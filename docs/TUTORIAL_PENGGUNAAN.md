# Tutorial Lengkap Penggunaan CoreAccountingSystem (Dari Pembuatan Master PT Hingga Hasil Akhir)

Panduan ini disusun sebagai acuan langkah demi langkah (*end-to-end*) untuk operasional harian staf konsultan pajak (KKP), staf klien, maupun presentasi demo **CoreAccountingSystem**.

```mermaid
flowchart TD
    S0["Login & Pilih Peran (/login)"] --> S1["1. Pengaturan KKP, Aplikasi, & Profil (/settings)"]
    S1 --> S2["2. Buat Master Perusahaan, User, & Proyek (/, /users, /projects)"]
    S2 --> S3["3. Susun Daftar Akun CoA & Saldo Awal (/coa, /opening-balances)"]
    S3 --> S4["4. Input Transaksi Harian (/journals, /worksheets, /imports)"]
    S4 --> S5["5. Penyesuaian Akhir Periode (/inventory-closings, /fixed-assets)"]
    S5 --> S6["6. Cek Laporan Keuangan Real-Time (/general-ledger, /worksheet-10, /income-statement, /balance-sheet)"]
    S6 --> S7["7. Rekonsiliasi Fiskal & PPh Badan (/tax-masters, /tax-worksheets)"]
    S7 --> S8["8. Kunci Periode, Close Year, & Jejak Audit (/periods, /audit-logs)"]
    S8 --> S9["9. View Print PDF Resmi & Export Excel (ID / 中文 / Bilingual)"]
```

---

## Persiapan & Pengenalan Antarmuka

### 1. Akses Lokal & 4 Akun Demo
Pastikan PostgreSQL Docker (`127.0.0.1:5438`), Backend API (`http://localhost:5180`), dan Frontend (`http://localhost:3180`) aktif. Di halaman `/login` tersedia 4 akun peran untuk membuktikan pemisahan kewenangan dan **Row-Level Security (RLS)** PostgreSQL:

| Peran | Email | Password | Hak Akses & Fungsi Utama |
| :--- | :--- | :--- | :--- |
| **Supervisor KKP** | `supervisor@kkp-nusantara.id` | `Pajak#2026!` | Akses penuh seluruh PT, buat/edit PT, kelola pengguna, pengaturan sistem/KKP, kunci periode, *close year*. |
| **Staf Akuntan KKP** | `akuntan@kkp-nusantara.id` | `Pajak#2026!` | Kerja akuntansi penuh hanya pada PT yang ditugaskan (`CKP` dan `SBM`). |
| **Admin Input Klien** | `admin@citrakurnia.co.id` | `Klien#2026!` | Terkunci hanya di `PT CKP`; jurnal yang dikirim berstatus `PendingReview` menunggu persetujuan KKP. |
| **Investor Mandarin** | `investor@citrakurnia.co.id` | `Klien#2026!` | Mode baca saja (*read-only*) di `PT CKP` dengan bahasa antarmuka default `简体中文`. |

### 2. Kontrol Navigasi Shell Dashboard
- **Minimize / Maximize Sidebar:** Klik ikon toggle di kiri header atau tombol bawah sidebar (`w-60` <-> `w-16`). Status tersimpan otomatis di browser, daftar menu dapat di-*scroll*, sementara **kartu Perusahaan Aktif tetap diam di bawah sidebar**.
- **Searchable PT Switcher:** Klik dropdown kode/nama PT di kiri header untuk mencari cepat berdasarkan **Kode PT, Nama Perusahaan (`ID`/`中文`), NPWP, atau Kota**.
- **Tahun Buku (`Fiscal Year`):** Ubah tahun buku di sebelah pemilih PT agar seluruh transaksi dan laporan mengikuti tahun kerja aktif.
- **Bahasa (`ID` | `中文`) & Menu Profil:** Ganti bahasa antarmuka seketika di kanan atas; klik foto/inisial karyawan untuk membuka dropdown (**Edit Profil & Foto Karyawan**, **Pengaturan Sistem & Kantor**, **Manajemen Pengguna**, dan **Keluar**).

