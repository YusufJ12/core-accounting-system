import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const frontendRoot = path.resolve(__dirname, "..");
const srcDir = path.join(frontendRoot, "src");
const appDir = path.join(srcDir, "app");
const guidesDir = path.join(srcDir, "guides");

const IGNORED_ROUTES = new Set(["/login"]);

function walk(dir, filterFn, acc = []) {
  for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
    const full = path.join(dir, entry.name);
    if (entry.isDirectory()) walk(full, filterFn, acc);
    else if (filterFn(full)) acc.push(full);
  }
  return acc;
}

const errors = [];

// 1. Discover all workspace routes from src/app/**/page.tsx
const pageFiles = walk(appDir, (p) => path.basename(p) === "page.tsx");
const discoveredRoutes = new Set();
for (const pf of pageFiles) {
  const relDir = path.relative(appDir, path.dirname(pf)).replace(/\\/g, "/");
  const route = relDir === "" ? "/" : `/${relDir}`;
  if (!IGNORED_ROUTES.has(route)) discoveredRoutes.add(route);
}

// 2. Verify every discovered route is registered in registry.ts, id/, and zh/
const registryText = fs.readFileSync(path.join(guidesDir, "registry.ts"), "utf8");
const idFiles = walk(path.join(guidesDir, "id"), (p) => p.endsWith(".ts"));
const zhFiles = walk(path.join(guidesDir, "zh"), (p) => p.endsWith(".ts"));
const idJoined = idFiles.map((f) => fs.readFileSync(f, "utf8")).join("\n");
const zhJoined = zhFiles.map((f) => fs.readFileSync(f, "utf8")).join("\n");

for (const route of discoveredRoutes) {
  const keyPattern = new RegExp(`["']${route.replace(/\//g, "\\/")}["']\\s*:`);
  if (!keyPattern.test(registryText)) {
    errors.push(`Missing route "${route}" in src/guides/registry.ts`);
  }
  if (!keyPattern.test(idJoined)) {
    errors.push(`Missing Indonesian (id) guide for route "${route}" in src/guides/id/`);
  }
  if (!keyPattern.test(zhJoined)) {
    errors.push(`Missing Simplified Chinese (zh) guide for route "${route}" in src/guides/zh/`);
  }
}

// 3. Verify no stale route in WORKSPACE_ROUTES that no longer exists in src/app
const routeListMatches = [...registryText.matchAll(/^\s*"(\/[^"]*)",$/gm)].map((m) => m[1]);
for (const regRoute of routeListMatches) {
  if (!discoveredRoutes.has(regRoute)) {
    errors.push(`Stale route "${regRoute}" in src/guides/registry.ts has no matching src/app page.tsx`);
  }
}

// 4. Collect all tour targets referenced in src/guides/**/*.ts
const guideFiles = walk(guidesDir, (p) => p.endsWith(".ts"));
const referencedTargets = new Map();
for (const gf of guideFiles) {
  const content = fs.readFileSync(gf, "utf8");
  const rel = path.relative(frontendRoot, gf).replace(/\\/g, "/");
  if (content.includes("\u2014")) {
    errors.push(`Forbidden em-dash found in ${rel}`);
  }
  for (const m of content.matchAll(/target:\s*"([^"]+)"/g)) {
    for (const part of m[1].split("|").map((s) => s.trim()).filter(Boolean)) {
      if (!referencedTargets.has(part)) referencedTargets.set(part, []);
      referencedTargets.get(part).push(rel);
    }
  }
}

// 5. Collect all data-tour="..." anchors present in src/**/*.tsx
const tsxFiles = walk(srcDir, (p) => p.endsWith(".tsx"));
const domAnchors = new Set();
for (const tf of tsxFiles) {
  const content = fs.readFileSync(tf, "utf8");
  for (const m of content.matchAll(/data-tour="([a-z0-9-]+)"/g)) {
    domAnchors.add(m[1]);
  }
}

for (const [target, refs] of referencedTargets.entries()) {
  if (!domAnchors.has(target)) {
    errors.push(`Broken tour target "${target}" (referenced in ${refs.join(", ")}) has no matching data-tour="${target}" in src/**/*.tsx`);
  }
}

for (const anchor of domAnchors) {
  if (!referencedTargets.has(anchor)) {
    errors.push(`Orphaned data-tour="${anchor}" in TSX is not referenced by any tour step in src/guides/`);
  }
}

if (errors.length > 0) {
  console.error("[check-guides] Living Guide & Tour Sync FAILED:\n");
  for (const err of errors) console.error(`  - ${err}`);
  process.exit(1);
}

console.log(
  `[check-guides] OK: ${discoveredRoutes.size} routes covered in ID/ZH, ${referencedTargets.size} data-tour anchors verified.`
);
