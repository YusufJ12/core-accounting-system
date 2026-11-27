using ClosedXML.Excel;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;

namespace CoreAccounting.Infrastructure.Services;

public static class ExcelExportService
{
    internal const string IdrFormat = "#,##0.00;[Red](#,##0.00);\"-\"";

    internal static string Label(string id, string zh, string lang) => PdfExportService.Label(id, zh, lang);

    internal static string CompanyHeader(Company co, string lang) =>
        lang.Equals("zh", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(co.NameZh)
            ? co.NameZh
            : lang.Equals("bilingual", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(co.NameZh)
            ? $"{co.Name} / {co.NameZh}"
            : co.Name;

    internal static void SetAmt(IXLCell cell, decimal value, bool bold = false)
    {
        cell.Value = value;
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
        ws.Cell(row + 1, 1).Value = $"{firm} | {note}";
        ws.Cell(row + 1, 1).Style.Font.FontColor = XLColor.FromHtml("#475569");
        ws.Cell(row + 1, 1).Style.Font.FontSize = 9;
    }

    public static byte[] GenerateIncomeStatementXlsx(Company co, IncomeStatementReportDto r, string lang, SystemSetting? setting = null)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("LabaRugi");
        ws.Cell(1, 1).Value = CompanyHeader(co, lang);
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(2, 1).Value = Label($"Laporan Laba Rugi ({r.FromMonth:D2}-{r.ToMonth:D2}/{r.Year})", $"利润表 ({r.Year}年 {r.FromMonth}-{r.ToMonth}月)", lang);

        ws.Cell(4, 1).Value = Label("Kode", "代码", lang);
        ws.Cell(4, 2).Value = Label("Nama Akun", "会计科目", lang);
        ws.Cell(4, 3).Value = Label("Jumlah (IDR)", "金额 (IDR)", lang);
        ws.Range(4, 1, 4, 3).Style.Font.Bold = true;
        ws.SheetView.FreezeRows(4);

        var row = 5;
        int WriteGroup(string id, string zh, IReadOnlyList<ReportAccountLineDto> lines, bool negateOther = false)
        {
            ws.Cell(row++, 1).Value = Label(id, zh, lang);
            var start = row;
            foreach (var l in lines)
            {
                var amt = negateOther && l.Section == Domain.Enums.ReportSection.OtherExpense ? -l.Amount : l.Amount;
                ws.Cell(row, 1).Value = l.AccountCode;
                ws.Cell(row, 2).Value = Label(l.NameId, l.NameZh, lang);
                SetAmt(ws.Cell(row, 3), amt);
                row++;
            }
            var totRow = row++;
            ws.Cell(totRow, 2).Value = Label($"Subtotal {id}", $"{zh}合计", lang);
            ws.Cell(totRow, 2).Style.Font.Bold = true;
            ws.Cell(totRow, 3).FormulaA1 = row - 1 >= start ? $"SUM(C{start}:C{totRow - 1})" : "0";
            ws.Cell(totRow, 3).Style.NumberFormat.Format = IdrFormat;
            ws.Cell(totRow, 3).Style.Font.Bold = true;
            return totRow;
        }

        var revTot = WriteGroup("Pendapatan Usaha", "营业收入", r.RevenueLines);
        var cogsTot = WriteGroup("HPP / COGS", "营业成本", r.CogsLines);
        var grossRow = row++;
        ws.Cell(grossRow, 2).Value = Label("Laba Kotor", "毛利润", lang);
        ws.Cell(grossRow, 2).Style.Font.Bold = true;
        ws.Cell(grossRow, 3).FormulaA1 = $"C{revTot}-C{cogsTot}";
        ws.Cell(grossRow, 3).Style.NumberFormat.Format = IdrFormat;
        ws.Cell(grossRow, 3).Style.Font.Bold = true;

        var expTot = WriteGroup("Beban Operasional", "营业费用", r.OperatingExpenseLines);
        var othTot = WriteGroup("Pendapatan/Beban Luar Usaha", "营业外收支", r.OtherIncomeExpenseLines, true);

        var netRow = row;
        ws.Cell(netRow, 2).Value = Label("Laba / (Rugi) Bersih", "净利润", lang);
        ws.Cell(netRow, 2).Style.Font.Bold = true;
        ws.Cell(netRow, 3).FormulaA1 = $"C{grossRow}-C{expTot}+C{othTot}";
        ws.Cell(netRow, 3).Style.NumberFormat.Format = IdrFormat;
        ws.Cell(netRow, 3).Style.Font.Bold = true;
        WriteSheetFooter(ws, netRow + 1, setting, lang);

        return ToBytes(wb);
    }

    public static byte[] GenerateBalanceSheetXlsx(Company co, BalanceSheetReportDto r, string lang, SystemSetting? setting = null)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Neraca");
        ws.Cell(1, 1).Value = CompanyHeader(co, lang);
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(2, 1).Value = Label($"Neraca Per {r.AsOfDate:yyyy-MM-dd}", $"资产负债表 (截至 {r.AsOfDate:yyyy-MM-dd})", lang);
        ws.Cell(4, 1).Value = Label("Kode", "代码", lang);
        ws.Cell(4, 2).Value = Label("Nama Akun", "会计科目", lang);
        ws.Cell(4, 3).Value = Label("Saldo (IDR)", "余额 (IDR)", lang);
        ws.Range(4, 1, 4, 3).Style.Font.Bold = true;
        ws.SheetView.FreezeRows(4);

        var row = 5;
        int WriteSec(string id, string zh, IReadOnlyList<ReportAccountLineDto> lines)
        {
            ws.Cell(row++, 1).Value = Label(id, zh, lang);
            var start = row;
            foreach (var l in lines)
            {
                ws.Cell(row, 1).Value = l.AccountCode;
                ws.Cell(row, 2).Value = Label(l.NameId, l.NameZh, lang);
                SetAmt(ws.Cell(row, 3), l.Amount);
                row++;
            }
            var tot = row++;
            ws.Cell(tot, 2).Value = Label($"Total {id}", $"{zh}合计", lang);
            ws.Cell(tot, 3).FormulaA1 = row - 1 >= start ? $"SUM(C{start}:C{tot - 1})" : "0";
            ws.Cell(tot, 3).Style.NumberFormat.Format = IdrFormat;
            ws.Cell(tot, 3).Style.Font.Bold = true;
            return tot;
        }

        var ca = WriteSec("Aset Lancar", "流动资产", r.CurrentAssets);
        var fa = WriteSec("Aset Tetap Bersih", "固定资产净值", r.FixedAndContraAssets);
        var totA = row++;
        ws.Cell(totA, 2).Value = Label("TOTAL ASET", "资产总计", lang);
        ws.Cell(totA, 3).FormulaA1 = $"C{ca}+C{fa}";
        ws.Cell(totA, 3).Style.NumberFormat.Format = IdrFormat;
        ws.Cell(totA, 3).Style.Font.Bold = true;

        var cl = WriteSec("Liabilitas Jangka Pendek", "流动负债", r.CurrentLiabilities);
        var ltl = WriteSec("Liabilitas Jangka Panjang", "长期负债", r.LongTermLiabilities);
        ws.Cell(row++, 1).Value = Label("Ekuitas", "所有者权益", lang);
        var eqStart = row;
        foreach (var l in r.EquityLines)
        {
            ws.Cell(row, 1).Value = l.AccountCode;
            ws.Cell(row, 2).Value = Label(l.NameId, l.NameZh, lang);
            SetAmt(ws.Cell(row, 3), l.Amount);
            row++;
        }
        ws.Cell(row, 1).Value = "313";
        ws.Cell(row, 2).Value = Label("Laba / (Rugi) Periode Berjalan", "本年净利润", lang);
        SetAmt(ws.Cell(row, 3), r.CurrentPeriodNetProfit);
        var eqEnd = row++;
        var totEq = row++;
        ws.Cell(totEq, 2).Value = Label("TOTAL LIABILITAS & EKUITAS", "负债及权益总计", lang);
        ws.Cell(totEq, 3).FormulaA1 = $"C{cl}+C{ltl}+SUM(C{eqStart}:C{eqEnd})";
        ws.Cell(totEq, 3).Style.NumberFormat.Format = IdrFormat;
        ws.Cell(totEq, 3).Style.Font.Bold = true;
        WriteSheetFooter(ws, totEq + 1, setting, lang);

        return ToBytes(wb);
    }

