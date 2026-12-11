# LIVING PROJECT PLAN — CoreAccountingSystem

Dokumen ini melacak progres pembangunan aktual dari **Fase 1 s/d Fase 28** (beserta roadmap opsional Fase 29).
Setiap item `[x]` menandakan selesai diimplementasikan dan terverifikasi; `[ ]` menandakan belum dikerjakan.

## Catatan Perubahan Teknis (Changelog Plan)
- **2026-11-26 (Fase 1):** Penyesuaian port lokal untuk menghindari bentrok dengan kontainer `nexhris` yang sudah berjalan di host (`3000`, `3001`, `5000`, `5433`):
  - PostgreSQL 18 Docker dipindah ke `127.0.0.1:5438:5432` (volume mount `/var/lib/postgresql` sesuai aturan baru PostgreSQL 18)
  - ASP.NET Core 10 API berjalan di `http://localhost:5180`
  - Next.js SPA berjalan di `http://localhost:3180`
- **2026-11-26 (Fase 1):** Penambahan dukungan RBAC 2-Dimensi (`INTERNAL_FIRM` vs `EXTERNAL_CLIENT`) untuk mengakomodir admin/direktur perusahaan klien (`CLIENT_INPUT` & `CLIENT_VIEWER`) agar terisolasi ketat pada PT-nya masing-masing.
- **2026-11-26 (Fase 1):** Penambahan role database non-superuser `coreacc_app` (`NOSUPERUSER NOBYPASSRLS`) yang diaktifkan otomatis oleh `TenantRlsConnectionInterceptor` saat request scoped agar Row-Level Security PostgreSQL 18 benar-benar berjalan di level engine database.
- **2026-11-26 (Fase 1):** Versi paket NuGet backend diselaraskan ke `10.0.*` (`Npgsql.EntityFrameworkCore.PostgreSQL 10.0.4`, `JwtBearer 10.0.15`, `Mvc.Testing 10.0.15`) karena paket `11.0.0` di NuGet menargetkan `net11.0`.
- **2026-11-26 (Fase 2):** Ditambahkan `Phase2SchemaMigrator` (idempotent SQL migration) + `pg_advisory_lock(20261126)` pada startup `Program.cs` agar migrasi tabel baru & seeding tetap aman meskipun database sudah terisi data Fase 1 atau dijalankan paralel saat test.
- **2026-11-26 (Fase 2):** Total akun `PT. Citra Kurnia Propertindo` (`CKP`) yang diseed dari dokumen Excel adalah **51 akun** (`111` s/d `526`), lengkap dengan penyesuaian `117 PPN Keluaran` sebagai `TAX_PAYABLE` (`Credit`) dan `311 Prive` sebagai `CONTRA_EQUITY` (`Debit`).
- **2026-11-26 (Fase 3):** Ditambahkan `Phase3SchemaMigrator` (`journal_entries`, `journal_lines`, `worksheet_templates`, `worksheet_columns`, `import_jobs` + PostgreSQL RLS), paket `ClosedXML 0.104.2` untuk baca/tulis `.xlsx`, `JournalImportBackgroundWorker` (`Channel<ImportWorkItem>`), serta seeding **19 jurnal nyata Januari 2026** `PT. Citra Kurnia Propertindo` (`Total Debit = Kredit = 1.698.339.877,14`) dan 1 antrean `PendingReview` Februari 2026.
- **2026-11-26 (Fase 4):** Ditambahkan `Phase4SchemaMigrator` (`inventory_closings` + PostgreSQL RLS), `FinancialReportEngine` & `FinancialStatementCalculator` (Buku Besar running balance, Neraca Lajur 10 Kolom seimbang otomatis, Laba Rugi dengan breakdown HPP Manufaktur COGM/COGS + Matriks 12 Bulan, & Neraca otomatis dengan `313 Laba Periode Berjalan` dinamis), `FirmDashboardEndpoints` lintas PT, serta seeding operasional & Stock Opname Januari 2026 `PT. Sinar Baja Manufaktur` (`SBM`). Data `CKP` terverifikasi silang cocok persis dengan Excel (`-352.447.822,90`).
- **2026-11-26 (Fase 5):** Ditambahkan `Phase5SchemaMigrator` (`fixed_assets`, `asset_depreciation_entries`, `tax_loss_carryforwards`, `annual_tax_worksheets` + PostgreSQL RLS), `FixedAssetDepreciationService` (Garis Lurus, Saldo Menurun, blokir Saldo Menurun pada Bangunan sesuai Pasal 11 UU PPh, alokasi Kantor vs BOP Pabrik, & pelepasan/disposal aset), serta `CorporateTaxCalculationService` (koreksi otomatis 50%/100%/Final, baris koreksi manual PMK, kompensasi rugi 5 tahun FIFO, Pasal 31E proporsional, PP 55 0,5%, PPh 22/23/24/25, PPh 29/28A). Data contoh `SBM` terverifikasi (`PKP 530 Juta`, `PPh 29 11,3 Juta`).
- **2026-11-26 (Fase 6):** Ditambahkan `QuestPDF 2024.12.2` (`PdfExportService` dengan fallback font CJK `Noto Sans SC` / `Noto Sans CJK SC` / `Microsoft YaHei` / `SimSun` dalam mode `ID`, `ZH`, & `BILINGUAL`), `ExcelExportService` (`ClosedXML` format akuntansi `#,##0.00;[Red](#,##0.00);"-"` & formula `SUM`/aritmatika aktif), `ExportEndpoints` (`/api/exports/{reportType}/{format}`), mekanisme Tutup Buku Tahunan + `snapshot_json` immutable (`GET /annual-status`, `POST /close-year`, `POST /reopen-year`), UI toolbar cetak/export + panel tutup buku di `/periods`, perbaikan `backend/Dockerfile` (`CoreAccounting.slnx`) + `backend/.dockerignore` & `frontend/.dockerignore`, `.env.production.example`, serta `docs/DEPLOY_AAPANEL.md`. Uji `dotnet test` (`29/29`) & build image produksi Docker (`api` & `web`) lulus tanpa error.
- **2026-11-26 (Fase 7):** Ditambahkan modul White-Label & Master Pengaturan Sistem (`Phase7SchemaMigrator` tabel `system_settings`, `SystemSettingsEndpoints` `/api/system-settings` & `/api/system-settings/public`), halaman `/settings` (Profil & Ubah Kata Sandi mandiri `/api/auth/profile` & `/api/auth/password`, Identitas Aplikasi White-Label, Profil Kantor Konsultan Pajak, Penandatangan Default, sakelar panel akun demo Login, & rentang Tahun Buku dinamis), komponen `AppFooter` global di seluruh halaman & cetakan PDF/Excel, serta dialog `EditCompanyDialog` dan `EditUserDialog` (`/api/users/{id}`) agar tidak ada nama user, PT, aplikasi, atau footer yang terkunci secara *hardcode* saat dipasarkan ke perusahaan konsultan lain. Uji `dotnet test` (`31/31`) & Next.js static export (`23/23` rute) lulus tanpa error.
- **2026-11-26 (Fase 8):** Diselesaikan seluruh 8 item Fase 8 (`8.1` s/d `8.8`): penguncian periode ganda (`entry.EntryDate` lama & baru) pada `PUT /api/journals/{id}`, pemblokiran edit/hapus manual atas 4 `SourceType` jurnal otomatis sistem (`DepreciationAuto`, `InventoryClosing`, `OpeningBalance`, `YearEndRollover`), pencegahan *unlock* bulanan saat Tutup Buku Tahunan `AnnualTaxWorksheets.IsLocked` aktif, penambahan `AuditLog` (`DetailJson` sebelum/sesudah) pada 6 endpoint mutasi, pemisahan modular `JournalReviewEndpoints` & `LedgerExportService` (`QuestPDF` + `ClosedXML` untuk Buku Besar & Daftar Jurnal), paginasi server-side `GET /api/journals?page=&pageSize=`, komponen `AccountCombobox` + `AmountInput` + `ConfirmDialog` + `ToastProvider`, pengelompokan 6 kategori sidebar *sticky* + *drawer* mobile, kontrol Buka/Tutup Semua di Buku Besar, serta *idle auto-logout* 30 menit & pengalihan `401` ke `/login?expired=1`. Uji `dotnet test` (`34/34` PASSED) serta `npm run lint` & `npm run build` lulus 0 error.
- **2026-11-26 (Fase 9):** Standarisasi Dokumen Resmi, View Print PDF, Sinkronisasi Bahasa Otomatis, Export Merata, & Import Cerdas: kodifikasi 5 aturan baku pada `AGENTS.md` dan `.agents/skills/cjk-pdf-excel/SKILL.md`; perbaikan header Mandarin pada Neraca Lajur 10 Kolom (`PdfExportService` & `ExcelExportService`) dan Rekonsiliasi Fiskal; penambahan `VoucherAndMatrixExportService` & `MasterAndAssetExportService` (Bukti Jurnal Satuan / 记账凭证单, Daftar Jurnal PDF, Laba Rugi 12 Bulan PDF/Excel, CoA, Saldo Awal, & Aset Tetap); template import kontekstual per PT + bahasa (`MasterExcelImportService`) beserta Import Excel CoA & Saldo Awal; komponen `DocumentPreviewModal` berbasis `QuestPDF` menggantikan `window.print()` mentah serta sinkronisasi otomatis bahasa `ReportExportToolbar`. Uji `dotnet test` (`36/36`) & `next build` (`23/23` rute statis) lulus tanpa error.

---

