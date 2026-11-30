import type { Language } from "@/types/accounting";
import type { PageGuideContent, PageGuideDefinition, WorkspaceRoute } from "./types";
import { coreMastersIdGuides } from "./id/coreMastersId";
import { transactionsIdGuides } from "./id/transactionsId";
import { assetsReportsIdGuides } from "./id/assetsReportsId";
import { statementsTaxIdGuides } from "./id/statementsTaxId";
import { adminIdGuides } from "./id/adminId";
import { coreMastersZhGuides } from "./zh/coreMastersZh";
import { transactionsZhGuides } from "./zh/transactionsZh";
import { assetsReportsZhGuides } from "./zh/assetsReportsZh";
import { statementsTaxZhGuides } from "./zh/statementsTaxZh";
import { adminZhGuides } from "./zh/adminZh";

const ID_BY_ROUTE: Record<WorkspaceRoute, PageGuideContent> = {
  ...coreMastersIdGuides,
  ...transactionsIdGuides,
  ...assetsReportsIdGuides,
  ...statementsTaxIdGuides,
  ...adminIdGuides,
};

const ZH_BY_ROUTE: Record<WorkspaceRoute, PageGuideContent> = {
  ...coreMastersZhGuides,
  ...transactionsZhGuides,
  ...assetsReportsZhGuides,
  ...statementsTaxZhGuides,
  ...adminZhGuides,
};

export const WORKSPACE_ROUTES: readonly WorkspaceRoute[] = [
  "/",
  "/tax-masters",
  "/coa",
  "/projects",
  "/opening-balances",
  "/worksheets",
  "/journals",
  "/imports",
  "/fixed-assets",
  "/inventory-closings",
  "/general-ledger",
  "/worksheet-10",
  "/income-statement",
  "/balance-sheet",
  "/tax-worksheets",
  "/periods",
  "/users",
  "/audit-logs",
  "/settings",
];

function pair(route: WorkspaceRoute): PageGuideDefinition {
  return { route, id: ID_BY_ROUTE[route], zh: ZH_BY_ROUTE[route] };
}

export const GUIDE_REGISTRY: Record<WorkspaceRoute, PageGuideDefinition> = {
  "/": pair("/"),
  "/tax-masters": pair("/tax-masters"),
  "/coa": pair("/coa"),
  "/projects": pair("/projects"),
  "/opening-balances": pair("/opening-balances"),
  "/worksheets": pair("/worksheets"),
  "/journals": pair("/journals"),
  "/imports": pair("/imports"),
  "/fixed-assets": pair("/fixed-assets"),
  "/inventory-closings": pair("/inventory-closings"),
  "/general-ledger": pair("/general-ledger"),
  "/worksheet-10": pair("/worksheet-10"),
  "/income-statement": pair("/income-statement"),
  "/balance-sheet": pair("/balance-sheet"),
  "/tax-worksheets": pair("/tax-worksheets"),
  "/periods": pair("/periods"),
  "/users": pair("/users"),
  "/audit-logs": pair("/audit-logs"),
  "/settings": pair("/settings"),
};

export function normalizeRoute(pathname: string): WorkspaceRoute {
  const clean = pathname.length > 1 ? pathname.replace(/\/+$/, "") : pathname;
  if (clean in GUIDE_REGISTRY) return clean as WorkspaceRoute;
  return "/";
}

export function getPageGuide(pathname: string, language: Language): PageGuideContent {
  const route = normalizeRoute(pathname);
  return language === "zh" ? GUIDE_REGISTRY[route].zh : GUIDE_REGISTRY[route].id;
}
