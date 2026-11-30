import type { PageGuideContent } from "../types";

export const adminZhGuides: Record<"/users" | "/audit-logs" | "/settings", PageGuideContent> = {
  "/users": {
    title: "用户管理与分企业 RBAC 权限控制",
    cadence: "新员工入职 / 开通客户账号时",
    purpose:
      "统一管理税务师事务所内部账号（所长/主管/会计专员）及客户企业外部账号（客户录入员/客户只读高管），并精细配置每个账号可访问的客户企业清单与角色。",
    roleNotes: {
      supervisor: "完整权限：创建用户、分配多企业访问权限、调整角色、重置密码及停用账号（所长账号仅限所长本人修改）。",
      staff: "本页面仅限主管或事务所所长访问。",
      clientInput: "本页面仅限主管或事务所所长访问。",
      clientViewer: "本页面仅限主管或事务所所长访问。",
    },
    steps: [
      { title: "创建新用户账号", detail: "点击新增用户，选择事务所内部或客户外部类型，填写用户名、邮箱、初始密码（至少8位）与默认界面语言。" },
      { title: "配置多企业分配（RBAC）", detail: "为会计专员或客户账号勾选可访问的一家或多家企业并指定单企业角色（主管自动享有全部企业权限）。" },
      { title: "编辑权限或停用离职账号", detail: "点击编辑可调整角色、更换头像或重置密码；停用账号后会立即在服务端吊销其全部有效登录会话。" },
    ],
    controls: [
      { name: "用户与企业快速搜索", detail: "支持按姓名、@用户名、邮箱或已分配的企业代码即时检索。" },
      { name: "多企业权限选择器", detail: "内置企业搜索与全选功能，支持为同一用户在多家企业配置差异化角色。" },
    ],
    tips: [
      {
        question: "事务所内部账号（InternalFirm）与客户外部账号（ExternalClient）的核心隔离机制是什么？",
        answer: "客户外部账号受数据库级 PostgreSQL 行级安全策略（RLS）严格隔离，从底层杜绝越权查看或访问其他客户企业的任何可能。",
      },
    ],
    tour: [
      { target: "usr-add-btn", title: "新增员工或客户账号", body: "在此创建新账号并同步设定用户角色、默认双语偏好（印/中）及可访问的企业范围。", audience: "supervisor" },
      { target: "usr-search", title: "检索用户与关联企业", body: "输入姓名、用户名、邮箱或企业代码快速定位目标账号。" },
      { target: "usr-table", title: "用户列表与企业权限概览", body: "核查角色徽章、启用状态及企业分配明细，点击编辑即可调整访问权限。" },
    ],
  },
  "/audit-logs": {
    title: "系统操作审计追踪日志",
    cadence: "定期内控复核 / 税务稽查举证",
    purpose:
      "以不可篡改的时间序列永久记录全部登录、凭证变更、审核批复、期间锁账、固定资产折旧、税务底稿及主数据变更轨迹，满足内控复核与税务稽查举证需求。",
    roleNotes: {
      supervisor: "可同时查阅当前企业业务日志及系统全局管理日志（用户、设置等），支持导出官方PDF/Excel。",
      staff: "可查阅已分配当前企业的业务操作日志并导出PDF/Excel。",
      clientInput: "本页面仅限税务师事务所内部人员使用。",
      clientViewer: "本页面仅限税务师事务所内部人员使用。",
    },
    steps: [
      { title: "按日期、动作类型与关键词筛选", detail: "结合起止日期、操作类型下拉菜单（如 JOURNAL_REVERSED、PERIOD_LOCKED）以及操作人/摘要关键词快速定位记录。" },
      { title: "核查变更前后 JSON 明细", detail: "点击带有详情按钮的日志行，展开格式化后的 JSON 数据包，核对字段修改前后的完整值。" },
      { title: "导出官方审计追踪报告", detail: "点击右上角导出工具栏，按当前筛选范围生成正式审计日志 PDF 或 Excel 归档备查。" },
    ],
    controls: [
      { name: "服务端日期与动作筛选分页", detail: "在数据库层执行高效分页筛选，即使累积数万条审计记录依然秒级响应。" },
      { name: "DetailJson 变更核查弹窗", detail: "清晰展示关键操作的原始结构化审计留痕载荷。" },
    ],
    tips: [
      {
        question: "系统审计日志是否可以被删除或篡改？",
        answer: "不可以。遵循税务师事务所内控与合规标准，审计日志表采用严格只追加（append-only）机制，禁止任何删除或修改操作。",
      },
    ],
    tour: [
      { target: "aud-export", title: "导出官方审计日志", body: "按当前日期区间、操作类型与搜索条件生成正式PDF或Excel审计追踪记录。" },
      { target: "aud-filters", title: "日期、操作类型与关键词筛选", body: "快速聚焦凭证冲销、期间锁账解锁、主数据变更等关键合规事件。" },
      { target: "aud-table", title: "审计日志明细表与JSON核查", body: "核查操作时间、执行人、IP来源与摘要，并可点击详情查看变更前后的完整JSON。" },
    ],
  },
  "/settings": {
    title: "个人资料、白标品牌与事务所公函抬头设置",
    cadence: "系统初始化 / 资料变更时",
    purpose:
      "供所有用户维护个人资料、@用户名、头像与密码；并供主管配置白标应用名称、主标志与浏览器图标、空闲会话超时策略，以及官方PDF/Excel报表的事务所公函抬头与默认签章人。",
    roleNotes: {
      supervisor: "完整管理全部3个标签页：个人资料与密码、应用品牌与会话策略、事务所公函抬头与PDF模板。",
      staff: "可修改本人资料与密码，并只读查看应用品牌与事务所抬头设置。",
      clientInput: "可自主修改本人姓名、@用户名、邮箱、头像、默认语言及登录密码。",
      clientViewer: "可自主修改本人姓名、@用户名、邮箱、头像、默认语言及登录密码。",
    },
    steps: [
      { title: "更新个人资料与登录密码", detail: "在第一个标签页维护姓名、@用户名、邮箱、默认界面语言、上传头像或修改密码（改密后其他设备旧会话将自动失效）。" },
      { title: "配置白标应用标识与会话安全", detail: "在第二个标签页设置印中双语应用名称、上传主Logo与Favicon图标、年度选择范围、公告栏以及空闲超时时间。", audience: "supervisor" },
      { title: "完善事务所抬头并预览PDF样张", detail: "在第三个标签页填写事务所名称、执业许可号、税号、地址与默认签章人，随后点击预览PDF公函抬头样张检验排版效果。", audience: "supervisor" },
    ],
    controls: [
      { name: "三大设置标签页", detail: "支持键盘方向键（左/右/Home/End）无障碍切换，并与浏览器地址栏参数（?tab=）自动同步。" },
      { name: "预览PDF公函抬头样张", detail: "实时调用服务端 QuestPDF 渲染完整样张，直观校验Logo、事务所抬头、地址与双签章区块效果。", audience: "internal" },
    ],
    tips: [
      {
        question: "修改密码后我在其他电脑上登录的账号会怎样？",
        answer: "系统会在数据库立即递增您的安全令牌版本，其他浏览器或设备上的历史会话将自动强制登出，同时保留您当前设备无缝继续使用。",
      },
    ],
    tour: [
      { target: "set-tabs", title: "个人与系统设置标签页", body: "在个人资料与安全、白标应用与会话策略、事务所公函抬头之间快速切换。" },
      { target: "set-panels", title: "当前设置配置表单", body: "完成修改后点击保存；在事务所档案标签页还可一键预览官方PDF抬头与签章样张。" },
    ],
  },
};