    public static byte[] GenerateWorksheet10Xlsx(Company co, Worksheet10ReportDto r, string lang, SystemSetting? setting = null)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("NeracaLajur10");
        ws.Cell(1, 1).Value = CompanyHeader(co, lang);
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(2, 1).Value = Label($"Neraca Lajur 10 Kolom ({r.FromMonth:D2}-{r.ToMonth:D2}/{r.Year})", $"十栏工作底稿 ({r.Year}年 {r.FromMonth}-{r.ToMonth}月)", lang);
        ws.SheetView.FreezeRows(4);

        string[] hdrs =
        [
            Label("Kode", "代码", lang),
            Label("Akun", "会计科目", lang),
            Label("Awal D", "期初借方", lang),
            Label("Awal K", "期初贷方", lang),
            Label("Mutasi D", "本期借方", lang),
            Label("Mutasi K", "本期贷方", lang),
            Label("Akhir D", "期末借方", lang),
            Label("Akhir K", "期末贷方", lang),
            Label("LR D", "损益借方", lang),
            Label("LR K", "损益贷方", lang),
            Label("Neraca D", "资负借方", lang),
            Label("Neraca K", "资负贷方", lang)
        ];
        for (var i = 0; i < hdrs.Length; i++) ws.Cell(4, i + 1).Value = hdrs[i];
        ws.Range(4, 1, 4, 12).Style.Font.Bold = true;

