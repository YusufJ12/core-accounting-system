# Panduan Lengkap Deploy Produksi ke VPS (100% Docker + aaPanel Nginx)

Panduan ini disusun langkah demi langkah untuk server VPS Linux (disarankan minimal **2-3 Core CPU, 4 GB RAM, 60 GB NVMe**) dengan **Docker (+ Compose v2)** dan **aaPanel** terpasang.

**Seluruh layanan berjalan di dalam kontainer Docker**, sehingga di host VPS **tidak perlu memasang .NET SDK, Node.js, maupun PostgreSQL**. Semua port kontainer hanya di-bind ke `127.0.0.1` dan hanya dapat diakses publik lewat HTTPS Reverse Proxy Nginx (aaPanel):
- **PostgreSQL 18 (`coreacc-postgres`):** limit `1536 MB`, `shared_buffers=384MB`, port `127.0.0.1:5438:5432`, volume permanen `coreacc_pgdata`.
- **ASP.NET Core 10 API (`coreacc-api`):** limit `512 MB` (termasuk font `fonts-noto-cjk` untuk render PDF Mandarin `简体中文` & `curl` healthcheck), port `127.0.0.1:5180:8080`.
- **Next.js Static SPA (`coreacc-web` / Nginx Alpine):** limit `64 MB` dengan gzip aktif, port `127.0.0.1:3180:80`.

---

## Tahap 1: Persiapan Subdomain DNS & Firewall VPS

1. Masuk ke panel manajemen DNS domain Anda (Cloudflare / registrar domain), lalu tambahkan **A Record**:
   - **Type:** `A`
   - **Name / Host:** `accounting` (contoh menghasilkan `accounting.domain-kantor-anda.co.id`)
   - **Target / IPv4 Address:** IP publik VPS Anda
   - *Catatan Cloudflare:* atur ke **DNS Only** (ikon awan abu-abu) sementara saat menerbitkan SSL Let's Encrypt di aaPanel; setelah SSL aktif, Anda boleh mengembalikannya ke Proxy (**Full (Strict)**).
2. Pastikan port **`80`** (HTTP untuk validasi SSL) dan **`443`** (HTTPS) terbuka di menu **Security** aaPanel serta firewall provider cloud VPS Anda.

---

## Tahap 2: Clone & Jalankan Kontainer Docker via SSH

Simpan kode aplikasi **di luar** folder web publik aaPanel (`/www/wwwroot/...`), misalnya di `/opt/core-accounting`, agar file `.env` tidak pernah terekspos ke publik dan folder `.well-known` SSL tidak bentrok.

1. Login SSH sebagai `root` dan clone repository dari GitHub:
   ```bash
   cd /opt
   git clone https://github.com/YusufJ12/core-accounting-system.git core-accounting
   cd /opt/core-accounting
   chmod +x docker/scripts/*.sh
   ```
2. Buat file `.env` produksi otomatis (password database, `JWT_SECRET` 48 karakter, dan password Supervisor awal dibuat acak, file disimpan berizin `600`). Parameter `--admin-email` bebas memakai email kantor maupun Gmail biasa (hanya sebagai username login awal, tidak mengirim email):
   - **Mode produksi bersih (tanpa data contoh PT, disarankan untuk kantor):**
     ```bash
     ./docker/scripts/deploy.sh init --domain https://accounting.domain-kantor-anda.co.id --admin-email admin@gmail.com
     ```
   - **Atau mode staging/demo (sertakan contoh PT CKP, SBM, MJN):**
     ```bash
     ./docker/scripts/deploy.sh init --domain https://demo.domain-kantor-anda.co.id --admin-email admin@gmail.com --with-demo
     ```
   **Simpan email & password Supervisor awal** yang tercetak di terminal.
3. Build image dan nyalakan 3 kontainer hingga sehat (~2-4 menit pada build pertama):
   ```bash
   ./docker/scripts/deploy.sh up
   ```
   Tunggu sampai tampil daftar status kontainer dan pesan `[coreacc] Deploy selesai`.

---

## Tahap 3: Buat Website, SSL Let's Encrypt, & Reverse Proxy di aaPanel

1. Buka aaPanel -> **Website -> Add site**:
   - **Domain name:** isi persis `accounting.domain-kantor-anda.co.id`
   - **PHP version:** pilih **Pure static**
   - Klik **Submit**.
2. Klik nama situs tersebut -> tab **SSL -> Let's Encrypt**:
   - Centang domain Anda -> klik **Apply**.
   - Aktifkan tombol **Force HTTPS**.
