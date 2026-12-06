import type { PageGuideContent } from "../types";

export const statementsTaxIdGuides: Record<"/income-statement" | "/balance-sheet" | "/tax-worksheets" | "/periods", PageGuideContent> = {
  "/income-statement": {
    title: "Laporan Laba Rugi & Matriks 12 Bulan",
    cadence: "Bulanan / Tahunan",
    purpose:
      "Menyajikan Laporan Laba Rugi lintas industri (termasuk rincian HPP Manufaktur COGM: Bahan Baku, BTKL, BOP) serta tab Matriks 12 Bulan untuk ekualisasi omzet dan biaya bulanan (PPh 21/23/PPN).",
    roleNotes: {
      supervisor: "Akses penuh Laba Rugi standar, filter per proyek, Matriks 12 Bulan, dan cetak PDF/Excel.",
      staff: "Akses penuh pada PT yang ditugaskan.",
      clientInput: "Dapat melihat dan mengekspor laporan perusahaan sendiri.",
      clientViewer: "Dapat melihat dan mengekspor laporan perusahaan sendiri.",
    },
    steps: [
      { title: "Pilih Mode Standar atau Matriks 12 Bulan", detail: "Tab Standar menampilkan struktur Pendapatan -> HPP -> Laba Kotor -> Beban -> Laba Bersih; Tab Matriks 12 Bulan menampilkan pergerakan Jan s/d Des." },
      { title: "Saring Bulan & Proyek/Kavling", detail: "Pada mode Standar, pilih rentang bulan dan proyek tertentu untuk mengevaluasi profitabilitas per unit/proyek." },
      { title: "Cek Sifat Fiskal & Drill-Down", detail: "Setiap baris menampilkan lencana sifat fiskal akun dan kode akun dapat diklik langsung menuju Buku Besar." },
    ],
    controls: [
      { name: "Tab Standar vs Matriks 12 Bulan", detail: "Toolbar Export otomatis menyesuaikan jenis dokumen PDF/Excel sesuai tab yang sedang aktif." },
      { name: "Tanpa Saldo Awal (Parsial) & Filter Proyek", detail: "Toggle Tanpa Saldo Awal (aktif default) memastikan Laba Rugi hanya menghitung mutasi periode berjalan, tersinkron ke PDF/Excel." },
    ],
    tips: [
      {
        question: "Untuk apa tab Matriks 12 Bulan bagi konsultan pajak?",
        answer: "Memudahkan ekualisasi bulanan antara SPT Masa PPN (omzet), SPT Masa PPh 21 (gaji), dan PPh 23/4(2) terhadap pembukuan setahun penuh.",
      },
    ],
    tour: [
      { target: "pl-export", title: "Export & Pratinjau Cetak Resmi", body: "Cetak Laba Rugi Standar atau Matriks 12 Bulan sesuai tab dan filter proyek yang sedang aktif." },
      { target: "pl-tabs", title: "Beralih Standar & Matriks 12 Bulan", body: "Gunakan Matriks 12 Bulan untuk membandingkan tren bulanan Jan-Des dan ekualisasi pajak." },
      { target: "pl-filters", title: "Filter Rentang Bulan & Proyek", body: "Saring periode bulan tertentu atau pilih proyek/kavling untuk analisa laba rugi per unit." },
      { target: "pl-report", title: "Rincian Akun & Drill-Down", body: "Klik kode akun mana saja untuk langsung memeriksa transaksi penyusunnya di Buku Besar." },
    ],
  },
  "/balance-sheet": {
    title: "Neraca (Laporan Posisi Keuangan)",
    cadence: "Bulanan / Tahunan",
    purpose:
      "Menampilkan posisi Aset, Liabilitas, dan Ekuitas per akhir bulan terpilih secara 2 kolom berdampingan, dengan perhitungan Laba Periode Berjalan (313) dan validasi keseimbangan otomatis.",
    roleNotes: {
      supervisor: "Akses penuh melihat posisi Neraca, drill-down ke Buku Besar, dan cetak PDF/Excel resmi.",
      staff: "Akses penuh pada PT yang ditugaskan.",
      clientInput: "Dapat melihat dan mengekspor Neraca perusahaan sendiri.",
      clientViewer: "Dapat melihat dan mengekspor Neraca perusahaan sendiri.",
    },
    steps: [
      { title: "Pilih Posisi Akhir Bulan", detail: "Pilih bulan (Per Akhir Bulan) di sudut kanan atas untuk melihat posisi Aset, Hutang, dan Modal sampai bulan tersebut." },
      { title: "Verifikasi Status Keseimbangan", detail: "Pastikan banner hijau NERACA SEIMBANG (Selisih Rp 0,00) tampil sebelum menyerahkan laporan ke klien atau menutup periode." },
      { title: "Telusuri Saldo ke Buku Besar", detail: "Klik kode akun di sisi Aset, Liabilitas, maupun Ekuitas untuk memeriksa mutasi pembentuk saldonya." },
    ],
    controls: [
      { name: "Pilihan Per Akhir Bulan", detail: "Menghitung saldo akumulasi sejak Saldo Awal tahun buku hingga akhir bulan terpilih." },
      { name: "Export Neraca PDF / Excel", detail: "Mencetak Neraca 2 kolom berkop PT & KKP beserta blok tanda tangan resmi." },
    ],
    tips: [
      {
        question: "Dari mana angka baris 313 Laba Periode Berjalan berasal?",
        answer: "Dihitung real-time dari total Laba Rugi sejak 1 Januari hingga akhir bulan yang dipilih, sehingga tidak perlu jurnal penutup bulanan manual.",
      },
    ],
    tour: [
      { target: "bs-export", title: "Cetak & Export Neraca", body: "Unduh PDF atau Excel Neraca resmi dalam mode ID, Mandarin, atau Bilingual." },
      { target: "bs-month", title: "Pilih Posisi per Akhir Bulan", body: "Ubah bulan untuk meninjau posisi Aset, Liabilitas, dan Ekuitas per tanggal tutup bulan tersebut." },
      { target: "bs-report", title: "Status Seimbang & 2 Kolom Neraca", body: "Cek banner keseimbangan di atas lalu klik kode akun mana saja untuk drill-down ke Buku Besar." },
    ],
  },
  "/tax-worksheets": {
    title: "Rekonsiliasi Fiskal & PPh Badan (SPT 1771)",
    cadence: "Tahunan / Simulasi Kuartalan",
    purpose:
      "Menghitung koreksi fiskal positif/negatif otomatis dari sifat akun & override baris jurnal, menambah koreksi manual PMK, menghitung kompensasi rugi 5 tahun FIFO, PPh terutang multi-rezim (Pasal 17, 31E, PP 55 0,5%, Final 4(2)), kredit pajak PPh 22/23/24/25, hingga PPh 29/28A dan estimasi angsuran PPh 25 tahun depan.",
    roleNotes: {
      supervisor: "Akses penuh: simpan koreksi manual, sinkron kredit pajak dari Buku Besar, dan kelola rugi fiskal 5 tahun.",
      staff: "Akses penuh perhitungan dan penyimpanan kertas kerja pajak pada PT yang ditugaskan.",
      clientInput: "Halaman khusus konsultan internal dan direktur/viewer.",
      clientViewer: "Mode baca saja kertas kerja pajak dan cetak PDF/Excel.",
    },
    steps: [
      { title: "Periksa Koreksi Otomatis per Akun", detail: "Cek kolom Komersial, Koreksi Positif/Negatif, Fiskal, dan Dasar Koreksi. Klik kode akun untuk memeriksa detail di Buku Besar." },
      { title: "Tambah Koreksi Manual & Kredit Pajak", detail: "Tambahkan baris koreksi manual sesuai PMK (wajib isi keterangan), lalu klik Ambil dari Buku Besar untuk menarik saldo PPh 22/23/25 dibayar dimuka.", audience: "internal" },
      { title: "Kelola Kompensasi Rugi Fiskal 5 Tahun", detail: "Buka tab Kompensasi Rugi Fiskal untuk mencatat rugi fiskal tahun-tahun sebelumnya yang masih berhak dikompensasikan.", audience: "internal" },
      { title: "Simpan & Cetak Kertas Kerja SPT", detail: "Periksa Ringkasan SPT Induk real-time, klik Simpan Kertas Kerja Pajak, lalu cetak PDF/Excel atau lanjut ke Tutup Buku Tahunan di /periods.", audience: "internal" },
    ],
    controls: [
      { name: "Ambil dari Buku Besar (PPh 22/23/25)", detail: "Menarik otomatis mutasi akun pajak dibayar dimuka (TAX_PREPAID) tahun berjalan tanpa perlu ketik manual.", audience: "internal" },
      { name: "Ringkasan SPT Induk Real-Time", detail: "Memperbarui hitungan PKP bulat, tarif 31E/UMKM, PPh 29/28A, dan angsuran PPh 25 tahun depan seketika saat Anda mengetik." },
      { name: "Pintasan Catat Jurnal PPh 29 & Tutup Tahun", detail: "Tautan cepat di pojok kanan atas untuk mencatat jurnal utang PPh 29 atau mengunci snapshot tahunan di Periode.", audience: "internal" },
    ],
    tips: [
      {
        question: "Bagaimana jika omzet PT UMKM PP 55 sudah lewat 3 tahun atau melebihi Rp 4,8 Miliar?",
        answer: "Sistem otomatis mendeteksi masa berlaku UMKM (3 tahun PT / 4 tahun CV) dan batas Rp 4,8 M, menampilkan peringatan, lalu beralih otomatis ke Tarif Umum Pasal 17/31E.",
      },
    ],
    tour: [
      { target: "tw-actions", title: "Export SPT & Pintasan Tindak Lanjut", body: "Cetak kertas kerja rekonsiliasi fiskal, lanjut ke Tutup Buku Tahunan, atau buat jurnal PPh 29." },
      { target: "tw-tabs", title: "Rekonsiliasi vs Kompensasi Rugi 5 Tahun", body: "Pindah ke tab kedua untuk mengelola daftar kerugian fiskal 5 tahun terakhir." },
      { target: "tw-summary", title: "Kartu Ringkasan Rezim & PPh Terutang", body: "Pantau peredaran bruto, penghasilan neto fiskal, PPh terutang, dan status Kurang/Lebih Bayar." },
      { target: "tw-recon-table", title: "Tabel Koreksi Fiskal Otomatis", body: "Lihat perhitungan koreksi per akun beserta dasar hukumnya; klik kode akun untuk audit ke Buku Besar." },
      { target: "tw-manual-form", title: "Koreksi Manual, Kredit Pajak & Simpan", body: "Tambahkan koreksi PMK, sinkronkan kredit PPh 22/23/25 dari Buku Besar, periksa waterfall SPT Induk, lalu Simpan." },
    ],
  },
  "/periods": {
    title: "Periode Pembukuan & Tutup Buku Tahunan",
    cadence: "Bulanan & Akhir Tahun Pajak",
    purpose:
      "Mengunci/membuka periode bulanan agar jurnal tidak berubah setelah pelaporan pajak, serta melakukan Tutup Buku Tahunan yang membekukan snapshot laporan keuangan & pajak beserta kompensasi rugi fiskal.",
    roleNotes: {
      supervisor: "Dapat mengunci/membuka kunci periode bulanan serta menjalankan Tutup Buku Tahunan / Buka Ulang Tahun.",
      staff: "Dapat memantau status terbuka/terkunci tiap bulan dan kesiapan tutup tahun.",
      clientInput: "Dapat melihat bulan mana saja yang sudah dikunci konsultan.",
      clientViewer: "Dapat melihat status periode dan angka snapshot tahunan yang sudah final.",
    },
    steps: [
      { title: "Pastikan Antrean Review Klien Kosong", detail: "Jika muncul peringatan jurnal PendingReview pada panel Tutup Buku Tahunan, klik tautannya untuk menyelesaikan review di /journals." },
      { title: "Kunci Periode Bulanan", detail: "Setelah penyusutan dan laporan bulan berjalan selesai diperiksa, klik Kunci Periode pada bulan tersebut agar jurnal bulan itu terlindungi.", audience: "supervisor" },
      { title: "Jalankan Tutup Buku Tahunan (Snapshot Final)", detail: "Di akhir tahun setelah SPT Badan final, klik Tutup Buku Tahunan. Laporan tahun tersebut akan dibekukan (immutable snapshot) dan rugi fiskal otomatis tercatat untuk 5 tahun depan.", audience: "supervisor" },
    ],
    controls: [
      { name: "Tutup Buku Tahunan / Buka Ulang", detail: "Membekukan seluruh 12 bulan & snapshot laporan, atau membuka ulang bila diperlukan pembetulan SPT.", audience: "supervisor" },
      { name: "Kunci / Buka Kunci Bulanan", detail: "Mengatur status Open/Locked per bulan. Bulan tidak bisa dibuka kunci jika Tutup Buku Tahunan masih terkunci.", audience: "supervisor" },
    ],
    tips: [
      {
        question: "Kenapa tombol Tutup Buku Tahunan tidak bisa diklik?",
        answer: "Sistem memblokir tutup buku tahunan selama masih ada jurnal berstatus PendingReview pada tahun tersebut agar tidak ada transaksi klien yang tertinggal.",
      },
    ],
    tour: [
      { target: "per-annual-card", title: "Panel Tutup Buku Tahunan & Snapshot", body: "Pantau status tahun buku, peringatan jurnal PendingReview, angka laba/pajak beku, dan tombol Tutup/Buka Ulang Tahun." },
      { target: "per-table", title: "Daftar 12 Periode Bulanan", body: "Cek status Terbuka/Dikunci dan waktu kunci setiap bulan; Supervisor dapat mengunci atau membuka kunci di kolom Aksi." },
    ],
  },
};
