import type { PageGuideContent } from "../types";

export const transactionsZhGuides: Record<"/opening-balances" | "/worksheets" | "/journals" | "/imports", PageGuideContent> = {
  "/opening-balances": {
    title: "期初余额与跨年结转预览",
    cadence: "会计年度初 / 客户账套迁移",
    purpose:
      "录入企业启用系统时的资产负债表期初余额，并预览上一会计年度末余额自动结转至下一年度（含未分配利润结转）的平衡结果。",
    roleNotes: {
      supervisor: "可保存草稿、正式过账、修改期初余额及通过Excel批量导入。",
      staff: "可在已分配企业内编制草稿、Excel导入并正式过账期初余额。",
      clientInput: "可在会计期间未锁定的情况下随时灵活录入或更新期初余额（支持先保存草稿）。",
      clientViewer: "只读查看期初余额明细与跨年结转预览。",
    },
    steps: [
      { title: "录入或Excel导入期初余额", detail: "在资产负债表科目行填报借方或贷方期初数（可勾选仅看已填行或搜索科目），或直接点击Excel导入。" },
      { title: "核验借贷试算平衡", detail: "确保借贷差额为 0,00。若存在差额，可点击将差额填入权益科目自动平衡至未分配利润或实收资本。" },
      { title: "保存草稿或正式过账", detail: "数据待核实时先存为草稿；确认无误后点击保存并过账，系统将自动生成正式期初凭证并计入总账与资产负债表。" },
      { title: "核查跨年结转预览", detail: "切换至结转预览标签页，核对系统推算的下年度期初数及本年利润转入未分配利润金额。" },
    ],
    controls: [
      { name: "保存草稿与正式过账", detail: "草稿不影响正式财务报表；过账后将生成正式的 OpeningBalance 类型凭证。" },
      { name: "差额自动平衡至权益", detail: "一键将借贷差额补齐至未分配利润（312）或资本科目，快速完成期初配平。" },
      { name: "期初凭证编号链接（OB-...）", detail: "点击编号可直接查看期初凭证详情并预览打印官方PDF记账凭证。" },
    ],
    tips: [
      {
        question: "为什么资产负债表上的银行存款或定期存款会出现负数？",
        answer: "通常是因为当期已录入取现或定期到期支取分录，但尚未在本页面录入1月1日的现金、银行或定期存款期初余额。",
      },
    ],
    tour: [
      { target: "ob-actions", title: "期初余额导出与Excel导入", body: "导出打印正式期初余额表，或下载本企业专属模板批量上传期初数据。" },
      { target: "ob-tabs", title: "期初录入与跨年结转预览", body: "切换至跨年结转标签页，提前校验本年期末余额向下一会计年度的结转结果。" },
      { target: "ob-grid", title: "期初网格与平衡摘要栏", body: "搜索科目、筛选已填行、核对顶部借贷差额，随后保存草稿或正式过账。" },
    ],
  },
  "/worksheets": {
    title: "Excel风格资金与银行工作表",
    cadence: "每日 / 每周",
    purpose:
      "模拟客户常用的多栏式现金及银行流水Excel格式，支持直接从Excel整块复制粘贴（完整兼容Alt+Enter单元格换行），一键自动生成借贷平衡的记账凭证。",
    roleNotes: {
      supervisor: "可维护资金工作表模板列、录入或粘贴流水，并直接过账生成已过账凭证。",
      staff: "可在已分配企业内配置工作表模板并提交生成凭证。",
      clientInput: "可填写并从Excel粘贴资金流水；若企业开启审核流程，提交后将自动进入待审核队列。",
      clientViewer: "无资金工作表录入权限。",
    },
    steps: [
      { title: "选择现金或银行账户模板", detail: "在顶部选择对应银行对账单或现金日记账模板（例如 Mandiri 8888、物业专户或备用金模板）。" },
      { title: "手工录入或整块粘贴Excel", detail: "点击从Excel粘贴数据块，支持直接复制客户表格多行数据；系统自动处理Alt+Enter多行文本、表头汇总行及空白A列。" },
      { title: "选择汇总模式或逐行模式", detail: "汇总模式（Summary）将整批流水合并生成1张汇总凭证；逐行模式（PerRow）按每行日期与摘要逐笔生成独立凭证。" },
      { title: "提交生成记账凭证", detail: "点击提交工作表生成凭证，随后点击查看凭证链接核对已生成的借贷分录。" },
    ],
    controls: [
      { name: "管理模板 / 新建模板", detail: "配置主资金科目（现金/银行）以及各对方科目列及其资金方向（流入/流出）。", audience: "internal" },
      { name: "从Excel粘贴数据块", detail: "内置 RFC-4180 TSV 解析器，完整保留Alt+Enter多行说明，应用前预览识别的有效行数。" },
      { name: "汇总（Summary）与逐行（PerRow）模式", detail: "汇总模式适合精简月度凭证量；逐行模式适合在总账中完整保留每张单据日期与明细摘要。" },
    ],
    tips: [
      {
        question: "从客户Excel复制带有Alt+Enter多行换行的费用清单会错行吗？",
        answer: "不会。系统采用标准RFC-4180引号解析，自动将同一单元格内多行文本以 ' | ' 合并并按数据库字段长度安全截断，绝不串行。",
      },
    ],
    tour: [
      { target: "ws-template-bar", title: "选择与管理工作表模板", body: "切换各银行或现金账户对应的多栏模板，或新建、编辑对方科目列配置。" },
      { target: "ws-paste-btn", title: "从Excel粘贴（支持Alt+Enter换行）", body: "直接复制客户Excel中的流水区域并在此粘贴，省去逐行手工录入。" },
      { target: "ws-grid", title: "多栏式资金工作表网格", body: "录入或核对日期、单据号、摘要、项目及各对方科目列的发生额。" },
      { target: "ws-submit-bar", title: "归集模式与提交生成凭证", body: "选择汇总（Summary）或逐行（PerRow）模式，点击提交即可自动生成平衡凭证。" },
    ],
  },
  "/journals": {
    title: "记账凭证与客户待审核队列",
    cadence: "每日",
    purpose:
      "编制标准复式记账凭证、集中审核并批准或驳回客户录入员提交的凭证、对已过账凭证执行规范红字冲销，以及打印官方记账凭证PDF。",
    roleNotes: {
      supervisor: "完整权限：新增、编辑、删除、审核批准/驳回客户凭证、红字冲销已过账凭证及设置单行税务覆盖。",
      staff: "在已分配企业内享有完整凭证操作、客户审核及红字冲销权限。",
      clientInput: "可编制草稿或提交待审凭证（不显示内部明细备注与单行税务覆盖），并可删除本人创建的草稿或被驳回凭证。",
      clientViewer: "只读浏览凭证序时账、凭证明细及打印官方记账凭证PDF。",
    },
    steps: [
      { title: "筛选并处理待审核队列", detail: "点击顶部客户待审核KPI卡片一键定位所有待审核凭证，或按月份、来源与关键词精准检索。" },
      { title: "填制新记账凭证", detail: "点击新增凭证，通过科目下拉框输入代码或名称选择科目，录入借贷金额直至差额为 0,00，再保存草稿或正式过账。" },
      { title: "核查详情、审核或红字冲销", detail: "点击凭证编号打开详情窗口，可执行批准/驳回、打印官方记账凭证PDF，或对已过账凭证一键生成冲销凭证（REV-...）。" },
    ],
    controls: [
      { name: "凭证弹窗保存草稿", detail: "暂存未完成的分录，不计入正式财务报表。", shortcut: "Ctrl + S" },
      { name: "凭证弹窗过账 / 提交审核", detail: "校验借贷试算平衡后直接过账或推送至待审核队列。", shortcut: "Ctrl + Enter" },
      { name: "增行 / 自动配平", detail: "快速增加分录行，或自动将剩余差额填入末行借贷方。", shortcut: "Alt+N / Alt+B" },
      { name: "单行税务覆盖与打印备注开关", detail: "仅供事务所内部人员设置单行纳税调整覆盖，并在导出或打印凭证时选择是否显示明细摘要备注。", audience: "internal" },
    ],
    tips: [
      {
        question: "为什么折旧、存货结转或期初余额生成的凭证不能直接在此修改？",
        answer: "系统自动生成的子模块凭证受一致性保护，如需调整或撤销，请前往对应源模块（固定资产、存货结转或期初余额）操作。",
      },
      {
        question: "如何在不破坏审计追踪的前提下更正已过账凭证？",
        answer: "打开已过账凭证详情并点击冲销凭证（Reverse），系统将原子化生成 REV-YYYYMM-xxxx 红字冲销凭证，随后再录入正确凭证即可。",
        audience: "internal",
      },
    ],
    tour: [
      { target: "jv-actions", title: "导出序时账与新增凭证", body: "按当前筛选条件导出PDF/Excel凭证序时账，或打开新记账凭证填制窗口。" },
      { target: "jv-kpi-cards", title: "汇总卡片与待审核快捷入口", body: "点击客户待审核卡片，立即筛选出等待事务所复核批准的全部凭证。" },
      { target: "jv-filters", title: "按月份、状态与来源筛选", body: "支持按期间、过账状态（已过账/草稿/待审核）、凭证来源及摘要关键词检索。" },
      { target: "jv-table", title: "凭证列表与快捷详情", body: "点击任意凭证编号查看完整借贷分录、打印记账凭证PDF、审核或执行红字冲销。" },
    ],
  },
  "/imports": {
    title: "凭证批量导入（Excel / CSV）",
    cadence: "每周 / 每月",
    purpose:
      "支持在后台非阻塞批量上传数百至上万行 Excel（.xlsx）或 CSV 交易数据，自动校验科目有效性、按单号分组校验借贷平衡，并逐行汇报错误明细。",
    roleNotes: {
      supervisor: "可下载专属模板、上传批量导入文件、实时跟踪进度并清理已完成或失败的历史任务。",
      staff: "在已分配企业内享有完整批量导入权限。",
      clientInput: "可上传导入文件（生成凭证的状态自动遵循企业审核配置）。",
      clientViewer: "无批量导入页面访问权限。",
    },
    steps: [
      { title: "下载当前企业专属模板", detail: "点击下载 XLSX 或 CSV 模板。模板会自动填入当前企业真实科目示例，并附带科目与项目参考工作表。" },
      { title: "按格式整理批量交易数据", detail: "在模板中填入业务流水。项目代码（KodeProyek）为选填字段可留空，并确保同一参考号（Reference No）分组内借方合计等于贷方合计。" },
      { title: "上传并跟踪导入结果", detail: "选择文件后点击开始导入，后台自动异步处理；若存在错误行，可展开查看全部行级错误提示以便修正重传。" },
    ],
    controls: [
      { name: "下载 XLSX / CSV 官方模板", detail: "自动同步当前界面语言（印尼语/简体中文）与当前企业的真实科目表代码。" },
      { name: "查看已导入凭证", detail: "一键跳转至记账凭证页面并自动筛选批量导入（BulkImport）来源凭证。" },
      { name: "删除导入任务记录", detail: "仅清理已完成或失败的上传日志记录，不会影响已成功生成的正式凭证。" },
    ],
    tips: [
      {
        question: "单个导入文件对大小和行数有什么限制？",
        answer: "单文件上限为 5 MB 且不超过 10,000 行。系统内置 Excel 压缩包防炸弹保护，并拒绝含非法二进制字符的 CSV 文件。",
      },
    ],
    tour: [
      { target: "imp-templates", title: "企业动态模板与凭证跳转", body: "建议始终从此处下载最新模板，内置当前企业真实科目代码与参考表。" },
      { target: "imp-upload-form", title: "上传 Excel / CSV 文件", body: "选择 .xlsx、.csv 或 .tsv 文件并点击开始导入，由后台队列自动校验入账。" },
      { target: "imp-jobs-table", title: "导入任务进度与错误报告", body: "实时跟踪导入状态、成功生成凭证数，以及可展开查看的逐行错误原因。" },
    ],
  },
};
