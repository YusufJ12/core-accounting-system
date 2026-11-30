#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
COMPOSE_FILE="$ROOT_DIR/docker-compose.prod.yml"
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
        POSTGRES_USER|POSTGRES_PASSWORD|POSTGRES_DB)
          export "$key=$val"
          ;;
      esac
    fi
  done < "$ENV_FILE"
fi

usage() {
  cat <<'EOF'
Pemakaian: ./docker/scripts/restore.sh <path/ke/core_accounting_YYYYMMDD_HHMMSS.dump.gz> [--yes]
EOF
}

if [[ $# -lt 1 || "$1" == "-h" || "$1" == "--help" ]]; then
  usage
  exit 0
fi

BACKUP_FILE="$1"
AUTO_CONFIRM="${2:-}"

[[ -f "$BACKUP_FILE" ]] || {
  printf '[coreacc][ERROR] File backup tidak ditemukan: %s\n' "$BACKUP_FILE" >&2
  exit 1
}

if [[ "$(docker inspect -f '{{.State.Running}}' coreacc-postgres 2>/dev/null || true)" != "true" ]]; then
  printf '[coreacc][ERROR] Kontainer coreacc-postgres sedang tidak berjalan.\n' >&2
  exit 1
fi

if [[ "$AUTO_CONFIRM" != "--yes" ]]; then
  printf 'PERINGATAN: Restore akan menimpa seluruh isi database "%s" dari %s.\n' "${POSTGRES_DB:-core_accounting}" "$BACKUP_FILE"
  printf 'Ketik RESTORE untuk melanjutkan: '
  read -r confirm
  [[ "$confirm" == "RESTORE" ]] || {
    printf '[coreacc] Restore dibatalkan.\n'
    exit 1
  }
fi

printf '[coreacc] Menghentikan sementara kontainer coreacc-api...\n'
docker compose -f "$COMPOSE_FILE" --env-file "$ENV_FILE" stop api

printf '[coreacc] Memulihkan database dari %s...\n' "$BACKUP_FILE"
gunzip -c "$BACKUP_FILE" | docker exec -i coreacc-postgres pg_restore \
  -U "${POSTGRES_USER:-coreacc}" \
  -d "${POSTGRES_DB:-core_accounting}" \
  --clean --if-exists --no-owner --no-privileges

printf '[coreacc] Menjalankan kembali kontainer coreacc-api...\n'
docker compose -f "$COMPOSE_FILE" --env-file "$ENV_FILE" start api

for _ in $(seq 1 30); do
  if curl -fsS http://127.0.0.1:5180/api/health >/dev/null 2>&1; then
    printf '[coreacc] Restore selesai dan API kembali sehat.\n'
    exit 0
  fi
  sleep 2
done

printf '[coreacc][ERROR] Database berhasil di-restore, namun healthcheck API melewati batas waktu.\n' >&2
exit 1