## Fase 1: Fondasi Proyek, AI Rules/Skills, Docker, Auth, RBAC 2-Dimensi, & PostgreSQL RLS
- [x] **1.1 Setup Repositori, Aturan Hemat Token, & Workspace Skills** (`AGENTS.md`, `CLAUDE.md`, `.agents/skills/*`, `docs/BLUEPRINT.md`, `docs/PLAN.md`, `docs/STATE.md`)
- [x] **1.2 Infrastruktur Docker Lokal & Produksi aaPanel** (`docker-compose.yml` Postgres 18 di port `5438`, `docker-compose.prod.yml` `127.0.0.1` + `mem_limit`, `backend/Dockerfile` dengan `fonts-noto-cjk`, `frontend/Dockerfile`, script backup)
- [x] **1.3 Solusi Backend ASP.NET Core 10 LTS** (`Domain`, `Application`, `Infrastructure`, `Api`, `Tests`)
- [x] **1.4 Entitas Inti & PostgreSQL 18 Row-Level Security (RLS)** (`users`, `companies`, `user_company_access`, `fiscal_periods`, `audit_logs`, fungsi `app_can_access_company`, role `coreacc_app`, `TenantRlsConnectionInterceptor`)
- [x] **1.5 Seeder Data Nyata Awal** (4 akun RBAC: Supervisor, Staf Akuntan, Admin Klien PT CKP, Investor Mandarin PT CKP; 3 perusahaan: `PT. Citra Kurnia Propertindo`, `PT. Sinar Baja Manufaktur`, `CV. Maju Jaya Niaga`)
- [x] **1.6 REST API Auth, Companies, Users/RBAC, Periods, Audit Logs, & Health**
- [x] **1.7 Automated Tests xUnit** (`dotnet test`: 6/6 PASSED mencakup Health, Auth, Supervisor, FirmStaff, isolasi `EXTERNAL_CLIENT`, dan pembuktian PostgreSQL 18 RLS langsung)
- [x] **1.8 Frontend Next.js Static SPA (Anti-Slop & Bilingual `ID`/`简体中文`)** (`/login`, Company Switcher, `ID`/`中文` Switcher, Direktori Multi-PT / Kartu Klien, `/periods`, `/users`, `/audit-logs`, `npm run lint` & `npm run build` 0 error)
- [x] **1.9 Verifikasi End-to-End** (`dotnet test` 6/6 pass, `next build` static export sukses, dan live API + frontend terverifikasi)

---

## Fase 2: Global Master, Regulasi Pajak Ber-Versi Tanggal, & Dynamic CoA ("Open Akun")
- [x] **2.1 Master Tipe Akun Lintas Industri** (`account_types`: 29 tipe akun mencakup Jasa, Dagang, Properti, F&B, dan Manufaktur COGM/COGS + UI `/tax-masters`)
- [x] **2.2 Master Regulasi Pajak Effective-Dated** (`tax_regulations`, `tax_rate_brackets`, `fiscal_depreciation_groups`, `spt_account_mappings` + auto-close versi lama & simulasi `?asOfDate=` di `/tax-masters`)
- [x] **2.3 Template CoA Bilingual Bawaan** (`coa_templates` & `coa_template_items` untuk Manufaktur, Dagang, Jasa, dan Properti)
- [x] **2.4 Modul Open Akun per PT & Salin CoA antar PT** (`accounts` + PostgreSQL RLS, 51 akun asli `CKP` & CoA Manufaktur `SBM`, fitur Open Akun, Apply Template, & Copy CoA di `/coa`, diblokir untuk `EXTERNAL_CLIENT`)
- [x] **2.5 Master Tag Proyek / Kavling / Departemen** (`company_projects` + PostgreSQL RLS, 14 kavling/unit `CKP` & 4 lini pabrik `SBM` + UI `/projects`)

---

## Fase 3: Saldo Awal, Auto-Rollover, Jurnal Umum Cepat, Kertas Kerja Gaya Excel, & Import
- [x] **3.1 Input Saldo Awal (`Opening Balance`) & Mekanisme Rollover Otomatis Antar Tahun**
- [x] **3.2 Mesin Jurnal Umum (`journal_entries`, `journal_lines`) dengan Validasi Double-Entry & Auto-Save Draft**
- [x] **3.3 Mode Kertas Kerja Kas / Bank / Biaya (Gaya Excel Klien + Copy-Paste Blok Excel + Custom Kolom per PT)**
- [x] **3.4 Alur Review Input Klien (`PENDING_REVIEW` -> Review & Posting Konsultan)**
- [x] **3.5 Import Massal Excel/CSV Non-Blocking** (`.NET Channel<T> BackgroundService` + pelacakan `import_jobs`)

---

## Fase 4: Mesin Laporan Keuangan Real-Time & HPP Manufaktur/Dagang
- [x] **4.1 Buku Besar (`General Ledger` / `总分类账`)** dengan saldo berjalan (`Running Balance`) & drill-down ke jurnal
- [x] **4.2 Neraca Lajur 10 Kolom (`Worksheet` / `工作底稿`)** format konsultan pajak
- [x] **4.3 Laporan Laba Rugi Standar (Lintas Industri + HPP Manufaktur COGM/COGS) & Matriks 12 Bulan (Ekualisasi Pajak)**
- [x] **4.4 Laporan Posisi Keuangan (`Neraca` / `资产负债表`)** seimbang otomatis dengan Laba Periode Berjalan
- [x] **4.5 Helper Penyesuaian Persediaan Akhir (`inventory_closings`) & Dashboard Monitoring Lintas PT untuk Supervisor**

---

## Fase 5: Penyusutan Aset Tetap & Kertas Kerja Pajak Tahunan
- [x] **5.1 Master Aset Tetap & Tak Berwujud (`fixed_assets`)** (alokasi beban ke Kantor atau BOP Pabrik)
- [x] **5.2 Mesin Penyusutan/Amortisasi Otomatis (`asset_depreciation_entries`) & Jurnal Otomatis + Disposal Aset**
- [x] **5.3 Riwayat Kompensasi Kerugian Fiskal 5 Tahun (`tax_loss_carryforwards`)**
- [x] **5.4 Kertas Kerja Rekonsiliasi Fiskal (`annual_tax_worksheets`)** (koreksi 50%/100%/Final + baris insentif manual PMK)
- [x] **5.5 Kalkulator PPh Badan Multi-Skema (Pasal 17, Diskon Pasal 31E, UMKM PP 55 0,5%, PPh Final 4(2), Kredit Pajak PPh 22/23/25, PPh 29/28A)**

---

## Fase 6: Print/Export Bilingual (PDF Mandarin & Excel), Tutup Buku Snapshot, & Produksi aaPanel
- [x] **6.1 Export PDF (`QuestPDF` + Font `Noto Sans SC`)** dalam mode `ID`, `中文`, dan `Bilingual`
- [x] **6.2 Export Excel (`ClosedXML`)** dengan format angka akuntansi & formula utuh
- [x] **6.3 Fitur Tutup Buku Tahunan + Historical Snapshot (`snapshot_json`)** agar laporan lama kebal perubahan aturan
- [x] **6.4 Seeding & Verifikasi Silang Data Asli `PT. Citra Kurnia Propertindo`** (validasi mutasi `1.698.339.877,14` & rugi `(352.447.822,90)`)
- [x] **6.5 Uji Paket Produksi `docker-compose.prod.yml` & Panduan Deploy aaPanel**

---

## Fase 7: Master Pengaturan White-Label, Profil Kantor Konsultan, Profil Akun & Footer Dinamis
- [x] **7.1 Master Pengaturan Sistem & White-Label (`system_settings`)** (nama aplikasi `ID`/`中文`, inisial logo, subjudul, rentang tahun buku, pengumuman workspace, & sakelar panel akun demo Login untuk produksi komersial)
- [x] **7.2 Master Profil Kantor Konsultan Pajak & Penandatangan Laporan** (nama KKP/KAP `ID`/`中文`, izin praktik SK KKP, NPWP kantor, alamat/kontak, serta nama & jabatan penandatangan default pada laporan PDF/Excel)
- [x] **7.3 Footer Dinamis Global (`AppFooter`) & Integrasi Footer Cetak** (footer di seluruh halaman workspace, halaman Login, serta header/footer dokumen PDF & Excel dari database)
- [x] **7.4 Menu Pengaturan Profil Mandiri (`/settings`) & Edit Master User/Perusahaan** (ubah nama/email/password sendiri termasuk akun Supervisor awal, plus `EditUserDialog` di `/users` dan `EditCompanyDialog` di `/`)


---

