#!/usr/bin/env bash
# OP-07: pg_dump diário, cifrado, com retenção de 7 dias. Cron: 2 3 * * * /opt/main-memo/backup.sh
# Restaurar em um banco VAZIO (OP-08): gpg -d arquivo.sql.gz.gpg | gunzip | psql "$URL_DO_BANCO_VAZIO"
set -euo pipefail
cd "$(dirname "$0")"
env_value() { grep -E "^$1=" .env | cut -d= -f2-; }
URL=${DATABASE_URL:-$(env_value DATABASE_URL)}
PASSPHRASE=${BACKUP_PASSPHRASE:-$(env_value BACKUP_PASSPHRASE)}
[ -n "$PASSPHRASE" ] || { echo "Defina BACKUP_PASSPHRASE" >&2; exit 1; }
DIR=${BACKUP_DIR:-backups}
ENGINE=$(command -v docker || command -v podman || true)
PG_DUMP=${PG_DUMP:-$ENGINE run --rm --network=host docker.io/library/postgres:18-alpine pg_dump}
mkdir -p "$DIR"
FILE="$DIR/main-memo-$(date +%F).sql.gz.gpg"
$PG_DUMP --no-owner --no-privileges "$URL" | gzip | gpg --batch --yes --symmetric --cipher-algo AES256 --passphrase-fd 3 -o "$FILE.tmp" 3<<<"$PASSPHRASE"
mv "$FILE.tmp" "$FILE"
find "$DIR" -name 'main-memo-*.gpg' -mtime +6 -delete
echo "$FILE"
