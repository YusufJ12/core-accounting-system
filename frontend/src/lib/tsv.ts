import { numberToIdrInput, parseAmountInput } from "@/lib/format";

export interface ParsedWorksheetRow {
  entryDate: string;
  referenceNo: string;
  description: string;
  cells: Record<string, string>;
}

/**
 * RFC-4180 tab-delimited parser for Excel clipboard data.
 * Preserves quoted multiline cells (Alt+Enter) and unescapes doubled quotes ("" -> ").
 */
export function parseTsvMatrix(raw: string): string[][] {
  const rows: string[][] = [];
  let row: string[] = [];
  let cell = "";
  let inQuotes = false;

  for (let i = 0; i < raw.length; i++) {
    const ch = raw[i];
    if (inQuotes) {
      if (ch === '"') {
        if (raw[i + 1] === '"') {
          cell += '"';
          i++;
        } else {
          inQuotes = false;
        }
      } else {
        cell += ch;
      }
      continue;
    }

    if (ch === '"' && cell.length === 0) {
      inQuotes = true;
    } else if (ch === "\t") {
      row.push(cell);
      cell = "";
    } else if (ch === "\r" || ch === "\n") {
      if (ch === "\r" && raw[i + 1] === "\n") i++;
      row.push(cell);
      rows.push(row);
      row = [];
      cell = "";
    } else {
      cell += ch;
    }
  }

  if (cell.length > 0 || row.length > 0) {
    row.push(cell);
    rows.push(row);
  }
  return rows;
}

const ISO_DATE_RE = /^(\d{4})[-/](\d{1,2})[-/](\d{1,2})$/;
const DMY_DATE_RE = /^(\d{1,2})[-/](\d{1,2})[-/](\d{4})$/;

function toIsoDateOrNull(raw: string): string | null {
  const s = raw.trim();
  const iso = ISO_DATE_RE.exec(s);
  if (iso) {
    const m = Number(iso[2]);
    const d = Number(iso[3]);
    if (m >= 1 && m <= 12 && d >= 1 && d <= 31) {
      return `${iso[1]}-${String(m).padStart(2, "0")}-${String(d).padStart(2, "0")}`;
    }
  }
  const dmy = DMY_DATE_RE.exec(s);
  if (dmy) {
    const d = Number(dmy[1]);
    const m = Number(dmy[2]);
    if (m >= 1 && m <= 12 && d >= 1 && d <= 31) {
      return `${dmy[3]}-${String(m).padStart(2, "0")}-${String(d).padStart(2, "0")}`;
    }
  }
  return null;
}

export function flattenCellText(raw: string, maxLength: number): string {
  const cleaned = raw
    .split(/\r?\n|\r/)
    .map((part) => part.trim())
    .filter((part) => part.length > 0)
    .join(" | ")
    .replace(/\s+/g, " ")
    .trim();
  if (cleaned.length <= maxLength) return cleaned;
  return `${cleaned.slice(0, Math.max(0, maxLength - 3)).trimEnd()}...`;
}

const SKIP_HEADS = new Set(["TANGGAL", "DATE", "TGL", "日期", "TOTAL", "JUMLAH", "SUBTOTAL", "合计"]);

export function parseWorksheetPasteRows(
  rawText: string,
  columns: { id: string }[],
  fallbackDate: string
): ParsedWorksheetRow[] {
  const matrix = parseTsvMatrix(rawText);
  const parsed: ParsedWorksheetRow[] = [];

  for (const rawRow of matrix) {
    if (rawRow.every((c) => c.trim().length === 0)) continue;

    // Auto-trim 1 leading blank margin column if col 1 starts with a valid date or header
    const parts =
      rawRow.length > 1 &&
      rawRow[0].trim().length === 0 &&
      (toIsoDateOrNull(rawRow[1]) !== null || SKIP_HEADS.has(rawRow[1].trim().toUpperCase()))
        ? rawRow.slice(1)
        : rawRow;

    const c0 = (parts[0] ?? "").trim().toUpperCase();
    const c1 = (parts[1] ?? "").trim().toUpperCase();
    if (SKIP_HEADS.has(c0) || c1 === "TOTAL" || c1 === "合计") continue;

    const isoDate = toIsoDateOrNull(parts[0] ?? "") ?? fallbackDate;
    const referenceNo = flattenCellText(parts[1] ?? "", 80);
    const description = flattenCellText(parts[2] ?? "", 300);

    const cells: Record<string, string> = {};
    let hasAmount = false;
    columns.forEach((col, i) => {
      const num = parseAmountInput(parts[3 + i] ?? "");
      if (num > 0) {
        cells[col.id] = numberToIdrInput(num);
        hasAmount = true;
      }
    });

    // Skip section title / bank heading rows that contain neither amount nor description with date
    if (!hasAmount && toIsoDateOrNull(parts[0] ?? "") === null && description.length === 0) continue;

    parsed.push({ entryDate: isoDate, referenceNo, description, cells });
  }

  return parsed;
}
