#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
COMPOSE_FILE="$ROOT_DIR/docker-compose.prod.yml"
ENV_FILE="$ROOT_DIR/.env"
COMPOSE=(docker compose -f "$COMPOSE_FILE" --env-file "$ENV_FILE")

log() {
  printf '[coreacc] %s\n' "$*"
}

fail() {
  printf '[coreacc][ERROR] %s\n' "$*" >&2
  exit 1
}

require_docker() {
  command -v docker >/dev/null 2>&1 || fail "Docker belum terpasang di server ini."
  docker compose version >/dev/null 2>&1 || fail "Docker Compose v2 belum tersedia."
}

gen_secret() {
  local length="${1:-32}"
  if command -v openssl >/dev/null 2>&1; then
    local bytes=$(( (length + 1) / 2 ))
    openssl rand -hex "$bytes" | cut -c1-"$length"
  else
    LC_ALL=C tr -dc 'A-Za-z0-9' </dev/urandom | head -c "$length"
  fi
}

load_env() {
  [[ -f "$ENV_FILE" ]] || fail "Berkas $ENV_FILE tidak ditemukan. Jalankan: $0 init --domain https://accounting.domain-anda.id"
  local line key val
  while IFS= read -r line || [[ -n "$line" ]]; do
    line="${line%$'\r'}"
    [[ -z "$line" || "$line" == \#* ]] && continue
    if [[ "$line" == *=* ]]; then
      key="${line%%=*}"
      val="${line#*=}"
      key="${key#"${key%%[![:space:]]*}"}"
      key="${key%"${key##*[![:space:]]}"}"
      if [[ "$val" =~ ^\"(.*)\"$ ]]; then
        val="${BASH_REMATCH[1]}"
      elif [[ "$val" =~ ^\'(.*)\'$ ]]; then
        val="${BASH_REMATCH[1]}"
      fi
      case "$key" in
        POSTGRES_USER|POSTGRES_PASSWORD|POSTGRES_DB|JWT_SECRET|FRONTEND_ORIGIN|SEED_SAMPLE_DATA|SEED_ADMIN_USERNAME|SEED_ADMIN_EMAIL|SEED_ADMIN_NAME|SEED_ADMIN_PASSWORD|BACKUP_DIR|RETENTION_DAYS|GEMINI_API_KEY|GEMINI_MODEL)
          export "$key=$val"
          ;;
      esac
    fi
  done < "$ENV_FILE"
}

validate_env() {
  [[ -n "${POSTGRES_PASSWORD:-}" ]] || fail "POSTGRES_PASSWORD kosong di $ENV_FILE"
  [[ "${POSTGRES_PASSWORD}" != GantiDengan* ]] || fail "POSTGRES_PASSWORD masih memakai nilai contoh di $ENV_FILE"
  [[ -n "${JWT_SECRET:-}" ]] || fail "JWT_SECRET kosong di $ENV_FILE"
  [[ "${JWT_SECRET}" != GantiDengan* ]] || fail "JWT_SECRET masih memakai nilai contoh di $ENV_FILE"
  [[ ${#JWT_SECRET} -ge 32 ]] || fail "JWT_SECRET minimal 32 karakter agar token JWT aman."
  if [[ "${SEED_SAMPLE_DATA:-false}" != "true" ]]; then
    [[ -n "${SEED_ADMIN_EMAIL:-}" ]] || fail "SEED_ADMIN_EMAIL kosong di $ENV_FILE"
    [[ -n "${SEED_ADMIN_PASSWORD:-}" ]] || fail "SEED_ADMIN_PASSWORD kosong di $ENV_FILE"
    [[ "${SEED_ADMIN_PASSWORD}" != GantiDengan* && "${SEED_ADMIN_PASSWORD}" != "Pajak#2026!" ]] || fail "SEED_ADMIN_PASSWORD masih memakai nilai contoh/bawaan di $ENV_FILE"
    [[ ${#SEED_ADMIN_PASSWORD} -ge 8 ]] || fail "SEED_ADMIN_PASSWORD minimal 8 karakter."
  fi
}

cmd_init() {
  require_docker
  local domain="https://accounting.domain-kantor-anda.co.id"
  local admin_email="supervisor@domain-kantor-anda.co.id"
  local admin_username=""
  local seed_sample="false"
  local force="false"

  while [[ $# -gt 0 ]]; do
    case "$1" in
      --domain)
        [[ $# -ge 2 ]] || fail "--domain memerlukan nilai URL (mis. https://acc.kkp-anda.id)"
        domain="$2"
        shift 2
        ;;
      --admin-email)
        [[ $# -ge 2 ]] || fail "--admin-email memerlukan alamat email"
        admin_email="$2"
        shift 2
        ;;
      --admin-username)
        [[ $# -ge 2 ]] || fail "--admin-username memerlukan username (3-64 karakter)"
        admin_username="$2"
        shift 2
        ;;
      --with-demo)
        seed_sample="true"
        shift
        ;;
      --force)
        force="true"
        shift
        ;;
      *)
        fail "Opsi init tidak dikenal: $1"
        ;;
    esac
  done

  if [[ -z "$admin_username" ]]; then
    admin_username="${admin_email%%@*}"
    admin_username="$(printf '%s' "$admin_username" | tr '[:upper:]' '[:lower:]' | sed 's/[^a-z0-9._-]/_/g')"
  fi

  if [[ -f "$ENV_FILE" && "$force" != "true" ]]; then
    log "Berkas .env sudah ada di $ENV_FILE (dilewati agar secret tidak tertimpa; pakai --force untuk menimpa)."
    return 0
  fi

  local pg_pass jwt_secret admin_pass
  pg_pass="$(gen_secret 24)"
  jwt_secret="$(gen_secret 48)"
  admin_pass="$(gen_secret 20)"

  umask 077
  cat >"$ENV_FILE" <<EOF
POSTGRES_USER=coreacc
POSTGRES_PASSWORD=${pg_pass}
POSTGRES_DB=core_accounting
JWT_SECRET=${jwt_secret}
FRONTEND_ORIGIN=${domain}
SEED_SAMPLE_DATA=${seed_sample}
SEED_ADMIN_USERNAME=${admin_username}
SEED_ADMIN_EMAIL=${admin_email}
SEED_ADMIN_NAME=Administrator Utama KKP
SEED_ADMIN_PASSWORD=${admin_pass}
EOF
  chmod 600 "$ENV_FILE"

  log "File konfigurasi produksi dibuat di: $ENV_FILE (izin 600)"
  log "Domain CORS         : $domain"
  log "Seed Demo Data      : $seed_sample"
  log "Kredensial Supervisor Awal (simpan di tempat aman):"
  log "  Username          : $admin_username"
  log "  Email             : $admin_email"
  log "  Password          : $admin_pass"
}

wait_for_services() {
  local attempts=45
  local i=1
  while [[ $i -le $attempts ]]; do
    if curl -fsS http://127.0.0.1:5180/api/health >/dev/null 2>&1 \
      && curl -fsS http://127.0.0.1:3180/ >/dev/null 2>&1; then
      return 0
    fi
    sleep 2
    i=$((i + 1))
  done

  log "Healthcheck melewati batas waktu 90 detik. Log kontainer terakhir:"
  "${COMPOSE[@]}" logs --tail=50 || true
  fail "Layanan tidak merespons pada 127.0.0.1:5180/api/health dan 127.0.0.1:3180/"
}

cmd_up() {
  require_docker
  load_env
  validate_env

  if [[ "$(docker inspect -f '{{.State.Health.Status}}' coreacc-postgres 2>/dev/null || true)" == "healthy" ]]; then
    log "PostgreSQL aktif terdeteksi; membuat backup pengaman sebelum rebuild..."
    "$ROOT_DIR/docker/scripts/backup.sh" || fail "Backup pradeploy gagal; deploy dibatalkan demi keamanan data."
  fi

  log "Membangun image Docker dan menjalankan kontainer CoreAccountingSystem..."
  "${COMPOSE[@]}" up -d --build --remove-orphans

  log "Menunggu API (127.0.0.1:5180) dan Web (127.0.0.1:3180) siap..."
  wait_for_services

  docker image prune -f >/dev/null 2>&1 || true
  docker builder prune -f --filter "until=24h" >/dev/null 2>&1 || true
  "${COMPOSE[@]}" ps
  log "Deploy selesai. Pastikan Nginx/aaPanel mem-proxy HTTPS ke 127.0.0.1:5180/api/ dan 127.0.0.1:3180/."
}

cmd_update() {
  require_docker
  command -v git >/dev/null 2>&1 || fail "git belum terpasang di server."
  log "Mengambil pembaruan terbaru dari origin/main..."
  git -C "$ROOT_DIR" pull --ff-only origin main
  cmd_up
}

cmd_status() {
  require_docker
  load_env
  "${COMPOSE[@]}" ps
}

cmd_logs() {
  require_docker
  load_env
  "${COMPOSE[@]}" logs -f --tail=100 "$@"
}

cmd_restart() {
  require_docker
  load_env
  "${COMPOSE[@]}" restart "$@"
  wait_for_services
  "${COMPOSE[@]}" ps
}

cmd_down() {
  require_docker
  load_env
  "${COMPOSE[@]}" down
}

print_help() {
  cat <<'EOF'
CoreAccountingSystem VPS Docker Deploy Script

Pemakaian:
  ./docker/scripts/deploy.sh <perintah> [opsi]

Perintah:
  init [--domain URL] [--admin-email EMAIL] [--with-demo] [--force]
      Membuat berkas .env produksi dengan password & JWT secret acak (chmod 600).
      Default tanpa --with-demo membuat akun Supervisor bersih tanpa data PT contoh.
  up (default)
      Memvalidasi .env, mem-backup DB jika sudah berjalan, build image Docker,
      menjalankan PostgreSQL + API + Web, serta menunggu healthcheck lulus.
  update
      Menarik commit terbaru (git pull --ff-only origin main) lalu menjalankan up.
  status
      Menampilkan status seluruh kontainer Docker.
  logs [service]
      Menampilkan log kontainer (api, web, postgres).
  restart [service]
      Me-restart kontainer lalu memverifikasi healthcheck.
  down
      Menghentikan dan menghapus kontainer (volume data coreacc_pgdata tetap aman).
  help | --help
      Menampilkan panduan ini.
EOF
}

main() {
  local cmd="${1:-up}"
  if [[ $# -gt 0 ]]; then
    shift
  fi

  case "$cmd" in
    init) cmd_init "$@" ;;
    up) cmd_up ;;
    update) cmd_update ;;
    status) cmd_status ;;
    logs) cmd_logs "$@" ;;
    restart) cmd_restart "$@" ;;
    down) cmd_down ;;
    help|-h|--help) print_help ;;
    *) fail "Perintah tidak dikenal: $cmd. Jalankan '$0 --help' untuk daftar perintah." ;;
  esac
}

main "$@"