        var row = 5;
        var start = 5;
        foreach (var x in r.Rows)
        {
            ws.Cell(row, 1).Value = x.AccountCode;
            ws.Cell(row, 2).Value = Label(x.NameId, x.NameZh, lang);
            decimal[] vals = [x.OpeningDebit, x.OpeningCredit, x.MutationDebit, x.MutationCredit, x.EndingDebit, x.EndingCredit, x.IncomeDebit, x.IncomeCredit, x.BalanceDebit, x.BalanceCredit];
            for (var c = 0; c < 10; c++) SetAmt(ws.Cell(row, 3 + c), vals[c]);
            row++;
        }

        ws.Cell(row, 2).Value = Label("Subtotal", "小计", lang);
        ws.Cell(row, 2).Style.Font.Bold = true;
        for (var c = 3; c <= 12; c++)
        {
            var colLetter = XLHelper.GetColumnLetterFromNumber(c);
            ws.Cell(row, c).FormulaA1 = row - 1 >= start ? $"SUM({colLetter}{start}:{colLetter}{row - 1})" : "0";
            ws.Cell(row, c).Style.NumberFormat.Format = IdrFormat;
            ws.Cell(row, c).Style.Font.Bold = true;
        }
        WriteSheetFooter(ws, row + 1, setting, lang);
        return ToBytes(wb);
    }

    public static byte[] GenerateTaxReconciliationXlsx(Company co, CorporateTaxComputationDto r, string lang, SystemSetting? setting = null)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("RekonsiliasiFiskal");
        ws.Cell(1, 1).Value = CompanyHeader(co, lang);
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(2, 1).Value = Label($"SPT PPh Badan {r.TaxYear}", $"企业所得税纳税调整 ({r.TaxYear}年度)", lang);
        ws.SheetView.FreezeRows(4);

        string[] hdrs =
        [
            Label("Kode", "代码", lang),
            Label("Akun", "会计科目", lang),
            Label("Komersial", "会计金额", lang),
            Label("Koreksi (+)", "纳税调增", lang),
            Label("Koreksi (-)", "纳税调减", lang),
            Label("Fiskal", "税法金额", lang),
            Label("Keterangan", "调整依据", lang)
        ];
        for (var i = 0; i < hdrs.Length; i++) ws.Cell(4, i + 1).Value = hdrs[i];
        ws.Range(4, 1, 4, 7).Style.Font.Bold = true;

        var row = 5;
        foreach (var l in r.AccountReconciliations)
        {
            ws.Cell(row, 1).Value = l.AccountCode;
            ws.Cell(row, 2).Value = Label(l.NameId, l.NameZh, lang);
            SetAmt(ws.Cell(row, 3), l.CommercialAmount);
            SetAmt(ws.Cell(row, 4), l.PositiveCorrection);
            SetAmt(ws.Cell(row, 5), l.NegativeCorrection);
            SetAmt(ws.Cell(row, 6), l.FiscalAmount, true);
            ws.Cell(row, 7).Value = l.ReasonCode;
            row++;
        }

        row++;
        void SumRow(string id, string zh, decimal amt)
        {
            ws.Cell(row, 2).Value = Label(id, zh, lang);
            ws.Cell(row, 2).Style.Font.Bold = true;
            SetAmt(ws.Cell(row, 6), amt, true);
            row++;
        }
        SumRow("Penghasilan Neto Fiskal", "税法应税所得", r.FiscalNetIncome);
        SumRow("PKP (Dibulatkan Rp 1.000)", "应纳税所得额 (PKP)", r.TaxableIncomePkpRounded);
        SumRow("PPh Badan Terutang", "应纳企业所得税", r.CorporateTaxPayable);
        SumRow("PPh 29 Kurang / (28A Lebih) Bayar", "应补 PPh 29 / (应退 PPh 28A)", r.UnderOrOverPaymentAmount);
        WriteSheetFooter(ws, row, setting, lang);

        return ToBytes(wb);
    }
}
