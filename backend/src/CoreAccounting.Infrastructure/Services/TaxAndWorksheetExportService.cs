using ClosedXML.Excel;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CoreAccounting.Infrastructure.Services;

public static class TaxAndWorksheetExportService
{
    private static string Label(string id, string zh, string lang) => PdfDocumentLayout.Label(id, zh, lang);
    private static string SafeText(string? val) => ExcelExportService.SafeText(val);

    private static bool IsNonZeroRow(Worksheet10RowDto x) =>
        x.OpeningDebit != 0m || x.OpeningCredit != 0m || x.MutationDebit != 0m || x.MutationCredit != 0m
        || x.EndingDebit != 0m || x.EndingCredit != 0m;

    public static byte[] GenerateWorksheet10Xlsx(Company co, Worksheet10ReportDto r, string lang, SystemSetting? setting = null, bool hideZero = false)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add(ExportLocalizationHelper.SheetName("NeracaLajur10", "十栏工作底稿", lang));
        ws.Cell(1, 1).Value = ExcelExportService.CompanyHeader(co, lang);
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(2, 1).Value = Label($"Neraca Lajur 10 Kolom ({r.FromMonth:D2}-{r.ToMonth:D2}/{r.Year})", $"十栏工作底稿 ({r.Year}年 {r.FromMonth}-{r.ToMonth}月)", lang);
        ws.SheetView.FreezeRows(5);

        ws.Cell(4, 1).Value = Label("Kode", "代码", lang);
        ws.Range(4, 1, 5, 1).Merge();
        ws.Cell(4, 2).Value = Label("Nama Akun", "会计科目", lang);
        ws.Range(4, 2, 5, 2).Merge();

        string[] groupHdrs =
        [
            Label("Saldo Awal", "期初余额", lang),
            Label("Mutasi Periode", "本期发生额", lang),
            Label("Saldo Akhir", "期末余额", lang),
            Label("Laba Rugi", "利润表", lang),
            Label("Neraca", "资产负债表", lang)
        ];
        for (var g = 0; g < groupHdrs.Length; g++)
        {
            var colStart = 3 + g * 2;
            ws.Cell(4, colStart).Value = groupHdrs[g];
            ws.Range(4, colStart, 4, colStart + 1).Merge();
            ws.Cell(5, colStart).Value = Label("Debit", "借方", lang);
            ws.Cell(5, colStart + 1).Value = Label("Kredit", "贷方", lang);
        }

        var hdrRange = ws.Range(4, 1, 5, 12);
        hdrRange.Style.Font.Bold = true;
        hdrRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#F1F5F9");
        hdrRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        hdrRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        hdrRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        hdrRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        hdrRange.Style.Border.OutsideBorderColor = XLColor.FromHtml("#CBD5E1");
        hdrRange.Style.Border.InsideBorderColor = XLColor.FromHtml("#CBD5E1");

        var rows = hideZero ? r.Rows.Where(IsNonZeroRow).ToList() : r.Rows;
        var row = 6;
        var start = 6;
        foreach (var x in rows)
        {
            ws.Cell(row, 1).Value = SafeText(x.AccountCode);
            ws.Cell(row, 2).Value = SafeText(Label(x.NameId, x.NameZh, lang));
            decimal[] vals = [x.OpeningDebit, x.OpeningCredit, x.MutationDebit, x.MutationCredit, x.EndingDebit, x.EndingCredit, x.IncomeDebit, x.IncomeCredit, x.BalanceDebit, x.BalanceCredit];
            for (var c = 0; c < 10; c++) ExcelExportService.SetAmt(ws.Cell(row, 3 + c), vals[c]);
            row++;
        }

        var subRow = row++;
        ws.Cell(subRow, 2).Value = Label("Subtotal", "小计", lang);
        ws.Cell(subRow, 2).Style.Font.Bold = true;
        for (var c = 3; c <= 12; c++)
        {
            var col = XLHelper.GetColumnLetterFromNumber(c);
            ExcelExportService.SetFormulaAmt(ws.Cell(subRow, c), subRow > start ? $"SUM({col}{start}:{col}{subRow - 1})" : "0");
        }

