# LIVING PROJECT PLAN — CoreAccountingSystem

Dokumen ini melacak progres pembangunan aktual dari **Fase 1 s/d Fase 9**.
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
