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
                    t.Header(h =>
                    {
                        h.Cell().Background("#E2E8F0").Padding(3).Text(Label("Kode", "代码", lang)).SemiBold();
                        h.Cell().Background("#E2E8F0").Padding(3).Text(Label("Nama Akun", "会计科目", lang)).SemiBold();
                        h.Cell().Background("#E2E8F0").AlignRight().Padding(3).Text(Label("Jumlah (IDR)", "金额 (IDR)", lang)).SemiBold();
                    });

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
                    t.Header(h =>
                    {
                        h.Cell().Background("#E2E8F0").Padding(3).Text(Label("Kode", "代码", lang)).SemiBold();
                        h.Cell().Background("#E2E8F0").Padding(3).Text(Label("Nama Akun", "会计科目", lang)).SemiBold();
                        h.Cell().Background("#E2E8F0").AlignRight().Padding(3).Text(Label("Saldo (IDR)", "余额 (IDR)", lang)).SemiBold();
                    });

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

    public static byte[] GenerateWorksheet10Pdf(Company co, Worksheet10ReportDto r, string lang, SystemSetting? setting = null, bool hideZero = true) =>
        TaxAndWorksheetExportService.GenerateWorksheet10Pdf(co, r, lang, setting, hideZero);

    public static byte[] GenerateTaxReconciliationPdf(Company co, CorporateTaxComputationDto r, string lang, SystemSetting? setting = null) =>
        TaxReconciliationExportService.GenerateTaxReconciliationPdf(co, r, lang, setting);
}