---

## Langkah 1: Pengaturan Identitas KKP, Dokumen PDF, & Profil (`/settings`)

*(Login sebagai **Supervisor KKP** -> klik Profil kanan atas -> **Pengaturan Sistem & Kantor**)*

1. **Tab Profil Saya (`/settings?tab=profile`):**
   - Ubah nama lengkap, email login, atau bahasa default.
   - **Foto Karyawan:** Klik **Unggah Foto** (`PNG`, `JPG`, `WebP` otomatis di-*crop* persegi `160x160`), atau klik **Hapus Foto** untuk otomatis kembali menampilkan lingkaran **2 huruf inisial nama**.
   - Ubah kata sandi akun pada panel sebelah kanan.
2. **Tab Identitas Aplikasi (`/settings?tab=branding`):**
   - Atur nama aplikasi (`ID` & `中文`), kode badge logo, subjudul, kode mata uang (`IDR`), serta batas minimal/maksimal/default tahun buku.
   - Atur **Batas Waktu Auto-Logout Saat Idle** (`0`, `15`, `30`, `60`, `120` menit) untuk keamanan PC kantor bersama.
   - Isi pengumuman workspace (*opsional*) atau matikan sakelar **Panel Akun Demo Login** saat masuk produksi komersial.
3. **Tab Kantor Konsultan & Dokumen (`/settings?tab=firmFooter`):**
   - Isi nama KKP (`ID` & `中文`), NPWP KKP, alamat, email, telepon, nama & jabatan penandatangan default (*Managing Partner*), dan kontak bantuan footer.
   - Kosongkan **Nomor Izin Praktik (SK KKP)** atau **Teks Footer / Hak Cipta** bila tidak ingin menampilkannya di footer aplikasi maupun kop PDF.
   - Atur preferensi dokumen resmi: **Bahasa Default Export** (`Otomatis Ikuti Bahasa Header` atau `Selalu Bilingual`), **Tampilkan Alamat PT & KKP di Kop PDF**, dan **Tampilkan Blok Tanda Tangan Ganda di Akhir Laporan PDF**.
   - Klik **"Pratinjau Contoh Kop & Tanda Tangan PDF"** untuk memeriksa tata letak dokumen resmi secara langsung.

---

## Langkah 2: Pembuatan Master Perusahaan, User, & Proyek (`/`, `/users`, `/projects`)

### 2.1 Tambah Perusahaan Baru (`/` - Direktori Kertas Kerja Klien)
1. Buka halaman utama `/` -> klik **Tambah PT / CV Baru**.
2. Lengkapi seluruh kolom perusahaan:
   - **Identitas & Domisili:** Kode PT unik (misal `MJU`), NPWP, **Kota Domisili** (dipakai sebagai tempat tanggal penandatanganan laporan PDF, misal `Jakarta`), Nama Perusahaan (`ID`), Nama Mandarin (`中文`), dan Alamat Lengkap.
   - **Jenis Usaha & Skema Pajak:**
     - Pilih **Jenis Usaha** (`Properti & Konstruksi`, `Manufaktur / Pabrik`, `Perdagangan`, `Jasa`, `F&B / Restoran`, `Lainnya`).
     - Pilih **Skema Pajak**: *Tarif Umum (Pasal 17 / 31E)*, *UMKM Final 0,5% (PP 55)*, atau *PPh Final Pasal 4(2)*.
     - Centang status **PKP** dan **Wajib Review Konsultan** (jika staf internal PT klien ikut menginput transaksi).
   - **Penandatangan Resmi PT (Dokumen PDF):** Isi **Nama Direktur / Penandatangan** beserta jabatan `ID` & `中文` untuk kolom tanda tangan kanan pada laporan keuangan dan kolom *Disetujui Oleh* pada Bukti Jurnal (*Voucher*).