3. Pindah ke tab **Config**:
   - **Wajib hapus** dua blok bawaan aaPanel berikut agar file `.js`, `.css`, dan gambar Next.js tidak menghasilkan error 404:
     - `location ~ .*\.(gif|jpg|jpeg|png|bmp|swf)$ { ... }`
     - `location ~ .*\.(js|css)?$ { ... }`
   - Tepat sebelum kurung penutup `}` paling akhir (atau gunakan struktur contoh di bawah ini dengan menyesuaikan nama domain Anda), tempel isi dari `docker/nginx/aapanel-reverse-proxy.conf`:
     ```nginx
     location ^~ /api/ {
         proxy_pass http://127.0.0.1:5180/api/;
         proxy_http_version 1.1;
         proxy_set_header Host $host;
         proxy_set_header X-Real-IP $remote_addr;
         proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
         proxy_set_header X-Forwarded-Proto $scheme;
         client_max_body_size 25M;
     }

     location / {
         proxy_pass http://127.0.0.1:3180/;
         proxy_http_version 1.1;
         proxy_set_header Host $host;
         proxy_set_header X-Real-IP $remote_addr;
         proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
         proxy_set_header X-Forwarded-Proto $scheme;
     }
     ```
   - Klik **Save**.

---

## Tahap 4: Checklist Pertama Kali Login Produksi

1. Buka `https://accounting.domain-kantor-anda.co.id` lalu login memakai email & password Supervisor awal hasil perintah `init`.
2. Masuk ke **Pengaturan -> Profil Akun** untuk mengganti kata sandi awal dan mengunggah foto profil bila diperlukan.
3. Masuk ke **Pengaturan -> Kantor & Dokumen** untuk mengisi nama KKP resmi (Indonesia & `简体中文`), NPWP, alamat, kontak bantuan, kota penerbitan, serta penandatangan laporan PDF.
4. Kembali ke **Ringkasan Perusahaan**, klik **Tambah Perusahaan** untuk mendaftarkan PT klien pertama, lalu buka **Daftar Akun (CoA)** untuk menerapkan template standar atau impor Excel.

---

## Tahap 5: Update Versi Terbaru dari GitHub (1 Perintah)

Setiap kali ada pembaruan kode yang sudah di-push ke branch `main` GitHub:
```bash
cd /opt/core-accounting
./docker/scripts/deploy.sh update
```
Perintah ini otomatis melakukan backup pengaman PostgreSQL dahulu, menarik commit terbaru (`git pull --ff-only origin main`), membangun ulang kontainer yang berubah, memeriksa ulang `/api/health` dan web, serta menghapus image Docker lama.

Perintah bantu operasional harian:
```bash
./docker/scripts/deploy.sh status      # Cek status kontainer
./docker/scripts/deploy.sh logs api    # Pantau log backend .NET
./docker/scripts/deploy.sh logs web    # Pantau log frontend Nginx
./docker/scripts/deploy.sh restart     # Restart kontainer & verifikasi healthcheck
./docker/scripts/deploy.sh down        # Hentikan kontainer (data DB di volume tetap aman)
```

---

## Tahap 6: Jadwal Backup Otomatis Harian & Restore Database

1. Di aaPanel **Cron -> Add Task**:
   - **Type:** Shell Script
   - **Name:** `Backup CoreAccounting Postgres 18`
   - **Period:** Setiap hari pukul `02:00 WIB`
   - **Script content:**
     ```bash
     /opt/core-accounting/docker/scripts/backup.sh
     ```
   Cadangan `pg_dump -Fc` terkompresi (`.dump.gz`) tersimpan di `/www/backup/core_accounting` dan otomatis membersihkan arsip yang lebih lama dari `14` hari.
2. Untuk memulihkan database dari file cadangan:
   ```bash
   cd /opt/core-accounting
   ./docker/scripts/restore.sh /www/backup/core_accounting/core_accounting_YYYYMMDD_HHMMSS.dump.gz
   ```

---

## Troubleshooting Cepat

| Gejala | Penyebab Umum | Solusi |
| :--- | :--- | :--- |
| **`DNS_PROBE_FINISHED_NXDOMAIN`** di browser | A Record baru belum terpropagasi atau DNS cache laptop/ISP masih menyimpan data lama. | Cek `nslookup accounting.domain-anda.id 1.1.1.1`, jalankan `ipconfig /flushdns` di CMD/PowerShell Windows, atau aktifkan *Use secure DNS (1.1.1.1)* di browser. |
| **Tampilan web polos tanpa gaya / error file `.js`/`.css` 404** | Blok regex bawaan aaPanel `location ~ .*\.(js\|css)?$` mencegat file statis Next.js sebelum sampai ke `location /`. | Hapus blok regex gambar dan `js\|css` di **aaPanel -> Website -> Config** dan simpan ulang. |
| **`502 Bad Gateway` dari Nginx aaPanel** | Kontainer `coreacc-api` atau `coreacc-web` belum menyala atau berhenti. | Jalankan `cd /opt/core-accounting && ./docker/scripts/deploy.sh status` dan cek `./docker/scripts/deploy.sh logs api`. |
| **Error CORS / gagal login saat akses domain** | `FRONTEND_ORIGIN` di `.env` tidak sama persis (`https://...`) dengan URL di browser. | Perbaiki `FRONTEND_ORIGIN` di `/opt/core-accounting/.env` lalu jalankan `./docker/scripts/deploy.sh up`. |
