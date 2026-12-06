using ClosedXML.Excel;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CoreAccounting.Infrastructure.Services;

public static class LedgerExportService
{
    private const string IdrFormat = "#,##0.00;[Red](#,##0.00);\"-\"";

    private static string Label(string id, string zh, string lang) => PdfExportService.Label(id, zh, lang);

    private static string CompanyHeader(Company co, string lang) =>
        lang.Equals("zh", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(co.NameZh)
            ? co.NameZh
            : lang.Equals("bilingual", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(co.NameZh)
            ? $"{co.Name} / {co.NameZh}"
            : co.Name;

    private static void SetAmt(IXLCell cell, decimal value, bool bold = false)
    {
        cell.Value = value;
        cell.Style.NumberFormat.Format = IdrFormat;
        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        if (bold) cell.Style.Font.Bold = true;
    }

    private static byte[] FinishWorkbook(XLWorkbook wb, IXLWorksheet ws, int footerRow, SystemSetting? setting, string lang)
    {
        var s = setting ?? new SystemSetting();
        ws.Cell(footerRow, 1).Value = $"{Label(s.FirmNameId, s.FirmNameZh, lang)} | {Label(s.PdfFooterNoteId, s.PdfFooterNoteZh, lang)}";
        ws.Cell(footerRow, 1).Style.Font.FontColor = XLColor.FromHtml("#475569");
        ws.Cell(footerRow, 1).Style.Font.FontSize = 9;

        ws.Columns().AdjustToContents();
        foreach (var col in ws.ColumnsUsed())
            col.Width = Math.Min(60, col.Width + 4);

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public static byte[] GenerateGeneralLedgerPdf(Company co, GeneralLedgerReportDto r, string lang, SystemSetting? setting = null, bool separatePagePerAccount = true)
    {
        var cfg = setting ?? new SystemSetting();
        var title = Label(
            $"Buku Besar ({r.FromMonth:D2}-{r.ToMonth:D2}/{r.Year})",
            $"总分类账 ({r.Year}年 {r.FromMonth}-{r.ToMonth}月)",
            lang);

        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(20);
            page.DefaultTextStyle(PdfExportService.BaseStyle(8f));
            page.Header().Element(c => PdfExportService.HeaderBlock(c, co, cfg, title, Label("Rincian Mutasi & Saldo Berjalan", "明细变动与逐笔余额", lang), lang));
            page.Content().PaddingTop(8).Column(col =>
            {
                col.Spacing(8);
                if (r.Accounts.Count == 0)
                {
                    col.Item().Text(Label("Tidak ada mutasi pada periode ini.", "本期无账务变动。", lang)).FontColor("#475569");
                    return;
                }

                for (var idx = 0; idx < r.Accounts.Count; idx++)
                {
                    if (separatePagePerAccount && idx > 0)
                        col.Item().PageBreak();

                    var acc = r.Accounts[idx];
                    col.Item().Table(t =>
                    {
                        t.ColumnsDefinition(cols =>
                        {
                            cols.ConstantColumn(60);
                            cols.ConstantColumn(78);
                            cols.ConstantColumn(72);
                            cols.ConstantColumn(55);
                            cols.RelativeColumn();
                            cols.ConstantColumn(90);
                            cols.ConstantColumn(90);
                            cols.ConstantColumn(96);
                        });

                        t.Header(h =>
                        {
                            h.Cell().ColumnSpan(5).Background("#EFF6FF").Padding(4)
                                .Text($"{acc.AccountCode} - {Label(acc.NameId, acc.NameZh, lang)}").SemiBold().FontColor("#1E3A8A");
                            h.Cell().ColumnSpan(3).Background("#EFF6FF").AlignRight().Padding(4)
                                .Text($"{Label("Saldo Awal", "期初余额", lang)}: {PdfExportService.Fmt(acc.OpeningBalance)}").SemiBold();

                            string[] hdrs =
                            [
                                Label("Tanggal", "日期", lang), Label("No. Jurnal", "凭证号", lang),
                                Label("Referensi", "单据号", lang), Label("Proyek", "项目", lang),
                                Label("Keterangan", "摘要", lang), Label("Debit", "借方", lang),
                                Label("Kredit", "贷方", lang), Label("Saldo", "余额", lang)
                            ];
                            for (var hi = 0; hi < hdrs.Length; hi++)
                            {
                                var hc = h.Cell().Background("#F1F5F9").BorderBottom(0.75f).BorderColor("#CBD5E1").Padding(3);
                                if (hi >= 5) hc.AlignRight().Text(hdrs[hi]).SemiBold();
                                else hc.Text(hdrs[hi]).SemiBold();
                            }
                        });

                        foreach (var m in acc.Mutations)
                        {
                            t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(m.EntryDate.ToString("yyyy-MM-dd"));
                            t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(m.JournalNumber);
                            t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(m.ReferenceNo);
                            t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(m.ProjectCode ?? "-");
                            t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(m.Description);
                            t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => PdfExportService.CellAmt(c, m.Debit));
                            t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => PdfExportService.CellAmt(c, m.Credit));
                            t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => PdfExportService.CellAmt(c, m.RunningBalance));
                        }

                        t.Cell().ColumnSpan(5).Background("#F8FAFC").Padding(3.5f).Text(Label("Subtotal & Saldo Akhir", "本期合计与期末余额", lang)).SemiBold();
                        t.Cell().Background("#F8FAFC").Element(c => PdfExportService.CellAmt(c, acc.TotalDebit, true));
                        t.Cell().Background("#F8FAFC").Element(c => PdfExportService.CellAmt(c, acc.TotalCredit, true));
                        t.Cell().Background("#F8FAFC").Element(c => PdfExportService.CellAmt(c, acc.EndingBalance, true));
                    });
                }
            });
            page.Footer().Element(c => PdfExportService.FooterBlock(c, cfg, lang));
        })).GeneratePdf();
    }

    public static byte[] GenerateGeneralLedgerXlsx(Company co, GeneralLedgerReportDto r, string lang, SystemSetting? setting = null)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add(ExportLocalizationHelper.SheetName("BukuBesar", "总分类账", lang));
        ws.Cell(1, 1).Value = CompanyHeader(co, lang);
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(2, 1).Value = Label(
            $"Buku Besar ({r.FromMonth:D2}-{r.ToMonth:D2}/{r.Year})",
            $"总分类账 ({r.Year}年 {r.FromMonth}-{r.ToMonth}月)",
            lang);

        string[] hdrs =
        [
            Label("Kode Akun", "科目代码", lang),
            Label("Nama Akun", "科目名称", lang),
            Label("Tanggal", "日期", lang),
            Label("No. Jurnal", "凭证号", lang),
            Label("Referensi", "单据号", lang),
            Label("Proyek", "项目", lang),
            Label("Keterangan", "摘要", lang),
            Label("Debit", "借方", lang),
            Label("Kredit", "贷方", lang),
            Label("Saldo Berjalan", "逐笔余额", lang)
        ];
        for (var i = 0; i < hdrs.Length; i++) ws.Cell(4, i + 1).Value = hdrs[i];
        ws.Range(4, 1, 4, hdrs.Length).Style.Font.Bold = true;
        ws.Range(4, 1, 4, hdrs.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#F1F5F9");
        ws.SheetView.FreezeRows(4);

        var row = 5;
        foreach (var acc in r.Accounts)
        {
            var accLabel = ExcelExportService.SafeText(Label(acc.NameId, acc.NameZh, lang));
            ws.Cell(row, 1).Value = ExcelExportService.SafeText(acc.AccountCode);
            ws.Cell(row, 2).Value = accLabel;
            ws.Cell(row, 7).Value = Label("Saldo Awal", "期初余额", lang);
            ws.Range(row, 1, row, 10).Style.Fill.BackgroundColor = XLColor.FromHtml("#EFF6FF");
            ws.Range(row, 1, row, 7).Style.Font.Bold = true;
            SetAmt(ws.Cell(row, 10), acc.OpeningBalance, true);
            row++;

            var mutStart = row;
            foreach (var m in acc.Mutations)
            {
                ws.Cell(row, 1).Value = ExcelExportService.SafeText(acc.AccountCode);
                ws.Cell(row, 2).Value = accLabel;
                ws.Cell(row, 3).Value = m.EntryDate.ToString("yyyy-MM-dd");
                ws.Cell(row, 4).Value = ExcelExportService.SafeText(m.JournalNumber);
                ws.Cell(row, 5).Value = ExcelExportService.SafeText(m.ReferenceNo);
                ws.Cell(row, 6).Value = ExcelExportService.SafeText(m.ProjectCode);
                ws.Cell(row, 7).Value = ExcelExportService.SafeText(m.Description);
                SetAmt(ws.Cell(row, 8), m.Debit);
                SetAmt(ws.Cell(row, 9), m.Credit);
                SetAmt(ws.Cell(row, 10), m.RunningBalance);
                row++;
            }

            ws.Cell(row, 1).Value = acc.AccountCode;
            ws.Cell(row, 7).Value = Label("Subtotal & Saldo Akhir", "本期合计与期末余额", lang);
            ws.Cell(row, 7).Style.Font.Bold = true;
            ws.Cell(row, 8).FormulaA1 = row - 1 >= mutStart ? $"SUM(H{mutStart}:H{row - 1})" : "0";
            ws.Cell(row, 8).Style.NumberFormat.Format = IdrFormat;
            ws.Cell(row, 8).Style.Font.Bold = true;
            ws.Cell(row, 9).FormulaA1 = row - 1 >= mutStart ? $"SUM(I{mutStart}:I{row - 1})" : "0";
            ws.Cell(row, 9).Style.NumberFormat.Format = IdrFormat;
            ws.Cell(row, 9).Style.Font.Bold = true;
            SetAmt(ws.Cell(row, 10), acc.EndingBalance, true);
            ws.Range(row, 1, row, 10).Style.Fill.BackgroundColor = XLColor.FromHtml("#F8FAFC");
            row += 2;
        }

        return FinishWorkbook(wb, ws, row, setting, lang);
    }

    public static byte[] GenerateJournalListXlsx(
        Company co,
        IReadOnlyList<JournalEntryDto> items,
        int year,
        int? month,
        string lang,
        SystemSetting? setting = null,
        bool includeNotes = true)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add(ExportLocalizationHelper.SheetName("DaftarJurnal", "记账凭证序时账", lang));
        ws.Cell(1, 1).Value = CompanyHeader(co, lang);
        ws.Cell(1, 1).Style.Font.Bold = true;
        var periodTag = month.HasValue ? $"{month.Value:D2}/{year}" : $"{year}";
        ws.Cell(2, 1).Value = Label($"Daftar Jurnal Umum ({periodTag})", $"记账凭证序时账 ({periodTag})", lang);

        string[] hdrs =
        [
            Label("No. Jurnal", "凭证号", lang),
            Label("Tanggal", "日期", lang),
            Label("Referensi", "单据号", lang),
            Label("Status", "状态", lang),
            Label("Kode Akun", "科目代码", lang),
            Label("Nama Akun", "科目名称", lang),
            Label("Proyek", "项目", lang),
            Label("Keterangan Baris", "分录摘要", lang),
            Label("Debit", "借方", lang),
            Label("Kredit", "贷方", lang)
        ];
        for (var i = 0; i < hdrs.Length; i++) ws.Cell(4, i + 1).Value = hdrs[i];
        ws.Range(4, 1, 4, hdrs.Length).Style.Font.Bold = true;
        ws.Range(4, 1, 4, hdrs.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#F1F5F9");
        ws.SheetView.FreezeRows(4);

        var row = 5;
        var start = row;
        foreach (var j in items)
        {
            foreach (var l in j.Lines)
            {
                ws.Cell(row, 1).Value = ExcelExportService.SafeText(j.JournalNumber);
                ws.Cell(row, 2).Value = j.EntryDate.ToString("yyyy-MM-dd");
                ws.Cell(row, 3).Value = ExcelExportService.SafeText(j.ReferenceNo);
                ws.Cell(row, 4).Value = ExcelExportService.SafeText(ExportLocalizationHelper.JournalStatusLabel(j.Status, lang));
                ws.Cell(row, 5).Value = ExcelExportService.SafeText(l.AccountCode);
                ws.Cell(row, 6).Value = ExcelExportService.SafeText(Label(l.AccountNameId, l.AccountNameZh, lang));
                ws.Cell(row, 7).Value = ExcelExportService.SafeText(l.ProjectCode);
                ws.Cell(row, 8).Value = ExcelExportService.SafeText(!includeNotes || string.IsNullOrWhiteSpace(l.Description) ? j.Description : l.Description);
                SetAmt(ws.Cell(row, 9), l.Debit);
                SetAmt(ws.Cell(row, 10), l.Credit);
                row++;
            }
        }

        ws.Cell(row, 8).Value = Label("Total", "合计", lang);
        ws.Cell(row, 8).Style.Font.Bold = true;
        ws.Cell(row, 9).FormulaA1 = row - 1 >= start ? $"SUM(I{start}:I{row - 1})" : "0";
        ws.Cell(row, 9).Style.NumberFormat.Format = IdrFormat;
        ws.Cell(row, 9).Style.Font.Bold = true;
        ws.Cell(row, 10).FormulaA1 = row - 1 >= start ? $"SUM(J{start}:J{row - 1})" : "0";
        ws.Cell(row, 10).Style.NumberFormat.Format = IdrFormat;
        ws.Cell(row, 10).Style.Font.Bold = true;

        return FinishWorkbook(wb, ws, row + 2, setting, lang);
    }
}