3. Setelah disimpan, sistem otomatis membuatkan **12 periode fiskal bulanan (Januari–Desember)** berstatus `Open` untuk perusahaan tersebut.

### 2.2 Penugasan Staf Akuntan & Akun Klien (`/users`)
1. Buka menu **Pengguna & Hak Akses** (`/users`) -> klik **Tambah Pengguna**.
2. Unggah foto karyawan (*opsional*), isi nama, email, kata sandi awal, dan bahasa default.
3. Pilih **Kategori User**:
   - **Internal KKP (`InternalFirm` -> `FirmAccountant`):** Centang/tugaskan PT mana saja yang boleh dikelola akuntan tersebut.
   - **Eksternal Klien (`ExternalClient` -> `ClientInput` atau `ClientViewer`):** Terkunci hanya pada PT miliknya sendiri.

### 2.3 Tambah Proyek / Unit Usaha (`/projects` - Opsional)
1. Pastikan **PT aktif** sudah dipilih di header.
2. Buka `/projects` -> klik **Tambah Proyek** (misal kode kavling properti, proyek konstruksi, atau lini pabrik) agar jurnal dan laporan **Laba Rugi** dapat difilter per proyek.

---

## Langkah 3: Penyusunan Daftar Akun (`CoA`) & Saldo Awal (`/coa`, `/opening-balances`)

### 3.1 Menyusun Daftar Akun (`/coa`)
Pilih PT baru di **Searchable PT Switcher**, lalu pilih salah satu dari **4 metode**:
1. **Terapkan Template Industri:** Klik **Terapkan Template** -> pilih template standar (*Properti/Konstruksi*, *Manufaktur*, *Perdagangan*, atau *Jasa*). Akun `ID` + `简体中文`, posisi laporan, dan tag fiskal langsung terbentuk otomatis.
2. **Salin dari Perusahaan Lain:** Klik **Salin CoA** untuk menduplikasi bagan akun dari PT klien lain yang mirip.
3. **Import Excel CoA:** Klik **Import Excel CoA** -> klik **Unduh Template** -> lengkapi kode/nama akun di `.xlsx` -> unggah kembali.
4. **Open Akun Manual (Buka / Ubah Akun):** Klik **Buka Akun Baru** untuk membuat akun/sub-akun baru, tentukan **Akun Induk**, **Perlakuan Fiskal** (*Fiskal Normal*, *Koreksi Positif +100%*, *Koreksi Positif +50%*, *PPh Final*, *Bukan Objek Pajak*), serta **Mapping SPT Badan**.

### 3.2 Input Neraca Saldo Awal (`/opening-balances`)
Anda dapat mengisi saldo awal pembukuan melalui **3 cara**:
1. **Ketik Langsung di Tabel Grid:** Masukkan angka Debit/Kredit pada tiap akun hingga **Total Debit = Total Kredit (Selisih = `0,00`)**, lalu klik **Simpan Saldo Awal**.
2. **Import Excel Saldo Awal:** Klik **Import Excel Saldo Awal** -> unduh template `.xlsx` yang otomatis sudah berisi daftar akun asli PT aktif -> isi saldo di Excel -> unggah.
3. **Tarik Saldo Tahun Lalu (`Rollover`):** Untuk pembukuan tahun berjalan lanjutan, tarik saldo akhir neraca tahun sebelumnya secara otomatis sebagai saldo awal tahun baru.

---

## Langkah 4: Input Transaksi Harian & Review Klien (`/journals`, `/worksheets`, `/imports`)

### 4.1 Jurnal Umum & Alur Persetujuan Klien (`/journals`)
1. Klik **Buat Jurnal Umum**:
   - Gunakan **AccountCombobox** (ketik langsung kode akun, nama Indonesia, atau huruf Mandarin untuk memilih akun cepat).
   - Ketik nominal pada **AmountInput** (pemisah ribuan format Indonesia otomatis aktif).
   - **Shortcut Produktivitas:** `Alt+N` (tambah baris), `Alt+B` (*auto-balance* menyamakan selisih baris terakhir), `Ctrl+S` (simpan draf), `Ctrl+Enter` (posting). Jika modal tertutup tidak sengaja, draf otomatis tersimpan di browser (*local draft*).
