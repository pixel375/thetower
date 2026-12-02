#!/usr/bin/env bash
# Use rootless Podman, never install PHP/MariaDB into the immutable SteamOS root.
set -euo pipefail
[[ "$(podman info --format '{{.Host.Security.Rootless}}')" == true ]]
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
work="$(mktemp -d "${RUNNER_TEMP:-/tmp}/tower-db.XXXXXXXX")"
pod="tower-fixture-${GITHUB_RUN_ID:-local}-${GITHUB_RUN_ATTEMPT:-1}-$$"
db="$pod-db"
image=localhost/tower-php83-pdo:1
cleanup() { podman pod rm -f "$pod" >/dev/null 2>&1 || true; rm -rf -- "$work"; }
trap cleanup EXIT
# Build once in rootless storage, reuse on subsequent runs. Upstream PHP image
# supplies the extension build tools; no host package manager involved.
if ! podman image exists "$image"; then
  printf '%s\n' 'FROM docker.io/library/php:8.3-cli' 'RUN docker-php-ext-install pdo_mysql' > "$work/Containerfile"
  podman build --pull=missing --tag "$image" --file "$work/Containerfile" "$work"
fi
podman run --rm --network none "$image" php -r 'if (PHP_INT_SIZE !== 8 || !extension_loaded("pdo_mysql")) exit(1); echo PHP_VERSION, PHP_EOL;'
podman run --rm --network none -v "$root/tools/verification-spike:/fixture:ro" "$image" php -l /fixture/parity.php
podman run --rm --network none -v "$root/tools/verification-spike:/fixture:ro" "$image" php /fixture/parity.php
# Isolated shared pod network, no ports exposed on the host, no production DB.
podman pull docker.io/library/mariadb:11.8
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
echo TOWER_STEAMOS_DB_CHECKS_OK
