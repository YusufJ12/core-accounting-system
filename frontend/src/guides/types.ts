export type WorkspaceRoute =
  | "/"
  | "/tax-masters"
  | "/coa"
  | "/projects"
  | "/opening-balances"
  | "/worksheets"
  | "/journals"
  | "/imports"
  | "/fixed-assets"
  | "/inventory-closings"
  | "/general-ledger"
  | "/worksheet-10"
  | "/income-statement"
  | "/balance-sheet"
  | "/tax-worksheets"
  | "/periods"
  | "/users"
  | "/audit-logs"
  | "/settings";

export type GuideAudience = "all" | "internal" | "supervisor" | "client";

export interface GuideRoleContext {
  isExternalClient: boolean;
  isSupervisor: boolean;
  effectiveCompanyRole?: string;
}

export interface GuideStepItem {
  title: string;
  detail: string;
  audience?: GuideAudience;
}

export interface GuideControlItem {
  name: string;
  detail: string;
  shortcut?: string;
  audience?: GuideAudience;
}

export interface GuideTipItem {
  question: string;
  answer: string;
  audience?: GuideAudience;
}

export interface TourStep {
  /** Matches `data-tour="<id>"`; pipe-separated fallbacks (e.g. "desktop-id|mobile-id") supported. */
  target: string;
  title: string;
  body: string;
  audience?: GuideAudience;
}

export interface PageGuideContent {
  title: string;
  clientTitle?: string;
  cadence: string;
  purpose: string;
  clientPurpose?: string;
  roleNotes: {
    supervisor: string;
    staff: string;
    clientInput: string;
    clientViewer: string;
  };
  steps: GuideStepItem[];
  controls: GuideControlItem[];
  tips: GuideTipItem[];
  tour: TourStep[];
}

export interface PageGuideDefinition {
  route: WorkspaceRoute;
  id: PageGuideContent;
  zh: PageGuideContent;
}

export function matchesAudience(audience: GuideAudience | undefined, ctx: GuideRoleContext): boolean {
  if (!audience || audience === "all") return true;
  if (audience === "client") return ctx.isExternalClient;
  if (audience === "supervisor") return !ctx.isExternalClient && ctx.isSupervisor;
  if (audience === "internal") return !ctx.isExternalClient;
  return true;
}

export function resolveRoleNote(content: PageGuideContent, ctx: GuideRoleContext): string {
  if (!ctx.isExternalClient) {
    return ctx.isSupervisor ? content.roleNotes.supervisor : content.roleNotes.staff;
  }
  return ctx.effectiveCompanyRole === "ClientViewer"
    ? content.roleNotes.clientViewer
    : content.roleNotes.clientInput;
}