2. **Alur Review Klien:**
   - Bila diinput oleh **Admin Input Klien** (pada PT dengan *Wajib Review*), jurnal masuk ke antrean berstatus **`PendingReview`** dan belum memengaruhi Buku Besar maupun Laporan Keuangan.
   - Staf/Supervisor KKP membuka detail jurnal tersebut -> mengisi catatan bila perlu -> klik **Setujui (`Approve`)** agar berstatus `Posted`, atau **Tolak (`Reject`)** dengan alasan revisi.
3. **Cetak Bukti Jurnal Satuan (`Voucher PDF`):** Buka detail jurnal mana pun -> klik **Cetak Bukti Jurnal** di kanan atas modal untuk melihat PDF Bukti Jurnal resmi (`记账凭证单`) lengkap dengan 3 kolom tanda tangan (*Dibuat / Diperiksa / Disetujui Direktur PT*).

### 4.2 Kertas Kerja Kas & Bank Gaya Excel (`/worksheets`)
1. Buat atau pilih **Template Kertas Kerja** (menentukan akun utama Kas/Bank beserta kolom-kolom akun lawan Pengeluaran/Pemasukan yang sering dipakai).
2. Ketik baris transaksi langsung di tabel, atau **salin baris dari Excel lalu tempel (`Paste Excel / TSV`)** ke dialog paste massal.
3. Klik **Generate Jurnal** untuk mengubah seluruh baris kertas kerja menjadi jurnal akuntansi berimbang sekaligus.

### 4.3 Import Massal Jurnal dari Excel/CSV (`/imports`)
1. Klik **Unduh Template Excel** (template otomatis menyesuaikan bahasa aktif `ID`/`中文`, memakai contoh kode akun nyata PT aktif, dan menyertakan **Sheet 2: Referensi Daftar Akun & Proyek PT Aktif**).
2. Isi transaksi di Excel lalu unggah di `/imports`. Proses berjalan *non-blocking* di latar belakang dengan status progres dan rincian pesan error per baris jika ada jurnal tidak seimbang atau mengarah ke periode terkunci.

---

## Langkah 5: Penyesuaian Akhir Periode (`/inventory-closings`, `/fixed-assets`)

### 5.1 Penutupan Persediaan & HPP Manufaktur (`/inventory-closings`)
- Untuk PT Dagang/Manufaktur (contoh riil: `SBM` - *PT Sinar Baja Manufaktur*):
  1. Pilih bulan & tahun -> masukkan saldo persediaan akhir **Bahan Baku (*Raw Material*)**, **Barang Dalam Proses (*WIP*)**, dan **Barang Jadi (*Finished Goods*)**.
  2. Simpan untuk membentuk jurnal penyesuaian persediaan akhir (`InventoryClosing`) yang otomatis terhubung ke perhitungan **COGM / HPP Manufaktur** di Laporan Laba Rugi.

### 5.2 Aset Tetap, Penyusutan Bulanan, & Pelepasan Aset (`/fixed-assets`)
1. Klik **Tambah Aset Tetap**: isi kode aset, nama (`ID`/`中文`), tanggal & harga perolehan, **Kelompok Penyusutan Fiskal UU HPP** (*Kelompok 1–4 Bukan Bangunan* atau *Bangunan*), alokasi biaya (*Beban Umum/Adm* atau *Overhead Pabrik*), serta pilih akun Aset, Akumulasi Penyusutan, dan Beban Penyusutan via `AccountCombobox`.
   - *Catatan:* Untuk kategori Bangunan, sistem otomatis mengunci metode ke **Garis Lurus (*Straight-Line*)** sesuai ketentuan perpajakan Indonesia.
