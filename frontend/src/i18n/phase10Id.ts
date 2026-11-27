export const phase10IdDict = {
  companySignatory: {
    sectionTitle: "Domisili & Penandatangan Resmi PT (Dokumen PDF)",
    cityLabel: "Kota Domisili",
    cityPlaceholder: "Jakarta",
    signatoryNameLabel: "Nama Direktur / Penandatangan",
    signatoryTitleIdLabel: "Jabatan Penandatangan (ID)",
    signatoryTitleZhLabel: "Jabatan Penandatangan (中文)",
  },
  docSettings: {
    sectionTitle: "Preferensi Dokumen PDF, Cetak & Export",
    exportLangModeLabel: "Bahasa Default Toolbar Export & Cetak",
    exportLangAuto: "Otomatis Ikuti Bahasa Header (ID / 中文)",
    exportLangBilingual: "Selalu Bilingual (ID + 中文)",
    showPdfAddressesLabel: "Tampilkan Alamat Lengkap PT & KKP di Kop Surat PDF",
    showPdfSigLabel: "Tampilkan Blok Tanda Tangan Ganda di Akhir Laporan PDF",
    idleTimeoutLabel: "Batas Waktu Auto-Logout Saat Idle (Keamanan PC Kantor)",
    idleOptions: {
      "0": "Nonaktif (Ikuti Masa Token 12 Jam)",
      "15": "15 Menit",
      "30": "30 Menit (Disarankan)",
      "60": "60 Menit",
      "120": "120 Menit",
    },
    previewLetterheadBtn: "Pratinjau Contoh Kop & Tanda Tangan PDF",
  },
} as const;
