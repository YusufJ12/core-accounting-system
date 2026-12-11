import type { PageGuideContent } from "../types";

export const coreMastersIdGuides: Record<"/" | "/tax-masters" | "/coa" | "/projects", PageGuideContent> = {
  "/": {
    title: "Ringkasan Perusahaan & Monitoring KKP",
    clientTitle: "Profil Entitas Perusahaan Anda",
    cadence: "Harian / Awal Sesi",
    purpose:
      "Pusat kontrol untuk memilih PT/CV klien yang sedang dikerjakan, mendaftarkan entitas klien baru, serta memantau status kesiapan pembukuan dan antrean review di seluruh klien.",
    clientPurpose:
      "Menampilkan identitas resmi perusahaan Anda (NPWP, jenis usaha, rezim pajak, jumlah periode terbuka/dikunci) serta hak akses akun Anda pada entitas ini.",
    roleNotes: {
      supervisor: "Akses penuh lintas seluruh PT: tambah/edit/arsipkan PT, lihat PT nonaktif, dan pantau KPI Monitoring KKP.",
      staff: "Menampilkan perusahaan yang ditugaskan kepada Anda beserta tab Monitoring KKP untuk antrean review.",
      clientInput: "Terkunci khusus pada kartu profil perusahaan Anda sendiri tanpa akses ke klien lain.",
      clientViewer: "Terkunci khusus pada kartu profil perusahaan Anda (baca saja).",
    },
    steps: [
      {
        title: "Pilih PT/CV Aktif",
        detail: "Klik tombol Pilih pada baris perusahaan (atau gunakan Company Switcher di header) sebelum masuk ke menu pembukuan.",
        audience: "internal",
      },
      {
        title: "Pantau Antrean Review & Kesehatan Buku",
        detail: "Buka tab Monitoring KKP untuk melihat PT yang masih punya jurnal PendingReview, belum punya CoA, atau ringkasan omzet/laba berjalan.",
        audience: "internal",
      },
      {
        title: "Tambah atau Edit Identitas PT",
        detail: "Gunakan Tambah PT/CV Baru atau Ubah untuk mengatur NPWP, jenis usaha, rezim pajak (Pasal 17 / UMKM PP 55 / Final 4(2)), serta penandatangan laporan PDF.",
        audience: "supervisor",
      },
      {
        title: "Cek Ringkasan Status Perusahaan Anda",
        detail: "Periksa NPWP, skema pajak, jumlah periode terbuka/dikunci, serta hak akses akun Anda pada kartu profil entitas.",
        audience: "client",
      },
    ],
    controls: [
      { name: "Tab Daftar Perusahaan / Monitoring KKP", detail: "Berpindah antara direktori konfigurasi PT dan papan skor kesehatan pembukuan lintas klien.", audience: "internal" },
      { name: "Tampilkan PT Nonaktif", detail: "Menampilkan perusahaan yang diarsipkan agar dapat direaktivasi sewaktu-waktu.", audience: "supervisor" },
      { name: "Kolom Sortir Monitoring KKP", detail: "Klik judul kolom (Kode, Nama, Jurnal, Pendapatan, Laba) untuk mengurutkan naik/turun.", audience: "internal" },
    ],
    tips: [
      {
        question: "Kenapa banner Persiapan PT Baru muncul di atas tabel?",
        answer: "Banner muncul otomatis ketika PT aktif belum menyelesaikan 3 langkah dasar: Daftar Akun (CoA), Saldo Awal, dan minimal 1 Jurnal Posted.",
        audience: "internal",
      },
      {
        question: "Bagaimana cara langsung meninjau jurnal kiriman admin klien?",
        answer: "Buka tab Monitoring KKP lalu klik tombol Review pada baris PT yang memiliki angka Menunggu Review > 0.",
        audience: "internal",
      },
    ],
    tour: [
      { target: "home-add-company", title: "Tambah PT / CV Baru", body: "Supervisor dapat mendaftarkan entitas klien baru lengkap dengan rezim pajak dan penandatangan PDF di sini.", audience: "supervisor" },
      { target: "home-tabs", title: "Beralih Daftar PT & Monitoring KKP", body: "Gunakan tab ini untuk berpindah antara pengelolaan data PT dan papan pantau antrean review lintas klien.", audience: "internal" },
      { target: "home-companies-table|home-monitor-panel", title: "Tabel Kertas Kerja Perusahaan", body: "Klik Pilih untuk mengganti konteks perusahaan aktif, atau Edit untuk memperbarui NPWP, rezim pajak, dan status aktif.", audience: "internal" },
      { target: "home-client-card", title: "Profil Entitas Anda", body: "Kartu ini menampilkan identitas resmi, skema pajak, status periode buku, dan peran akses Anda pada perusahaan ini.", audience: "client" },
    ],
  },
  "/tax-masters": {
    title: "Master Regulasi Pajak & Standar Akun",
    cadence: "Tahunan / Saat Regulasi Berubah",
    purpose:
      "Mengelola aturan pajak global berbasis tanggal berlaku (effective-dated), kelompok penyusutan fiskal UU HPP, tipe akun lintas industri, dan mapping baris SPT Badan.",
    roleNotes: {
      supervisor: "Dapat menambah, mengubah, dan menghapus (aman) versi regulasi pajak, grup penyusutan, tipe akun, serta mapping SPT.",
      staff: "Mode baca saja untuk mengecek tarif berlaku dan kelompok penyusutan saat pembukuan.",
      clientInput: "Halaman khusus internal kantor konsultan pajak.",
      clientViewer: "Halaman khusus internal kantor konsultan pajak.",
    },
    steps: [
      { title: "Pilih Tab Master", detail: "Gunakan 4 tab: Regulasi Pajak Ber-Versi, Penyusutan Fiskal, Tipe Akun Lintas Industri, dan Mapping Baris SPT." },
      { title: "Simulasi Aturan per Tanggal", detail: "Pada tab Regulasi Pajak, isi tanggal simulasi untuk mengecek tarif mana yang aktif pada tahun pajak tertentu." },
      { title: "Tambah Versi Baru Tanpa Merusak Histori", detail: "Saat UU/PMK berubah, tambahkan versi baru dengan tanggal berlaku baru; versi lama otomatis ditutup agar laporan tahun lalu tetap akurat.", audience: "supervisor" },
    ],
    controls: [
      { name: "Simulasi Aturan Efektif per Tanggal", detail: "Menyaring daftar regulasi berdasarkan tanggal berlaku untuk verifikasi tahun pajak lama maupun baru." },
      { name: "Tambah Versi / Edit / Hapus", detail: "Supervisor dapat memperbarui master global; item standar inti yang masih dipakai otomatis dilindungi dari penghapusan.", audience: "supervisor" },
    ],
    tips: [
      {
        question: "Kenapa kelompok Bangunan tidak menyediakan tarif Saldo Menurun?",
        answer: "Sesuai Pasal 11 UU PPh, bangunan (permanen maupun non-permanen) hanya boleh disusutkan menggunakan metode Garis Lurus.",
      },
    ],
    tour: [
      { target: "tm-tabs", title: "4 Tab Master Global", body: "Kelola tarif pajak ber-versi tanggal, kelompok penyusutan UU HPP, tipe akun, dan mapping SPT dalam satu halaman." },
      { target: "tm-add-btn", title: "Tambah Master Baru", body: "Klik untuk menambahkan versi regulasi, grup penyusutan, tipe akun, atau baris mapping SPT sesuai tab aktif.", audience: "supervisor" },
      { target: "tm-sim-date", title: "Simulasi Tanggal Berlaku", body: "Pilih tanggal tertentu untuk memastikan aturan pajak mana yang dipakai sistem pada tahun pajak tersebut." },
      { target: "tm-table-region", title: "Daftar Aturan & Master", body: "Periksa dasar hukum, tarif, masa manfaat, serta gunakan aksi Edit/Hapus bila diperlukan.", audience: "internal" },
    ],
  },
  "/coa": {
    title: "Daftar Akun Dinamis (Chart of Accounts)",
    cadence: "Setup Awal PT / Saat Buka Akun Baru",
    purpose:
      "Mengatur struktur kode akun khusus per perusahaan (mendukung sub-kode seperti 112-1.2), nama dwibahasa ID/中文, serta sifat koreksi fiskal yang menjadi dasar laporan keuangan dan SPT Badan.",
    roleNotes: {
      supervisor: "Akses penuh: buka/edit/hapus akun aman, terapkan template industri, salin CoA antar PT, dan impor Excel CoA.",
      staff: "Akses penuh pada perusahaan yang ditugaskan untuk mengelola CoA dan impor template.",
      clientInput: "Dapat melihat daftar akun perusahaan dan mengekspor PDF/Excel (tidak dapat mengubah struktur CoA).",
      clientViewer: "Dapat melihat daftar akun perusahaan dan mengekspor PDF/Excel.",
    },
    steps: [
      { title: "Kelola & Terapkan Template CoA", detail: "Klik Kelola Template CoA untuk memilih template industri, menyesuaikan isi akun template, membuat template baru, atau menerapkan ke PT aktif.", audience: "internal" },
      { title: "Buka Akun Baru (Open Akun)", detail: "Klik Buka Akun Baru untuk menambah sub-rekening bank, biaya spesifik, atau akun HPP. Nama Mandarin (中文) bersifat opsional dan dapat diisi otomatis via AI dengan menekan tombol Isi Otomatis.", audience: "internal" },
      { title: "Cari & Telusuri ke Buku Besar", detail: "Saring berdasarkan posisi (Neraca/Laba Rugi) atau sifat fiskal, lalu klik kode akun untuk langsung membuka Buku Besar akun tersebut." },
    ],
    controls: [
      { name: "Import Excel CoA", detail: "Unduh template Excel berisikan dropdown tipe akun valid lalu unggah untuk menambah banyak akun sekaligus; tipe akun mengenali kode maupun istilah Indonesia/Inggris dan menampilkan rincian baris jika ada error.", audience: "internal" },
      { name: "Sifat Fiskal Akun", detail: "Menentukan koreksi otomatis di Rekonsiliasi Fiskal (+100%, +50%, PPh Final, Bukan Objek Pajak, atau Normal)." },
      { name: "Export PDF / Excel / Lihat Cetak", detail: "Mencetak daftar akun sesuai filter layar dan bahasa aktif." },
    ],
    tips: [
      {
        question: "Kenapa akun tertentu tidak bisa dihapus?",
        answer: "Sistem mencegah penghapusan akun yang sudah dipakai di jurnal, aset tetap, template kertas kerja, persediaan, atau masih memiliki sub-akun. Nonaktifkan saja akun tersebut melalui Edit.",
        audience: "internal",
      },
    ],
    tour: [
      { target: "coa-actions", title: "Aksi CoA, Template & Export", body: "Terapkan template industri, salin CoA dari PT lain, impor Excel, tambah akun baru, atau cetak PDF/Excel di sini." },
      { target: "coa-search-filter", title: "Pencarian & Filter Fiskal", body: "Cari kode/nama akun (Indonesia maupun Mandarin) serta saring posisi Neraca/Laba Rugi dan perlakuan fiskalnya." },
      { target: "coa-table", title: "Tabel Daftar Akun & Drill-Down", body: "Klik kode akun aktif (bukan Header) untuk langsung melompat ke Buku Besar akun tersebut." },
    ],
  },
  "/projects": {
    title: "Master Proyek, Kavling & Unit Usaha",
    cadence: "Setup Awal / Saat Proyek Baru Dibuka",
    purpose:
      "Menandai transaksi berdasarkan proyek, kavling properti, cabang, atau lini produksi pabrik agar Buku Besar dan Laba Rugi dapat difilter per unit usaha.",
    roleNotes: {
      supervisor: "Dapat menambah, mengubah, menonaktifkan, dan menghapus proyek yang belum terpakai.",
      staff: "Dapat mengelola daftar proyek/kavling pada PT yang ditugaskan.",
      clientInput: "Dapat melihat daftar kode proyek untuk dipilih saat input transaksi.",
      clientViewer: "Mode baca saja daftar unit/proyek perusahaan.",
    },
    steps: [
      { title: "Daftarkan Kode Unit / Kavling", detail: "Klik Tambah Proyek / Unit lalu isi kode singkat (mis. B18, KAV-22, LINE-A), nama ID/中文, dan kategori.", audience: "internal" },
      { title: "Gunakan Saat Input Jurnal atau Kertas Kerja", detail: "Pilih proyek pada baris jurnal, kertas kerja kas/bank, atau aset tetap untuk pelacakan biaya dan pendapatan per unit." },
      { title: "Analisa per Proyek di Laporan", detail: "Buka Laba Rugi atau Buku Besar lalu pilih proyek pada filter untuk melihat kinerja khusus kavling/unit tersebut." },
    ],
    controls: [
      { name: "Tambah Proyek / Unit", detail: "Membuka formulir pendaftaran unit atau kavling baru.", audience: "internal" },
      { name: "Status Aktif / Hapus Aman", detail: "Proyek yang sudah dipakai di jurnal tidak dapat dihapus, cukup dinonaktifkan agar histori tetap utuh.", audience: "internal" },
    ],
    tips: [
      {
        question: "Apakah semua perusahaan wajib mengisi menu Proyek?",
        answer: "Tidak wajib. Kolom proyek bersifat opsional; paling bermanfaat bagi perusahaan properti (per kavling), kontraktor (per proyek), atau manufaktur (per lini).",
      },
    ],
    tour: [
      { target: "proj-add-btn", title: "Tambah Proyek / Kavling", body: "Daftarkan kode kavling, proyek, atau lini produksi baru untuk penandaan transaksi.", audience: "internal" },
      { target: "proj-search", title: "Cari Unit Cepat", body: "Cari kode atau nama unit dalam bahasa Indonesia maupun Mandarin." },
      { target: "proj-table", title: "Daftar Proyek & Aksi", body: "Lihat status aktif unit serta ubah atau hapus unit yang belum dipakai di transaksi." },
    ],
  },
};
