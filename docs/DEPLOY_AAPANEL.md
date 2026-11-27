# Panduan Deploy Produksi ke VPS (100% Docker + aaPanel Nginx)

Panduan ini dirancang untuk server VPS Linux (disarankan minimal **2-3 Core CPU, 4 GB RAM, 60 GB NVMe**) dengan **Docker** dan **aaPanel** terpasang.

**Seluruh layanan aplikasi berjalan di dalam kontainer Docker**, sehingga di host VPS Anda **tidak perlu memasang .NET SDK, Node.js, maupun PostgreSQL**. Semua port kontainer hanya di-bind ke `127.0.0.1` dan hanya dapat diakses publik lewat HTTPS Reverse Proxy Nginx (aaPanel).

## 1. Arsitektur Kontainer (`docker-compose.prod.yml`)
- **PostgreSQL 18 (`coreacc-postgres`):** limit `1536 MB`, `shared_buffers=384MB`, port `127.0.0.1:5438:5432`, volume permanen `coreacc_pgdata`.
- **ASP.NET Core 10 API (`coreacc-api`):** limit `512 MB` (termasuk `fonts-noto-cjk` untuk PDF Mandarin `简体中文` dan `curl` healthcheck), port `127.0.0.1:5180:8080`.
- **Next.js Static SPA (`coreacc-web` / Nginx Alpine):** limit `64 MB`, port `127.0.0.1:3180:80` dengan gzip aktif.
- **Total Limit Memori Kontainer:** ~2.1 GB (menyisakan ~1.9 GB RAM aman untuk OS Linux + aaPanel).

## 2. Deploy Pertama Kali dengan Script (`deploy.sh`)
1. Pastikan **Docker** dan **Docker Compose v2** aktif di VPS.
2. Clone repository dari GitHub ke folder terpisah dari root web aaPanel (misalnya `/opt/core-accounting`) dan beri izin eksekusi:
   ```bash
   cd /opt
   git clone https://github.com/YusufJ12/core-accounting-system.git core-accounting
   cd /opt/core-accounting
   chmod +x docker/scripts/*.sh
   ```
3. Inisialisasi `.env` produksi secara otomatis (script akan membuat password PostgreSQL, `JWT_SECRET`, dan password Supervisor acak):
   - **Mode produksi bersih (tanpa PT contoh, disarankan untuk kantor):**
     ```bash
     ./docker/scripts/deploy.sh init --domain https://accounting.kkp-anda.id --admin-email admin@kkp-anda.id
     ```
   - **Atau sertakan data demo CKP/SBM/MJN (untuk staging/demo):**
     ```bash
     ./docker/scripts/deploy.sh init --domain https://demo.kkp-anda.id --admin-email supervisor@kkp-anda.id --with-demo
     ```
   Catat email dan password Supervisor awal yang ditampilkan di terminal.
4. Bangun dan jalankan seluruh kontainer serta tunggu verifikasi healthcheck:
   ```bash
   ./docker/scripts/deploy.sh up
   ```
   Untuk memeriksa status atau log kapan saja:
   ```bash
   ./docker/scripts/deploy.sh status
   ./docker/scripts/deploy.sh logs api
   ```

## 3. Update Versi Terbaru dari GitHub (1 Perintah)
Setiap kali ada commit baru di GitHub branch `main`:
```bash
cd /opt/core-accounting
./docker/scripts/deploy.sh update
```
Perintah `update` otomatis membuat backup pengaman PostgreSQL lebih dahulu (jika kontainer DB sedang sehat), menarik commit terbaru (`git pull --ff-only`), membangun ulang image Docker, memverifikasi healthcheck `127.0.0.1:5180/api/health` dan `127.0.0.1:3180/`, serta membersihkan image lama yang tidak terpakai.

## 4. Pengaturan Website, Reverse Proxy, & SSL di aaPanel
1. Buka panel **Website -> Add site** di aaPanel menggunakan domain/subdomain kantor Anda (mis. `accounting.kkp-anda.id`), pilih **PHP version: Pure static**.
2. Aktifkan **SSL -> Let's Encrypt** dan nyalakan **Force HTTPS**.
3. Masuk ke **Site Settings -> Config** lalu tempel blok `location /api/` dan `location /` dari berkas `docker/nginx/aapanel-reverse-proxy.conf` sebelum kurung penutup `}`.
4. Simpan konfigurasi Nginx dan uji login lewat HTTPS.

## 5. Jadwal Backup Harian & Restore Database
1. Di aaPanel **Cron -> Add Task**:
   - **Type:** Shell Script
   - **Name:** `Backup CoreAccounting Postgres 18`
   - **Period:** Setiap hari pukul `02:00 WIB`
   - **Script content:**
     ```bash
     /opt/core-accounting/docker/scripts/backup.sh
     ```
   Skrip otomatis membaca `.env`, membuat `pg_dump -Fc` terkompresi (`.dump.gz`) di `/www/backup/core_accounting`, dan menghapus arsip yang lebih lama dari 14 hari.
2. Untuk memulihkan cadangan database sewaktu-waktu:
   ```bash
   ./docker/scripts/restore.sh /www/backup/core_accounting/core_accounting_YYYYMMDD_HHMMSS.dump.gz
   ```
