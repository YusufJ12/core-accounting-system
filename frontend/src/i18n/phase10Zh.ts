export const phase10ZhDict = {
  companySignatory: {
    sectionTitle: "企业所在地与正式签章人（用于 PDF 报表与凭证）",
    cityLabel: "所在城市",
    cityPlaceholder: "Jakarta",
    signatoryNameLabel: "法定代表人 / 批准人姓名",
    signatoryTitleIdLabel: "批准人职务 (ID)",
    signatoryTitleZhLabel: "批准人职务 (中文)",
  },
  docSettings: {
    sectionTitle: "PDF 正式文档、打印与导出偏好设置",
    exportLangModeLabel: "导出与打印工具栏默认语言模式",
    exportLangAuto: "自动跟随顶部界面语言 (ID / 中文)",
    exportLangBilingual: "始终默认双语对照 (ID + 中文)",
    showPdfAddressesLabel: "在 PDF 抬头显示企业与事务所详细地址",
    showPdfSigLabel: "在 PDF 财务报表末尾显示双签章栏（事务所与企业）",
    idleTimeoutLabel: "无操作自动退出登录时长（办公电脑安全防护）",
    idleOptions: {
      "0": "关闭（仅遵循 12 小时令牌有效期）",
      "15": "15 分钟",
      "30": "30 分钟（推荐）",
      "60": "60 分钟",
      "120": "120 分钟",
    },
    previewLetterheadBtn: "预览正式公文抬头与签章效果 (PDF)",
  },
} as const;
