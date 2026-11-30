#!/usr/bin/env bash
set -euo pipefail
umask 077

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
ENV_FILE="$ROOT_DIR/.env"
if [[ -f "$ENV_FILE" ]]; then
  while IFS= read -r line || [[ -n "$line" ]]; do
    line="${line%$'\r'}"
    [[ -z "$line" || "$line" == \#* ]] && continue
    if [[ "$line" == *=* ]]; then
      key="${line%%=*}"
      val="${line#*=}"
      key="${key#"${key%%[![:space:]]*}"}"
      key="${key%"${key##*[![:space:]]}"}"
      if [[ "$val" =~ ^\"(.*)\"$ || "$val" =~ ^\'(.*)\'$ ]]; then
        val="${BASH_REMATCH[1]}"
      fi
      case "$key" in
        POSTGRES_USER|POSTGRES_PASSWORD|POSTGRES_DB|BACKUP_DIR|RETENTION_DAYS)
          export "$key=$val"
          ;;
      esac
    fi
  done < "$ENV_FILE"
fi

BACKUP_DIR="${BACKUP_DIR:-/www/backup/core_accounting}"
RETENTION_DAYS="${RETENTION_DAYS:-14}"
TIMESTAMP="$(date +%Y%m%d_%H%M%S)"
FILENAME="core_accounting_${TIMESTAMP}.dump"
TARGET_PATH="${BACKUP_DIR}/${FILENAME}"

if [[ "$(docker inspect -f '{{.State.Running}}' coreacc-postgres 2>/dev/null || true)" != "true" ]]; then
  printf '[coreacc][ERROR] Kontainer coreacc-postgres sedang tidak berjalan.\n' >&2
  exit 1
fi

mkdir -p "$BACKUP_DIR"
chmod 700 "$BACKUP_DIR"

docker exec coreacc-postgres pg_dump -U "${POSTGRES_USER:-coreacc}" -Fc "${POSTGRES_DB:-core_accounting}" > "$TARGET_PATH"

if [[ ! -s "$TARGET_PATH" ]]; then
  rm -f "$TARGET_PATH"
  printf '[coreacc][ERROR] File backup kosong: %s\n' "$TARGET_PATH" >&2
  exit 1
fi

gzip -f "$TARGET_PATH"
chmod 600 "${TARGET_PATH}.gz"
find "$BACKUP_DIR" -name "core_accounting_*.dump.gz" -type f -mtime +"$RETENTION_DAYS" -delete

printf '[coreacc] Backup created: %s.gz (mode 600)\n' "$TARGET_PATH"
