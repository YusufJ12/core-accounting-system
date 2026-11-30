using System.Globalization;
using System.Text;
using ClosedXML.Excel;

namespace CoreAccounting.Infrastructure.Services;

internal sealed record ParsedImportRow(
    int RowNumber,
    DateOnly? EntryDate,
    string ReferenceNo,
    string Description,
    string AccountCode,
    string? ProjectCode,
    decimal Debit,
    decimal Credit,
    string? ParseError);

public static class JournalImportFileParser
{
    public const int MaxImportRows = 10_000;

    internal static List<ParsedImportRow> ParseRows(string fileName, byte[] content) =>
        fileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase)
            ? ParseXlsxRows(content)
            : ParseDelimitedRows(content);

    public static bool TryParseAmount(string? raw, out decimal value)
    {
        value = 0m;
        if (string.IsNullOrWhiteSpace(raw))
            return true;

        var clean = raw.Trim().Trim('"').Replace(" ", string.Empty);
        if (clean.StartsWith("Rp", StringComparison.OrdinalIgnoreCase))
            clean = clean[2..].Trim();

        if (clean.Length == 0 || clean == "-")
            return true;

        var dotCount = clean.Count(c => c == '.');
        var commaCount = clean.Count(c => c == ',');

        if (dotCount > 0 && commaCount > 0)
        {
            clean = clean.LastIndexOf(',') > clean.LastIndexOf('.')
                ? clean.Replace(".", string.Empty).Replace(',', '.')
                : clean.Replace(",", string.Empty);
        }
        else if (commaCount > 1)
        {
            clean = clean.Replace(",", string.Empty);
        }
        else if (dotCount > 1)
        {
            clean = clean.Replace(".", string.Empty);
        }
        else if (commaCount == 1)
        {
            var parts = clean.Split(',');
            clean = parts[1].Length <= 2
                ? clean.Replace(',', '.')
                : parts[1].Length == 3 && parts[0].Length > 0 && parts[0] != "0" && parts[0] != "-0"
                    ? clean.Replace(",", string.Empty)
                    : clean.Replace(',', '.');
        }
        else if (dotCount == 1)
        {
            var parts = clean.Split('.');
            if (parts[1].Length == 3 && parts[0].Length > 0 && parts[0] != "0" && parts[0] != "-0")
                clean = clean.Replace(".", string.Empty);
        }

        return decimal.TryParse(clean, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value);
    }

    public static List<string> ParseCsvLine(string line, char delimiter)
    {
        var fields = new List<string>();
        var sb = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (inQuotes)
            {
                if (ch == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    {
                        sb.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    sb.Append(ch);
                }
            }
            else if (ch == '"' && sb.Length == 0)
            {
                inQuotes = true;
            }
            else if (ch == delimiter)
            {
                fields.Add(sb.ToString());
                sb.Clear();
            }
            else
            {
                sb.Append(ch);
            }
        }

        fields.Add(sb.ToString());
        return fields;
    }

    private static List<ParsedImportRow> ParseXlsxRows(byte[] content)
    {
        var list = new List<ParsedImportRow>();
        using var ms = new MemoryStream(content, writable: false);
        using var wb = new XLWorkbook(ms);
        var ws = wb.Worksheets.First();
        var lastRow = ws.LastRowUsed()?.RowNumber() ?? 0;

        for (var r = 2; r <= lastRow; r++)
        {
            var rawDate = ws.Cell(r, 1).GetValue<string>().Trim();
            var refNo = ws.Cell(r, 2).GetValue<string>().Trim();
            var desc = ws.Cell(r, 3).GetValue<string>().Trim();
            var accCode = ws.Cell(r, 4).GetValue<string>().Trim();
            var projCode = ws.Cell(r, 5).GetValue<string>().Trim();

            if (string.IsNullOrWhiteSpace(rawDate) && string.IsNullOrWhiteSpace(accCode))
                continue;

            if (list.Count >= MaxImportRows)
                throw new InvalidOperationException($"Jumlah baris melebihi batas maksimum {MaxImportRows:N0} baris per berkas.");

            DateOnly? parsedDate = ws.Cell(r, 1).DataType == XLDataType.DateTime
                ? DateOnly.FromDateTime(ws.Cell(r, 1).GetDateTime())
                : ParseDateString(rawDate);

            var debitOk = TryReadExcelCellDecimal(ws.Cell(r, 6), out var debit);
            var creditOk = TryReadExcelCellDecimal(ws.Cell(r, 7), out var credit);

            list.Add(BuildParsedRow(
                r, parsedDate, refNo, desc, accCode,
                string.IsNullOrWhiteSpace(projCode) ? null : projCode,
                debit, credit, debitOk && creditOk));
        }

        return list;
    }

    private static List<ParsedImportRow> ParseDelimitedRows(byte[] content)
    {
        var list = new List<ParsedImportRow>();
        using var ms = new MemoryStream(content, writable: false);
        using var reader = new StreamReader(ms, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        var rowNum = 0;
        char? sep = null;

        while (!reader.EndOfStream)
        {
            var line = reader.ReadLine();
            rowNum++;
            if (string.IsNullOrWhiteSpace(line)) continue;
            if (sep is null)
            {
                sep = DetectDelimiter(line);
                continue;
            }

            if (list.Count >= MaxImportRows)
                throw new InvalidOperationException($"Jumlah baris melebihi batas maksimum {MaxImportRows:N0} baris per berkas.");

            var cols = ParseCsvLine(line, sep.Value);
            if (cols.Count < 4)
            {
                list.Add(new ParsedImportRow(
                    rowNum, null, string.Empty, string.Empty, string.Empty, null, 0m, 0m,
                    "Jumlah kolom minimal 7 (Tanggal, NoRef, Keterangan, KodeAkun, KodeProyek, Debit, Kredit)."));
                continue;
            }

            var dateStr = cols[0].Trim();
            var refNo = cols.Count > 1 ? cols[1].Trim() : string.Empty;
            var desc = cols.Count > 2 ? cols[2].Trim() : string.Empty;
            var accCode = cols.Count > 3 ? cols[3].Trim() : string.Empty;
            var projCode = cols.Count > 4 ? cols[4].Trim() : string.Empty;
            var debitOk = cols.Count <= 5 || TryParseAmount(cols[5], out _);
            var creditOk = cols.Count <= 6 || TryParseAmount(cols[6], out _);
            decimal debit = 0m, credit = 0m;
            if (cols.Count > 5) debitOk = TryParseAmount(cols[5], out debit);
            if (cols.Count > 6) creditOk = TryParseAmount(cols[6], out credit);

            list.Add(BuildParsedRow(
                rowNum, ParseDateString(dateStr), refNo, desc, accCode,
                string.IsNullOrWhiteSpace(projCode) ? null : projCode,
                debit, credit, debitOk && creditOk));
        }

        return list;
    }

    internal static bool TryReadExcelCellDecimal(IXLCell cell, out decimal value)
    {
        if (cell.IsEmpty())
        {
            value = 0m;
            return true;
        }

        if (cell.Value.IsNumber)
        {
            value = Convert.ToDecimal(cell.Value.GetNumber());
            return true;
        }

        return TryParseAmount(cell.GetValue<string>(), out value);
    }

    private static char DetectDelimiter(string headerLine)
    {
        if (headerLine.Contains('\t')) return '\t';
        if (headerLine.Contains(';')) return ';';
        return ',';
    }

    private static ParsedImportRow BuildParsedRow(
        int rowNumber, DateOnly? date, string refNo, string desc, string accCode,
        string? projCode, decimal debit, decimal credit, bool amountsValid)
    {
        string? err = null;
        if (!date.HasValue) err = "Format tanggal tidak valid (gunakan YYYY-MM-DD).";
        else if (string.IsNullOrWhiteSpace(refNo)) err = "Kolom NoRef wajib diisi agar pasangan baris Debit & Kredit dapat dikelompokkan.";
        else if (string.IsNullOrWhiteSpace(accCode)) err = "Kode akun wajib diisi.";
        else if (!amountsValid) err = "Format nominal Debit/Kredit tidak valid (harus berupa angka).";

        return new ParsedImportRow(rowNumber, date, refNo, desc, accCode, projCode, debit, credit, err);
    }

    private static DateOnly? ParseDateString(string s)
    {
        if (DateOnly.TryParseExact(s, ["yyyy-MM-dd", "dd/MM/yyyy", "dd-MM-yyyy", "M/d/yyyy"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
            return d;
        return DateOnly.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out d) ? d : null;
    }
}
