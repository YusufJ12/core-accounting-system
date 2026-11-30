import type { Language } from "@/types/accounting";
import type { TourStep } from "./types";

export interface HelpUiDictionary {
  helpBtnLabel: string;
  drawerSubtitle: string;
  closeLabel: string;
  startPageTourBtn: string;
  startWelcomeTourBtn: string;
  purposeHeading: string;
  roleAccessHeading: string;
  stepsHeading: string;
  controlsHeading: string;
  tipsHeading: string;
  noTourStepsToast: string;
  tourWelcomeTitle: string;
  tourStepPrefix: string;
  tourStepOf: string;
  tourPrevBtn: string;
  tourNextBtn: string;
  tourFinishBtn: string;
  tourSkipBtn: string;
  welcomeTourSteps: TourStep[];
}

const HELP_UI_ID: HelpUiDictionary = {
  helpBtnLabel: "Panduan & Tur Halaman Ini",
  drawerSubtitle: "Panduan Praktis Alur Kerja KKP",
  closeLabel: "Tutup panduan",
  startPageTourBtn: "Jalankan Tur Halaman Ini",
  startWelcomeTourBtn: "Tur Pengenalan Aplikasi",
  purposeHeading: "Fungsi & Jadwal Pakai",
  roleAccessHeading: "Hak Akses Anda di Halaman Ini",
  stepsHeading: "Langkah Penggunaan",
  controlsHeading: "Tombol, Kolom & Shortcut Penting",
  tipsHeading: "Tips & Solusi Cepat",
  noTourStepsToast: "Tidak ada elemen tur interaktif tambahan pada halaman ini untuk peran Anda.",
  tourWelcomeTitle: "Tur Pengenalan Workspace",
  tourStepPrefix: "Langkah",
  tourStepOf: "dari",
  tourPrevBtn: "Kembali",
  tourNextBtn: "Lanjut",
  tourFinishBtn: "Selesai",
  tourSkipBtn: "Lewati",
  welcomeTourSteps: [
    {
      target: "shell-company-switcher",
      title: "1. Pilih Perusahaan Aktif (Multi-PT)",
      body: "Klik di sini untuk berpindah antar PT/CV klien secara instan. Seluruh data di layar otomatis terisolasi ke perusahaan yang dipilih.",
    },
    {
      target: "shell-fiscal-year",
      title: "2. Tahun Buku Aktif",
      body: "Menentukan tahun pajak untuk jurnal, laporan keuangan, penyusutan aset, dan kertas kerja SPT Badan. Pilihan ini tersimpan otomatis.",
    },
    {
      target: "shell-language-toggle",
      title: "3. Dwibahasa Indonesia / Mandarin",
      body: "Ganti tampilan antarmuka, nama akun, laporan keuangan, serta bahasa default cetak PDF/Excel antara Indonesia dan 简体中文.",
    },
    {
      target: "shell-sidebar-nav|shell-mobile-menu-btn",
      title: "4. Navigasi Urut Siklus Kerja KKP",
      body: "Menu disusun dari atas ke bawah mengikuti alur kerja nyata: Master -> Saldo Awal -> Transaksi -> Aset/Persediaan -> Laporan -> Pajak & Tutup Buku.",
    },
    {
      target: "shell-help-btn",
      title: "5. Panduan Detail & Ulangi Tur Kapan Saja",
      body: "Klik ikon tanda tanya (?) ini di halaman mana pun untuk membaca panduan lengkap halaman tersebut atau menjalankan ulang tur interaktif.",
    },
  ],
};

const HELP_UI_ZH: HelpUiDictionary = {
  helpBtnLabel: "本页操作指南与互动引导",
  drawerSubtitle: "财税事务所实战操作手册",
  closeLabel: "关闭指南",
  startPageTourBtn: "开始本页互动引导",
  startWelcomeTourBtn: "重播系统入门引导",
  purposeHeading: "模块定位与使用频率",
  roleAccessHeading: "您在本页的操作权限",
  stepsHeading: "标准操作步骤",
  controlsHeading: "核心按钮、字段与快捷键",
  tipsHeading: "常见问题与排查技巧",
  noTourStepsToast: "当前页面暂无适用于您权限的互动高亮步骤。",
  tourWelcomeTitle: "系统工作台入门引导",
  tourStepPrefix: "第",
  tourStepOf: "/",
  tourPrevBtn: "上一步",
  tourNextBtn: "下一步",
  tourFinishBtn: "完成",
  tourSkipBtn: "跳过",
  welcomeTourSteps: [
    {
      target: "shell-company-switcher",
      title: "1. 切换当前客户企业账套",
      body: "点击此处即可在多个客户企业之间秒速切换。所有科目、凭证与报表数据均由 PostgreSQL RLS 严格隔离。",
    },
    {
      target: "shell-fiscal-year",
      title: "2. 切换会计年度",
      body: "决定当前页面展示的会计年度，涵盖记账凭证、财务报表、折旧及企业所得税底稿，切换后自动记忆。",
    },
    {
      target: "shell-language-toggle",
      title: "3. 印尼语 / 简体中文即时切换",
      body: "一键切换界面、会计科目名称、财务报表以及 PDF/Excel 导出文件的默认语言。",
    },
    {
      target: "shell-sidebar-nav|shell-mobile-menu-btn",
      title: "4. 按财税闭环顺序排列的导航菜单",
      body: "菜单严格遵循做账流程：基础主数据 -> 期初余额 -> 日常凭证 -> 资产与存货 -> 财务报表 -> 纳税调整与结账。",
    },
    {
      target: "shell-help-btn",
      title: "5. 随时查阅本页指南与重播引导",
      body: "在任意页面点击此问号图标 (?)，即可查看该页详细说明、快捷键，并随时重新运行本页或全局互动引导。",
    },
  ],
};

export function getHelpUiLabels(language: Language): HelpUiDictionary {
  return language === "zh" ? HELP_UI_ZH : HELP_UI_ID;
}