## Fase 8: Integritas Audit, Paginasi & Export Buku Besar, Pemolesan UX Akuntan, & Keamanan Sesi
- [x] **8.1 `[P0]` Penguatan Integritas Periode & Proteksi Jurnal Otomatis Sistem** (`PUT /api/journals/{id}` wajib memvalidasi `CheckPeriodOpenAsync` pada `entry.EntryDate` asli **dan** `req.EntryDate` baru; blokir edit/hapus manual di layar Jurnal Umum untuk 4 `SourceType` sistem: `DepreciationAuto`, `InventoryClosing`, `OpeningBalance`, dan `YearEndRollover`; serta cegah `POST /api/periods/{periodId}/unlock` selama Tutup Buku Tahunan `AnnualTaxWorksheets.IsLocked` masih aktif sebelum `reopen-year`)
- [x] **8.2 `[P0]` Kelengkapan Jejak Audit (`AuditLog`) Lintas Endpoint Mutasi & Integration Tests** (tambahkan pencatatan `AuditLog` lengkap pada 6 endpoint mutasi yang belum tercatat: `PUT /api/journals/{id}` beserta ringkasan nilai sebelum/sesudah, `DELETE /api/inventory-closings/{id}`, `PUT /api/users/{id}/company-access`, `POST /api/fixed-assets`, serta `POST` & `DELETE /api/tax-worksheets/loss-carryforwards`, disertai pengujian xUnit)
- [x] **8.3 `[P1]` Perbaikan Bug Form Jurnal, Kertas Kerja, & Konsistensi Bilingual (`ID`/`简体中文`)** (tanggal default dinamis mengikuti `fiscalYear` aktif / periode terbuka menggantikan hardcode `"2026-01-31"` & `"2026-02-05"`, pemulihan draft lokal `localStorage` secara utuh mencakup tanggal/referensi/deskripsi + tombol buang draft, serta lokalisasi tombol `"Detail"` & `"Edit"` di daftar jurnal)
- [x] **8.4 `[P1]` Paginasi Server-Side Daftar Jurnal Umum** (`GET /api/journals?page=&pageSize=` menggantikan batas potong `.Take(200)` agar seluruh transaksi pada PT berfrekuensi tinggi tetap dapat diakses tanpa kehilangan akurasi ringkasan total Debit/Kredit satu periode)
- [x] **8.5 `[P1]` Export PDF (`Noto Sans SC`) & Excel (`ClosedXML`) untuk Buku Besar (`General Ledger`) & Daftar Jurnal** (penambahan handler `general-ledger` & `journals` pada `ExportEndpoints` serta toolbar export di `/general-ledger` dan `/journals` untuk kebutuhan pemeriksaan pajak / SP2DK KPP)
- [x] **8.6 `[P2]` Peningkatan Kecepatan Input Akuntan (`AccountCombobox`, `AmountInput`, & Konfirmasi Aksi)** (pencarian akun ketik kode/nama `ID`/`中文` dengan navigasi keyboard menggantikan `<select>` biasa, pemisah ribuan saat ketik nominal, shortcut keyboard form jurnal, serta `ConfirmDialog` sebelum Hapus/Reject/Lock dan notifikasi *toast* ringan Anti-Slop)
- [x] **8.7 `[P2]` Restrukturisasi Navigasi Sidebar Terkelompok & Kontrol Buku Besar** (pengelompokan 19 menu `WorkspaceShell` ke dalam 6 kategori dengan key `i18n` khusus tanpa `.split(...)`, *sticky* sidebar + *drawer* mobile dengan tutup `Esc`, serta tombol Buka/Tutup Semua akun pada `/general-ledger`)
- [x] **8.8 `[P3]` Keamanan Sesi Kerja Kantor (`Idle Auto-Logout` & Penanganan `401` Tengah Sesi)** (auto-logout saat tidak ada aktivitas melampaui batas waktu *idle* di PC kantor konsultan, serta pengalihan bersih ke `/login?expired=1` jika token kedaluwarsa di tengah aksi simpan)


---

## Fase 9: Standarisasi Dokumen Resmi (View Print PDF), Sinkronisasi Bahasa Otomatis, Export Merata, & Import Cerdas
- [x] **9.1 Aturan Baku Dokumen Resmi, View Print, Export, & Import** (kodifikasi 5 aturan standar pada `AGENTS.md` dan `.agents/skills/cjk-pdf-excel/SKILL.md`)
- [x] **9.2 Lokalisasi Penuh PDF/Excel & Perluasan Mesin Export Semua Modul** (perbaikan header/sheet Mandarin pada Neraca Lajur 10 Kolom & Rekonsiliasi Fiskal, dukungan filter `projectId` Laba Rugi, serta penambahan export PDF & Excel untuk Laba Rugi Matriks 12 Bulan, Daftar Jurnal, Bukti Jurnal Satuan / *Journal Voucher*, Daftar Akun CoA, Saldo Awal, dan Aset Tetap)
- [x] **9.3 Template Import Kontekstual per PT & Import Excel CoA + Saldo Awal** (template Excel/CSV Jurnal dinamis memakai kode akun asli PT aktif + Sheet Referensi Akun/Proyek sesuai bahasa `ID`/`中文`, ditambah fitur Import Excel Daftar Akun CoA & Import Excel Saldo Awal)
- [x] **9.4 Modal Pratinjau Dokumen Resmi (`DocumentPreviewModal`) & Sinkronisasi Bahasa Otomatis** (mengganti `window.print()` mentah menjadi pratinjau dokumen PDF resmi ber-Kop PT & KKP siap cetak, serta sinkronisasi otomatis pilihan bahasa `ReportExportToolbar` saat bahasa aplikasi `ID`/`中文` diganti)
- [x] **9.5 Integrasi Toolbar Cetak/Export/Import Lintas Halaman & Penyegaran Server Lokal** (pemasangan pada Jurnal + Bukti Jurnal, Laba Rugi 12M, CoA, Saldo Awal, Aset Tetap, Import, uji `dotnet test` + `next build`, dan *restart* proses API lokal di port `5180`)

---

## Fase 10: Standarisasi Modal (`ModalShell`), Penandatangan PT & Preferensi Dokumen/Sesi
- [x] **10.1 Standarisasi Seluruh Modal UI (`ModalShell`)** (pembuatan `ModalShell.tsx` dengan 6 tingkat ukuran proporsional `sm`–`3xl`, header/footer *sticky*, body *scrollable* `max-h-[90vh]`, serta migrasi seluruh 15 modal fitur & peningkatan `FixedAssetFormDialog` / `AssetDisposeDialog` menggunakan `AccountCombobox` + `AmountInput`)
- [x] **10.2 Domisili & Penandatangan Resmi per Perusahaan (`companies`)** (penambahan `city`, `signatory_name`, `signatory_title_id`, `signatory_title_zh` pada entitas/DTO/migrator serta input di `AddCompanyDialog` & `EditCompanyDialog`)
- [x] **10.3 Preferensi Dokumen Resmi & Keamanan Sesi (`system_settings`)** (penambahan `default_export_lang_mode`, `show_pdf_addresses`, `show_pdf_signature_block`, `idle_timeout_minutes`, pemecahan `MasterBrandingPanel.tsx` menjadi `AppAndSessionSettingsPanel.tsx` & `FirmAndDocumentSettingsPanel.tsx`, serta integrasi ke `WorkspaceContext.tsx` & `ReportExportToolbar.tsx`)
- [x] **10.4 Peningkatan Kop Surat, Blok Tanda Tangan Ganda PDF, & Pratinjau Contoh Kop (`/exports/letterhead-preview/pdf`)** (`PdfDocumentLayout.cs` terpusat untuk alamat lengkap PT & KKP serta blok tanda tangan ganda KKP + Direktur PT di laporan keuangan & Bukti Jurnal)
- [x] **10.5 Verifikasi Integrasi Fase 10 & Penyegaran Server Lokal** (penambahan `Phase10ModalAndDocumentSettingsTests.cs`, `dotnet test` `38/38` lulus, `npm run lint` + `npm run build` `23/23` rute statis, serta *restart* proses API lokal di port `5180`)

---

## Fase 11: Standarisasi Dashboard Shell Enterprise (Anti-AI-Slop), Collapsible Sidebar, Searchable PT Switcher, & Foto/Dropdown Profil Karyawan
- [x] **11.1 Skema DB, Validasi, & Endpoint Foto Karyawan (`users.avatar_data_url`)** (`User.AvatarDataUrl`, `Phase11SchemaMigrator`, `AvatarValidation.TryNormalize`, pembaruan `AuthEndpoints` & `UserEndpoints`)
- [x] **11.2 Komponen `UserAvatar`, `CompanySwitcherPopover` (Pencarian PT), & `UserProfileMenu`** (lingkaran avatar foto/inisial, pencarian kode/nama/NPWP/kota PT + navigasi keyboard, serta dropdown menu profil berstandar `focusgroup`/keyboard fallback)
- [x] **11.3 Tata Letak Dashboard Shell 2 Kolom & Sidebar *Minimize/Maximize*** (`WorkspaceShell.tsx` + `WorkspaceNavList.tsx` dengan `w-60`/`w-16` tersimpan di `localStorage` via `useSyncExternalStore`, *sticky header*, dan *drawer* mobile)
- [x] **11.4 Pembaruan Footer Workspace, Unggah/Crop Foto di `/settings` & `/users`, & Pemecahan Panel Profil** (`AppFooter.tsx` + status PT/tahun aktif, `PasswordChangeForm.tsx` + `ProfileSettingsPanel.tsx` `< 280` baris, sinkronisasi tab `?tab=`, serta foto pada `AddUserDialog`/`EditUserDialog`/`/users`)
- [x] **11.5 Verifikasi Integrasi Fase 11 & Penyegaran Server Lokal** (`Phase11ShellAndAvatarTests.cs`, `dotnet test` `40/40` lulus, `npm run lint` + `npm run build` `23/23` rute statis, serta *restart* proses API lokal di port `5180`)

---

