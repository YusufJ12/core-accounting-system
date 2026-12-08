import type { PageGuideContent } from "../types";

export const adminIdGuides: Record<"/users" | "/audit-logs" | "/settings", PageGuideContent> = {
  "/users": {
    title: "Manajemen Pengguna & Hak Akses RBAC Per-PT",
    cadence: "Saat Tambah Staf / Klien Baru",
    purpose:
      "Mengelola akun staf internal kantor konsultan pajak (Pemilik/Supervisor/Staf Akuntan) serta akun khusus perusahaan klien (Admin Input Klien / Direktur Viewer) beserta penugasan PT yang diizinkan.",
    roleNotes: {
      supervisor: "Akses penuh membuat pengguna, mengatur penugasan multi-PT, mengubah peran, reset sandi, dan nonaktifkan akun (akun Pemilik KKP hanya bisa diubah oleh Pemilik KKP).",
      staff: "Halaman khusus Supervisor / Pemilik KKP.",
      clientInput: "Halaman khusus Supervisor / Pemilik KKP.",
      clientViewer: "Halaman khusus Supervisor / Pemilik KKP.",
    },
    steps: [
      { title: "Tambah Pengguna Baru", detail: "Klik Tambah Pengguna Baru, pilih kategori Internal Konsultan atau Eksternal Klien, isi username/email/kata sandi (min. 8 karakter), dan pilih bahasa default." },
      { title: "Atur Penugasan Perusahaan (Multi-PT)", detail: "Untuk Staf Akuntan atau Klien, pilih satu atau lebih PT beserta perannya pada tiap PT. Khusus Staf Akuntan internal, tersedia toggle Akses Semua PT (termasuk PT baru) tanpa hak Supervisor." },
      { title: "Edit atau Nonaktifkan Akun", detail: "Gunakan tombol Edit untuk mempromosikan peran, mengganti foto/sandi, atau menonaktifkan akun staf yang sudah resign (sesi JWT langsung dicabut)." },
    ],
    controls: [
      { name: "Pencarian Pengguna", detail: "Cari berdasarkan nama, @username, email, atau kode PT yang ditugaskan." },
      { name: "Pemilih Multi-Perusahaan", detail: "Mendukung pencarian PT, pilih semua PT, serta pengaturan peran berbeda per perusahaan." },
    ],
    tips: [
      {
        question: "Apa bedanya InternalFirm dan ExternalClient?",
        answer: "ExternalClient diisolasi ketat oleh PostgreSQL Row-Level Security sehingga secara teknis database tidak mungkin melihat atau mengakses data PT klien lain.",
      },
    ],
    tour: [
      { target: "usr-add-btn", title: "Tambah Staf atau Akun Klien", body: "Buat akun baru sekaligus menentukan peran RBAC, bahasa default (ID/中文), dan PT yang boleh diakses.", audience: "supervisor" },
      { target: "usr-search", title: "Cari Pengguna & PT", body: "Temukan user berdasarkan nama, username, email, atau kode perusahaan." },
      { target: "usr-table", title: "Tabel Pengguna & Akses PT", body: "Periksa lencana peran, status aktif/nonaktif, daftar PT yang ditugaskan, lalu klik Edit untuk mengubah akses." },
    ],
  },
  "/audit-logs": {
    title: "Jejak Audit Aktivitas Sistem",
    cadence: "Review Berkala / Pemeriksaan Pajak",
    purpose:
      "Menyimpan catatan kronologis permanen (immutable) atas setiap aktivitas login, perubahan jurnal, persetujuan review, kunci periode, aset tetap, pajak, dan master data untuk kebutuhan audit & pemeriksaan pajak.",
    roleNotes: {
      supervisor: "Melihat log aktivitas PT aktif sekaligus log global sistem (profil, user, pengaturan), dilengkapi export PDF/Excel.",
      staff: "Melihat log aktivitas PT aktif yang ditugaskan dan dapat mengekspor PDF/Excel.",
      clientInput: "Halaman khusus internal kantor konsultan pajak.",
      clientViewer: "Halaman khusus internal kantor konsultan pajak.",
    },
    steps: [
      { title: "Saring Periode, Jenis Aksi & Kata Kunci", detail: "Gunakan filter rentang tanggal, dropdown jenis aksi (mis. JOURNAL_REVERSED, PERIOD_LOCKED), dan pencarian pelaku/ringkasan." },
      { title: "Inspeksi Detail Perubahan (Before / After)", detail: "Klik tombol Detail pada baris yang memiliki ikon/tombol JSON untuk melihat rekaman nilai sebelum dan sesudah perubahan." },
      { title: "Export Bukti Audit PDF / Excel", detail: "Gunakan toolbar export di pojok kanan atas untuk mencetak log audit sesuai filter tanggal & aksi yang sedang aktif." },
    ],
    controls: [
      { name: "Filter Rentang Tanggal & Aksi", detail: "Menyaring log di sisi server lengkap dengan paginasi agar tetap cepat meski puluhan ribu baris." },
      { name: "Modal Inspeksi DetailJson", detail: "Menampilkan payload JSON terformat rapi untuk bukti audit perubahan data." },
    ],
    tips: [
      {
        question: "Apakah catatan Jejak Audit bisa dihapus atau diubah?",
        answer: "Tidak. Sesuai standar pemeriksaan pajak dan pengendalian internal KKP, catatan audit bersifat append-only (hanya tambah, tidak dapat dihapus).",
      },
    ],
    tour: [
      { target: "aud-export", title: "Export Jejak Audit Resmi", body: "Unduh laporan jejak audit PDF atau Excel sesuai filter tanggal, aksi, dan kata kunci yang sedang aktif." },
      { target: "aud-filters", title: "Filter Tanggal, Aksi & Pencarian", body: "Saring cepat aktivitas spesifik seperti pembalikan jurnal, buka/kunci periode, atau perubahan master pajak." },
      { target: "aud-table", title: "Tabel Log & Inspeksi JSON", body: "Tinjau waktu, pelaku, asal, aksi, ringkasan, dan buka Detail JSON untuk melihat nilai sebelum/sesudah perubahan." },
    ],
  },
  "/settings": {
    title: "Pengaturan Profil, White-Label & Kop KKP",
    cadence: "Setup Awal / Saat Profil Berubah",
    purpose:
      "Mengubah profil, @username, foto, dan kata sandi akun Anda sendiri, serta (khusus Supervisor) mengatur identitas aplikasi white-label, logo/favicon, batas sesi idle, dan kop surat serta penandatangan resmi laporan PDF/Excel.",
    roleNotes: {
      supervisor: "Akses penuh seluruh 3 tab: Profil Akun, Identitas Aplikasi & Sesi, serta Profil KKP & Dokumen PDF.",
      staff: "Dapat mengubah Profil, @username, foto, bahasa default, dan Kata Sandi akun sendiri (tab aplikasi/KKP khusus Supervisor).",
      clientInput: "Dapat mengubah Profil, @username, foto, bahasa default, dan Kata Sandi akun sendiri.",
      clientViewer: "Dapat mengubah Profil, @username, foto, bahasa default, dan Kata Sandi akun sendiri.",
    },
    steps: [
      { title: "Perbarui Profil & Kata Sandi", detail: "Pada tab pertama, ubah nama lengkap, @username, email, bahasa default, unggah foto profil, atau ganti kata sandi (otomatis mencabut sesi lama di perangkat lain)." },
      { title: "Atur Identitas Aplikasi & Logo", detail: "Pada tab kedua, ubah nama aplikasi ID/中文, unggah Logo Utama & Favicon browser, atur batas tahun buku, pengumuman workspace, dan timeout sesi idle.", audience: "supervisor" },
      { title: "Lengkapi Kop KKP & Pratinjau PDF", detail: "Pada tab ketiga, isi nama KKP, nomor izin praktik, NPWP, alamat, dan penandatangan default, lalu klik Pratinjau Contoh Kop PDF untuk mengecek hasil cetakan.", audience: "supervisor" },
    ],
    controls: [
      { name: "3 Tab Pengaturan", detail: "Navigasi mendukung keyboard ArrowLeft/ArrowRight/Home/End dan tersinkron dengan URL (?tab=)." },
      { name: "Pratinjau Contoh Kop PDF", detail: "Menampilkan dokumen contoh QuestPDF lengkap dengan logo aplikasi, kop KKP, alamat, dan blok tanda tangan ganda.", audience: "internal" },
    ],
    tips: [
      {
        question: "Apa yang terjadi setelah saya mengganti kata sandi?",
        answer: "Versi token JWT Anda langsung dirotasi di database sehingga sesi lama di browser/perangkat lain otomatis keluar demi keamanan, sementara sesi Anda saat ini tetap aktif.",
      },
    ],
    tour: [
      { target: "set-tabs", title: "Tab Pengaturan Profil & Sistem", body: "Beralih antara Profil & Sandi Pribadi, Identitas White-Label & Sesi, serta Profil KKP & Kop Dokumen." },
      { target: "set-panels", title: "Formulir Pengaturan Aktif", body: "Perbarui data lalu klik Simpan; khusus tab Profil KKP tersedia tombol pratinjau contoh kop & tanda tangan PDF." },
    ],
  },
};
