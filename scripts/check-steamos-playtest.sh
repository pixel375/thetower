#!/usr/bin/env bash
# Disposable fixture only: no real network, desktop, toolchain or game saves.
set -euo pipefail
script="$(cd "$(dirname "$0")" && pwd)/install-steamos-playtest.sh"
tmp="$(mktemp -d)"
trap 'rm -rf -- "$tmp"' EXIT
export HOME="$tmp/home with spaces"
mkdir -p "$HOME/Desktop" "$HOME/Applications/TowerToolchain" "$tmp/bin" "$tmp/upstream/scripts"
export PATH="$tmp/bin:$PATH"
export GIT_CONFIG_NOSYSTEM=1 GIT_CONFIG_GLOBAL="$tmp/gitconfig"
git config --global user.name "Tower launcher test"
git config --global user.email "fixture@example.invalid"
git config --global protocol.file.allow always
# Keep the expected origin URL literal while rewriting transport to fixture.
git config --global url."file://$tmp/upstream".insteadOf https://github.com/pixel375/thetower.git
# git remote get-url expands rewrite, so override only this read in test wrapper.
real_git="$(command -v git)"
cat > "$tmp/bin/git" <<EOF
#!/usr/bin/env bash
if [[ "\$*" == "remote get-url origin" ]]; then
    exec "$real_git" config --get remote.origin.url
fi
exec "$real_git" "\$@"
EOF
cat > "$tmp/bin/xdg-user-dir" <<'EOF'
#!/usr/bin/env bash
printf '%s/Desktop\n' "$HOME"
EOF
cat > "$tmp/bin/dotnet" <<'EOF'
#!/usr/bin/env bash
exit 0
EOF
chmod +x "$tmp/bin/"*
printf '# fixture\n' > "$HOME/Applications/TowerToolchain/environment.sh"
git -C "$tmp/upstream" init -b main -q
cat > "$tmp/upstream/scripts/dev.sh" <<'EOF'
#!/usr/bin/env bash
set -euo pipefail
[[ "$1" == run ]]
git rev-parse HEAD > "$HOME/launch-witness"
EOF
cp "$(dirname "$script")/../.gitignore" "$tmp/upstream/.gitignore"
mkdir -p "$tmp/upstream/game"
echo fixture > "$tmp/upstream/game/Main.cs"
git -C "$tmp/upstream" add .
git -C "$tmp/upstream" commit -qm initial
bash "$script" --install
launcher="$HOME/.local/bin/the-tower-playtest"
test -x "$launcher"
grep -F "Exec=/usr/bin/env bash \"$launcher\" --run" "$HOME/Desktop/The Tower.desktop"
bash "$launcher" --run
test "$(cat "$HOME/launch-witness")" = "$(git -C "$tmp/upstream" rev-parse HEAD)"
source_dir="$HOME/.local/share/the-tower-playtest/source"
echo 'uid://fixture' > "$source_dir/game/Main.cs.uid"
echo update > "$tmp/upstream/version.txt"
git -C "$tmp/upstream" add .
git -C "$tmp/upstream" commit -qm update
bash "$launcher" --run
test "$(cat "$HOME/launch-witness")" = "$(git -C "$tmp/upstream" rev-parse HEAD)"
source_dir="$HOME/.local/share/the-tower-playtest/source"
echo dirty >> "$source_dir/version.txt"
rm "$HOME/launch-witness"
if bash "$launcher" --run </dev/null; then echo "dirty checkout unexpectedly launched" >&2; exit 1; fi
test ! -e "$HOME/launch-witness"
grep -q dirty "$source_dir/version.txt"
git -C "$source_dir" restore version.txt
git -C "$source_dir" commit --allow-empty -qm local
if bash "$launcher" --run </dev/null; then echo "local commit unexpectedly launched" >&2; exit 1; fi
test ! -e "$HOME/launch-witness"
echo preserved > "$source_dir/local-notes.txt"
bash "$launcher" --recover
test ! -e "$source_dir"
shopt -s nullglob
backups=("$HOME/.local/share/the-tower-playtest"/source-backup.*/source)
test "${#backups[@]}" = 1
grep -q preserved "${backups[0]}/local-notes.txt"
test -f "${backups[0]}/game/Main.cs.uid"
bash "$launcher" --run
test "$(cat "$HOME/launch-witness")" = "$(git -C "$tmp/upstream" rev-parse HEAD)"
echo TOWER_STEAMOS_LAUNCHER_OK
