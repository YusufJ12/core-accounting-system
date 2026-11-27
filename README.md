# CoreAccountingSystem

Sistem Akuntansi Multi-Perusahaan dan Kertas Kerja Pajak Terpadu untuk Kantor Konsultan Pajak (KKP), dengan dukungan antarmuka dan dokumen resmi dwibahasa Indonesia dan Mandarin (`简体中文`).

## Arsitektur & Port Lokal

- **Database:** PostgreSQL 18 (`127.0.0.1:5438`, DB: `core_accounting`) dengan isolasi *multi-tenant* Row-Level Security (RLS) per `company_id`.
- **Backend API:** ASP.NET Core 10 LTS (`net10.0`, C# 14), Vertical Slice Architecture, EF Core 10, QuestPDF (`Noto Sans SC`), ClosedXML (`http://localhost:5180`).
- **Frontend SPA:** Next.js 16 (`output: 'export'`), React 19, TypeScript 5, Tailwind CSS v4 (`http://localhost:3180`).

## Menjalankan Secara Lokal

### 1. Database (Docker PostgreSQL 18)

```powershell
docker compose up -d
```

### 2. Backend API

```powershell
dotnet run --project backend/src/CoreAccounting.Api --urls http://localhost:5180
```

### 3. Frontend Web

```powershell
cd frontend
npm install
npm run dev -- -p 3180
```

### 4. Pengujian & Build Produksi

```powershell
dotnet test backend/CoreAccounting.slnx
cd frontend; npm run lint; if ($LASTEXITCODE -eq 0) { npm run build }
```

## Deploy ke VPS (Docker Produksi)

Seluruh komponen (`postgres`, `api`, `web`) berjalan terisolasi di dalam Docker tanpa perlu instalasi .NET atau Node.js di server VPS:

```bash
git clone https://github.com/YusufJ12/core-accounting-system.git core-accounting
cd core-accounting
chmod +x docker/scripts/*.sh
./docker/scripts/deploy.sh init --domain https://accounting.kkp-anda.id --admin-email admin@kkp-anda.id
./docker/scripts/deploy.sh up
```

Untuk update berikutnya cukup jalankan `./docker/scripts/deploy.sh update`. Lihat panduan lengkap aaPanel Nginx, backup harian, dan restore di [Panduan Deploy Produksi (aaPanel)](docs/DEPLOY_AAPANEL.md).

## Dokumentasi Proyek

- [Tutorial Penggunaan Aplikasi](docs/TUTORIAL_PENGGUNAAN.md) - Panduan langkah demi langkah dari pembuatan PT hingga laporan akhir dan kertas kerja pajak.
- [Rencana Pengembangan (PLAN)](docs/PLAN.md) - Daftar fase implementasi (Fase 1 sampai Fase 12).
- [Status Proyek (STATE)](docs/STATE.md) - Ringkasan progres dan status verifikasi terkini.
- [Cetak Biru Sistem (BLUEPRINT)](docs/BLUEPRINT.md) - Spesifikasi arsitektur, akuntansi, dan perpajakan.
- [Panduan Deploy Produksi (aaPanel)](docs/DEPLOY_AAPANEL.md) - Langkah instalasi server produksi dengan `docker-compose.prod.yml`.
