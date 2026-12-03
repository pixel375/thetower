#!/usr/bin/env bash
# User-local desktop launcher. Never modifies the runner checkout or personal saves.
set -euo pipefail
repo=https://github.com/pixel375/thetower.git
base="$HOME/.local/share/the-tower-playtest"
launcher="$HOME/.local/bin/the-tower-playtest"
checkout="$base/source"
die(){ printf 'The Tower: %s\n' "$*" >&2; exit 1; }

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
        install -m 0755 -- "$0" "$launcher"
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
        [[ -d "$checkout/.git" && ! -L "$checkout" ]] || die "Unexpected checkout; refusing recovery."
        backup="$(mktemp -d "$base/source-backup.XXXXXXXX")"
        mv -- "$checkout" "$backup/source"
        printf 'Previous checkout preserved at: %s/source\n' "$backup"
    fi
    printf 'Recovery complete. Launch The Tower again to clone current main.\n'
    ;;
--run)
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
    [[ -d "$checkout/.git" ]] || die "Playtest source path is not a dedicated Git checkout."
    cd "$checkout"
    [[ "$(git remote get-url origin)" == "$repo" ]] || die "Unexpected source remote; refusing update."
    [[ "$(git branch --show-current)" == main ]] || die "Playtest checkout is not on main."
    changes="$(git status --porcelain --untracked-files=normal)"
    if [[ -n "$changes" ]]; then
        printf 'Changed files:\n%s\n' "$changes" >&2
        die "Playtest checkout has local changes. Run the installed launcher with --recover to preserve the entire checkout and start fresh."
    fi
    git fetch --no-tags origin refs/heads/main
    git merge-base --is-ancestor HEAD FETCH_HEAD || die "Local history is ahead or divergent; refusing to reset."
    git merge --ff-only FETCH_HEAD
    [[ "$(git rev-parse HEAD)" == "$(git rev-parse FETCH_HEAD)" ]] || die "Source update did not reach remote main."
    printf 'Starting The Tower from main commit %s\n' "$(git rev-parse --short HEAD)"
    # Reuse the repository's pinned-toolchain importer/build/launch script.
    bash scripts/dev.sh run
    ;;
*) die "Usage: bash install-steamos-playtest.sh [--install|--run|--recover]" ;;
esac