2. Klik **Jalankan Penyusutan Bulanan** untuk membuat seluruh jurnal penyusutan bulan aktif secara otomatis (`DepreciationAuto`).
3. Jika ada aset dijual/dihapusbukukan, klik **Pelepasan (`Dispose`)** -> isi harga jual & akun kas/bank penerima + akun laba/rugi pelepasan -> jurnal pelepasan otomatis dibuat berimbang.

---

## Langkah 6: Pemeriksaan Laporan Keuangan Real-Time

Seluruh laporan di bawah langsung membaca transaksi berstatus `Posted` tanpa proses *posting ulang* manual:

1. **Buku Besar (`/general-ledger`):** Filter rentang bulan (`Dari–Sampai`) dan filter akun tertentu; tersedia tombol **Buka / Tutup Semua Akun** serta klik nomor jurnal untuk *drill-down* ke rincian ayat jurnal.
2. **Neraca Lajur 10 Kolom (`/worksheet-10`):** Menampilkan **Saldo Awal**, **Mutasi Periode**, **Neraca Saldo Disesuaikan**, **Laba Rugi**, dan **Neraca** secara berdampingan dan seimbang.
3. **Laporan Laba Rugi (`/income-statement`):**
   - **Tab Standar:** Rentang bulan fleksibel + filter **Proyek**, termasuk skedul **Harga Pokok Produksi & Penjualan Manufaktur (COGM/COGS)** untuk perusahaan manufaktur.
   - **Tab Matriks 12 Bulan:** Menampilkan perbandingan 12 kolom (`Jan–Des + Total Setahun`).
4. **Neraca / Posisi Keuangan (`/balance-sheet`):** Pilih bulan posisi (`As of Month`) untuk melihat keseimbangan `Aset = Liabilitas + Ekuitas + Laba/(Rugi) Tahun Berjalan`.

---

## Langkah 7: Master Tarif Pajak & Rekonsiliasi Fiskal PPh Badan (`/tax-masters`, `/tax-worksheets`)

1. **Master Tarif Pajak Efektif (`/tax-masters`):**
   - Menyimpan aturan pajak berdasarkan **tanggal berlaku efektif** (contoh: PPN, PPh Badan 22%, batas omzet UMKM Rp4,8 Miliar, dan plafon diskon tarif Pasal 31E Rp4,8 Miliar s.d. Rp50 Miliar). Perubahan regulasi tahun mendatang tidak merusak perhitungan laporan pajak tahun sebelumnya.
2. **Kertas Kerja Rekonsiliasi Fiskal & PPh Badan (`/tax-worksheets`):**
   - Sistem otomatis menarik **Omzet Komersial** dan **Laba/(Rugi) Komersial Sebelum Pajak**, memisahkan **Penghasilan PPh Final & Non-Objek**, serta menjumlahkan **Koreksi Fiskal Positif Otomatis** dari akun yang ditandai *Non-Deductible 100%* / *50%*.
   - Tambahkan **Penyesuaian Fiskal Manual** (positif/negatif + referensi PMK), kelola **Kompensasi Kerugian Fiskal 5 Tahun (*Loss Carryforward*)**, dan input **Kredit Pajak (`PPh 22`, `PPh 23`, `PPh 25`)**.
   - Klik **Hitung & Simpan**: sistem membulatkan PKP ribuan ke bawah, menerapkan fasilitas diskon 50% **Pasal 31E** secara proporsional bila memenuhi syarat omzet, lalu menghasilkan status akhir **PPh Pasal 29 Kurang Bayar** atau **Pasal 28A Lebih Bayar**.

---

## Langkah 8: Kunci Periode, Tutup Buku Tahunan, & Jejak Audit (`/periods`, `/audit-logs`)

1. **Kunci Periode Bulanan (`/periods`):**
   - Supervisor klik **Kunci (`Lock`)** pada bulan yang sudah final. Jurnal tidak dapat dibuat, diubah, ataupun dihapus pada periode terkunci.
