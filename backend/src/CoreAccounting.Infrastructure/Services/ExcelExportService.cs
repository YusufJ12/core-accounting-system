using ClosedXML.Excel;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;

namespace CoreAccounting.Infrastructure.Services;

public static class ExcelExportService
{
    internal const string IdrFormat = "#,##0.00;[Red](#,##0.00);\"-\"";

    internal static string Label(string id, string zh, string lang) => PdfExportService.Label(id, zh, lang);

    internal static string SafeText(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        var first = value[0];
        if (first is '=' or '+' or '-' or '@' or '\t' or '\r')
            return "'" + value;
        return value;
    }

    internal static string CompanyHeader(Company co, string lang) =>
        SafeText(lang.Equals("zh", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(co.NameZh)
            ? co.NameZh
            : lang.Equals("bilingual", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(co.NameZh)
            ? $"{co.Name} / {co.NameZh}"
            : co.Name);

    internal static void SetAmt(IXLCell cell, decimal value, bool bold = false)
    {
        cell.Value = value;
        cell.Style.NumberFormat.Format = IdrFormat;
        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        if (bold) cell.Style.Font.Bold = true;
    }

    internal static void SetFormulaAmt(IXLCell cell, string formulaA1, bool bold = true)
    {
        cell.FormulaA1 = formulaA1;
        cell.Style.NumberFormat.Format = IdrFormat;
        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        if (bold) cell.Style.Font.Bold = true;
    }

    internal static byte[] ToBytes(XLWorkbook wb)
    {
        foreach (var ws in wb.Worksheets)
        {
            ws.Columns().AdjustToContents();
            foreach (var col in ws.ColumnsUsed())
                col.Width = Math.Min(60, col.Width + 4);
        }
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    internal static void WriteSheetFooter(IXLWorksheet ws, int row, SystemSetting? setting, string lang)
    {
        var s = setting ?? new SystemSetting();
        var firm = Label(s.FirmNameId, s.FirmNameZh, lang);
        var note = Label(s.PdfFooterNoteId, s.PdfFooterNoteZh, lang);
        ws.Cell(row + 1, 1).Value = SafeText($"{firm} | {note}");
        ws.Cell(row + 1, 1).Style.Font.FontColor = XLColor.FromHtml("#475569");
        ws.Cell(row + 1, 1).Style.Font.FontSize = 9;
    }

    public static byte[] GenerateIncomeStatementXlsx(Company co, IncomeStatementReportDto r, string lang, SystemSetting? setting = null)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add(ExportLocalizationHelper.SheetName("LabaRugi", "利润表", lang));
        ws.Cell(1, 1).Value = CompanyHeader(co, lang);
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(2, 1).Value = Label($"Laporan Laba Rugi ({r.FromMonth:D2}-{r.ToMonth:D2}/{r.Year})", $"利润表 ({r.Year}年 {r.FromMonth}-{r.ToMonth}月)", lang);

        ws.Cell(4, 1).Value = Label("Kode", "代码", lang);
        ws.Cell(4, 2).Value = Label("Nama Akun", "会计科目", lang);
        ws.Cell(4, 3).Value = Label("Jumlah (IDR)", "金额 (IDR)", lang);
        ws.Range(4, 1, 4, 3).Style.Font.Bold = true;
        ws.Range(4, 1, 4, 3).Style.Fill.BackgroundColor = XLColor.FromHtml("#F1F5F9");
        ws.SheetView.FreezeRows(4);

        var row = 5;
        int WriteGroup(string id, string zh, IReadOnlyList<ReportAccountLineDto> lines, bool negateOther = false)
        {
            ws.Cell(row, 1).Value = Label(id, zh, lang);
            ws.Cell(row, 1).Style.Font.Bold = true;
            row++;
            var start = row;
            foreach (var l in lines)
            {
                var amt = negateOther && l.Section == Domain.Enums.ReportSection.OtherExpense ? -l.Amount : l.Amount;
                ws.Cell(row, 1).Value = SafeText(l.AccountCode);
                ws.Cell(row, 2).Value = SafeText(Label(l.NameId, l.NameZh, lang));
                SetAmt(ws.Cell(row, 3), amt);
                row++;
            }
            var totRow = row++;
            ws.Cell(totRow, 2).Value = Label($"Subtotal {id}", $"{zh}合计", lang);
            ws.Cell(totRow, 2).Style.Font.Bold = true;
            SetFormulaAmt(ws.Cell(totRow, 3), totRow > start ? $"SUM(C{start}:C{totRow - 1})" : "0");
            return totRow;
        }

        var revTot = WriteGroup("Pendapatan Usaha", "营业收入", r.RevenueLines);
        var cogsTot = WriteGroup("HPP / COGS", "营业成本", r.CogsLines);
        var grossRow = row++;
        ws.Cell(grossRow, 2).Value = Label("Laba Kotor", "毛利润", lang);
        ws.Cell(grossRow, 2).Style.Font.Bold = true;
        SetFormulaAmt(ws.Cell(grossRow, 3), $"C{revTot}-C{cogsTot}");

        var expTot = WriteGroup("Beban Operasional", "营业费用", r.OperatingExpenseLines);
        var opRow = row++;
        ws.Cell(opRow, 2).Value = Label("Laba / (Rugi) Usaha", "营业利润", lang);
        ws.Cell(opRow, 2).Style.Font.Bold = true;
        SetFormulaAmt(ws.Cell(opRow, 3), $"C{grossRow}-C{expTot}");

        var othTot = WriteGroup("Pendapatan/Beban Luar Usaha", "营业外收支", r.OtherIncomeExpenseLines, true);
        var pbtRow = row++;
        ws.Cell(pbtRow, 2).Value = Label("Laba / (Rugi) Sebelum Pajak", "税前利润", lang);
        ws.Cell(pbtRow, 2).Style.Font.Bold = true;
        SetFormulaAmt(ws.Cell(pbtRow, 3), $"C{opRow}+C{othTot}");

        var taxTot = WriteGroup("Beban Pajak Penghasilan", "所得税费用", r.TaxExpenseLines);

        var netRow = row;
        ws.Cell(netRow, 2).Value = Label("Laba / (Rugi) Bersih", "净利润", lang);
        ws.Cell(netRow, 2).Style.Font.Bold = true;
        SetFormulaAmt(ws.Cell(netRow, 3), $"C{pbtRow}-C{taxTot}");
        ws.Range(netRow, 1, netRow, 3).Style.Fill.BackgroundColor = XLColor.FromHtml("#EFF6FF");
        WriteSheetFooter(ws, netRow + 1, setting, lang);

        return ToBytes(wb);
    }

    public static byte[] GenerateBalanceSheetXlsx(Company co, BalanceSheetReportDto r, string lang, SystemSetting? setting = null)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add(ExportLocalizationHelper.SheetName("Neraca", "资产负债表", lang));
        ws.Cell(1, 1).Value = CompanyHeader(co, lang);
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(2, 1).Value = Label($"Neraca Per {r.AsOfDate:yyyy-MM-dd}", $"资产负债表 (截至 {r.AsOfDate:yyyy-MM-dd})", lang);
        ws.Cell(4, 1).Value = Label("Kode", "代码", lang);
        ws.Cell(4, 2).Value = Label("Nama Akun", "会计科目", lang);
        ws.Cell(4, 3).Value = Label("Saldo (IDR)", "余额 (IDR)", lang);
        ws.Range(4, 1, 4, 3).Style.Font.Bold = true;
        ws.Range(4, 1, 4, 3).Style.Fill.BackgroundColor = XLColor.FromHtml("#F1F5F9");
        ws.SheetView.FreezeRows(4);

        var row = 5;
        int WriteSec(string id, string zh, IReadOnlyList<ReportAccountLineDto> lines)
        {
            ws.Cell(row, 1).Value = Label(id, zh, lang);
            ws.Cell(row, 1).Style.Font.Bold = true;
            row++;
            var start = row;
            foreach (var l in lines)
            {
                ws.Cell(row, 1).Value = SafeText(l.AccountCode);
                ws.Cell(row, 2).Value = SafeText(Label(l.NameId, l.NameZh, lang));
                SetAmt(ws.Cell(row, 3), l.Amount);
                row++;
            }
            var tot = row++;
            ws.Cell(tot, 2).Value = Label($"Total {id}", $"{zh}合计", lang);
            ws.Cell(tot, 2).Style.Font.Bold = true;
            SetFormulaAmt(ws.Cell(tot, 3), tot > start ? $"SUM(C{start}:C{tot - 1})" : "0");
            return tot;
        }

        var ca = WriteSec("Aset Lancar", "流动资产", r.CurrentAssets);
        var fa = WriteSec("Aset Tetap Bersih", "固定资产净值", r.FixedAndContraAssets);
        var totA = row++;
        ws.Cell(totA, 2).Value = Label("TOTAL ASET", "资产总计", lang);
        ws.Cell(totA, 2).Style.Font.Bold = true;
        SetFormulaAmt(ws.Cell(totA, 3), $"C{ca}+C{fa}");
        ws.Range(totA, 1, totA, 3).Style.Fill.BackgroundColor = XLColor.FromHtml("#EFF6FF");

        var cl = WriteSec("Liabilitas Jangka Pendek", "流动负债", r.CurrentLiabilities);
        var ltl = WriteSec("Liabilitas Jangka Panjang", "长期负债", r.LongTermLiabilities);
        ws.Cell(row, 1).Value = Label("Ekuitas", "所有者权益", lang);
        ws.Cell(row, 1).Style.Font.Bold = true;
        row++;
        var eqStart = row;
        foreach (var l in r.EquityLines)
        {
            ws.Cell(row, 1).Value = SafeText(l.AccountCode);
            ws.Cell(row, 2).Value = SafeText(Label(l.NameId, l.NameZh, lang));
            SetAmt(ws.Cell(row, 3), l.Amount);
            row++;
        }
        ws.Cell(row, 1).Value = "313";
        ws.Cell(row, 2).Value = Label("Laba / (Rugi) Periode Berjalan", "本年净利润", lang);
        SetAmt(ws.Cell(row, 3), r.CurrentPeriodNetProfit);
        var eqEnd = row++;
        var totEq = row++;
        ws.Cell(totEq, 2).Value = Label("TOTAL LIABILITAS & EKUITAS", "负债及权益总计", lang);
        ws.Cell(totEq, 2).Style.Font.Bold = true;
        SetFormulaAmt(ws.Cell(totEq, 3), $"C{cl}+C{ltl}+SUM(C{eqStart}:C{eqEnd})");
        ws.Range(totEq, 1, totEq, 3).Style.Fill.BackgroundColor = XLColor.FromHtml("#EFF6FF");
        WriteSheetFooter(ws, totEq + 1, setting, lang);

        return ToBytes(wb);
    }

    public static byte[] GenerateWorksheet10Xlsx(Company co, Worksheet10ReportDto r, string lang, SystemSetting? setting = null, bool hideZero = false) =>
        TaxAndWorksheetExportService.GenerateWorksheet10Xlsx(co, r, lang, setting, hideZero);

    public static byte[] GenerateTaxReconciliationXlsx(Company co, CorporateTaxComputationDto r, string lang, SystemSetting? setting = null) =>
        TaxReconciliationExportService.GenerateTaxReconciliationXlsx(co, r, lang, setting);
}
