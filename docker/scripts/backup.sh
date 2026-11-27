#!/usr/bin/env bash
set -euo pipefail

BACKUP_DIR="${BACKUP_DIR:-/www/backup/core_accounting}"
RETENTION_DAYS="${RETENTION_DAYS:-14}"
TIMESTAMP="$(date +%Y%m%d_%H%M%S)"
FILENAME="core_accounting_${TIMESTAMP}.dump"

mkdir -p "$BACKUP_DIR"

docker exec coreacc-postgres pg_dump -U "${POSTGRES_USER:-coreacc}" -Fc "${POSTGRES_DB:-core_accounting}" > "${BACKUP_DIR}/${FILENAME}"
gzip -f "${BACKUP_DIR}/${FILENAME}"

find "$BACKUP_DIR" -name "core_accounting_*.dump.gz" -type f -mtime +"$RETENTION_DAYS" -delete

echo "Backup created: ${BACKUP_DIR}/${FILENAME}.gz"