2. **Tutup Buku Tahunan (`Close Year Snapshot`):**
   - Klik **Tutup Tahun Buku (`Close Year`)**: membekukan angka laporan keuangan & SPT Badan tahun tersebut ke dalam *snapshot* permanen (`snapshot_json`). Selama tahun buku terkunci, bulan satuan di tahun tersebut tidak bisa dibuka paksa sebelum menjalankan **Buka Kembali Tahun (`Reopen Year`)**.
3. **Jejak Audit (`/audit-logs`):**
   - Menampilkan riwayat lengkap setiap perubahan data (termasuk nilai *sebelum -> sesudah* edit jurnal, persetujuan, penambahan aset, hingga penguncian periode).

---

## Langkah 9: Hasil Akhir — View Print PDF Resmi, Export Excel, & Bilingual

Pada toolbar atas halaman **Jurnal**, **Buku Besar**, **Neraca Lajur 10 Kolom**, **Laba Rugi Standar & 12 Bulan**, **Neraca**, **Rekonsiliasi Pajak**, **Daftar Akun**, **Saldo Awal**, dan **Aset Tetap**:

- **Pilihan Bahasa Dokumen (`ID` | `中文` | `ID + 中文`):** Otomatis mengikuti bahasa header aktif (atau default Bilingual sesuai `/settings`).
- **Lihat & Cetak (`View Print`):** Membuka **Modal Pratinjau Dokumen PDF Resmi** (server-rendered QuestPDF berfont `Noto Sans SC`) lengkap dengan Kop Perusahaan & KKP, NPWP, alamat, filter aktif yang identik dengan layar, penomoran halaman `1/N`, serta **Blok Tanda Tangan Ganda (Konsultan KKP & Direktur PT)**. Di dalam modal tersedia tombol **Cetak ke Printer** dan **Unduh PDF**.
- **Export Excel (`.xlsx`):** Mengunduh file Excel terformat rapi dengan header terlokalisasi penuh (`ID`/`中文`/`Bilingual`) dan rumus `=SUM(...)` aktif.

---

> [!TIP]
> **Rute Demo Cepat 10–15 Menit (Data Riil Siap Pakai):**
> 1. **Menit 1–2:** Login `supervisor@kkp-nusantara.id` -> tunjukkan *Minimize Sidebar*, **Searchable PT Switcher** (`CKP` vs `SBM`), dan menu `/settings` + **Pratinjau Contoh Kop PDF**.
> 2. **Menit 3–5:** Pilih **`CKP` (*PT Citra Kurnia Propertindo*)** -> buka `/journals` (19 jurnal riil senilai Rp1.698.339.877,14), demo buat draf pakai `AccountCombobox` + `Alt+B`, lalu klik **Cetak Bukti Jurnal PDF** di detail jurnal.
> 3. **Menit 6–8:** Pindah ke **`SBM` (*PT Sinar Baja Manufaktur*)** -> buka `/worksheet-10`, `/income-statement` (**Standar HPP Manufaktur** & **Matriks 12 Bulan**), serta `/balance-sheet`.
> 4. **Menit 9–11:** Di `SBM`, buka `/fixed-assets` dan `/tax-worksheets` -> tunjukkan perhitungan otomatis dari Omzet Rp1,45 Miliar & Laba Komersial Rp615 Juta -> Koreksi +Rp15 Juta -> Rugi Fiskal Rp100 Juta -> Diskon **Pasal 31E** -> Kredit Pajak Rp47 Juta -> **PPh 29 Kurang Bayar Rp11.300.000**.
> 5. **Menit 12–15:** Ganti bahasa ke **`中文`** -> klik **Lihat & Cetak** Laporan Laba Rugi / Neraca untuk memperlihatkan PDF bilingual/Mandarin bertanda tangan ganda, lalu login singkat sebagai `investor@citrakurnia.co.id` atau `admin@citrakurnia.co.id` untuk menunjukkan isolasi klien (`RLS`).
