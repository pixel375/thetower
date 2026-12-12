#!/usr/bin/env bash
# User-local desktop launcher. Never modifies the runner checkout or personal saves.
set -euo pipefail
repo=https://github.com/pixel375/thetower.git
base="$HOME/.local/share/the-tower-playtest"
launcher="$HOME/.local/bin/the-tower-playtest"
checkout="$base/source"
die(){ printf 'The Tower: %s\n' "$*" >&2; exit 1; }

preserve_checkout(){
    [[ -d "$checkout/.git" && ! -L "$checkout" ]] || die "Unexpected checkout; refusing recovery."
    local backup
    backup="$(mktemp -d "$base/source-backup.XXXXXXXX")"
    mv -- "$checkout" "$backup/source"
    printf 'Previous checkout preserved at: %s/source\n' "$backup"
}

# Update the installed launcher atomically, even when it is currently running.
refresh_launcher(){
    local candidate="$1" temporary
    [[ -f "$candidate" && ! -L "$candidate" ]] || die "Updated launcher missing."
    bash -n "$candidate"
    mkdir -p -- "$(dirname "$launcher")"
    if [[ -f "$launcher" ]] && cmp -s "$candidate" "$launcher"; then return; fi
    temporary="$(mktemp "$(dirname "$launcher")/.the-tower-playtest.XXXXXXXX")"
    if ! install -m 0755 -- "$candidate" "$temporary" || ! mv -fT -- "$temporary" "$launcher"; then
        rm -f -- "$temporary"
        die "Could not refresh installed launcher."
    fi
    printf 'Desktop launcher updated.\n'
}

case "${1:---install}" in
--install)
    command -v xdg-user-dir >/dev/null || die "xdg-user-dir is required in desktop mode."
    desktop="$(xdg-user-dir DESKTOP)"
    [[ "$desktop" = /* && "$desktop" != "$HOME" ]] || die "Configure a Desktop folder first."
    # Desktop Entry Exec quoting supports ordinary absolute paths including spaces.
    # Reject other special characters rather than emitting an ambiguous command.
    [[ "$launcher" =~ ^/[a-zA-Z0-9_./\ -]+$ ]] || die "Unsupported special character in home path."
    mkdir -p -- "$(dirname "$launcher")" "$desktop" "$HOME/.local/share/applications"
    if [[ "$(realpath "$0")" != "$(realpath -m "$launcher")" ]]; then
        refresh_launcher "$0"
    fi
    entry="$HOME/.local/share/applications/the-tower-playtest.desktop"
    cat > "$entry" <<EOF
[Desktop Entry]
Type=Application
Name=The Tower (Playtest)
Comment=Update, compile and start the latest main gameplay build
Exec=/usr/bin/env bash "$launcher" --run
Icon=applications-games
Terminal=true
Categories=Game;
StartupNotify=false
EOF
    install -m 0755 -- "$entry" "$desktop/The Tower.desktop"
    printf 'Installed desktop shortcut: %s\n' "$desktop/The Tower.desktop"
    ;;
--recover)
    # Explicitly requested recovery. Preserve the ENTIRE old checkout,
    # including unknown generated files and any real edits, without reset.
    mkdir -p -- "$base"
    exec 9>"$base/launch.lock"
    flock -n 9 || die "Close the running game or update before recovery."
    if [[ -e "$checkout" ]]; then
        preserve_checkout
    fi
    printf 'Recovery complete. Launch The Tower again to clone current main.\n'
    ;;
--run)
    shift
    # Keep errors readable when launched from a KDE terminal.
    trap 'status=$?; if ((status != 0)); then printf "\nThe Tower did not start or exited with an error (%s).\n" "$status" >&2; if [[ -t 0 ]]; then read -r -p "Press Enter to close..." _ || true; fi; fi' EXIT
    mkdir -p -- "$base"
    exec 9>"$base/launch.lock"
    flock -n 9 || die "A playtest update or game is already running."
    envfile="$HOME/Applications/TowerToolchain/environment.sh"
    [[ -r "$envfile" ]] || die "Existing SteamOS toolchain not found: $envfile"
    # shellcheck disable=SC1090
    source "$envfile"
    command -v git >/dev/null || die "Git is required."
    command -v dotnet >/dev/null || die ".NET SDK is unavailable."
    if [[ ! -e "$checkout" ]]; then
        git clone --single-branch --branch main -- "$repo" "$checkout"
    fi
    [[ -d "$checkout/.git" && ! -L "$checkout" ]] || die "Playtest source path is not a dedicated Git checkout."
    cd "$checkout"
    [[ "$(git remote get-url origin)" == "$repo" ]] || die "Unexpected source remote; refusing update."
    # Local excludes cover sidecars even on older commits, before a pull can
    # install the corresponding .gitignore. Never ignore actual source edits.
    exclude="$(git rev-parse --git-path info/exclude)"
    mkdir -p -- "$(dirname "$exclude")"
    for pattern in '/game/i18n/bootstrap.csv.import' '/game/i18n/*.translation' '/game/*.cs.uid' '/game/art/*.gdshader.uid' '/game/art/packs/.tower-local-art.sha256' '/game/art/packs/.local-art-stage-*/' '/game/p0_assets/' '/.p0-stage-*/' '/game/expansion_assets/' '/.expansion-stage-*/'; do
        if ! grep -qxF -- "$pattern" "$exclude" 2>/dev/null; then
            printf '\n%s\n' "$pattern" >> "$exclude"
        fi
    done
    git fetch --no-tags origin refs/heads/main
    target="$(git rev-parse FETCH_HEAD)"
    changes="$(git status --porcelain --untracked-files=normal)"
    if [[ -n "$changes" || "$(git branch --show-current)" != main ]] || ! git merge-base --is-ancestor HEAD "$target"; then
        printf 'Playtest checkout has local changes or diverged. Preserving it automatically.\n%s\n' "$changes"
        cd "$base"
        preserve_checkout
        git clone --single-branch --branch main -- "$repo" "$checkout"
        cd "$checkout"
        # Remote may advance between fetch and clone. The clone is the new target.
        target="$(git rev-parse HEAD)"
    else
        # A newly tracked file may collide with an ignored generated file.
        # Git must not silently overwrite it. Preserve the old checkout instead.
        if ! git merge --ff-only --no-overwrite-ignore "$target"; then
            cd "$base"
            preserve_checkout
            git clone --single-branch --branch main -- "$repo" "$checkout"
            cd "$checkout"
            target="$(git rev-parse HEAD)"
        fi
    fi
    [[ "$(git rev-parse HEAD)" == "$target" ]] || die "Source update did not reach remote main."
    refresh_launcher "$checkout/scripts/install-steamos-playtest.sh"
    printf 'Starting The Tower from main commit %s\n' "$(git rev-parse --short HEAD)"
    # Import optional user-local packs with the standard native build.
    if [[ -z "${TOWER_LOCAL_ART_DIR:-}" && -f "$base/art/SHA256SUMS" ]]; then
        export TOWER_LOCAL_ART_DIR="$base/art"
    fi
    export SourceRevisionId="$target"
    bash scripts/dev.sh run "$@"
    ;;
*) die "Usage: bash install-steamos-playtest.sh [--install|--run|--recover]" ;;
esac
