# Panduan Deploy Produksi ke VPS aaPanel (Docker Compose)

Panduan ini dirancang khusus untuk server **Dedicated VPS (3 Core CPU, 4 GB RAM, 60 GB NVMe)** dengan **aaPanel** terpasang, agar seluruh layanan aman, hemat RAM, dan terisolasi pada `127.0.0.1` (hanya dapat diakses publik melalui HTTPS Nginx aaPanel).

## 1. Alokasi Memori & Port (`docker-compose.prod.yml`)
- **PostgreSQL 18 (`coreacc-postgres`):** limit `1536 MB`, `shared_buffers=384MB`, port `127.0.0.1:5438:5432`
- **ASP.NET Core 10 API (`coreacc-api`):** limit `512 MB` (sudah termasuk `fonts-noto-cjk` untuk render PDF Mandarin `简体中文`), port `127.0.0.1:5180:8080`
- **Next.js Static SPA (`coreacc-web` / Nginx Alpine):** limit `64 MB`, port `127.0.0.1:3180:80`
- **Total RAM Maksimal Kontainer:** ~2.1 GB (menyisakan ~1.9 GB RAM aman untuk OS Linux + aaPanel).

## 2. Langkah Deploy di VPS
1. Pastikan **Docker** dan **Docker Compose v2** aktif di aaPanel (*Docker Manager* atau terminal SSH).
2. Unggah repositori ke folder server, misalnya `/www/wwwroot/core-accounting`.
3. Salin `.env.production.example` menjadi `.env` dan isi kata sandi database + `JWT_SECRET` (minimal 32 karakter acak) + domain produksi:
   ```bash
   cd /www/wwwroot/core-accounting
   cp .env.production.example .env
   nano .env
   ```
4. Jalankan build & start produksi:
   ```bash
   docker compose -f docker-compose.prod.yml --env-file .env up -d --build
   ```
5. Pastikan status seluruh kontainer `healthy` / `running`:
   ```bash
   docker compose -f docker-compose.prod.yml ps
   curl -s http://127.0.0.1:5180/api/health
   ```

## 3. Pengaturan Website, Reverse Proxy, & SSL di aaPanel
1. Buka panel **Website -> Add site** di aaPanel menggunakan domain/subdomain kantor Anda (mis. `accounting.kkp-anda.id`), **PHP version: Pure static**.
2. Aktifkan **SSL -> Let's Encrypt** dan aktifkan **Force HTTPS**.
3. Masuk ke **Site Settings -> Config** lalu tempel blok `location /api/` dan `location /` dari berkas `docker/nginx/aapanel-reverse-proxy.conf` sebelum blok penutup `}`.
4. Simpan konfigurasi Nginx dan uji login melalui HTTPS.

## 4. Jadwal Backup Harian Otomatis (Hemat Disk 60 GB)
1. Berikan izin eksekusi pada skrip backup:
   ```bash
   chmod +x /www/wwwroot/core-accounting/docker/scripts/backup.sh
   ```
2. Di aaPanel **Cron -> Add Task**:
   - **Type:** Shell Script
   - **Name:** `Backup CoreAccounting Postgres 18`
   - **Period:** Setiap hari pukul `02:00 WIB`
   - **Script content:**
     ```bash
     /www/wwwroot/core-accounting/docker/scripts/backup.sh
     ```
3. Skrip otomatis melakukan `pg_dump` terkompresi (`.sql.gz`) dan menghapus cadangan lebih lama dari 14 hari agar NVMe 60 GB tetap lega.
