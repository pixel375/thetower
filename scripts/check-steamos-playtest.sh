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
mkdir -p "$tmp/upstream/game/i18n"
echo fixture > "$tmp/upstream/game/Main.cs"
printf 'key,en\nfixture,Fixture\n' > "$tmp/upstream/game/i18n/bootstrap.csv"
cp "$script" "$tmp/upstream/scripts/install-steamos-playtest.sh"
# Simulate an older commit which did not ignore the generated CSV sidecar.
sed -i '\|^/game/i18n/bootstrap.csv.import$|d' "$tmp/upstream/.gitignore"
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
echo '[remap]' > "$source_dir/game/i18n/bootstrap.csv.import"
echo update > "$tmp/upstream/version.txt"
# New remote launcher must install itself on ordinary update.
echo '# launcher update witness' >> "$tmp/upstream/scripts/install-steamos-playtest.sh"
git -C "$tmp/upstream" add .
git -C "$tmp/upstream" commit -qm update
bash "$launcher" --run
test "$(cat "$HOME/launch-witness")" = "$(git -C "$tmp/upstream" rev-parse HEAD)"
grep -q 'launcher update witness' "$launcher"
shopt -s nullglob
backups=("$HOME/.local/share/the-tower-playtest"/source-backup.*/source)
test "${#backups[@]}" = 0
test -f "$source_dir/game/i18n/bootstrap.csv.import"
# Real edits and unknown files are preserved automatically; current main launches.
echo dirty >> "$source_dir/version.txt"
echo preserved > "$source_dir/local-notes.txt"
rm "$HOME/launch-witness"
bash "$launcher" --run
test "$(cat "$HOME/launch-witness")" = "$(git -C "$tmp/upstream" rev-parse HEAD)"
backups=("$HOME/.local/share/the-tower-playtest"/source-backup.*/source)
test "${#backups[@]}" = 1
grep -q preserved "${backups[0]}/local-notes.txt"
grep -q dirty "${backups[0]}/version.txt"
test -f "${backups[0]}/game/Main.cs.uid"
# Local commits are also preserved, not reset.
git -C "$source_dir" commit --allow-empty -qm local
local_head="$(git -C "$source_dir" rev-parse HEAD)"
bash "$launcher" --run
test "$(cat "$HOME/launch-witness")" = "$(git -C "$tmp/upstream" rev-parse HEAD)"
backups=("$HOME/.local/share/the-tower-playtest"/source-backup.*/source)
test "${#backups[@]}" = 2
found=0
for saved in "${backups[@]}"; do
    if [[ "$(git -C "$saved" rev-parse HEAD)" == "$local_head" ]]; then found=1; fi
done
test "$found" = 1
# Explicit recovery remains available.
bash "$launcher" --recover
test ! -e "$source_dir"
bash "$launcher" --run
test "$(cat "$HOME/launch-witness")" = "$(git -C "$tmp/upstream" rev-parse HEAD)"
echo TOWER_STEAMOS_LAUNCHER_OK
