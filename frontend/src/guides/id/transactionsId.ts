import type { PageGuideContent } from "../types";

export const transactionsIdGuides: Record<"/opening-balances" | "/worksheets" | "/journals" | "/imports", PageGuideContent> = {
  "/opening-balances": {
    title: "Saldo Awal & Rollover Antar Tahun",
    cadence: "Awal Tahun Buku / Migrasi Klien",
    purpose:
      "Mencatat saldo awal Neraca perusahaan saat mulai menggunakan sistem serta meninjau rollover otomatis saldo akhir tahun sebelumnya ke tahun buku berikutnya.",
    roleNotes: {
      supervisor: "Dapat menyimpan draft, memposting, mengubah, dan mengimpor Excel saldo awal.",
      staff: "Dapat menyusun draft, impor Excel, dan memposting saldo awal pada PT yang ditugaskan.",
      clientInput: "Dapat mengisi draft maupun memperbarui saldo awal secara fleksibel kapan saja selama periode tahun buku masih terbuka.",
      clientViewer: "Mode baca saja saldo awal dan pratinjau rollover.",
    },
    steps: [
      { title: "Isi atau Impor Saldo Awal", detail: "Masukkan nominal Debit/Kredit pada akun Neraca (gunakan tombol Terisi Saja atau cari akun cepat), atau klik Impor Excel." },
      { title: "Seimbangkan Total Debit & Kredit", detail: "Pastikan selisih 0,00. Gunakan tombol Isi Selisih ke Ekuitas jika ingin menyeimbangkan otomatis ke Laba Ditahan/Modal." },
      { title: "Simpan Draft atau Posting", detail: "Simpan sebagai Draft bila data belum final, atau klik Simpan & Posting agar saldo langsung masuk ke Buku Besar dan Neraca." },
      { title: "Cek Tab Pratinjau Rollover", detail: "Gunakan tab Rollover untuk memverifikasi proyeksi saldo awal tahun buku berikutnya termasuk pemindahan Laba Periode Berjalan ke Laba Ditahan." },
    ],
    controls: [
      { name: "Simpan Draft vs Posting", detail: "Draft tidak mengubah laporan keuangan; Posting membentuk jurnal OpeningBalance resmi." },
      { name: "Isi Selisih ke Ekuitas", detail: "Mengisi sisa ketidakseimbangan Debit/Kredit otomatis ke akun Laba Ditahan (312) atau Modal." },
      { name: "Link Nomor Jurnal (OB-...)", detail: "Klik nomor jurnal saldo awal untuk melihat detail bukti jurnal dan pratinjau PDF." },
    ],
    tips: [
      {
        question: "Kenapa saldo Bank atau Deposito saya minus di Neraca?",
        answer: "Umumnya karena transaksi tarik tunai atau pencairan deposito sudah dijurnal, tetapi Saldo Awal kas/bank/deposito per 1 Januari belum diinput di halaman ini.",
      },
    ],
    tour: [
      { target: "ob-actions", title: "Export & Impor Excel Saldo Awal", body: "Cetak dokumen resmi saldo awal atau unggah saldo awal massal menggunakan template Excel khusus PT ini." },
      { target: "ob-tabs", title: "Input Saldo Awal & Rollover", body: "Pindah ke tab Pratinjau Rollover untuk melihat estafet saldo Neraca ke tahun buku berikutnya." },
      { target: "ob-grid", title: "Grid Saldo Awal & Ringkasan Seimbang", body: "Cari akun, filter baris terisi saja, cek selisih di panel ringkasan, lalu Simpan Draft atau Posting." },
    ],
  },
  "/worksheets": {
    title: "Kertas Kerja Kas & Bank Gaya Excel",
    cadence: "Harian / Mingguan",
    purpose:
      "Mempercepat input mutasi kas dan rekening koran bank dalam format kolom ala Excel klien, mendukung copy-paste langsung dari Excel termasuk sel multi-baris (Alt+Enter), lalu mengubahnya otomatis menjadi jurnal seimbang.",
    roleNotes: {
      supervisor: "Dapat mengelola template kolom kertas kerja, menginput data, dan memposting langsung menjadi jurnal Posted.",
      staff: "Dapat mengelola template kolom dan memposting kertas kerja pada PT yang ditugaskan.",
      clientInput: "Dapat mengisi dan menyalin data Excel ke template kertas kerja; hasil submit otomatis masuk antrean PendingReview bila PT mewajibkan review.",
      clientViewer: "Tidak memiliki akses input kertas kerja.",
    },
    steps: [
      { title: "Pilih Template Rekening / Kas", detail: "Pilih template sesuai rekening koran atau buku kas (mis. Mandiri 8888, Mandiri IPL, atau Kas Biaya)." },
      { title: "Ketik atau Paste Blok dari Excel", detail: "Klik Paste Blok dari Excel untuk menempelkan banyak baris sekaligus. Format sel Alt+Enter, baris TANGGAL/TOTAL, dan kolom margin A kosong ditangani otomatis." },
      { title: "Pilih Mode Rekap (Summary) atau Per Baris (PerRow)", detail: "Summary menggabungkan seluruh baris menjadi 1 jurnal rekap; PerRow membuat 1 jurnal untuk setiap baris tanggal transaksi." },
      { title: "Submit Menjadi Jurnal", detail: "Klik Submit Kertas Kerja lalu klik tautan Lihat Jurnal untuk meninjau jurnal yang baru terbentuk." },
    ],
    controls: [
      { name: "Kelola Template / Template Baru", detail: "Atur akun utama (Kas/Bank) serta daftar kolom akun lawan beserta arah Masuk (Inflow) atau Keluar (Outflow).", audience: "internal" },
      { name: "Paste Blok dari Excel", detail: "Parser TSV RFC-4180 mendukung sel multi-baris Alt+Enter dan menampilkan jumlah baris valid sebelum diterapkan." },
      { name: "Mode Summary vs PerRow", detail: "Summary cocok untuk rekap bulanan ringkas; PerRow cocok bila ingin tanggal dan uraian tiap nota tersimpan rinci di Buku Besar." },
    ],
    tips: [
      {
        question: "Apakah aman copy-paste nota belanja yang punya banyak baris (Alt+Enter) dari Excel?",
        answer: "Ya. Sistem otomatis menjaga baris tetap utuh, menggabungkan baris teks dengan pemisah ' | ', dan memotong aman sesuai batas kolom database.",
      },
    ],
    tour: [
      { target: "ws-template-bar", title: "Pilih & Kelola Template", body: "Pilih template buku kas/bank yang sesuai, atau buat/ubah kolom akun lawan pada template perusahaan ini." },
      { target: "ws-paste-btn", title: "Paste Blok Excel (Dukung Alt+Enter)", body: "Salin blok transaksi langsung dari Excel klien dan tempel di sini tanpa perlu mengetik ulang baris demi baris." },
      { target: "ws-grid", title: "Grid Kertas Kerja Multi-Kolom", body: "Masukkan atau periksa tanggal, referensi, keterangan, proyek, dan nominal pada kolom akun lawan." },
      { target: "ws-submit-bar", title: "Mode Grouping & Submit Jurnal", body: "Pilih mode Summary (1 jurnal rekap) atau PerRow (per baris), lalu klik Submit untuk menerbitkan jurnal seimbang." },
    ],
  },
  "/journals": {
    title: "Jurnal Umum & Review Antrean Klien",
    cadence: "Harian",
    purpose:
      "Mencatat jurnal umum double-entry, meninjau dan menyetujui (Approve/Reject) jurnal kiriman admin klien, membuat jurnal pembalik (Reverse), serta mencetak Bukti Jurnal resmi.",
    roleNotes: {
      supervisor: "Akses penuh: buat, edit, hapus, Approve/Reject review klien, Reverse jurnal Posted, dan atur Override Fiskal per baris.",
      staff: "Akses penuh operasional jurnal pada PT yang ditugaskan termasuk review dan Reverse.",
      clientInput: "Dapat membuat draft/submit jurnal (tanpa kolom catatan internal/Override Fiskal) dan menghapus draft/rejected miliknya sendiri.",
      clientViewer: "Mode baca saja daftar jurnal, detail, dan cetak Bukti Jurnal PDF.",
    },
    steps: [
      { title: "Saring & Pantau Antrean Review", detail: "Klik kartu KPI Menunggu Review Klien untuk memfilter jurnal yang butuh persetujuan, atau gunakan filter bulan/sumber/pencarian." },
      { title: "Buat Jurnal Umum Baru", detail: "Klik Jurnal Baru, pilih akun dengan AccountCombobox (ketik kode/nama), isi nominal Debit/Kredit hingga selisih 0,00, lalu simpan Draft atau Posting." },
      { title: "Periksa Detail, Approve/Reject, atau Balik Jurnal", detail: "Klik nomor jurnal untuk membuka dialog detail: setujui/tolak antrean klien, cetak Bukti Jurnal PDF, atau buat Jurnal Pembalik (REV-...) jika perlu koreksi jurnal Posted." },
    ],
    controls: [
      { name: "Simpan Draft di Modal Jurnal", detail: "Menyimpan draft tanpa memposting ke laporan keuangan.", shortcut: "Ctrl + S" },
      { name: "Posting Jurnal di Modal Jurnal", detail: "Memvalidasi keseimbangan Debit = Kredit lalu memposting/mengirim review.", shortcut: "Ctrl + Enter" },
      { name: "Tambah Baris / Auto-Balance", detail: "Tambah baris jurnal baru atau isi otomatis nominal penyeimbang pada baris terakhir.", shortcut: "Alt+N / Alt+B" },
      { name: "Override Fiskal & Tampilkan Catatan", detail: "Khusus internal KKP: atur sifat koreksi fiskal per baris dan pilih tampil/tidaknya catatan uraian baris saat cetak PDF/Excel.", audience: "internal" },
    ],
    tips: [
      {
        question: "Kenapa jurnal Penyusutan, Persediaan, atau Saldo Awal tidak bisa diedit di sini?",
        answer: "Jurnal otomatis sistem dilindungi agar konsisten dengan sub-modulnya. Lakukan perubahan/pembatalan dari menu asalnya (Aset Tetap, Persediaan, atau Saldo Awal).",
      },
      {
        question: "Bagaimana mengoreksi jurnal Posted tanpa menghapus jejak audit?",
        answer: "Buka detail jurnal Posted lalu klik Balik Jurnal (Reverse). Sistem membuat jurnal pembalik REV-YYYYMM-xxxx secara atomik.",
        audience: "internal",
      },
    ],
    tour: [
      { target: "jv-actions", title: "Export & Buat Jurnal Baru", body: "Cetak Daftar Jurnal PDF/Excel sesuai filter layar atau buka formulir Buat Jurnal Baru." },
      { target: "jv-kpi-cards", title: "Kartu Ringkasan & Antrean Review", body: "Klik kartu Antrean Review Klien untuk langsung menyaring jurnal PendingReview yang menunggu persetujuan." },
      { target: "jv-filters", title: "Filter Periode, Status & Sumber", body: "Saring berdasarkan bulan, status (Posted/Draft/PendingReview), sumber jurnal, atau kata kunci pencarian." },
      { target: "jv-table", title: "Daftar Jurnal & Aksi Cepat", body: "Klik nomor jurnal untuk melihat detail, mencetak Bukti Jurnal resmi (PDF), Approve/Reject, atau Reverse." },
    ],
  },
  "/imports": {
    title: "Import Massal Jurnal (Excel / CSV)",
    cadence: "Mingguan / Bulanan",
    purpose:
      "Mengunggah ratusan hingga ribuan baris transaksi dari Excel (.xlsx) atau CSV secara non-blocking di latar belakang dengan validasi akun, keseimbangan jurnal, dan pelaporan error per baris.",
    roleNotes: {
      supervisor: "Dapat mengunduh template, mengunggah file import, memantau progres, dan menghapus riwayat job selesai/gagal.",
      staff: "Akses penuh import massal pada PT yang ditugaskan.",
      clientInput: "Dapat mengunggah file import (hasil jurnal mengikuti aturan review perusahaan).",
      clientViewer: "Tidak memiliki akses halaman import.",
    },
    steps: [
      { title: "Unduh Template Kontekstual PT Aktif", detail: "Klik Unduh Template XLSX atau CSV. Template otomatis memakai kode akun nyata PT aktif beserta Sheet Referensi Akun & Proyek." },
      { title: "Lengkapi Data Transaksi", detail: "Isi baris jurnal sesuai format template. Kolom KodeProyek bersifat opsional (boleh dikosongkan), dan pastikan setiap kelompok No. Referensi memiliki total Debit = Kredit." },
      { title: "Unggah & Pantau Progres", detail: "Pilih file lalu klik Mulai Import. Progres berjalan otomatis di latar belakang; jika ada baris bermasalah, klik Lihat Semua Error untuk memperbaikinya." },
    ],
    controls: [
      { name: "Unduh Template XLSX / CSV", detail: "Menghasilkan template resmi sesuai bahasa header aktif (ID/中文) dan kode akun nyata perusahaan." },
      { name: "Buka Jurnal Hasil Import", detail: "Langsung melompat ke Daftar Jurnal dengan filter sumber BulkImport." },
      { name: "Hapus Riwayat Job", detail: "Menghapus catatan riwayat upload yang sudah selesai/gagal (tidak menghapus jurnal yang sudah berhasil dibuat)." },
    ],
    tips: [
      {
        question: "Apa batas ukuran dan jumlah baris file import?",
        answer: "Maksimal 5 MB dan 10.000 baris per file. File Excel terproteksi ZIP-bomb dan file CSV wajib bebas karakter biner.",
      },
    ],
    tour: [
      { target: "imp-templates", title: "Template Dinamis & Tautan Jurnal", body: "Selalu unduh template dari sini karena sudah memuat contoh kode akun asli dan sheet referensi PT aktif." },
      { target: "imp-upload-form", title: "Unggah File Excel / CSV", body: "Pilih file .xlsx, .csv, atau .tsv lalu klik Mulai Import untuk diproses di latar belakang." },
      { target: "imp-jobs-table", title: "Riwayat & Laporan Error per Baris", body: "Pantau progres real-time, jumlah jurnal yang terbentuk, serta rincian baris error bila ada data tidak valid." },
    ],
  },
};
