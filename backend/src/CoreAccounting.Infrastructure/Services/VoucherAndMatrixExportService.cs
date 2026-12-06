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
    private static string SafeText(string? val) => ExcelExportService.SafeText(val);

    public static byte[] GenerateJournalListPdf(
        Company co, IReadOnlyList<JournalEntryDto> items, int year, int? month, string lang, SystemSetting? setting = null, bool includeNotes = true)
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
                    cols.ConstantColumn(72); cols.ConstantColumn(54); cols.ConstantColumn(62);
                    cols.ConstantColumn(48); cols.RelativeColumn(1.2f); cols.ConstantColumn(46);
                    cols.RelativeColumn(1.4f); cols.ConstantColumn(86); cols.ConstantColumn(86);
                });

                t.Header(h =>
                {
                    string[] hdrs =
                    [
                        Label("No. Jurnal", "凭证号", lang), Label("Tanggal", "日期", lang),
                        Label("Referensi", "单据号", lang), Label("Status", "状态", lang),
                        Label("Akun", "会计科目", lang), Label("Proyek", "项目", lang),
                        Label("Uraian", "摘要", lang), Label("Debit", "借方", lang), Label("Kredit", "贷方", lang)
                    ];
                    for (var hi = 0; hi < hdrs.Length; hi++)
                    {
                        var hc = h.Cell().Background("#F1F5F9").BorderBottom(0.75f).BorderColor("#CBD5E1").Padding(3);
                        if (hi >= 7) hc.AlignRight().Text(hdrs[hi]).SemiBold();
                        else hc.Text(hdrs[hi]).SemiBold();
                    }
                });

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
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2).Text(ExportLocalizationHelper.JournalStatusLabel(j.Status, lang));
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2).Text($"{l.AccountCode} - {Label(l.AccountNameId, l.AccountNameZh, lang)}");
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2).Text(l.ProjectCode ?? "-");
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2).Text(!includeNotes || string.IsNullOrWhiteSpace(l.Description) ? j.Description : l.Description);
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

    public static byte[] GenerateJournalVoucherPdf(Company co, JournalEntryDto j, string lang, SystemSetting? setting = null, bool includeNotes = true)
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
                        c2.Item().Text($"{Label("Status", "状态", lang)}: {ExportLocalizationHelper.JournalStatusLabel(j.Status, lang)}");
                        c2.Item().Text($"{Label("Sumber", "来源", lang)}: {ExportLocalizationHelper.JournalSourceLabel(j.SourceType, lang)}");
                    });
                });

                col.Item().Table(t =>
                {
                    t.ColumnsDefinition(cols =>
                    {
                        cols.ConstantColumn(60); cols.RelativeColumn(includeNotes ? 1.4f : 2.8f); cols.ConstantColumn(52);
                        if (includeNotes) cols.RelativeColumn(1.4f);
                        cols.ConstantColumn(90); cols.ConstantColumn(90);
                    });

                    t.Header(h =>
                    {
                        var hdrs = new List<string> { Label("Kode", "科目代码", lang), Label("Nama Akun", "会计科目", lang), Label("Proyek", "项目", lang) };
                        if (includeNotes) hdrs.Add(Label("Uraian Baris", "分录摘要", lang));
                        hdrs.Add(Label("Debit", "借方", lang)); hdrs.Add(Label("Kredit", "贷方", lang));
                        for (var i = 0; i < hdrs.Count; i++)
                        {
                            var cell = h.Cell().Background("#F1F5F9").BorderBottom(0.75f).BorderColor("#CBD5E1").Padding(4);
                            if (i >= hdrs.Count - 2) cell.AlignRight().Text(hdrs[i]).SemiBold();
                            else cell.Text(hdrs[i]).SemiBold();
                        }
                    });

                    foreach (var l in j.Lines)
                    {
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(3).Text(l.AccountCode);
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(3).Text(Label(l.AccountNameId, l.AccountNameZh, lang));
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(3).Text(l.ProjectCode ?? "-");
                        if (includeNotes) t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(3).Text(l.Description);
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => PdfExportService.CellAmt(c, l.Debit));
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => PdfExportService.CellAmt(c, l.Credit));
                    }

                    t.Cell().ColumnSpan((uint)(includeNotes ? 4 : 3)).Background("#EFF6FF").Padding(4).Text(Label("Total Debit / Kredit", "借贷合计", lang)).SemiBold();
                    t.Cell().Background("#EFF6FF").Element(c => PdfExportService.CellAmt(c, j.TotalDebit, true));
                    t.Cell().Background("#EFF6FF").Element(c => PdfExportService.CellAmt(c, j.TotalCredit, true));
                });

                if (includeNotes && !string.IsNullOrWhiteSpace(j.ReviewNote))
                    col.Item().Border(0.75f).BorderColor("#F59E0B").Background("#FFFBEB").Padding(6)
                        .Text($"{Label("Catatan Review", "审核批注", lang)}: {j.ReviewNote}");

                if (cfg.ShowPdfSignatureBlock)
                {
                    col.Item().PaddingTop(18).ShowEntire().Row(sig =>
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
                        var approverName = !string.IsNullOrWhiteSpace(co.SignatoryName) ? co.SignatoryName : cfg.DefaultSignatoryName;
                        SigBox("Disetujui Oleh", "批准人", approverName);
                    });
                }
            });
            page.Footer().Element(c => PdfExportService.FooterBlock(c, cfg, lang));
        })).GeneratePdf();
    }

    public static byte[] GenerateIncomeStatement12mPdf(Company co, IncomeStatement12MonthDto r, string lang, SystemSetting? setting = null)
    {
        var cfg = setting ?? new SystemSetting();
        var title = Label($"Laba Rugi Matriks 12 Bulan ({r.Year})", $"年度12个月损益矩阵表 ({r.Year}年)", lang);
        var otherMonths = r.MonthlyOtherNetTotals ?? new decimal[12];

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
                    cols.ConstantColumn(36); cols.RelativeColumn(1.5f);
                    for (var m = 0; m < 12; m++) cols.RelativeColumn(0.8f);
                    cols.RelativeColumn(1f);
                });

                t.Header(h =>
                {
                    h.Cell().Background("#F1F5F9").Padding(2).Text(Label("Kode", "代码", lang)).SemiBold();
                    h.Cell().Background("#F1F5F9").Padding(2).Text(Label("Akun", "会计科目", lang)).SemiBold();
                    for (var m = 1; m <= 12; m++) h.Cell().Background("#F1F5F9").AlignRight().Padding(2).Text($"{m:D2}").SemiBold();
                    h.Cell().Background("#F1F5F9").AlignRight().Padding(2).Text(Label("Total", "全年合计", lang)).SemiBold();
                });

                foreach (var row in r.Rows.Where(x => x.Months.Any(v => v != 0m)))
                {
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2).Text(row.AccountCode);
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2).Text(Label(row.NameId, row.NameZh, lang));
                    foreach (var val in row.Months)
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => PdfExportService.CellAmt(c, val));
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => PdfExportService.CellAmt(c, row.AnnualTotal, true));
                }

                void SummaryRow(string id, string zh, IReadOnlyList<decimal> monthly, decimal annual, string bg)
                {
                    t.Cell().ColumnSpan(2).Background(bg).Padding(2.5f).Text(Label(id, zh, lang)).SemiBold();
                    foreach (var v in monthly) t.Cell().Background(bg).Element(c => PdfExportService.CellAmt(c, v, true));
                    t.Cell().Background(bg).Element(c => PdfExportService.CellAmt(c, annual, true));
                }

                SummaryRow("Pendapatan Usaha", "营业收入合计", r.MonthlyRevenueTotals, r.AnnualRevenue, "#F8FAFC");
                SummaryRow("HPP / COGS", "营业成本合计", r.MonthlyCogsTotals, r.AnnualCogs, "#F8FAFC");
                SummaryRow("Beban Operasional", "营业费用合计", r.MonthlyExpenseTotals, r.AnnualExpense, "#F8FAFC");
                if (otherMonths.Any(v => v != 0m))
                    SummaryRow("Luar Usaha & Pajak (Neto)", "营业外收支及税费净额", otherMonths, r.AnnualOtherNet, "#F8FAFC");
                SummaryRow("Laba / (Rugi) Bersih", "净利润", r.MonthlyNetProfitTotals, r.AnnualNetProfit, "#EFF6FF");
            });
            page.Footer().Element(c => PdfExportService.FooterBlock(c, cfg, lang));
        })).GeneratePdf();
    }

    public static byte[] GenerateIncomeStatement12mXlsx(Company co, IncomeStatement12MonthDto r, string lang, SystemSetting? setting = null)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add(ExportLocalizationHelper.SheetName("LabaRugi12Bln", "12个月利润矩阵", lang));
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
        foreach (var item in r.Rows.Where(x => x.Months.Any(v => v != 0m)))
        {
            ws.Cell(row, 1).Value = SafeText(item.AccountCode);
            ws.Cell(row, 2).Value = SafeText(Label(item.NameId, item.NameZh, lang));
            for (var m = 0; m < 12; m++) ExcelExportService.SetAmt(ws.Cell(row, 3 + m), item.Months[m]);
            ExcelExportService.SetFormulaAmt(ws.Cell(row, 15), $"SUM(C{row}:N{row})");
            row++;
        }

        void WriteSummary(string id, string zh, IReadOnlyList<decimal> monthly, string? fillHex = null)
        {
            ws.Cell(row, 2).Value = Label(id, zh, lang);
            ws.Cell(row, 2).Style.Font.Bold = true;
            for (var m = 0; m < 12; m++) ExcelExportService.SetAmt(ws.Cell(row, 3 + m), monthly[m], true);
            ExcelExportService.SetFormulaAmt(ws.Cell(row, 15), $"SUM(C{row}:N{row})");
            if (fillHex != null) ws.Range(row, 1, row, 15).Style.Fill.BackgroundColor = XLColor.FromHtml(fillHex);
            row++;
        }

        WriteSummary("Pendapatan Usaha", "营业收入合计", r.MonthlyRevenueTotals, "#F8FAFC");
        WriteSummary("HPP / COGS", "营业成本合计", r.MonthlyCogsTotals, "#F8FAFC");
        WriteSummary("Beban Operasional", "营业费用合计", r.MonthlyExpenseTotals, "#F8FAFC");
        var otherMonths = r.MonthlyOtherNetTotals ?? new decimal[12];
        if (otherMonths.Any(v => v != 0m))
            WriteSummary("Luar Usaha & Pajak (Neto)", "营业外收支及税费净额", otherMonths, "#F8FAFC");
        WriteSummary("Laba / (Rugi) Bersih", "净利润", r.MonthlyNetProfitTotals, "#EFF6FF");

        ExcelExportService.WriteSheetFooter(ws, row, setting, lang);
        return ExcelExportService.ToBytes(wb);
    }
}
