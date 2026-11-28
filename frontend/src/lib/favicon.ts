import type { PublicSystemSettingsDto } from "@/types/accounting";

const BRAND_CACHE_KEY = "coreacc_public_brand_cache";

/** Builds a crisp SVG data URL badge using the configured brandShortCode. */
export function buildBadgeSvgDataUrl(shortCode: string): string {
  const clean = (shortCode || "CA").trim().slice(0, 4).toUpperCase() || "CA";
  const escaped = clean.replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;");
  const fontSize = clean.length >= 4 ? 19 : clean.length === 3 ? 22 : 27;
  const svg =
    `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 64 64">` +
    `<rect width="64" height="64" rx="12" fill="#1e3a8a"/>` +
    `<text x="32" y="34" dominant-baseline="central" text-anchor="middle" ` +
    `font-family="system-ui, -apple-system, sans-serif" font-weight="700" font-size="${fontSize}" fill="#ffffff">` +
    `${escaped}</text></svg>`;
  return `data:image/svg+xml;utf8,${encodeURIComponent(svg)}`;
}

/** Extracts the MIME type from a data URL, defaulting to image/png. */
export function extractDataUrlMime(dataUrl: string): string {
  const match = /^data:([^;,]+)[;,]/i.exec(dataUrl);
  return match ? match[1] : "image/png";
}

/** Updates and replaces browser favicon <link> tags in document.head immediately. */
export function applyBrowserFavicon(
  settings: Pick<PublicSystemSettingsDto, "faviconDataUrl" | "appLogoDataUrl" | "brandShortCode">
): void {
  if (typeof document === "undefined") return;
  const href = settings.faviconDataUrl || settings.appLogoDataUrl || buildBadgeSvgDataUrl(settings.brandShortCode);
  const mime = extractDataUrlMime(href);

  const existingBrandLink = document.head.querySelector<HTMLLinkElement>('link[data-brand-favicon="icon"]');
  if (document.head.dataset.brandFaviconHref === href && existingBrandLink) {
    return;
  }

  document.head
    .querySelectorAll<HTMLLinkElement>('link[rel="icon"]:not([data-brand-favicon]), link[rel="shortcut icon"]:not([data-brand-favicon])')
    .forEach((el) => {
      el.href = href;
      el.type = mime;
      el.removeAttribute("sizes");
    });

  document.head.querySelectorAll("link[data-brand-favicon]").forEach((el) => el.remove());

  const iconLink = document.createElement("link");
  iconLink.rel = "icon";
  iconLink.type = mime;
  iconLink.setAttribute("sizes", "any");
  iconLink.setAttribute("data-brand-favicon", "icon");
  iconLink.href = href;

  const shortcutLink = document.createElement("link");
  shortcutLink.rel = "shortcut icon";
  shortcutLink.type = mime;
  shortcutLink.setAttribute("data-brand-favicon", "shortcut");
  shortcutLink.href = href;

  document.head.appendChild(iconLink);
  document.head.appendChild(shortcutLink);
  document.head.dataset.brandFaviconHref = href;
}

type CachedBrandSubset = Pick<
  PublicSystemSettingsDto,
  | "appNameId"
  | "appNameZh"
  | "appSubtitleId"
  | "appSubtitleZh"
  | "brandShortCode"
  | "firmNameId"
  | "firmNameZh"
  | "firmLicenseNo"
  | "footerTextId"
  | "footerTextZh"
  | "supportContact"
  | "appLogoDataUrl"
  | "faviconDataUrl"
>;

/** Reads non-sensitive branding fields cached from the previous public settings fetch. */
export function readCachedPublicBranding(fallback: PublicSystemSettingsDto): PublicSystemSettingsDto {
  if (typeof window === "undefined") return fallback;
  try {
    const raw = localStorage.getItem(BRAND_CACHE_KEY);
    if (!raw) return fallback;
    const parsed = JSON.parse(raw) as Partial<CachedBrandSubset>;
    return {
      ...fallback,
      appNameId: typeof parsed.appNameId === "string" && parsed.appNameId ? parsed.appNameId : fallback.appNameId,
      appNameZh: typeof parsed.appNameZh === "string" ? parsed.appNameZh : fallback.appNameZh,
      appSubtitleId: typeof parsed.appSubtitleId === "string" ? parsed.appSubtitleId : fallback.appSubtitleId,
      appSubtitleZh: typeof parsed.appSubtitleZh === "string" ? parsed.appSubtitleZh : fallback.appSubtitleZh,
      brandShortCode: typeof parsed.brandShortCode === "string" ? parsed.brandShortCode : fallback.brandShortCode,
      firmNameId: typeof parsed.firmNameId === "string" ? parsed.firmNameId : fallback.firmNameId,
      firmNameZh: typeof parsed.firmNameZh === "string" ? parsed.firmNameZh : fallback.firmNameZh,
      firmLicenseNo: typeof parsed.firmLicenseNo === "string" ? parsed.firmLicenseNo : fallback.firmLicenseNo,
      footerTextId: typeof parsed.footerTextId === "string" ? parsed.footerTextId : fallback.footerTextId,
      footerTextZh: typeof parsed.footerTextZh === "string" ? parsed.footerTextZh : fallback.footerTextZh,
      supportContact: typeof parsed.supportContact === "string" ? parsed.supportContact : fallback.supportContact,
      appLogoDataUrl: parsed.appLogoDataUrl === null || typeof parsed.appLogoDataUrl === "string" ? parsed.appLogoDataUrl : fallback.appLogoDataUrl,
      faviconDataUrl: parsed.faviconDataUrl === null || typeof parsed.faviconDataUrl === "string" ? parsed.faviconDataUrl : fallback.faviconDataUrl,
    };
  } catch {
    return fallback;
  }
}

/** Persists non-sensitive branding fields in localStorage to eliminate reload icon flash. */
export function writeCachedPublicBranding(pub: PublicSystemSettingsDto): void {
  if (typeof window === "undefined") return;
  try {
    const subset: CachedBrandSubset = {
      appNameId: pub.appNameId,
      appNameZh: pub.appNameZh,
      appSubtitleId: pub.appSubtitleId,
      appSubtitleZh: pub.appSubtitleZh,
      brandShortCode: pub.brandShortCode,
      firmNameId: pub.firmNameId,
      firmNameZh: pub.firmNameZh,
      firmLicenseNo: pub.firmLicenseNo,
      footerTextId: pub.footerTextId,
      footerTextZh: pub.footerTextZh,
      supportContact: pub.supportContact,
      appLogoDataUrl: pub.appLogoDataUrl,
      faviconDataUrl: pub.faviconDataUrl,
    };
    localStorage.setItem(BRAND_CACHE_KEY, JSON.stringify(subset));
  } catch {
    // ignore storage quota errors
  }
}