        var profRow = row++;
        ws.Cell(profRow, 2).Value = Label("Laba / (Rugi) Periode Berjalan", "本期净利润 / (亏损)", lang);
        ws.Cell(profRow, 2).Style.Font.Bold = true;
        ExcelExportService.SetFormulaAmt(ws.Cell(profRow, 9), $"MAX(0,J{subRow}-I{subRow})");
        ExcelExportService.SetFormulaAmt(ws.Cell(profRow, 10), $"MAX(0,I{subRow}-J{subRow})");
        ExcelExportService.SetFormulaAmt(ws.Cell(profRow, 11), $"MAX(0,L{subRow}-K{subRow})");
        ExcelExportService.SetFormulaAmt(ws.Cell(profRow, 12), $"MAX(0,K{subRow}-L{subRow})");
        ws.Range(profRow, 1, profRow, 12).Style.Fill.BackgroundColor = XLColor.FromHtml("#F8FAFC");

        var finalRow = row;
        ws.Cell(finalRow, 2).Value = Label("Total Akhir (Seimbang)", "平衡合计", lang);
        ws.Cell(finalRow, 2).Style.Font.Bold = true;
        for (var c = 3; c <= 8; c++)
        {
            var col = XLHelper.GetColumnLetterFromNumber(c);
            ExcelExportService.SetFormulaAmt(ws.Cell(finalRow, c), $"{col}{subRow}");
        }
        for (var c = 9; c <= 12; c++)
        {
            var col = XLHelper.GetColumnLetterFromNumber(c);
            ExcelExportService.SetFormulaAmt(ws.Cell(finalRow, c), $"{col}{subRow}+{col}{profRow}");
        }
        ws.Range(finalRow, 1, finalRow, 12).Style.Fill.BackgroundColor = XLColor.FromHtml("#EFF6FF");