## Fase 12: Standarisasi Alert & Toast, Onboarding Checklist PT Baru, Filter Cepat Saldo Awal, Debounced Search Jurnal, & Badge Antrean Review
- [x] **12.1 Standarisasi Aturan Alert & Toast Global** (Pembaruan `AGENTS.md` aturan #8 dan `.agents/skills/financial-grid-ui/SKILL.md` bagian *Standardized Alerts & Toast Notifications*)
- [x] **12.2 Backend Statistik Kesiapan Perusahaan & Antrean Review** (`CompanyModels.cs` & `CompanyEndpoints.cs`: `accountsCount`, `hasOpeningBalance`, `postedJournalsCount`, `pendingReviewCount` pada `GET /api/companies` & `PUT /api/companies/{id}`, beserta sinkronisasi DTO & kamus i18n `phase12Id.ts`/`phase12Zh.ts`)
- [x] **12.3 Komponen Standar AlertBanner, ToastProvider Aksesibel, & CompanySetupBanner** (`AlertBanner.tsx` dengan 4 tone `error|warning|success|info`; `ToastContext.tsx` di `bottom-12 right-4` dengan jeda *auto-dismiss* saat hover/fokus, `role="region" aria-label="Notifications"`, *live region* polite, & pemulihan fokus saat ditutup; serta `CompanySetupBanner.tsx` *3-step onboarding checklist* PT baru)
- [x] **12.4 Peningkatan UX Halaman Utama, CoA, Saldo Awal, Jurnal, & Badge Navigasi** (Pencarian cepat + filter *Terisi Saja* di `/opening-balances` tanpa mengubah total global + toast simpan; pencarian *debounced 300ms* & `refreshCompanies()` di `/journals` & `/coa`; serta badge antrean `PendingReview` di `WorkspaceNavList` dan `CompanySwitcherPopover`)
- [x] **12.5 Migrasi Serempak 18 Halaman & 21 Komponen ke AlertBanner + Verifikasi Integrasi** (`Phase12CompanyStatsAndUxTests.cs` 2/2 lulus, `npm run lint` + `npm run build` 23/23 rute statis lulus, serta penyegaran server API lokal di port `5180`)

---

## Fase 13: Otomasi Script Deploy VPS Docker, Healthcheck Kontainer, Backup/Restore, & Bootstrap Produksi Bersih
- [x] **13.1 Line-Ending & Konfigurasi Produksi** (`.gitattributes` EOL `LF` untuk skrip/Dockerfile/YAML/Nginx, pembaruan `.env.production.example` untuk opsi `SEED_SAMPLE_DATA=false` & kredensial admin awal)
- [x] **13.2 Penguatan Dockerfile, Healthcheck Compose, & Bootstrap Produksi Bersih** (`backend/Dockerfile` + `curl`, `frontend/Dockerfile` gzip, `docker-compose.prod.yml` healthcheck API & Web + `depends_on: service_healthy`, serta `DatabaseSeeder.cs` + `Program.cs` dukungan bootstrap Supervisor bersih saat `Seed:SampleData=false`)
- [x] **13.3 Skrip Deploy, Backup, & Restore VPS** (`docker/scripts/deploy.sh` subperintah `init|up|update|status|logs|restart|down`, `docker/scripts/backup.sh` auto-source `.env` + validasi non-kosong, `docker/scripts/restore.sh` aman dengan konfirmasi)
- [x] **13.4 Pembaruan Dokumentasi & Verifikasi** (Pembaruan `docs/DEPLOY_AAPANEL.md` & `README.md`, validasi `docker compose config`, `bash -n`, LF check, dan build/uji backend)

---

## Fase 14: Standarisasi Select2 Multi-Perusahaan, SearchableSelect Bebas-Clipping, & Audit Menyeluruh Input/Modal
- [x] **14.1 Komponen Inti Select2 & Floating Dropdown Bebas-Clipping** (`useFloatingDropdown.ts` berbasis *viewport-aware fixed positioning* di dalam `<dialog>` top-layer tanpa *portal inert*, `SearchableSelect.tsx`, peningkatan `AccountCombobox.tsx` & `AmountInput.tsx` + kamus `phase14Id.ts`/`phase14Zh.ts`)
- [x] **14.2 Penugasan Multi-Perusahaan di Pembuatan & Pengeditan Pengguna** (`CompanyAccessMultiSelect.tsx` dengan pencarian kode/nama/NPWP, tombol *Pilih Semua PT*/*Kosongkan*, ubah role per PT, tombol hapus terdisambiguasi per PT; terpasang pada `AddUserDialog.tsx` bersama pilihan role Supervisor/Staf serta `EditUserDialog.tsx`)
- [x] **14.3 Pembaruan Seluruh Modal & Grid Transaksi** (`AccountFormDialog.tsx`, `CoaImportToolsDialog.tsx`, `WorksheetTemplateDialog.tsx`, `FixedAssetFormDialog.tsx`, `AssetDisposeDialog.tsx`, `JournalLinesGrid.tsx`, dan `WorksheetGridTable.tsx` memakai `SearchableSelect`/`AccountCombobox`)
- [x] **14.4 Standardisasi Input Nominal & Pencarian Filter Laporan + Atribut Pengenal** (`AmountInput` dengan pemisah ribuan di `/inventory-closings`, `/tax-worksheets`, & `LossCarryforwardPanel`; `SearchableSelect` di `/general-ledger`, `/income-statement`, & `/worksheets`; serta `autoCorrect="off" autoCapitalize="none"` pada seluruh kolom kode/NPWP/email)
- [x] **14.5 Verifikasi Build Frontend & Modularitas File** (`npm run lint` 0 error/warning, `npm run build` 23/23 rute statis lulus, serta kepatuhan ukuran berkas modular)

---

## Fase 15: Dukungan Login Menggunakan Username atau Email (`users.username`)
- [x] **15.1 Migrasi Kolom `username` & Entitas Backend** (`User.Username`, indeks unik EF Core & PostgreSQL `ix_users_username_lower`, serta `Phase15SchemaMigrator.cs` yang otomatis mengisi *backfill* username unik dari prefiks email akun yang sudah ada)
- [x] **15.2 Validasi, Endpoint Auth/User, & Seeder Produksi** (`UsernameValidation` pada `AuthModels.cs`, login `Identifier`/`Email`, ubah username di `PUT /api/auth/profile` & `/api/users`, serta dukungan `SEED_ADMIN_USERNAME` / `--admin-username` di `DatabaseSeeder.cs`, `docker-compose.prod.yml`, & `deploy.sh`)
- [x] **15.3 Antarmuka Login, Profil, & Manajemen Pengguna** (`login/page.tsx` menerima username atau email dengan `autocomplete="username"`, saran username otomatis di `AddUserDialog`, edit di `EditUserDialog` & `ProfileSettingsPanel`, serta badge `@username` di `/users` & `UserProfileMenu`)
- [x] **15.4 Pengujian Integrasi & Build Produksi** (`Phase15UsernameAuthTests` bersama tes Fase 11 & 12 lulus, `npm run lint` + `npm run build` 23/23 rute statis lulus, dan server API lokal diperbarui)

---

## Fase 16: Pengaturan Unggah Logo Utama Aplikasi & Favicon Dinamis
- [x] **16.1 Skema & Endpoint Logo Aplikasi (`app_logo_data_url` & `favicon_data_url`)** (`SystemSetting`, `Phase7EntityConfigurations`, `Phase16SchemaMigrator.cs`, `AvatarValidation` 260 KB, `SystemSettingModels`, `SystemSettingsEndpoints`, serta rendering logo PNG/JPG pada kop laporan PDF di `PdfDocumentLayout.cs`)
- [x] **16.2 Komponen `BrandMark`, Resizer Logo/Favicon, & Sinkronisasi Tab Browser** (`resizeImageToLogoDataUrl` & `resizeImageToFaviconDataUrl` di `avatar.ts`, `BrandMark.tsx`, `favicon.ts` tanpa `favicon.ico` statis bawaan Next.js, endpoint publik `/api/system-settings/favicon`, serta sinkronisasi `<link rel="icon">` + cache branding di `WorkspaceContext.tsx`)
- [x] **16.3 UI Pengaturan Logo & Penerapan di Login / Sidebar** (`BrandLogoFields.tsx` pada `AppAndSessionSettingsPanel.tsx`, `WorkspaceShell.tsx` mode diperluas/diminimalkan/mobile, & `login/page.tsx`)
- [x] **16.4 Verifikasi Integrasi, Build Frontend, & Sinkronisasi ke GitHub** (`Phase16BrandLogosTests` lulus, `npm run lint` + `npm run build` 23/23 rute statis lulus, API lokal diperbarui, dan push Fase 15–16 ke `origin/main`)

---

## Fase 17: Perbaikan UX & Simpan Draft Saldo Awal (`Opening Balances`)
- [x] **17.1 Dukungan Simpan Draft & Deduplikasi Baris Saldo Awal** (`SaveOpeningBalanceRequest.SubmitForPosting` pada `OpeningBalanceModels.cs` & `OpeningBalanceEndpoints.cs` + `Phase17OpeningBalanceSaveTests.cs`)
- [x] **17.2 Perbaikan Input `"0"`, Sticky Summary Bar, Validasi Jelas, & Auto-Balance Ekuitas** (perbaikan bug `val ? ""` pada `OpeningBalanceGridSection.tsx` & `JournalLinesGrid.tsx`, pemecahan modular `< 280` baris, serta tombol *Simpan Draft* dan *Isi Selisih ke Ekuitas*)

---

## Fase 18: Fleksibilitas Penuh Master Pajak & Standar Akun (`/tax-masters` Tambah & Edit di 4 Tab)
- [x] **18.1 Endpoint & Validasi Master Pajak, Penyusutan, Tipe Akun, & Mapping SPT** (`MasterDataEndpoints.cs` + `TaxAndSptMasterEndpoints.cs` mendukung Create & Edit di seluruh 4 tab, aturan `Building` wajib Garis Lurus, kesesuaian `ReportSection` vs `ReportPosition`, proteksi akun/grup standar sistem, & pencatatan `AuditLog`)
- [x] **18.2 Komponen Dialog & Tabel 4 Tab + Uji Integrasi** (`TaxRuleFormDialog.tsx`, `DepreciationGroupDialog.tsx`, `AccountTypeDialog.tsx`, `SptMappingDialog.tsx`, `TaxMastersTables.tsx`, `tax-masters/page.tsx`, serta `Phase18FlexibleTaxMastersTests.cs`)

---

## Fase 19: Penataan Sidebar Urut Alur Kerja Akuntansi & Pintasan Tab Master
- [x] **19.1 Reorganisasi Sidebar 7 Tahap Siklus Kerja (`WorkspaceNavList.tsx`)** (urutan dari atas ke bawah: `Utama` -> `Master & Persiapan` [Master Pajak & Tipe Akun, CoA, Proyek, Saldo Awal] -> `Transaksi & Jurnal` -> `Aset & Penyesuaian` -> `Laporan Keuangan` -> `Pajak & Tutup Buku` -> `Administrasi`)
- [x] **19.2 Sinkronisasi `?tab=` `/tax-masters` & Pintasan Kontekstual** (`useSyncExternalStore` query `?tab=` di `tax-masters/page.tsx` serta tautan pintas langsung dari `coa/page.tsx`, `AccountFormDialog.tsx`, dan `fixed-assets/page.tsx`)
- [x] **19.3 Pembatalan Penyusutan Bulanan (`DELETE /api/fixed-assets/depreciation`)** (default bulan `Januari` & tombol *Batalkan Penyusutan Bulan Ini* di `fixed-assets/page.tsx` dengan validasi kronologis nilai buku + `AuditLog`)

---

## Fase 20: Perbaikan Simpan, Pratinjau Langsung, & Sinkron Kredit Rekonsiliasi Pajak (`/tax-worksheets`)
- [x] **20.1 Validasi Baris Koreksi Manual & Ringkasan SPT 1771 Real-Time** (`TaxSummaryWaterfallCard.tsx` + `ManualAdjustmentsAndCreditsForm.tsx`, perbaikan bug baris tanpa keterangan terhapus diam-diam, tombol *Ambil dari Buku Besar (116-x)*, toast sukses, serta uji integrasi `Phase20TaxWorksheetSaveTests.cs`)

---

## Fase 21: Sinkronisasi Username Edit Profil, Nginx No-Cache HTML, Promosi Role, CRUD Aset Tetap, & Audit UX Menyeluruh
- [x] **21.1 Sinkronisasi & UX Edit Profil (`/settings`) + Nginx Cache Busting** (`AuthEndpoints.cs` backfill `@username` + ringkasan audit, `settings/page.tsx` *keyed remount*, `ProfileSettingsPanel.tsx` `< 250` baris dengan lencana `@username` + hint di atas input + toast, `PasswordChangeForm.tsx` *hidden username* autofill + toast, serta `frontend/Dockerfile` *no-cache* untuk HTML/RSC agar pembaruan deploy langsung tampil di browser)
- [x] **21.2 Peningkatan Manajemen Pengguna (`/users`), Menu Header, & Visibilitas Audit Log Global** (Pemecahan `UserMutationEndpoints.cs`, dukungan ubah peran *Staf Akuntan* <-> *Supervisor* dengan proteksi diri sendiri, tombol lihat sandi di `AddUserDialog`/`EditUserDialog`, pencarian `<search>` di `/users`, tampilan `@username` + pintasan Profil Kantor di `UserProfileMenu.tsx`, serta visibilitas log global `CompanyId == null` khusus Supervisor di `PeriodAndAuditEndpoints.cs`)
- [x] **21.3 Audit Lintas Modul (Aset Tetap Edit/Hapus, Persediaan, Proyek, PT, Jurnal, & Rumus PPh 25)** (`FixedAssetMutationEndpoints.cs` + `FixedAssetCardList.tsx` + `FixedAssetFormDialog.tsx` + `ConfirmDialog` penyusutan/aset/persediaan, `ProjectFormDialog.tsx` + pencarian proyek, default tahun buku aktif & input *Tahun Mulai PP 55* pada `AddCompanyDialog`/`EditCompanyDialog`, validasi *double-entry* saat submit di `JournalFormModal.tsx`, serta rincian rumus Pasal 25 di `ManualAdjustmentsAndCreditsForm.tsx` dan pengujian `Phase21ProfileAndSystemAuditTests.cs`)
- [x] **21.4 Penghapusan Fallback Akun Dummy Login (`WorkspaceContext.tsx` & `SystemSetting.cs`)** (menghapus 4 akun dummy `citrakurnia`/`kkp-nusantara` beserta `showLoginDemoPanel: true` dari `FALLBACK_PUBLIC_SETTINGS` pre-rendered build statis, mengubah default `SystemSetting.ShowLoginDemoPanel = false`, serta menyimpan cache footer/firm non-sensitif di `favicon.ts`)

---

## Fase 22: `[P0]` Penguatan Keamanan Kritis, Sesi JWT, RBAC 2D, & Hardening Produksi
- [x] **22.1 Revokasi Sesi JWT Real-Time, Logout Server-Side, & Lockout Login** (`Phase22SecuritySchemaMigrator` menambah `token_version`, `failed_login_count`, `lockout_until` + hak akses minimal `REVOKE INSERT/UPDATE/DELETE` + `GRANT SELECT` role `coreacc_app` pada 11 tabel global; `RlsSchemaInitializer` cek siap zero-lock agar bebas deadlock paralel; `JwtTokenGenerator` + `InMemoryUserSessionCache` + `UserSessionGuardMiddleware`; `POST /api/auth/logout`, rotasi token pada `PUT /api/auth/password`, verifikasi constant-time, & lockout 5x gagal / 15 menit pada `AuthEndpoints.cs` + `AuthProfileEndpoints.cs`)
- [x] **22.2 Penutupan Celah RBAC 2D, Validasi Cross-Tenant FK, & Eliminasi Toggle `BypassRls`** (normalisasi case-insensitive `reportType` & allowlist `langMode` di `ExportEndpoints.cs`; blokir `ExternalClient` pada `GET /api/inventory-closings`, `GET /api/system-settings`, `letterhead-preview`, overwrite Saldo Awal `Posted`, & strip `FiscalOverrideCategory`; proteksi eksklusif `FirmOwner` & aturan konsistensi role di `UserEndpoints.cs` + `UserMutationEndpoints.cs`; helper `CanInternalFirmMutateAsync` & `ValidateActiveLeafAccountsAndProjectAsync` pada Aset Tetap, Kertas Kerja, Akun, Proyek, Persediaan, Review Jurnal, & Pajak; serta pencegahan enumerasi UUID tenant di `TenantContextMiddleware.cs`)
- [x] **22.3 Hardening Unggahan ZIP/Excel, Magic-Bytes Gambar/PDF, Rate Limiting, & Security Headers** (`UploadSecurityValidator.cs` batas 5 MB, cek signature ZIP/OpenXML, anti-ZIP bomb 200 entri / 25 MB / rasio 50x, & blokir biner CSV; `AvatarValidation` verifikasi magic bytes PNG/JPEG/WebP + batas 195 KB; proteksi `Image.FromBinaryData` di `PdfDocumentLayout.cs`; `SystemSettingsEndpoints.cs` menonaktifkan panel demo & loop BCrypt di produksi + `sandbox` CSP pada `/favicon`; serta rate limiter IP `auth-login`/`public-read`, global exception handler, `ForwardedHeaders`, security headers, & redaksi versi DB `/api/health` di `Program.cs`)
- [x] **22.4 Hygiene Secret, Container Non-Root, Skrip VPS Aman, & Sinkronisasi Sesi Frontend** (pemisahan secret dev ke `appsettings.Development.json` dengan `appsettings.json` fail-closed; `DatabaseSeeder.cs` fail-closed untuk `Seed:SampleData` & validasi sandi admin produksi kuat sebagai `FirmOwner`; `backend/Dockerfile` `USER $APP_UID`, `frontend/Dockerfile` `nginxinc/nginx-unprivileged:alpine` + CSP/headers; `docker-compose.prod.yml` tanpa port Postgres publik + `no-new-privileges:true`; Nginx HSTS + `10M`; allowlist `.env` & `chmod 600` pada `backup.sh`/`restore.sh`/`deploy.sh`; serta `useIdleSessionGuard.ts` lintas-tab, panggilan `POST /api/auth/logout` `keepalive`, kebijakan sandi 8 karakter, & penanganan status `429` di frontend)
- [x] **22.5 Pengujian Integrasi Keamanan & Verifikasi Build** (`Phase22SessionAndAuthHardeningTests.cs` & `Phase22RbacAndUploadHardeningTests.cs`, `dotnet test` **58/58 PASSED** pada DB terisolasi `core_accounting_test`, `npm run lint` + `tsc` + `next build` 22/22 rute statis 0 error, serta `bash -n` & EOL LF lulus)

---

## Fase 23: `[P0]` Perbaikan Integritas Akuntansi, Transaksi DB, Import/Paste, & Export Excel/PDF
- [x] **23.1 Mesin Laporan Keuangan, Akun Nonaktif, Rollover, & Snapshot Freeze** (`FinancialReportEngine.cs`, `FinancialStatementCalculator.cs`, `ReportEndpoints.cs`, `OpeningBalanceEndpoints.cs`, `CorporateTaxCalculationService.cs`: Laba Rugi rentang bulan pakai mutasi periode `MutationDebit - MutationCredit`, akun nonaktif bersaldo tetap dihitung agar Neraca/Neraca Lajur selalu seimbang, Opening Balance tengah bulan diakui sebagai saldo awal, `FindRetainedEarningsAccount` + baris sintetis `312*` mencegah korupsi modal disetor, Laba Rugi 12 bulan memisahkan `MonthlyOtherNetTotals` & menampilkan akun dengan mutasi bulanan meski net tahunan nol, serta live `/api/reports/*` membaca `SnapshotJson` dengan `IsFrozenSnapshot = true` saat tahun buku terkunci)
- [x] **23.2 Transaksi DB Atomik & Kunci Nomor Jurnal Anti-Race Condition** (`JournalAccountingService.cs`: `EnsureYearPeriodsExistAsync` memakai SQL atomik `INSERT ... ON CONFLICT DO NOTHING` tanpa mencemari change tracker & `NextJournalNumberAsync` memakai `pg_advisory_xact_lock`; pembungkusan `BeginTransactionAsync` penuh di `JournalEndpoints`, `OpeningBalanceEndpoints`, `WorksheetSubmitEndpoints` dengan rollback penuh `PerRow`, `InventoryClosingEndpoints`, `FixedAssetDepreciationService`/`FixedAssetDisposalService`, dan `PeriodAndAuditEndpoints` `close-year`)
- [x] **23.3 Hardening Background Import CSV/Excel & Saldo Awal** (`JournalImportFileParser.cs` RFC-4180 CSV quoted commas, parser nominal Indonesia/Internasional strict, batas 10.000 baris, wajib `ReferenceNo`; `JournalImportBackgroundWorker.cs` recovery job menggantung pasca-restart, `ChangeTracker.Clear()` pada blok `catch`, eliminasi N+1 akun/proyek/periode, pengisian metadata review untuk `Posted`, & transaksi DB; `MasterExcelImportExecutionService.cs` deduplikasi/penjumlahan akun ganda Saldo Awal, `.GroupBy` anti-crash duplikat, & `try/catch` file workbook rusak)
- [x] **23.4 Akurasi Export Excel/PDF, Anti-Formula Injection, & Sinkronisasi Filter** (`ExcelExportService.cs` fix circular reference `SUM` seksi kosong, penambahan `TaxExpenseLines` + rumus Laba Bersih akurat, & `SafeText` quote-prefix anti formula injection; `TaxAndWorksheetExportService.cs` & `TaxReconciliationExportService.cs` baris penyeimbang Laba/(Rugi) + `Total Akhir` Neraca Lajur, rincian penuh `ManualAdjustments`, `LossUsages` 5 tahun FIFO, Pasal 31E, `UmkmFinalTaxEstimate`, dan PPh 22/23/24/25; `FixedAssetExportService.cs` total hanya aset `Active` + catatan `Disposed`; `t.Header(...)` berulang di seluruh tabel QuestPDF multi-halaman, `ShowPdfSignatureBlock` pada Voucher PDF, serta sinkronisasi query filter `sourceType`, `position`, `fiscalCategory`, `search`, & `hideZero` di `ExportEndpoints.cs`)
- [x] **23.5 Perbaikan Parser Nominal, Modal Jurnal/Paste, Banner Snapshot, & Pengujian Otomatis** (`format.ts` fix `parseAmountInput` untuk ribuan koma `"1,500"` / `"1,250,000"` & `"0.125"`; `WorksheetPasteDialog.tsx` tanggal default dari `fiscalYear` & format `numberToIdrInput`; `JournalFormModal.tsx` stop simpan draf kosong ke `localStorage` & validasi baris nominal tanpa akun; `IncomeStatement12mTable.tsx` tampilkan baris non-nol bulanan + ringkasan Pendapatan/HPP/Beban/Lain-lain Neto; lencana `Snapshot Final` pada `/income-statement`, `/balance-sheet`, & `/worksheet-10`; filter & export parity di `/journals`, `/coa`, & `/worksheet-10`; serta `Phase23AccountingAndExportIntegrityTests.cs` dengan hasil `dotnet test` **61/61 PASSED** & `next build` `22/22` rute 0 error)

---

## Fase 24: `[P1]` Akurasi Pajak Badan Indonesia (SPT 1771), Aset Tetap, & Tutup Buku Tahunan
- [x] **24.1 Skema DB Kompensasi Rugi Multi-Tahun & Aset Migrasi (`Phase24TaxAndAssetSchemaMigrator`)** (tabel `tax_loss_utilizations` dengan composite index + RLS `app_can_access_company(company_id)` + grant `coreacc_app`; kolom `is_auto_generated` pada `tax_loss_carryforwards`; kolom `initial_accumulated_depreciation` & `initial_depreciated_months` pada `fixed_assets`; serta cek siap zero-lock 15 tabel RLS pada `RlsSchemaInitializer.cs`)
- [x] **24.2 Mesin Kalkulasi PPh Badan SPT 1771 Multi-Rezim (`CorporateTaxCalculationService` & `CorporateTaxRegimeHelper`)** (pengecualian `ReportSection.IncomeTaxExpense` dari `CommercialProfitBeforeTax`; implementasi penuh `DominantFinalArt4_2` dengan keterangan bilingual; validasi batas waktu 3 thn PT / 4 thn CV-Koperasi-Firma `UmkmStartYear` & plafon Rp 4,8M pada `UmkmFinalPp55` dengan pengenaan 0,5% khusus `nonFinalTurnover`, status `Final_UMKM_PP55`, & fallback otomatis ke Tarif Umum + peringatan bila habis/melebihi; peredaran bruto Pasal 31E mencakup `OperatingRevenue + OtherIncome` non-Pasal 4(3); perbaikan `FiscalOverrideCategory` per baris walau `comTotal == 0`; auto-deteksi kredit pajak GL semua akun `TAX_PREPAID` bebas prefix `116-` & tanpa `OpeningBalance`; serta pengiriman parameter regulasi DB penuh di `CorporateTaxComputationDto`)
- [x] **24.3 Tutup Buku Tahunan, Pelacakan Rugi Fiskal, & Pembentukan Periode Otomatis (`AnnualClosingService` & `PeriodAndAuditEndpoints`)** (pencatatan `TaxLossUtilization` & pembentukan otomatis `TaxLossCarryforward` 5 tahun saat `close-year`, rollback bersih saat `reopen-year`, dan pemanggilan otomatis `EnsureYearPeriodsExistAsync` di `GET /api/periods` & `/annual-status`)
- [x] **24.4 Aset Tetap Siap Migrasi, `Undo Disposal`, & Validasi Persediaan (`FixedAssetDepreciationService`, `FixedAssetDisposalService`, `FixedAssetEndpoints`, `FixedAssetMutationEndpoints`, `InventoryClosingEndpoints`)** (perhitungan akumulasi awal & bulan awal pada penyusutan/NBV/disposal, validasi kronologis bulan penyusutan, perbaikan akhir masa manfaat Saldo Menurun `targetYear >= endMonth.Year`, validasi tanggal pelepasan vs tanggal perolehan & riwayat penyusutan, endpoint `POST /api/fixed-assets/{id}/undo-dispose` bertransaksi, serta validasi jenis akun & urutan kronologis pada `POST`/`DELETE /api/inventory-closings`)
- [x] **24.5 Sinkronisasi UI Pajak & Aset Tetap + Pengujian Integrasi Fase 24** (`tax-worksheets/page.tsx` & `TaxSummaryWaterfallCard.tsx` memakai parameter regulasi dari API tanpa angka hardcode + banner peringatan rezim; `FixedAssetFormDialog.tsx`, `FixedAssetCardList.tsx`, & `fixed-assets/page.tsx` menambah input migrasi, klarifikasi nilai sisa komersial, & tombol `Batalkan Pelepasan`; kamus `ID`/`简体中文` lengkap; serta `Phase24TaxAccuracyAndAssetLifecycleTests.cs` dengan hasil `dotnet test` **63/63 PASSED** & `next build` `22/22` rute 0 error)

---

## Fase 25: `[P1]` Konektivitas Workflow antar Menu, Drill-Down URL, & Eliminasi Stale State
- [x] **25.1 Persistensi Tahun Buku, Badge Review, & Perbaikan Setup Banner** (`sessionDefaults.ts` + `WorkspaceContext.tsx` mempersistensikan `fiscalYear` di `coreacc_fiscal_year` terklamp ke `fiscalYearMin..fiscalYearMax` & membersihkan param URL `accountId`/`projectId` saat berpindah PT; `WorkspaceNavList.tsx` & `FirmMonitorPanel.tsx` menautkan badge/tombol `PendingReview` langsung ke `/journals?status=PendingReview`; `CompanySetupBanner.tsx` memastikan Step 2 Saldo Awal tetap akurat sampai seluruh 3 langkah selesai)
- [x] **25.2 Helper URL Query Statis & Drill-Down Laporan/CoA ke Buku Besar** (`useUrlQueryParams.ts` berbasis `useSyncExternalStore` aman `output: 'export'`; `/journals` membaca `?status=`, `?month=`, `?sourceType=`, `?search=`, `?action=new` + kartu KPI `PendingReview` dapat diklik untuk toggle filter; `/general-ledger` membaca `?accountId=`, `?fromMonth=`, `?toMonth=`, `?projectId=`; seluruh kode akun di `CoaAccountsTable.tsx`, `worksheet-10/page.tsx`, `income-statement/page.tsx`, `IncomeStatement12mTable.tsx`, `balance-sheet/page.tsx`, & `tax-worksheets/page.tsx` menjadi `<Link href="/general-ledger?...">`)
- [x] **25.3 Quick-View Voucher Jurnal & Tautan Kontekstual Lintas Menu** (`useJournalQuickView.ts` menyambungkan nomor jurnal pada `OpeningBalanceGridSection.tsx`, `FixedAssetCardList.tsx`, `inventory-closings/page.tsx`, & `general-ledger/page.tsx` langsung ke `JournalDetailDialog`; `OpeningRolloverPanel.tsx` menggunakan daftar tahun dinamis `fiscalYearMin..fiscalYearMax+1`; tautan pasca-submit/aksi di `/worksheets` & `/imports` -> `/journals?sourceType=...`, peringatan `/periods` -> `/journals?status=PendingReview`, dan `/tax-worksheets` -> `/periods` + `/journals?action=new`)
- [x] **25.4 Eliminasi Stale State, Sinkronisasi `refreshCompanies()`, & Guard RBAC Langsung** (seluruh state data/filter/banner/dialog pada `/journals`, `/general-ledger`, `/worksheet-10`, `/income-statement`, `/balance-sheet`, `/opening-balances`, `/worksheets`, `/imports`, `/fixed-assets`, `/inventory-closings`, `/periods`, & `/tax-worksheets` di-scope ke `(activeCompanyId, fiscalYear)` sehingga ganti PT/tahun nol stale flash; `refreshCompanies()` dipanggil pasca-mutasi di `/worksheets`, `/imports`, `/fixed-assets`, & `/inventory-closings`; komponen `ForbiddenView.tsx` menjaga akses URL langsung `ClientInput` di `/fixed-assets` & `/tax-worksheets`, `ClientViewer` di `/worksheets` & `/imports`, serta non-internal di `/inventory-closings`; `npm run lint` + `tsc --noEmit` + `next build` `22/22` rute statis lulus 0 error)

---

## Fase 26: `[P2]` Kelengkapan CRUD, Jurnal Pembalik (`Reverse`), & Audit Log Pemeriksaan Pajak
- [x] **26.1 Jurnal Pembalik (`Reverse`), Self-Delete `ClientInput`, & Override Fiskal per Baris** (`JournalModels.cs`, `JournalReviewEndpoints.cs`: `POST /api/journals/{id}/reverse` dengan transaksi DB, nomor `REV-YYYYMM-xxxx`, pembalikan Debit/Kredit otomatis, pelestarian `FiscalOverrideCategory`, & `AuditLog` `DetailJson`; pembaruan `DELETE /api/journals/{id}` mengizinkan `ClientInput` menghapus jurnal `Draft`/`Rejected` miliknya sendiri; `JournalLinesGrid.tsx`, `JournalFormModal.tsx`, `JournalDetailDialog.tsx`, `journals/page.tsx` dengan `key={inspecting?.id}`)
- [x] **26.2 Arsip & Reaktivasi Perusahaan (`includeInactive`)** (`CompanyEndpoints.cs`: `GET /api/companies?includeInactive=true` khusus Supervisor dengan cleanup `try/finally` `SetBypassRls(false)` & log `COMPANY_ARCHIVED`/`COMPANY_REACTIVATED`; `EditCompanyDialog.tsx` toggle `isActive` & `app/page.tsx` filter *Tampilkan PT Nonaktif* + lencana nonaktif)
- [x] **26.3 Safe `DELETE`, Endpoint `PUT` Kurang, & CRUD Template CoA** (`AccountEndpoints.cs` `DELETE /api/accounts/{id}`, `ProjectEndpoints.cs` `DELETE /api/projects/{id}`, `WorksheetEndpoints.cs` + `WorksheetSubmitEndpoints.cs` toggle `IsActive`, `DELETE /api/worksheets/templates/{id}`, & `AuditLog` semua mutasi; `MasterDeleteEndpoints.cs` safe `DELETE` 4 tab master; `CoaTemplateCrudEndpoints.cs` `GET`/`POST`/`PUT`/`DELETE` template CoA non-sistem; `ImportEndpoints.cs` `DELETE /api/imports/{id}`; `InventoryClosingMutationEndpoints.cs` `PUT /api/inventory-closings/{id}` transaksional; `TaxWorksheetEndpoints.cs` `PUT /api/tax-worksheets/loss-carryforwards/{id}`)
- [x] **26.4 Paginasi, Filter, Inspeksi `DetailJson`, & Export Audit Log Standar Pemeriksaan Pajak** (`PeriodAndAuditModels.cs`, `PeriodAndAuditEndpoints.cs`: `GET /api/audit-logs/paged` dengan `page`/`pageSize`/`fromDate`/`toDate`/`action`/`search`/`tzOffsetMinutes` + `AvailableActions` sambil menjaga kompatibilitas penuh `GET /api/audit-logs`; `AuditLogExportService.cs` & `ExportEndpoints.cs` `/api/exports/audit-logs/{pdf|xlsx}`; `audit-logs/page.tsx` & `ReportExportToolbar.tsx`)
- [x] **26.5 Kelengkapan CRUD Frontend, Dialog Konfirmasi, Filter Aset Tetap, & Pengujian Fase 26** (`CoaAccountsTable.tsx`/`coa/page.tsx`, `projects/page.tsx`, `WorksheetGridTable.tsx` hapus baris / `WorksheetTemplateDialog.tsx` / `worksheets/page.tsx`, `TaxMastersTables.tsx`/`tax-masters/page.tsx`, `imports/page.tsx` hapus riwayat & tombol lihat semua error, `inventory-closings/page.tsx` + `InventoryClosingEditDialog.tsx` input `notes` & edit inline, `LossCarryforwardPanel.tsx` edit + `ConfirmDialog` + error handling, `periods/page.tsx` `ConfirmDialog` untuk *Unlock Period* & *Reopen Year*, `fixed-assets/page.tsx` search & filter status, kamus `phase26Id.ts`/`phase26Zh.ts`, serta `Phase26CrudReversalAndAuditLogTests.cs` dengan `dotnet test` **65/65 PASSED** & `next build` `22/22` rute 0 error)

---

## Fase 27: `[P2]` Sapu Bersih Bilingual (`ID`/`简体中文`), Polish UI/UX, & Kepatuhan `AGENTS.md`
- [x] **27.1 Lokalisasi Backend DTO, `ReasonZh`, & Semua Export PDF/Excel (`ID`/`简体中文`/`Bilingual`)** (`ExportLocalizationHelper.cs` terpusat untuk nama sheet Excel Mandarin/Indonesia, status/enum lokal tanpa bocoran string Inggris, & pasangan alasan koreksi fiskal `FiscalReasonPair`; penambahan `CogsAccountNameZh` pada `InventoryClosingDto` & `ReasonZh` pada `FiscalReconciliationAccountLineDto`; pembaruan 8 layanan export PDF/Excel termasuk rumus dinamis `SUMIF` pada `FixedAssetExportService.cs`)
- [x] **27.2 Sapu Bersih String Hardcode, Locale Tanggal, & Badge Status Frontend** (`phase27Id.ts`/`phase27Zh.ts` + peran `FirmOwner`/`FirmStaff` pada `id.ts`/`zh.ts`; penghapusan seluruh string hardcode Indonesia/Inggris di `/tax-worksheets`, `ManualAdjustmentsAndCreditsForm.tsx`, `/fixed-assets`, `FixedAssetCardList.tsx`, `FixedAssetFormDialog.tsx`, `TaxRuleFormDialog.tsx`, `WorksheetPasteDialog.tsx`, `WorksheetTemplateDialog.tsx`, `/worksheets`, `/imports`, `/general-ledger`, `/worksheet-10`, `/inventory-closings`, `ToastContext.tsx`, & `WorkspaceShell.tsx`; penghapusan `toLocaleString("id-ID")` terakhir di `/periods`; penambahan lencana nonaktif di `CoaAccountsTable.tsx` & `/users`; serta penambahan `data-label` penuh pada tabel responsif `/inventory-closings`)
- [x] **27.3 Tipografi Google Fonts, Tab Aksesibel, Sortir Pure-React, & Pemolesan UX Komponen** (`next/font/google` `Inter`, `Noto_Sans_SC`, & `JetBrains_Mono` + `font-size-adjust: from-font` pada `layout.tsx`/`globals.css`; penghapusan tombol tutup sidebar duplikat pada `WorkspaceShell.tsx`; `max-w-[calc(100vw-1.5rem)]` pada `CompanySwitcherPopover.tsx`; fallback `role="menu"`/`menuitem` kondisional saat `focusgroup` tak didukung pada `UserProfileMenu.tsx`; komponen bersama `UnderlineTabs.tsx` pada `/`, `/income-statement`, `/opening-balances`, & `/tax-worksheets` + `Home`/`End` pada `/tax-masters`; penulisan ulang sortir pure-React dengan `Intl.Collator` & `aria-describedby` pada `FirmMonitorPanel.tsx`; migrasi 3 banner warna ad-hoc ke `<AlertBanner>` pada `/periods`, `JournalFormModal.tsx`, & `TaxSummaryWaterfallCard.tsx`; scrollable `JournalLinesGrid.tsx`, tombol `X` kondisional `allowEmpty` pada `AccountCombobox.tsx`, tone error akurat pada `ReportExportToolbar.tsx`, dan validasi visual `user-invalid-fallback` pada `FixedAssetFormDialog.tsx`)
- [x] **27.4 Hygiene Repositori, Modularitas 100% `<= 280` Baris, & Penghapusan `catch` Kosong** (pemecahan 3 file tersisa di atas 280 baris: `frontend/src/types/accounting.ts` -> `accountingMasters.ts`, `CompanyJournalAndWorksheetSeeder.cs` -> `CompanyWorksheetTemplateSeeder.cs`, `DatabaseSeeder.cs` -> `AdminBootstrapSeeder.cs`; eliminasi seluruh `.catch(() => {})` kosong pada `/coa`, `/fixed-assets`, `/income-statement`, `/settings`, & `/`; serta penghapusan 5 berkas SVG starter bawaan Next.js di `frontend/public/`)
- [x] **27.5 Sinkronisasi Dokumentasi & Verifikasi Penuh Fase 27** (pembaruan `docs/BLUEPRINT.md`, `docs/PLAN.md`, `docs/STATE.md`, penambahan `Phase27ExportLocalizationTests.cs`, `dotnet build` 0 warning/error, `dotnet test` **67/67 PASSED** pada `core_accounting_test`, `npm run lint` 0 warning/error, `npx tsc --noEmit` 0 error, `next build` `22/22` rute statis, dan audit otomatis 0 file `> 280` baris)

---

## Fase 28: Panduan Kontekstual (`?`), Tur Spotlight Interaktif, & Penjaga Sinkronisasi Otomatis
- [x] **28.1 Aturan Permanen Sinkronisasi Panduan & Tur (`AGENTS.md` #9 & `financial-grid-ui/SKILL.md`)** (kodifikasi kewajiban memperbarui `frontend/src/guides/*` dan jangkar `data-tour="..."` setiap kali ada rute, tab, tombol, filter, atau alur kerja baru/berubah)
- [x] **28.2 Mesin Help Drawer Slide-Over, Spotlight Tour Interaktif, & Registry Terikat Tipe** (`frontend/src/guides/types.ts`, `uiLabels.ts`, `registry.ts`; `HelpDrawer.tsx` slide-over kanan dengan filter RBAC otomatis, tujuan halaman, langkah urut, tombol/shortcut, & FAQ; `SpotlightTourOverlay.tsx` zero-dependency cutout + popover viewport-clamped + navigasi keyboard `Esc`/`ArrowLeft`/`ArrowRight` + fallback selector `|`; serta `WorkspaceHelpController.tsx` dengan auto-trigger Global Welcome Tour 1x per `user.id` di `localStorage` dan replay kapan saja lewat tombol `?`)
- [x] **28.3 Panduan & Tur Dwibahasa (`ID` / `简体中文`) Lengkap Seluruh 19 Halaman + Jangkar `data-tour`** (`frontend/src/guides/id/*` & `frontend/src/guides/zh/*` masing-masing 5 modul modular `<= 230` baris mencakup seluruh 19 rute workspace; pemasangan tombol `?` & penyesuaian lebar mobile `375px` di `WorkspaceShell.tsx` + `CompanySwitcherPopover.tsx`; serta pemasangan 69 jangkar `data-tour="..."` di shell dan 19 halaman)
- [x] **28.4 Script Guard Otomatis (`check-guides.mjs`) di `lint`/`prebuild` & Verifikasi E2E** (`frontend/scripts/check-guides.mjs` memverifikasi 100% cakupan rute `src/app/**/page.tsx` di `registry.ts`/`id`/`zh`, 100% keutuhan setiap target `data-tour`, 0 orphaned anchor, dan 0 em-dash `—`; terpasang pada `npm run check:guides`, `npm run lint`, dan `prebuild`; verifikasi build, hygiene `<= 280` baris, serta uji live browser E2E)

---

## Fase 29: Paket Revisi Klien (9 Poin UX, RBAC, Cetak PDF, & Template CoA)
- [x] **29.1 Modal Tidak Menutup Saat Klik Backdrop (`ModalShell.tsx`)** (penghapusan handler klik luar backdrop sambil tetap mempertahankan `Esc`, tombol `×`, dan Batal)
- [x] **29.2 Pembatasan Menu `ClientInput` (Jurnal & Saldo Awal) & Fleksibilitas Saldo Awal** (`WorkspaceNavList.tsx`, redirect `/`, `ForbiddenView` rute non-skop, serta pembaruan `OpeningBalanceEndpoints.cs` & `opening-balances/page.tsx` agar Saldo Awal dapat diisi/diperbarui fleksibel kapan saja selama periode terbuka)
- [x] **29.3 Opsi Tampil/Tidak Catatan (`Uraian Baris`) saat Cetak & Isolasi Eksternal** (`JournalAccountingService.StripLineNotes`, param `includeNotes` pada `ExportEndpoints`/`LedgerExportService`/`VoucherAndMatrixExportService`/`ReportEndpoints`, penyembunyian kolom catatan bagi `ExternalClient`, serta checkbox toggle bagi internal di `JournalDetailDialog.tsx` & `ReportExportToolbar.tsx`)
- [x] **29.4 Toggle Laporan Laba Rugi Tanpa Saldo Awal (Parsial)** (`excludeOpeningBalance` default `true` pada `FinancialReportEngine.cs`, `FinancialStatementCalculator.cs`, `ReportEndpoints.cs`, `ExportEndpoints.cs`, & `income-statement/page.tsx` untuk Standar & Matriks 12 Bulan)
- [x] **29.5 Cetak Terpisah per Akun Buku Besar & Perapian Print View** (`PageBreak()` per akun pada `LedgerExportService.GenerateGeneralLedgerPdf`, `GeneralLedgerAccountCard.tsx` + tombol *Cetak Akun*, `.ShowEntire()` blok tanda tangan & perataan header angka di layanan PDF, serta perluasan `DocumentPreviewModal.tsx`)
- [x] **29.6 Perapian Kolom DataTables & Input Debit/Kredit** (`JournalLinesGrid.tsx`, `JournalListTable.tsx`, `OpeningBalanceGridSection.tsx`, & `GeneralLedgerAccountCard.tsx`)
- [x] **29.7 Pengelola & Editor Template CoA Penuh** (`CoaTemplateManagerDialog.tsx` & `CoaTemplateEditorDialog.tsx` di `/coa` untuk memilih, meninjau, menyesuaikan, menduplikasi, membuat baru dari nol/CoA PT aktif, & menghapus template kustom)
- [x] **29.8 Sinkronisasi i18n, Panduan (`check:guides`), & Uji Integrasi `Phase29RevisionTests.cs`**

---

## Fase 30: Toggle Eksplisit "Akses Semua PT" untuk Staf Akuntan Internal (`FirmStaff`)
- [x] **30.1 Skema DB & Auto-Migrator (`users.has_all_companies_access`)** (`User.HasAllCompaniesAccess`, `CoreAccountingDbContext.cs`, `Phase30UserAllCompaniesMigrator.cs`, `RlsSchemaInitializer.cs` dengan default `false` / *fail-closed*)
- [x] **30.2 DTO, Endpoint User, Middleware & Query Lintas PT** (`UserModels.cs`, `UserEndpoints.cs`, `UserMutationEndpoints.cs`, `JournalAccountingService.HasAllCompaniesAccessAsync`, `TenantContextMiddleware.cs`, `CompanyEndpoints.cs`, `FirmDashboardEndpoints.cs`, & `AccountBulkEndpoints.cs`)
- [x] **30.3 UI ToggleSwitch, Lencana `/users`, Panduan, & Uji Integrasi** (`AddUserDialog.tsx`, `EditUserDialog.tsx`, `users/page.tsx`, `phase29Id.ts`/`phase29Zh.ts`, `adminId.ts`/`adminZh.ts`, serta `Phase30StaffAllCompaniesAccessTests.cs`)

---

## Fase 31: Revisi Klien (Auto-Mandarin CoA, Header Neraca Lajur 2-Baris, Opsional `KodeProyek`, & Fix Import CoA Excel)
- [x] **31.1 Terjemahan Mandarin CoA (`Nama Akun (中文)`) On-Demand Full Gemini AI** (`DotEnvLoader.cs` + `.env` / `docker-compose.prod.yml` / `deploy.sh`, `GeminiAccountTranslationService.cs`, `POST /api/accounts/suggest-zh`, `useAutoTranslateZh.ts`, `AccountNameZhField.tsx`, & `AccountFormDialog.tsx`: hapus `required`, terjemahan AI dipanggil **hanya saat tombol *Isi Otomatis* diklik** agar pemakaian token terkontrol)
- [x] **31.2 Header Bertingkat 2-Baris Neraca Lajur 10 Kolom (PDF & Excel)** (`TaxAndWorksheetExportService.cs`: grup *Saldo Awal*, *Mutasi Periode*, *Saldo Akhir*, *Laba Rugi*, *Neraca* masing-masing menaungi sub-kolom `Debit` | `Kredit`)
- [x] **31.3 Klarifikasi `KodeProyek (Opsional)` pada Template & UI Import Jurnal** (`MasterExcelImportService.cs`, `imports/page.tsx`, `transactionsId.ts`/`transactionsZh.ts`)
- [x] **31.4 Perbaikan Import Excel CoA (`CoaImportHelper.cs` & Dialog Error Reporting)** (`CoaImportHelper.cs`, `MasterExcelImportExecutionService.cs`, dropdown validasi ClosedXML pada `MasterExcelImportService.cs`, `ExcelMasterImportDialog.tsx` agar tidak menutup diam-diam bila ada error baris, serta `Phase31CoaImportAndWorksheetTests.cs`)

---

## Roadmap Pasca-Audit Opsional (Fase 32)
- [ ] **Fase 32 (`[P3]`):** Pengembangan Komersial Opsional (PSAK Cash Flow/Ekuitas/Komparatif, Multi-Currency PMA, Lampiran & Rekonsiliasi Bank, Ekspor Coretax DJP)
