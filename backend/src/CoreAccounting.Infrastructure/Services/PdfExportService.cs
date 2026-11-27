using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CoreAccounting.Infrastructure.Services;

public static class PdfExportService
{
    internal static TextStyle BaseStyle(float size = 8.5f) => PdfDocumentLayout.BaseStyle(size);

    public static string Label(string id, string zh, string lang) => PdfDocumentLayout.Label(id, zh, lang);

    internal static string Fmt(decimal val) => PdfDocumentLayout.Fmt(val);

    internal static void HeaderBlock(IContainer c, Company co, SystemSetting s, string title, string subtitle, string lang) =>
        PdfDocumentLayout.HeaderBlock(c, co, s, title, subtitle, lang);

    internal static void FooterBlock(IContainer c, SystemSetting s, string lang) =>
        PdfDocumentLayout.FooterBlock(c, s, lang);

    internal static void SignatureBlock(IContainer c, Company co, SystemSetting s, DateOnly reportDate, string lang) =>
        PdfDocumentLayout.SignatureBlock(c, co, s, reportDate, lang);

    internal static void CellAmt(IContainer c, decimal val, bool bold = false) =>
        PdfDocumentLayout.CellAmt(c, val, bold);

    public static byte[] GenerateIncomeStatementPdf(Company co, IncomeStatementReportDto r, string lang, SystemSetting? setting = null)
    {
        var cfg = setting ?? new SystemSetting();
        var title = Label($"Laporan Laba Rugi ({r.FromMonth:D2}-{r.ToMonth:D2}/{r.Year})", $"利润表 ({r.Year}年 {r.FromMonth}-{r.ToMonth}月)", lang);
        var reportDate = new DateOnly(r.Year, r.ToMonth, DateTime.DaysInMonth(r.Year, r.ToMonth));
        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(24);
            page.DefaultTextStyle(BaseStyle());
            page.Header().Element(c => HeaderBlock(c, co, cfg, title, Label("Standar Komersial", "企业会计准则", lang), lang));
            page.Content().PaddingTop(8).Column(col =>
            {
                col.Item().Table(t =>
                {
                    t.ColumnsDefinition(cols => { cols.ConstantColumn(65); cols.RelativeColumn(); cols.ConstantColumn(120); });
                    void SectionRow(string id, string zh) => t.Cell().ColumnSpan(3).Background("#F1F5F9").Padding(4).Text(Label(id, zh, lang)).SemiBold();
                    void LineRows(IReadOnlyList<ReportAccountLineDto> lines, bool negateOther = false)
                    {
                        foreach (var l in lines.Where(x => x.Amount != 0m))
                        {
                            var amt = negateOther && l.Section == Domain.Enums.ReportSection.OtherExpense ? -l.Amount : l.Amount;
                            t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(3).Text(l.AccountCode);
                            t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(3).Text(Label(l.NameId, l.NameZh, lang));
                            t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => CellAmt(c, amt));
                        }
                    }
                    void TotalRow(string id, string zh, decimal amt, string bg = "#F8FAFC")
                    {
                        t.Cell().ColumnSpan(2).Background(bg).Padding(4).Text(Label(id, zh, lang)).SemiBold();
                        t.Cell().Background(bg).Element(c => CellAmt(c, amt, true));
                    }

                    SectionRow("Pendapatan Usaha", "一、营业收入");
                    LineRows(r.RevenueLines);
                    TotalRow("Total Pendapatan Usaha", "营业收入合计", r.TotalOperatingRevenue);

                    SectionRow("Harga Pokok Penjualan / Produksi (HPP)", "二、营业成本与生产成本");
                    LineRows(r.CogsLines);
                    TotalRow("Laba / (Rugi) Kotor", "三、毛利润", r.GrossProfit);

                    SectionRow("Beban Operasional", "四、营业费用");
                    LineRows(r.OperatingExpenseLines);
                    TotalRow("Laba / (Rugi) Usaha", "五、营业利润", r.OperatingProfit);

                    SectionRow("Pendapatan & Beban Luar Usaha", "六、营业外收支");
                    LineRows(r.OtherIncomeExpenseLines, true);
                    TotalRow("Laba / (Rugi) Sebelum Pajak", "七、税前利润", r.ProfitBeforeTax);

                    if (r.TaxExpenseLines.Any(x => x.Amount != 0m))
                    {
                        SectionRow("Beban Pajak Penghasilan", "八、所得税费用");
                        LineRows(r.TaxExpenseLines);
                    }
                    TotalRow("Laba / (Rugi) Bersih", "九、净利润", r.NetProfit, "#EFF6FF");
                });
                col.Item().Element(c => SignatureBlock(c, co, cfg, reportDate, lang));
            });
            page.Footer().Element(c => FooterBlock(c, cfg, lang));
        })).GeneratePdf();
    }

    public static byte[] GenerateBalanceSheetPdf(Company co, BalanceSheetReportDto r, string lang, SystemSetting? setting = null)
    {
        var cfg = setting ?? new SystemSetting();
        var title = Label($"Laporan Posisi Keuangan / Neraca (Per {r.AsOfDate:yyyy-MM-dd})", $"资产负债表 (截至 {r.AsOfDate:yyyy-MM-dd})", lang);
        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(24);
            page.DefaultTextStyle(BaseStyle());
            page.Header().Element(c => HeaderBlock(c, co, cfg, title, Label("Posisi Seimbang Otomatis", "资产与权益平衡表", lang), lang));
            page.Content().PaddingTop(8).Column(col =>
            {
                col.Item().Table(t =>
                {
                    t.ColumnsDefinition(cols => { cols.ConstantColumn(65); cols.RelativeColumn(); cols.ConstantColumn(120); });
                    void AddBlock(string id, string zh, IReadOnlyList<ReportAccountLineDto> lines, decimal tot)
                    {
                        t.Cell().ColumnSpan(3).Background("#F1F5F9").Padding(4).Text(Label(id, zh, lang)).SemiBold();
                        foreach (var l in lines)
                        {
                            t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(3).Text(l.AccountCode);
                            t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(3).Text(Label(l.NameId, l.NameZh, lang));
                            t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => CellAmt(c, l.Amount));
                        }
                        t.Cell().ColumnSpan(2).Background("#F8FAFC").Padding(4).Text(Label($"Total {id}", $"{zh}合计", lang)).SemiBold();
                        t.Cell().Background("#F8FAFC").Element(c => CellAmt(c, tot, true));
                    }

                    AddBlock("Aset Lancar", "流动资产", r.CurrentAssets, r.TotalCurrentAssets);
                    AddBlock("Aset Tetap Bersih", "固定资产净值", r.FixedAndContraAssets, r.TotalNetFixedAssets);
                    t.Cell().ColumnSpan(2).Background("#EFF6FF").Padding(4).Text(Label("TOTAL ASET", "资产总计", lang)).SemiBold();
                    t.Cell().Background("#EFF6FF").Element(c => CellAmt(c, r.TotalAssets, true));

                    AddBlock("Liabilitas Jangka Pendek", "流动负债", r.CurrentLiabilities, r.TotalCurrentLiabilities);
                    if (r.LongTermLiabilities.Count > 0) AddBlock("Liabilitas Jangka Panjang", "长期负债", r.LongTermLiabilities, r.TotalLongTermLiabilities);

                    t.Cell().ColumnSpan(3).Background("#F1F5F9").Padding(4).Text(Label("Ekuitas", "所有者权益", lang)).SemiBold();
                    foreach (var l in r.EquityLines)
                    {
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(3).Text(l.AccountCode);
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(3).Text(Label(l.NameId, l.NameZh, lang));
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => CellAmt(c, l.Amount));
                    }
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(3).Text("313");
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(3).Text(Label("Laba / (Rugi) Periode Berjalan", "本年净利润", lang));
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => CellAmt(c, r.CurrentPeriodNetProfit));

                    t.Cell().ColumnSpan(2).Background("#EFF6FF").Padding(4).Text(Label("TOTAL LIABILITAS & EKUITAS", "负债及所有者权益总计", lang)).SemiBold();
                    t.Cell().Background("#EFF6FF").Element(c => CellAmt(c, r.TotalLiabilitiesAndEquity, true));
                });
                col.Item().Element(c => SignatureBlock(c, co, cfg, r.AsOfDate, lang));
            });
            page.Footer().Element(c => FooterBlock(c, cfg, lang));
        })).GeneratePdf();
    }

    public static byte[] GenerateWorksheet10Pdf(Company co, Worksheet10ReportDto r, string lang, SystemSetting? setting = null)
    {
        var cfg = setting ?? new SystemSetting();
        var title = Label($"Neraca Lajur 10 Kolom ({r.FromMonth:D2}-{r.ToMonth:D2}/{r.Year})", $"十栏工作底稿 ({r.Year}年)", lang);
        var reportDate = new DateOnly(r.Year, r.ToMonth, DateTime.DaysInMonth(r.Year, r.ToMonth));
        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(18);
            page.DefaultTextStyle(BaseStyle(7f));
            page.Header().Element(c => HeaderBlock(c, co, cfg, title, cfg.DefaultCurrencyCode, lang));
            page.Content().PaddingTop(6).Column(col =>
            {
                col.Item().Table(t =>
                {
                    t.ColumnsDefinition(cols =>
                    {
                        cols.ConstantColumn(42);
                        cols.RelativeColumn(1.4f);
                        for (var i = 0; i < 10; i++) cols.RelativeColumn(1f);
                    });
                    string[] hdrs =
                    [
                        Label("Kode", "代码", lang), Label("Akun", "科目", lang),
                        Label("Aw D", "期初借", lang), Label("Aw K", "期初贷", lang),
                        Label("Mut D", "本期借", lang), Label("Mut K", "本期贷", lang),
                        Label("Ak D", "期末借", lang), Label("Ak K", "期末贷", lang),
                        Label("LR D", "损益借", lang), Label("LR K", "损益贷", lang),
                        Label("Ner D", "资负借", lang), Label("Ner K", "资负贷", lang)
                    ];
                    foreach (var h in hdrs) t.Cell().Background("#F1F5F9").BorderBottom(1).BorderColor("#CBD5E1").Padding(2).Text(h).SemiBold();

                    foreach (var row in r.Rows.Where(x => x.OpeningDebit != 0 || x.OpeningCredit != 0 || x.MutationDebit != 0 || x.MutationCredit != 0 || x.EndingDebit != 0 || x.EndingCredit != 0))
                    {
                        t.Cell().Padding(2).Text(row.AccountCode);
                        t.Cell().Padding(2).Text(Label(row.NameId, row.NameZh, lang));
                        decimal[] vals = [row.OpeningDebit, row.OpeningCredit, row.MutationDebit, row.MutationCredit, row.EndingDebit, row.EndingCredit, row.IncomeDebit, row.IncomeCredit, row.BalanceDebit, row.BalanceCredit];
                        foreach (var v in vals) t.Cell().Element(c => CellAmt(c, v));
                    }

                    t.Cell().ColumnSpan(2).Background("#EFF6FF").Padding(3).Text(Label("Total Akhir", "平衡合计", lang)).SemiBold();
                    decimal[] tots = [r.TotalOpeningDebit, r.TotalOpeningCredit, r.TotalMutationDebit, r.TotalMutationCredit, r.TotalEndingDebit, r.TotalEndingCredit, r.FinalIncomeDebit, r.FinalIncomeCredit, r.FinalBalanceDebit, r.FinalBalanceCredit];
                    foreach (var v in tots) t.Cell().Background("#EFF6FF").Element(c => CellAmt(c, v, true));
                });
                col.Item().Element(c => SignatureBlock(c, co, cfg, reportDate, lang));
            });
            page.Footer().Element(c => FooterBlock(c, cfg, lang));
        })).GeneratePdf();
    }

    public static byte[] GenerateTaxReconciliationPdf(Company co, CorporateTaxComputationDto r, string lang, SystemSetting? setting = null)
    {
        var cfg = setting ?? new SystemSetting();
        var title = Label($"Rekonsiliasi Fiskal & PPh Badan ({r.TaxYear})", $"纳税调整工作底稿与所得税计算 ({r.TaxYear}年度)", lang);
        var reportDate = new DateOnly(r.TaxYear, 12, 31);
        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(24);
            page.DefaultTextStyle(BaseStyle());
            page.Header().Element(c => HeaderBlock(c, co, cfg, title, r.AppliedRegulationRef, lang));
            page.Content().PaddingTop(8).Column(col =>
            {
                col.Spacing(8);
                col.Item().Table(t =>
                {
                    t.ColumnsDefinition(cols => { cols.ConstantColumn(60); cols.RelativeColumn(); cols.ConstantColumn(85); cols.ConstantColumn(85); cols.ConstantColumn(85); cols.ConstantColumn(85); });
                    string[] hdrs = [Label("Kode", "代码", lang), Label("Akun", "科目", lang), Label("Komersial", "会计金额", lang), Label("+ Positif", "调增", lang), Label("- Negatif", "调减", lang), Label("Fiskal", "税法金额", lang)];
                    foreach (var h in hdrs) t.Cell().Background("#F1F5F9").Padding(3).Text(h).SemiBold();

                    foreach (var line in r.AccountReconciliations)
                    {
                        t.Cell().Padding(2).Text(line.AccountCode);
                        t.Cell().Padding(2).Text(Label(line.NameId, line.NameZh, lang));
                        t.Cell().Element(c => CellAmt(c, line.CommercialAmount));
                        t.Cell().Element(c => CellAmt(c, line.PositiveCorrection));
                        t.Cell().Element(c => CellAmt(c, line.NegativeCorrection));
                        t.Cell().Element(c => CellAmt(c, line.FiscalAmount, true));
                    }
                });

                col.Item().Border(1).BorderColor("#CBD5E1").Padding(8).Column(box =>
                {
                    void Row(string id, string zh, decimal amt) =>
                        box.Item().Row(rw => { rw.RelativeItem().Text(Label(id, zh, lang)); rw.ConstantItem(130).Element(c => CellAmt(c, amt, true)); });

                    Row("Laba/(Rugi) Komersial", "税前会计利润", r.CommercialProfitBeforeTax);
                    Row("Penghasilan Neto Fiskal", "纳税调整后所得", r.FiscalNetIncome);
                    Row("Kompensasi Rugi Fiskal", "弥补以前年度亏损", -r.TotalLossCompensated);
                    Row("PKP (Dibulatkan Rp 1.000)", "应纳税所得额 (PKP)", r.TaxableIncomePkpRounded);
                    Row("PPh Badan Terutang", "应纳企业所得税", r.CorporateTaxPayable);
                    Row("Total Kredit Pajak (PPh 22/23/24/25)", "已预缴税款抵免", -r.TotalTaxCredits);
                    Row("PPh 29 Kurang / (28A Lebih) Bayar", "应补 PPh 29 / (应退 PPh 28A)", r.UnderOrOverPaymentAmount);
                });
                col.Item().Element(c => SignatureBlock(c, co, cfg, reportDate, lang));
            });
            page.Footer().Element(c => FooterBlock(c, cfg, lang));
        })).GeneratePdf();
    }
}
