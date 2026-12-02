#!/usr/bin/env bash
# Use rootless Podman, never install PHP/MariaDB into the immutable SteamOS root.
set -euo pipefail
# Godot's per-job XDG environment must never redirect container image layers
# into the temporary directory deleted by the runner. Use persistent project
# storage, and never prune the user's default Podman store.
cache="${TOWER_BUILD_CACHE:-$HOME/tower-build-cache}/podman"
export XDG_DATA_HOME="$cache/data" XDG_CONFIG_HOME="$cache/config" XDG_CACHE_HOME="$cache/cache"
mkdir -p "$XDG_DATA_HOME" "$XDG_CONFIG_HOME" "$XDG_CACHE_HOME"
exec 9>"$cache/.fixture.lock"
flock -w 90 9
[[ "$(podman info --format '{{.Host.Security.Rootless}}')" == true ]]
graph="$(podman info --format '{{.Store.GraphRoot}}')"
[[ "$graph" == "$XDG_DATA_HOME/containers/storage" ]] || { echo "::error::Unexpected Podman graph root: $graph"; exit 1; }
printf 'Persistent Podman graph root: %s\n' "$graph"
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
work="$(mktemp -d "${RUNNER_TEMP:-/tmp}/tower-db.XXXXXXXX")"
pod="tower-fixture-${GITHUB_RUN_ID:-local}-${GITHUB_RUN_ATTEMPT:-1}-$$"
db="$pod-db"
image=localhost/tower-php83-pdo:1
cleanup() {
  local status=$?
  trap - EXIT
  if podman pod exists "$pod"; then
    podman pod rm -f "$pod" >/dev/null || status=1
  fi
  rm -rf -- "$work" || status=1
  exit "$status"
}
trap cleanup EXIT
# Build once in rootless storage, reuse on subsequent runs. Upstream PHP image
# supplies the extension build tools; no host package manager involved.
if ! podman image exists "$image"; then
  printf '%s\n' 'FROM docker.io/library/php:8.3-cli' 'RUN docker-php-ext-install pdo_mysql' > "$work/Containerfile"
  podman build --pull=missing --tag "$image" --file "$work/Containerfile" "$work"
else
  echo TOWER_PHP_IMAGE_CACHE_HIT
fi
podman run --rm --network none "$image" php -r 'if (PHP_INT_SIZE !== 8 || !extension_loaded("pdo_mysql")) exit(1); echo PHP_VERSION, PHP_EOL;'
podman run --rm --network none -v "$root/tools/verification-spike:/fixture:ro" "$image" php -l /fixture/parity.php
podman run --rm --network none -v "$root/tools/verification-spike:/fixture:ro" "$image" php /fixture/parity.php
# Isolated shared pod network, no ports exposed on the host, no production DB.
if ! podman image exists docker.io/library/mariadb:11.8; then
  podman pull docker.io/library/mariadb:11.8
else
  echo TOWER_MARIADB_IMAGE_CACHE_HIT
fi
podman pod create --name "$pod" >/dev/null
password="$(openssl rand -hex 24)"
root_password="$(openssl rand -hex 24)"
if [[ -n "${GITHUB_ACTIONS:-}" ]]; then
  echo "::add-mask::$password"
  echo "::add-mask::$root_password"
fi
podman run --rm -d --pod "$pod" --name "$db" \
  -e MARIADB_ROOT_PASSWORD="$root_password" -e MARIADB_DATABASE=tower_spike \
  -e MARIADB_USER=tower_fixture -e MARIADB_PASSWORD="$password" \
  --tmpfs /var/lib/mysql:rw,size=512m docker.io/library/mariadb:11.8 >/dev/null
ready=0
for i in $(seq 1 90); do
  if podman exec "$db" healthcheck.sh --connect --innodb_initialized >/dev/null 2>&1; then ready=1; break; fi
  sleep 1
done
[[ "$ready" == 1 ]]
podman run --rm --pod "$pod" -v "$root/tools/verification-spike:/fixture:ro" \
  -e TOWER_DISPOSABLE_DB=1 -e TOWER_SQL_PORT=3306 -e TOWER_SQL_PASSWORD="$password" \
  "$image" php /fixture/mariadb_spike.php
podman pod rm -f "$pod" >/dev/null
if podman pod exists "$pod"; then echo "::error::Fixture pod still exists"; exit 1; fi
echo TOWER_STEAMOS_DB_CHECKS_OK