        ExcelExportService.WriteSheetFooter(ws, finalRow + 1, setting, lang);
        return ExcelExportService.ToBytes(wb);
    }

    public static byte[] GenerateWorksheet10Pdf(Company co, Worksheet10ReportDto r, string lang, SystemSetting? setting = null, bool hideZero = true)
    {
        var cfg = setting ?? new SystemSetting();
        var title = Label($"Neraca Lajur 10 Kolom ({r.FromMonth:D2}-{r.ToMonth:D2}/{r.Year})", $"十栏工作底稿 ({r.Year}年)", lang);
        var reportDate = new DateOnly(r.Year, r.ToMonth, DateTime.DaysInMonth(r.Year, r.ToMonth));
        var displayRows = hideZero ? r.Rows.Where(IsNonZeroRow).ToList() : r.Rows;

        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(14);
            page.DefaultTextStyle(PdfDocumentLayout.BaseStyle(6.4f));
            page.Header().Element(c => PdfDocumentLayout.HeaderBlock(c, co, cfg, title, cfg.DefaultCurrencyCode, lang));
            page.Content().PaddingTop(6).Column(col =>
            {
                col.Item().Table(t =>
                {
                    t.ColumnsDefinition(cols =>
                    {
                        cols.ConstantColumn(36);
                        cols.RelativeColumn(1.25f);
                        for (var i = 0; i < 10; i++) cols.RelativeColumn(1f);
                    });

                    t.Header(h =>
                    {
                        static IContainer HdrCell(IContainer c) =>
                            c.Background("#F1F5F9").Border(0.5f).BorderColor("#CBD5E1").Padding(2).AlignMiddle();

                        h.Cell().RowSpan(2).Element(HdrCell).Text(Label("Kode", "代码", lang)).SemiBold();
                        h.Cell().RowSpan(2).Element(HdrCell).Text(Label("Nama Akun", "会计科目", lang)).SemiBold();

                        string[] groupHdrs =
                        [
                            Label("Saldo Awal", "期初余额", lang),
                            Label("Mutasi Periode", "本期发生额", lang),
                            Label("Saldo Akhir", "期末余额", lang),
                            Label("Laba Rugi", "利润表", lang),
                            Label("Neraca", "资产负债表", lang)
                        ];
                        foreach (var g in groupHdrs)
                            h.Cell().ColumnSpan(2).Element(HdrCell).AlignCenter().Text(g).SemiBold();

                        for (var g = 0; g < 5; g++)
                        {
                            h.Cell().Element(HdrCell).AlignRight().Text(Label("Debit", "借方", lang)).SemiBold();
                            h.Cell().Element(HdrCell).AlignRight().Text(Label("Kredit", "贷方", lang)).SemiBold();
                        }
                    });

                    foreach (var row in displayRows)
                    {
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2).Text(row.AccountCode);
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2).Text(Label(row.NameId, row.NameZh, lang));
                        decimal[] vals = [row.OpeningDebit, row.OpeningCredit, row.MutationDebit, row.MutationCredit, row.EndingDebit, row.EndingCredit, row.IncomeDebit, row.IncomeCredit, row.BalanceDebit, row.BalanceCredit];
                        foreach (var v in vals) t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => PdfDocumentLayout.CellAmt(c, v));
                    }

                    t.Cell().ColumnSpan(2).Background("#F8FAFC").Padding(2.5f).Text(Label("Subtotal", "小计", lang)).SemiBold();
                    decimal[] subs = [r.TotalOpeningDebit, r.TotalOpeningCredit, r.TotalMutationDebit, r.TotalMutationCredit, r.TotalEndingDebit, r.TotalEndingCredit, r.SubtotalIncomeDebit, r.SubtotalIncomeCredit, r.SubtotalBalanceDebit, r.SubtotalBalanceCredit];
                    foreach (var v in subs) t.Cell().Background("#F8FAFC").Element(c => PdfDocumentLayout.CellAmt(c, v, true));

                    var np = r.NetProfitOrLoss;
                    t.Cell().ColumnSpan(2).Background("#F8FAFC").Padding(2.5f).Text(Label("Laba / (Rugi)", "本期净利润", lang)).SemiBold();
                    for (var i = 0; i < 6; i++) t.Cell().Background("#F8FAFC").Text(string.Empty);
                    t.Cell().Background("#F8FAFC").Element(c => PdfDocumentLayout.CellAmt(c, np >= 0m ? np : 0m, true));
                    t.Cell().Background("#F8FAFC").Element(c => PdfDocumentLayout.CellAmt(c, np < 0m ? Math.Abs(np) : 0m, true));
                    t.Cell().Background("#F8FAFC").Element(c => PdfDocumentLayout.CellAmt(c, np < 0m ? Math.Abs(np) : 0m, true));
                    t.Cell().Background("#F8FAFC").Element(c => PdfDocumentLayout.CellAmt(c, np >= 0m ? np : 0m, true));

                    t.Cell().ColumnSpan(2).Background("#EFF6FF").Padding(3).Text(Label("Total Akhir", "平衡合计", lang)).SemiBold();
                    decimal[] tots = [r.TotalOpeningDebit, r.TotalOpeningCredit, r.TotalMutationDebit, r.TotalMutationCredit, r.TotalEndingDebit, r.TotalEndingCredit, r.FinalIncomeDebit, r.FinalIncomeCredit, r.FinalBalanceDebit, r.FinalBalanceCredit];
                    foreach (var v in tots) t.Cell().Background("#EFF6FF").Element(c => PdfDocumentLayout.CellAmt(c, v, true));
                });
                col.Item().Element(c => PdfDocumentLayout.SignatureBlock(c, co, cfg, reportDate, lang));
            });
            page.Footer().Element(c => PdfDocumentLayout.FooterBlock(c, cfg, lang));
        })).GeneratePdf();
    }
}
