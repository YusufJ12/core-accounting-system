using ClosedXML.Excel;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CoreAccounting.Infrastructure.Services;

public static class VoucherAndMatrixExportService
{
    private static string Label(string id, string zh, string lang) => PdfExportService.Label(id, zh, lang);

    public static byte[] GenerateJournalListPdf(
        Company co,
        IReadOnlyList<JournalEntryDto> items,
        int year,
        int? month,
        string lang,
        SystemSetting? setting = null)
    {
        var cfg = setting ?? new SystemSetting();
        var periodTag = month.HasValue ? $"{month.Value:D2}/{year}" : $"{year}";
        var title = Label($"Daftar Jurnal Umum ({periodTag})", $"记账凭证序时账 ({periodTag})", lang);

        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(20);
            page.DefaultTextStyle(PdfExportService.BaseStyle(7.5f));
            page.Header().Element(c => PdfExportService.HeaderBlock(c, co, cfg, title, Label("Rincian Transaksi Jurnal", "记账凭证明细清单", lang), lang));
            page.Content().PaddingTop(8).Table(t =>
            {
                t.ColumnsDefinition(cols =>
                {
                    cols.ConstantColumn(72);
                    cols.ConstantColumn(54);
                    cols.ConstantColumn(62);
                    cols.ConstantColumn(48);
                    cols.RelativeColumn(1.2f);
                    cols.ConstantColumn(46);
                    cols.RelativeColumn(1.4f);
                    cols.ConstantColumn(78);
                    cols.ConstantColumn(78);
                });

                string[] hdrs =
                [
                    Label("No. Jurnal", "凭证号", lang),
                    Label("Tanggal", "日期", lang),
                    Label("Referensi", "单据号", lang),
                    Label("Status", "状态", lang),
                    Label("Akun", "会计科目", lang),
                    Label("Proyek", "项目", lang),
                    Label("Uraian", "摘要", lang),
                    Label("Debit", "借方", lang),
                    Label("Kredit", "贷方", lang)
                ];
                foreach (var h in hdrs)
                    t.Cell().Background("#F1F5F9").BorderBottom(0.75f).BorderColor("#CBD5E1").Padding(3).Text(h).SemiBold();

                decimal totD = 0m, totC = 0m;
                foreach (var j in items)
                {
                    foreach (var l in j.Lines)
                    {
                        totD += l.Debit;
                        totC += l.Credit;
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2).Text(j.JournalNumber);
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2).Text(j.EntryDate.ToString("yyyy-MM-dd"));
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2).Text(j.ReferenceNo);
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2).Text(j.Status.ToString());
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2).Text($"{l.AccountCode} - {Label(l.AccountNameId, l.AccountNameZh, lang)}");
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2).Text(l.ProjectCode ?? "-");
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2).Text(string.IsNullOrWhiteSpace(l.Description) ? j.Description : l.Description);
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => PdfExportService.CellAmt(c, l.Debit));
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => PdfExportService.CellAmt(c, l.Credit));
                    }
                }

                t.Cell().ColumnSpan(7).Background("#EFF6FF").Padding(4).Text(Label("Total Keseluruhan", "借贷总计", lang)).SemiBold();
                t.Cell().Background("#EFF6FF").Element(c => PdfExportService.CellAmt(c, totD, true));
                t.Cell().Background("#EFF6FF").Element(c => PdfExportService.CellAmt(c, totC, true));
            });
            page.Footer().Element(c => PdfExportService.FooterBlock(c, cfg, lang));
        })).GeneratePdf();
    }

    public static byte[] GenerateJournalVoucherPdf(Company co, JournalEntryDto j, string lang, SystemSetting? setting = null)
    {
        var cfg = setting ?? new SystemSetting();
        var title = Label($"Bukti Jurnal Umum ({j.JournalNumber})", $"记账凭证单 ({j.JournalNumber})", lang);

        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(24);
            page.DefaultTextStyle(PdfExportService.BaseStyle(8.5f));
            page.Header().Element(c => PdfExportService.HeaderBlock(c, co, cfg, title, $"{Label("Referensi", "单据号", lang)}: {j.ReferenceNo}", lang));
            page.Content().PaddingTop(10).Column(col =>
            {
                col.Spacing(10);
                col.Item().Background("#F8FAFC").Border(0.75f).BorderColor("#CBD5E1").Padding(8).Row(r =>
                {
                    r.RelativeItem().Column(c1 =>
                    {
                        c1.Item().Text($"{Label("Tanggal", "日期", lang)}: {j.EntryDate:yyyy-MM-dd}");
                        c1.Item().Text($"{Label("Keterangan", "摘要", lang)}: {j.Description}");
                    });
                    r.ConstantItem(190).Column(c2 =>
                    {
                        c2.Item().Text($"{Label("Status", "状态", lang)}: {j.Status}");
                        c2.Item().Text($"{Label("Sumber", "来源", lang)}: {j.SourceType}");
                    });
                });

                col.Item().Table(t =>
                {
                    t.ColumnsDefinition(cols =>
                    {
                        cols.ConstantColumn(60);
                        cols.RelativeColumn(1.4f);
                        cols.ConstantColumn(52);
                        cols.RelativeColumn(1.4f);
                        cols.ConstantColumn(88);
                        cols.ConstantColumn(88);
                    });

                    string[] hdrs =
                    [
                        Label("Kode", "科目代码", lang),
                        Label("Nama Akun", "会计科目", lang),
                        Label("Proyek", "项目", lang),
                        Label("Uraian Baris", "分录摘要", lang),
                        Label("Debit", "借方", lang),
                        Label("Kredit", "贷方", lang)
                    ];
                    foreach (var h in hdrs)
                        t.Cell().Background("#F1F5F9").BorderBottom(0.75f).BorderColor("#CBD5E1").Padding(4).Text(h).SemiBold();

                    foreach (var l in j.Lines)
                    {
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(3).Text(l.AccountCode);
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(3).Text(Label(l.AccountNameId, l.AccountNameZh, lang));
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(3).Text(l.ProjectCode ?? "-");
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(3).Text(l.Description);
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => PdfExportService.CellAmt(c, l.Debit));
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => PdfExportService.CellAmt(c, l.Credit));
                    }

                    t.Cell().ColumnSpan(4).Background("#EFF6FF").Padding(4).Text(Label("Total Debit / Kredit", "借贷合计", lang)).SemiBold();
                    t.Cell().Background("#EFF6FF").Element(c => PdfExportService.CellAmt(c, j.TotalDebit, true));
                    t.Cell().Background("#EFF6FF").Element(c => PdfExportService.CellAmt(c, j.TotalCredit, true));
                });

                if (!string.IsNullOrWhiteSpace(j.ReviewNote))
                    col.Item().Border(0.75f).BorderColor("#F59E0B").Background("#FFFBEB").Padding(6)
                        .Text($"{Label("Catatan Review", "审核批注", lang)}: {j.ReviewNote}");

                col.Item().PaddingTop(18).Row(sig =>
                {
                    void SigBox(string roleId, string roleZh, string name)
                    {
                        sig.RelativeItem().Column(box =>
                        {
                            box.Item().AlignCenter().Text(Label(roleId, roleZh, lang)).FontSize(8f).FontColor("#475569");
                            box.Item().Height(36);
                            box.Item().AlignCenter().Text(string.IsNullOrWhiteSpace(name) ? "( __________________ )" : name).SemiBold();
                        });
                    }
                    SigBox("Dibuat Oleh", "制单人", j.CreatedByName);
                    SigBox("Diperiksa Oleh", "复核人", j.ReviewedByName ?? string.Empty);
                    var approverName = !string.IsNullOrWhiteSpace(co.SignatoryName)
                        ? co.SignatoryName
                        : cfg.DefaultSignatoryName;
                    SigBox("Disetujui Oleh", "批准人", approverName);
                });
            });
            page.Footer().Element(c => PdfExportService.FooterBlock(c, cfg, lang));
        })).GeneratePdf();
    }

    public static byte[] GenerateIncomeStatement12mPdf(Company co, IncomeStatement12MonthDto r, string lang, SystemSetting? setting = null)
    {
        var cfg = setting ?? new SystemSetting();
        var title = Label($"Laba Rugi Matriks 12 Bulan ({r.Year})", $"年度12个月损益矩阵表 ({r.Year}年)", lang);

        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(16);
            page.DefaultTextStyle(PdfExportService.BaseStyle(6.5f));
            page.Header().Element(c => PdfExportService.HeaderBlock(c, co, cfg, title, Label("Ekualisasi Peredaran Usaha & Biaya Bulanan", "月度收支汇总与税务比对", lang), lang));
            page.Content().PaddingTop(6).Table(t =>
            {
                t.ColumnsDefinition(cols =>
                {
                    cols.ConstantColumn(36);
                    cols.RelativeColumn(1.5f);
                    for (var m = 0; m < 12; m++) cols.RelativeColumn(0.8f);
                    cols.RelativeColumn(1f);
                });

                t.Cell().Background("#F1F5F9").Padding(2).Text(Label("Kode", "代码", lang)).SemiBold();
                t.Cell().Background("#F1F5F9").Padding(2).Text(Label("Akun", "会计科目", lang)).SemiBold();
                for (var m = 1; m <= 12; m++) t.Cell().Background("#F1F5F9").AlignRight().Padding(2).Text($"{m:D2}").SemiBold();
                t.Cell().Background("#F1F5F9").AlignRight().Padding(2).Text(Label("Total", "全年合计", lang)).SemiBold();

                foreach (var row in r.Rows.Where(x => x.AnnualTotal != 0m))
                {
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2).Text(row.AccountCode);
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2).Text(Label(row.NameId, row.NameZh, lang));
                    foreach (var val in row.Months)
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => PdfExportService.CellAmt(c, val));
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => PdfExportService.CellAmt(c, row.AnnualTotal, true));
                }

                t.Cell().ColumnSpan(2).Background("#EFF6FF").Padding(3).Text(Label("Laba / (Rugi) Bersih", "净利润", lang)).SemiBold();
                foreach (var tot in r.MonthlyNetProfitTotals)
                    t.Cell().Background("#EFF6FF").Element(c => PdfExportService.CellAmt(c, tot, true));
                t.Cell().Background("#EFF6FF").Element(c => PdfExportService.CellAmt(c, r.AnnualNetProfit, true));
            });
            page.Footer().Element(c => PdfExportService.FooterBlock(c, cfg, lang));
        })).GeneratePdf();
    }

    public static byte[] GenerateIncomeStatement12mXlsx(Company co, IncomeStatement12MonthDto r, string lang, SystemSetting? setting = null)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("LabaRugi12Bln");
        ws.Cell(1, 1).Value = ExcelExportService.CompanyHeader(co, lang);
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(2, 1).Value = Label($"Laba Rugi 12 Bulan ({r.Year})", $"12个月利润矩阵表 ({r.Year}年)", lang);

        ws.Cell(4, 1).Value = Label("Kode", "代码", lang);
        ws.Cell(4, 2).Value = Label("Nama Akun", "会计科目", lang);
        for (var m = 1; m <= 12; m++) ws.Cell(4, 2 + m).Value = $"{m:D2}/{r.Year}";
        ws.Cell(4, 15).Value = Label("Total Setahun", "全年合计", lang);
        ws.Range(4, 1, 4, 15).Style.Font.Bold = true;
        ws.Range(4, 1, 4, 15).Style.Fill.BackgroundColor = XLColor.FromHtml("#F1F5F9");
        ws.SheetView.FreezeRows(4);

        var row = 5;
        foreach (var item in r.Rows.Where(x => x.AnnualTotal != 0m))
        {
            ws.Cell(row, 1).Value = item.AccountCode;
            ws.Cell(row, 2).Value = Label(item.NameId, item.NameZh, lang);
            for (var m = 0; m < 12; m++) ExcelExportService.SetAmt(ws.Cell(row, 3 + m), item.Months[m]);
            ws.Cell(row, 15).FormulaA1 = $"SUM(C{row}:N{row})";
            ws.Cell(row, 15).Style.NumberFormat.Format = ExcelExportService.IdrFormat;
            ws.Cell(row, 15).Style.Font.Bold = true;
            row++;
        }

        ws.Cell(row, 2).Value = Label("Laba / (Rugi) Bersih", "净利润", lang);
        ws.Cell(row, 2).Style.Font.Bold = true;
        for (var m = 0; m < 12; m++) ExcelExportService.SetAmt(ws.Cell(row, 3 + m), r.MonthlyNetProfitTotals[m], true);
        ws.Cell(row, 15).FormulaA1 = $"SUM(C{row}:N{row})";
        ws.Cell(row, 15).Style.NumberFormat.Format = ExcelExportService.IdrFormat;
        ws.Cell(row, 15).Style.Font.Bold = true;
        ws.Range(row, 1, row, 15).Style.Fill.BackgroundColor = XLColor.FromHtml("#EFF6FF");

        ExcelExportService.WriteSheetFooter(ws, row + 1, setting, lang);
        return ExcelExportService.ToBytes(wb);
    }
}
