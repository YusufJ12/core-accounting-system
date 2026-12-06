import type { PageGuideContent } from "../types";

export const assetsReportsIdGuides: Record<"/fixed-assets" | "/inventory-closings" | "/general-ledger" | "/worksheet-10", PageGuideContent> = {
  "/fixed-assets": {
    title: "Aset Tetap & Penyusutan Fiskal",
    cadence: "Bulanan (Tutup Bulan) / Saat Beli & Jual Aset",
    purpose:
      "Mengelola daftar aset tetap berwujud/tak berwujud (termasuk aset migrasi yang sudah punya akumulasi awal), menjalankan jurnal penyusutan bulanan otomatis sesuai UU HPP, serta mencatat pelepasan/penjualan aset.",
    roleNotes: {
      supervisor: "Akses penuh: tambah/edit/hapus aset, jalankan & batalkan penyusutan bulanan, lepas aset & batalkan pelepasan.",
      staff: "Akses penuh pengelolaan aset tetap pada PT yang ditugaskan.",
      clientInput: "Halaman khusus konsultan internal dan direktur/viewer.",
      clientViewer: "Mode baca saja daftar aset tetap, riwayat penyusutan, dan cetak PDF/Excel.",
    },
    steps: [
      { title: "Daftarkan Aset Tetap", detail: "Klik Tambah Aset Tetap, pilih kelompok penyusutan UU HPP, metode (Garis Lurus / Saldo Menurun), alokasi biaya (Kantor vs BOP Pabrik), dan akun terkait. Isi Akumulasi Awal jika aset migrasi.", audience: "internal" },
      { title: "Jalankan Penyusutan Bulanan", detail: "Pilih bulan penyusutan lalu klik Jalankan Penyusutan. Sistem membuat jurnal otomatis (DEP-...) secara kronologis.", audience: "internal" },
      { title: "Periksa Riwayat atau Pelepasan Aset", detail: "Klik baris aset untuk membuka histori penyusutan, klik nomor jurnal untuk melihat bukti jurnal, atau gunakan Lepas Aset / Batalkan Pelepasan bila aset dijual.", audience: "internal" },
    ],
    controls: [
      { name: "Jalankan / Batalkan Penyusutan Bulan Ini", detail: "Menghitung penyusutan seluruh aset aktif bulan terpilih atau membatalkan bulan terakhir secara kronologis.", audience: "internal" },
      { name: "Filter Pencarian & Status", detail: "Saring aset berdasarkan kode/nama atau status Aktif vs Dilepas." },
      { name: "Export PDF / Excel Aset", detail: "Mencetak daftar aset tetap beserta rumus total khusus aset Aktif." },
    ],
    tips: [
      {
        question: "Kenapa tanggal penyusutan harus berurutan bulan demi bulan?",
        answer: "Untuk menjaga keakuratan nilai buku dan mencegah penyusutan melompat/ganda, sistem memvalidasi urutan kronologis saat menjalankan maupun membatalkan penyusutan.",
      },
      {
        question: "Kenapa Nilai Sisa tidak mengurangi dasar penyusutan fiskal?",
        answer: "Sesuai Pasal 11 UU PPh, penyusutan fiskal Indonesia tidak mengenal nilai residu; kolom Nilai Sisa disediakan sebagai catatan nilai sisa komersial.",
      },
    ],
    tour: [
      { target: "fa-actions", title: "Export, Grup Penyusutan & Tambah Aset", body: "Cetak register aset tetap, lompat ke master kelompok penyusutan, atau daftarkan aset tetap baru." },
      { target: "fa-summary", title: "Ringkasan Nilai Aset Aktif", body: "Menampilkan total harga perolehan, akumulasi penyusutan, dan nilai buku bersih (NBV) seluruh aset berstatus Aktif." },
      { target: "fa-run-dep", title: "Mesin Penyusutan Bulanan Otomatis", body: "Pilih bulan lalu jalankan penyusutan untuk menerbitkan jurnal otomatis, atau batalkan bulan terakhir jika perlu koreksi.", audience: "internal" },
      { target: "fa-list", title: "Daftar Kartu Aset & Riwayat", body: "Klik baris aset untuk membuka detail akun, riwayat jurnal penyusutan, tombol Edit, atau Pelepasan Aset." },
    ],
  },
  "/inventory-closings": {
    title: "Penyesuaian Persediaan Akhir (COGM / HPP)",
    cadence: "Akhir Bulan (Dagang & Manufaktur)",
    purpose:
      "Mencatat hasil stock opname akhir bulan untuk akun persediaan bahan baku/barang dagangan agar sistem otomatis menghitung selisih terhadap saldo buku dan memposting jurnal penyesuaian HPP.",
    roleNotes: {
      supervisor: "Akses penuh: catat stock opname baru, ubah nilai fisik/catatan, dan hapus penyesuaian terakhir.",
      staff: "Akses penuh penyesuaian persediaan pada PT yang ditugaskan.",
      clientInput: "Halaman khusus konsultan internal.",
      clientViewer: "Halaman khusus konsultan internal.",
    },
    steps: [
      { title: "Pilih Bulan & Akun Persediaan", detail: "Pilih bulan opname, akun persediaan (mis. 114-1 Bahan Baku), serta akun lawan HPP/Pemakaian (mis. 510)." },
      { title: "Masukkan Nilai Fisik Akhir & Catatan", detail: "Ketik nilai hasil opname fisik. Sistem langsung menampilkan saldo buku berjalan dan estimasi nominal jurnal penyesuaian." },
      { title: "Posting & Verifikasi Jurnal Otomatis", detail: "Klik Simpan & Posting. Klik nomor jurnal (INV-...) pada tabel riwayat untuk memeriksa debit/kredit penyesuaian yang terbentuk." },
    ],
    controls: [
      { name: "Estimasi Penyesuaian Live", detail: "Menghitung otomatis Nilai Akhir Fisik dikurangi Saldo Buku saat ini sebelum Anda memposting." },
      { name: "Edit / Hapus Riwayat Terakhir", detail: "Perbarui nilai opname atau batalkan penyesuaian terbaru (wajib berurutan kronologis dari bulan paling akhir)." },
    ],
    tips: [
      {
        question: "Kenapa riwayat bulan Januari tidak bisa dihapus jika bulan Februari sudah ditutup persediaannya?",
        answer: "Karena saldo buku Februari bergantung pada jurnal penyesuaian Januari. Hapus atau ubah secara berurutan dari bulan terbaru terlebih dahulu.",
      },
    ],
    tour: [
      { target: "ic-form", title: "Form Stock Opname & Estimasi HPP", body: "Pilih bulan, akun persediaan, akun HPP lawan, dan masukkan nilai fisik akhir untuk melihat estimasi penyesuaian otomatis." },
      { target: "ic-history", title: "Riwayat Penyesuaian & Quick-View Jurnal", body: "Klik nomor jurnal untuk memeriksa bukti penyesuaian, atau gunakan tombol Edit/Hapus pada entri kronologis terbaru." },
    ],
  },
  "/general-ledger": {
    title: "Buku Besar (General Ledger)",
    cadence: "Harian / Bulanan / Pemeriksaan Pajak",
    purpose:
      "Menampilkan mutasi kronologis per akun beserta saldo awal, total Debit/Kredit, dan saldo berjalan (running balance) dengan akses langsung ke bukti jurnal asli.",
    roleNotes: {
      supervisor: "Akses penuh filter lintas bulan, akun, proyek, drill-down jurnal, serta cetak PDF/Excel.",
      staff: "Akses penuh pada PT yang ditugaskan.",
      clientInput: "Dapat melihat Buku Besar perusahaan sendiri dan mengekspor PDF/Excel.",
      clientViewer: "Dapat melihat Buku Besar perusahaan sendiri dan mengekspor PDF/Excel.",
    },
    steps: [
      { title: "Atur Rentang Bulan, Akun & Proyek", detail: "Pilih bulan awal hingga bulan akhir, pilih satu akun spesifik (atau Semua Akun), dan filter proyek bila perlu." },
      { title: "Buka / Tutup Rincian Akun", detail: "Gunakan tombol Buka Semua / Tutup Semua atau klik kartu akun untuk melihat daftar mutasi." },
      { title: "Telusuri ke Bukti Jurnal", detail: "Klik nomor jurnal di dalam baris mutasi untuk membuka JournalDetailDialog beserta tombol cetak Bukti Jurnal PDF." },
    ],
    controls: [
      { name: "Filter Akun & Proyek", detail: "Mendukung tautan URL drill-down otomatis dari CoA, Neraca Lajur, Laba Rugi, Neraca, dan Rekonsiliasi Pajak." },
      { name: "Buka Semua / Tutup Semua", detail: "Membuka atau melipat seluruh kartu akun secara instan untuk memudahkan review." },
      { name: "Export PDF / Excel & Cetak Akun Terpisah", detail: "PDF Buku Besar otomatis memisahkan halaman per akun; klik Cetak Akun di kartu akun untuk mencetak satu akun tertentu." },
    ],
    tips: [
      {
        question: "Kenapa jurnal Draft atau PendingReview tidak muncul di Buku Besar?",
        answer: "Hanya jurnal berstatus Posted yang masuk ke Buku Besar dan laporan keuangan agar angka pelaporan selalu valid.",
      },
    ],
    tour: [
      { target: "gl-export", title: "Cetak & Export Buku Besar", body: "Unduh PDF Mandarin/Indonesia, Excel berformula, atau pratinjau cetak resmi sesuai filter aktif." },
      { target: "gl-filters", title: "Filter Periode, Akun & Proyek", body: "Saring rentang bulan, cari akun spesifik, filter proyek, atau klik Buka/Tutup Semua." },
      { target: "gl-region", title: "Kartu Mutasi & Drill-Down Jurnal", body: "Klik baris akun untuk melihat saldo berjalan, lalu klik nomor jurnal untuk membuka bukti transaksi asalnya." },
    ],
  },
  "/worksheet-10": {
    title: "Neraca Lajur 10 Kolom (Worksheet)",
    cadence: "Bulanan / Tahunan",
    purpose:
      "Menyajikan kertas kerja konsultan pajak 10 kolom standar (Saldo Awal, Mutasi, Saldo Akhir, Laba Rugi, Neraca) dengan baris penyeimbang Laba/(Rugi) otomatis dan total akhir seimbang.",
    roleNotes: {
      supervisor: "Akses penuh melihat, drill-down ke Buku Besar, dan mengekspor PDF/Excel 10 kolom.",
      staff: "Akses penuh pada PT yang ditugaskan.",
      clientInput: "Dapat melihat dan mengekspor Neraca Lajur perusahaan sendiri.",
      clientViewer: "Dapat melihat dan mengekspor Neraca Lajur perusahaan sendiri.",
    },
    steps: [
      { title: "Pilih Rentang Bulan", detail: "Tentukan bulan awal dan bulan akhir untuk melihat posisi Neraca Lajur kumulatif periode tersebut." },
      { title: "Sembunyikan Akun Nol", detail: "Centang Sembunyikan Baris Nol agar tabel fokus hanya pada akun yang memiliki saldo atau mutasi." },
      { title: "Drill-Down & Export Kertas Kerja", detail: "Klik kode akun mana saja untuk langsung memeriksa mutasinya di Buku Besar, atau cetak PDF/Excel (ikut opsi Sembunyikan Baris Nol)." },
    ],
    controls: [
      { name: "Sembunyikan Baris Nol", detail: "Menyaring akun tanpa saldo/mutasi di layar sekaligus tersinkron ke file export PDF/Excel." },
      { name: "Lencana Snapshot Final", detail: "Muncul otomatis jika tahun buku sudah ditutup permanen (data dibaca dari snapshot beku)." },
    ],
    tips: [
      {
        question: "Apakah akun yang sudah dinonaktifkan tapi punya saldo historis tetap tampil?",
        answer: "Ya. Mesin laporan tetap menyertakan akun nonaktif yang memiliki saldo historis agar total Neraca Lajur selalu seimbang.",
      },
    ],
    tour: [
      { target: "ws10-export", title: "Export PDF/Excel 10 Kolom", body: "Unduh Neraca Lajur resmi dengan formula Excel lengkap dan header ID/中文/Bilingual." },
      { target: "ws10-filters", title: "Rentang Bulan & Filter Baris Nol", body: "Sesuaikan periode laporan dan centang Sembunyikan Baris Nol agar tampilan lebih ringkas." },
      { target: "ws10-table", title: "Tabel 10 Kolom & Baris Penyeimbang", body: "Klik kode akun untuk membuka Buku Besar; periksa baris Subtotal, Laba/(Rugi), dan Total Akhir Seimbang di bagian bawah." },
    ],
  },
};
