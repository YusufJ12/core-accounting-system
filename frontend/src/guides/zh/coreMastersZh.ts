import type { PageGuideContent } from "../types";

export const coreMastersZhGuides: Record<"/" | "/tax-masters" | "/coa" | "/projects", PageGuideContent> = {
  "/": {
    title: "企业总览与事务所监控看板",
    clientTitle: "贵公司企业档案总览",
    cadence: "每日 / 会话开始",
    purpose:
      "用于选择当前处理的客户企业（PT/CV）、登记新客户主体，以及统筹监控所有客户企业的建账进度、待审核凭证队列与经营指标。",
    clientPurpose:
      "用于查看贵公司官方登记信息（税号、行业类型、适用所得税制、已开启与已锁账期间数量）以及您当前账号在本企业的访问权限。",
    roleNotes: {
      supervisor: "拥有跨全部企业的完整权限：新增、编辑、归档/启用企业，并查看事务所全局监控指标。",
      staff: "展示已分配给您的客户企业列表及事务所监控看板，便于跟进待审核凭证。",
      clientInput: "仅锁定显示贵公司专属企业档案卡片，无权访问其他客户企业。",
      clientViewer: "仅锁定显示贵公司专属企业档案卡片（只读模式）。",
    },
    steps: [
      {
        title: "选择当前工作企业",
        detail: "在企业列表中点击选择按钮（或使用顶部标题栏的企业切换器）切换当前账套后再进入各项核算菜单。",
        audience: "internal",
      },
      {
        title: "监控待审核队列与账套健康度",
        detail: "切换至事务所监控看板标签页，快速识别仍存在待审核凭证、尚未初始化会计科目或查看当期营收与利润的企业。",
        audience: "internal",
      },
      {
        title: "新增或维护企业主档案",
        detail: "点击新增企业或编辑按钮，维护税号（NPWP）、行业类型、所得税制（第17条 / PP 55小微 / 4(2)最终税）以及PDF报表签章人。",
        audience: "supervisor",
      },
      {
        title: "核对贵公司账套状态摘要",
        detail: "在企业档案卡片中查看税号、适用税制、已开启与已结账月份数量，以及您在本企业的访问权限。",
        audience: "client",
      },
    ],
    controls: [
      { name: "企业列表 / 事务所监控标签页", detail: "在企业档案管理目录与跨客户核算健康度监控看板之间快速切换。", audience: "internal" },
      { name: "显示已停用企业", detail: "展开已归档的企业记录，方便随时核查或重新启用。", audience: "supervisor" },
      { name: "监控看板列排序", detail: "点击表头（代码、名称、凭证数、营业收入、净利润）可按升序或降序排列。", audience: "internal" },
    ],
    tips: [
      {
        question: "为什么表格上方会出现新企业初始化提示横幅？",
        answer: "当当前企业尚未完成三项基础配置（会计科目表、期初余额、至少1笔已过账凭证）时，系统会自动提示快捷引导。",
        audience: "internal",
      },
      {
        question: "如何直接审核客户录入员提交的凭证？",
        answer: "打开事务所监控标签页，在待审核数量大于0的企业行点击审核按钮，即可直达对应企业的待审核凭证列表。",
        audience: "internal",
      },
    ],
    tour: [
      { target: "home-add-company", title: "新增客户企业", body: "主管可在此登记新客户主体，配置适用税制及官方PDF报表签章信息。", audience: "supervisor" },
      { target: "home-tabs", title: "切换企业目录与事务所监控", body: "在此切换企业主档管理视图与跨客户账套审核进度监控面板。", audience: "internal" },
      { target: "home-companies-table|home-monitor-panel", title: "企业工作表列表", body: "点击选择切换当前工作企业，或点击编辑更新税号、税制及启用状态。", audience: "internal" },
      { target: "home-client-card", title: "企业档案卡片", body: "此处展示贵公司官方登记信息、适用税制、会计期间状态及您当前的账号权限。", audience: "client" },
    ],
  },
  "/tax-masters": {
    title: "税法主数据与会计科目标准",
    cadence: "年度 / 税法政策调整时",
    purpose:
      "集中管理按生效日期分版本的印尼全局税法规则、UU HPP税法折旧资产类别、跨行业科目大类以及企业所得税申报表（SPT）行次映射。",
    roleNotes: {
      supervisor: "可新增、修改及安全删除全局税法版本、折旧资产组、科目类型及SPT行次映射。",
      staff: "只读查看模式，便于核算与报税时核对适用税率及法定折旧年限。",
      clientInput: "本页面仅限税务师事务所内部人员使用。",
      clientViewer: "本页面仅限税务师事务所内部人员使用。",
    },
    steps: [
      { title: "选择主数据标签页", detail: "按需切换四个标签页：分版本税法规则、税法折旧类别、跨行业科目类型、SPT报表映射。" },
      { title: "按日期模拟生效规则", detail: "在税法规则标签页输入模拟日期，校验指定纳税年度实际生效的税率与限额版本。" },
      { title: "新增政策版本不破坏历史", detail: "法规更新时直接新增带新生效日期的版本，旧版本将自动截断，确保往年报表重算依然精准。", audience: "supervisor" },
    ],
    controls: [
      { name: "按生效日期模拟查询", detail: "按指定日期筛选有效法规版本，方便核验历史年度与当前年度政策差异。" },
      { name: "新增版本 / 编辑 / 删除", detail: "主管可维护全局主数据；仍被引用的核心标准条目受系统保护禁止误删。", audience: "supervisor" },
    ],
    tips: [
      {
        question: "为什么房屋建筑物类别不提供双倍余额递减法税率？",
        answer: "依据印尼所得税法第11条规定，永久及非永久性建筑物在税法上仅允许采用直线法计提折旧。",
      },
    ],
    tour: [
      { target: "tm-tabs", title: "四大全局主数据标签", body: "在同一页面集中维护分版本税率规则、税法折旧分组、科目大类与SPT行次映射。" },
      { target: "tm-add-btn", title: "新增主数据条目", body: "根据当前所在标签页，点击添加新税法版本、折旧类别、科目大类或SPT映射。", audience: "supervisor" },
      { target: "tm-sim-date", title: "生效日期模拟校验", body: "选择任意日期以验证系统在该纳税年度所采纳的有效税法版本。" },
      { target: "tm-table-region", title: "法规与主数据明细表", body: "查看法规依据、税率与折旧年限，主管可直接执行编辑或安全删除。", audience: "internal" },
    ],
  },
  "/coa": {
    title: "动态会计科目表（Chart of Accounts）",
    cadence: "建账初期 / 增设明细科目时",
    purpose:
      "维护各企业专属的灵活科目编码结构（支持 112-1.2 等多级子编码）、印中双语科目名称及税务纳税调整属性，作为全部财务报表与所得税汇算清缴的基础。",
    roleNotes: {
      supervisor: "完整权限：开立、编辑及安全删除科目，套用行业模板、跨企业复制科目表及Excel批量导入。",
      staff: "在已分配企业内享有完整科目表管理与模板导入权限。",
      clientInput: "可查阅本企业科目表并导出PDF/Excel（不可修改科目结构）。",
      clientViewer: "可查阅本企业科目表并导出PDF/Excel。",
    },
    steps: [
      { title: "管理与套用科目模板", detail: "点击管理科目模板可预览、编辑模板科目行、新建或复制模板，并将其套用至当前企业。", audience: "internal" },
      { title: "开立明细科目", detail: "点击新增科目，建立细分银行账户、专用费用或成本核算科目。中文名称为选填项，可点击自动填充按钮按需调用 AI 翻译，并设定对应税务调整属性。", audience: "internal" },
      { title: "检索并钻取至总分类账", detail: "按报表归属（资产负债表/利润表）或税务属性筛选，点击任意末级科目代码即可直达该科目总账。" },
    ],
    controls: [
      { name: "Excel导入科目表", detail: "下载带有效科目类型下拉选项的官方模板，支持标准代码及印尼语/英语常用别名匹配，上传后会汇总成功数量并逐行提示错误。", audience: "internal" },
      { name: "科目税务属性", detail: "决定汇算清缴时的自动纳税调整规则（调增100%、调增50%、最终税、免税或正常税前扣除）。" },
      { name: "导出 PDF / Excel / 打印预览", detail: "按当前页面筛选条件与界面语言生成官方版科目表。" },
    ],
    tips: [
      {
        question: "为什么部分科目无法删除？",
        answer: "若科目已被凭证、固定资产、工作表模板、存货结转引用，或仍包含下级子科目，系统会禁止删除以保护账务完整，请在编辑中将其停用即可。",
        audience: "internal",
      },
    ],
    tour: [
      { target: "coa-actions", title: "科目初始化、新增与导出工具栏", body: "在此套用行业模板、跨企业复制科目表、Excel批量导入、开立新科目或导出打印。" },
      { target: "coa-search-filter", title: "双语搜索与税务属性筛选", body: "支持印中双语关键词搜索，并按报表归属与税务调整属性快速过滤。" },
      { target: "coa-table", title: "科目明细表与总账钻取", body: "点击任意非汇总类科目代码，可直接跳转查看该科目的总分类账流水。" },
    ],
  },
  "/projects": {
    title: "项目、地块与核算单元主数据",
    cadence: "建账初期 / 新项目立项时",
    purpose:
      "按工程项目、房地产地块、分支机构或制造产线对收支交易进行辅助核算标记，便于在总账与利润表中分项目独立统计盈亏。",
    roleNotes: {
      supervisor: "可新增、修改、停用及删除尚未被引用的项目或核算单元。",
      staff: "可在已分配企业内维护项目与地块列表。",
      clientInput: "可查阅项目代码列表，便于在录入凭证或工作表时准确选用。",
      clientViewer: "只读查看本企业已登记的项目与核算单元。",
    },
    steps: [
      { title: "登记项目或地块代码", detail: "点击新增项目/单元，录入简明代码（如 B18、KAV-22、LINE-A）、印中双语名称与分类。", audience: "internal" },
      { title: "在交易录入中关联项目", detail: "在记账凭证、资金工作表或固定资产卡片中选择对应项目，实现按单元归集收入与成本。" },
      { title: "按项目出具专项分析报表", detail: "打开利润表或总分类账，在筛选器中选择指定项目即可查看单项目收支与毛利。" },
    ],
    controls: [
      { name: "新增项目 / 核算单元", detail: "打开新增弹窗以登记新的地块、工程或业务单元。", audience: "internal" },
      { name: "启用状态与安全删除", detail: "已被凭证引用的项目受保护不可删除，可将其设为停用以保留历史核算记录。", audience: "internal" },
    ],
    tips: [
      {
        question: "所有企业都必须设置项目主数据吗？",
        answer: "并非强制。项目字段为选填辅助核算项，特别适合房地产（按地块）、工程承包（按项目）及制造企业（按产线）使用。",
      },
    ],
    tour: [
      { target: "proj-add-btn", title: "新增项目 / 地块", body: "在此登记新的房地产地块、工程项目或产线代码用于辅助核算。", audience: "internal" },
      { target: "proj-search", title: "快速检索核算单元", body: "支持输入代码、印尼语或简体中文名称快速定位项目。" },
      { target: "proj-table", title: "项目列表与管理操作", body: "查看项目启用状态，并编辑或安全删除尚未在凭证中使用过的条目。" },
    ],
  },
};
