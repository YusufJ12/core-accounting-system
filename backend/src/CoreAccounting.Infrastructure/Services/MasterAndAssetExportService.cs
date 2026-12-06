using ClosedXML.Excel;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CoreAccounting.Infrastructure.Services;

public static class MasterAndAssetExportService
{
    private static string Label(string id, string zh, string lang) => PdfExportService.Label(id, zh, lang);
    private static string SafeText(string? val) => ExcelExportService.SafeText(val);

    public static byte[] GenerateCoaPdf(Company co, IReadOnlyList<AccountDto> items, string lang, SystemSetting? setting = null)
    {
        var cfg = setting ?? new SystemSetting();
        var title = Label("Daftar Akun (Chart of Accounts)", "会计科目表 (CoA)", lang);
        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(20);
            page.DefaultTextStyle(PdfExportService.BaseStyle(8f));
            page.Header().Element(c => PdfExportService.HeaderBlock(c, co, cfg, title, $"{Label("Total Akun", "科目总数", lang)}: {items.Count}", lang));
            page.Content().PaddingTop(8).Table(t =>
            {
                t.ColumnsDefinition(cols =>
                {
                    cols.ConstantColumn(58);
                    cols.ConstantColumn(48);
                    cols.RelativeColumn(1.6f);
                    cols.RelativeColumn(1f);
                    cols.ConstantColumn(54);
                    cols.ConstantColumn(42);
                    cols.ConstantColumn(96);
                });
                t.Header(h =>
                {
                    string[] hdrs =
                    [
                        Label("Kode", "代码", lang), Label("Induk", "上级", lang),
                        Label("Nama Akun", "科目名称", lang), Label("Tipe Akun", "科目类别", lang),
                        Label("Normal", "余额方向", lang), Label("Header", "标题科目", lang),
                        Label("Kategori Fiskal", "税务分类", lang)
                    ];
                    foreach (var lbl in hdrs)
                        h.Cell().Background("#F1F5F9").BorderBottom(0.75f).BorderColor("#CBD5E1").Padding(3).Text(lbl).SemiBold();
                });

                foreach (var a in items)
                {
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(a.Code).SemiBold();
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(a.ParentCode ?? "-");
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(Label(a.NameId, a.NameZh, lang));
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(Label(a.AccountTypeNameId, a.AccountTypeNameZh, lang));
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(ExportLocalizationHelper.NormalBalanceLabel(a.NormalBalance, lang));
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(a.IsHeader ? ExportLocalizationHelper.YesNo(true, lang) : "-");
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(ExportLocalizationHelper.FiscalCategoryLabel(a.FiscalCategory, lang));
                }
            });
            page.Footer().Element(c => PdfExportService.FooterBlock(c, cfg, lang));
        })).GeneratePdf();
    }

    public static byte[] GenerateCoaXlsx(Company co, IReadOnlyList<AccountDto> items, string lang, SystemSetting? setting = null)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add(ExportLocalizationHelper.SheetName("DaftarAkun", "会计科目表", lang));
        ws.Cell(1, 1).Value = ExcelExportService.CompanyHeader(co, lang);
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(2, 1).Value = Label("Daftar Akun (Chart of Accounts)", "会计科目表", lang);

        string[] hdrs =
        [
            Label("Kode", "科目代码", lang), Label("Induk", "上级代码", lang),
            Label("Nama Akun (ID)", "印尼语名称", lang), Label("Nama Akun (中文)", "中文名称", lang),
            Label("Kode Tipe", "类别代码", lang), Label("Tipe Akun", "科目类别", lang),
            Label("Saldo Normal", "余额方向", lang), Label("Header", "标题科目", lang),
            Label("Kategori Fiskal", "税务分类", lang), Label("Kode SPT", "申报表映射", lang)
        ];
        for (var i = 0; i < hdrs.Length; i++) ws.Cell(4, i + 1).Value = hdrs[i];
        ws.Range(4, 1, 4, hdrs.Length).Style.Font.Bold = true;
        ws.Range(4, 1, 4, hdrs.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#F1F5F9");
        ws.SheetView.FreezeRows(4);

        var row = 5;
        foreach (var a in items)
        {
            ws.Cell(row, 1).Value = SafeText(a.Code);
            ws.Cell(row, 2).Value = SafeText(a.ParentCode);
            ws.Cell(row, 3).Value = SafeText(a.NameId);
            ws.Cell(row, 4).Value = SafeText(a.NameZh);
            ws.Cell(row, 5).Value = SafeText(a.AccountTypeCode);
            ws.Cell(row, 6).Value = SafeText(Label(a.AccountTypeNameId, a.AccountTypeNameZh, lang));
            ws.Cell(row, 7).Value = SafeText(ExportLocalizationHelper.NormalBalanceLabel(a.NormalBalance, lang));
            ws.Cell(row, 8).Value = ExportLocalizationHelper.YesNo(a.IsHeader, lang);
            ws.Cell(row, 9).Value = SafeText(ExportLocalizationHelper.FiscalCategoryLabel(a.FiscalCategory, lang));
            ws.Cell(row, 10).Value = SafeText(a.SptMappingCode);
            row++;
        }

        ExcelExportService.WriteSheetFooter(ws, row + 1, setting, lang);
        return ExcelExportService.ToBytes(wb);
    }

    public static byte[] GenerateOpeningBalancePdf(Company co, OpeningBalanceSheetDto r, string lang, SystemSetting? setting = null)
    {
        var cfg = setting ?? new SystemSetting();
        var title = Label($"Neraca Saldo Awal ({r.OpeningBalanceDate:yyyy-MM-dd})", $"期初余额表 ({r.OpeningBalanceDate:yyyy-MM-dd})", lang);
        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(24);
            page.DefaultTextStyle(PdfExportService.BaseStyle(8.5f));
            page.Header().Element(c => PdfExportService.HeaderBlock(c, co, cfg, title, $"{Label("No. Jurnal", "凭证号", lang)}: {r.JournalNumber ?? "-"}", lang));
            page.Content().PaddingTop(8).Column(col =>
            {
                col.Item().Table(t =>
                {
                    t.ColumnsDefinition(cols => { cols.ConstantColumn(60); cols.RelativeColumn(); cols.ConstantColumn(105); cols.ConstantColumn(105); });
                    t.Header(h =>
                    {
                        string[] hdrs = [Label("Kode", "代码", lang), Label("Nama Akun", "会计科目", lang), Label("Debit", "借方", lang), Label("Kredit", "贷方", lang)];
                        for (var hi = 0; hi < hdrs.Length; hi++)
                        {
                            var hc = h.Cell().Background("#F1F5F9").BorderBottom(0.75f).BorderColor("#CBD5E1").Padding(3);
                            if (hi >= 2) hc.AlignRight().Text(hdrs[hi]).SemiBold();
                            else hc.Text(hdrs[hi]).SemiBold();
                        }
                    });

                    foreach (var row in r.Rows.Where(x => x.Debit != 0m || x.Credit != 0m))
                    {
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(3).Text(row.AccountCode);
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(3).Text(Label(row.NameId, row.NameZh, lang));
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => PdfExportService.CellAmt(c, row.Debit));
                        t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => PdfExportService.CellAmt(c, row.Credit));
                    }

                    t.Cell().ColumnSpan(2).Background("#EFF6FF").Padding(4).Text(Label("Total Saldo Awal", "期初借贷合计", lang)).SemiBold();
                    t.Cell().Background("#EFF6FF").Element(c => PdfExportService.CellAmt(c, r.TotalDebit, true));
                    t.Cell().Background("#EFF6FF").Element(c => PdfExportService.CellAmt(c, r.TotalCredit, true));
                });
                col.Item().Element(c => PdfDocumentLayout.SignatureBlock(c, co, cfg, r.OpeningBalanceDate, lang));
            });
            page.Footer().Element(c => PdfExportService.FooterBlock(c, cfg, lang));
        })).GeneratePdf();
    }

    public static byte[] GenerateOpeningBalanceXlsx(Company co, OpeningBalanceSheetDto r, string lang, SystemSetting? setting = null)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add(ExportLocalizationHelper.SheetName("SaldoAwal", "期初余额表", lang));
        ws.Cell(1, 1).Value = ExcelExportService.CompanyHeader(co, lang);
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(2, 1).Value = Label($"Saldo Awal ({r.OpeningBalanceDate:yyyy-MM-dd})", $"期初余额表 ({r.OpeningBalanceDate:yyyy-MM-dd})", lang);

        string[] hdrs = [Label("Kode", "科目代码", lang), Label("Nama Akun", "科目名称", lang), Label("Saldo Normal", "余额方向", lang), Label("Debit", "借方", lang), Label("Kredit", "贷方", lang)];
        for (var i = 0; i < hdrs.Length; i++) ws.Cell(4, i + 1).Value = hdrs[i];
        ws.Range(4, 1, 4, hdrs.Length).Style.Font.Bold = true;
        ws.Range(4, 1, 4, hdrs.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#F1F5F9");
        ws.SheetView.FreezeRows(4);

        var row = 5;
        var start = 5;
        foreach (var item in r.Rows)
        {
            ws.Cell(row, 1).Value = SafeText(item.AccountCode);
            ws.Cell(row, 2).Value = SafeText(Label(item.NameId, item.NameZh, lang));
            ws.Cell(row, 3).Value = SafeText(ExportLocalizationHelper.NormalBalanceLabel(item.NormalBalance, lang));
            ExcelExportService.SetAmt(ws.Cell(row, 4), item.Debit);
            ExcelExportService.SetAmt(ws.Cell(row, 5), item.Credit);
            row++;
        }

        ws.Cell(row, 2).Value = Label("Total", "合计", lang);
        ws.Cell(row, 2).Style.Font.Bold = true;
        ExcelExportService.SetFormulaAmt(ws.Cell(row, 4), row > start ? $"SUM(D{start}:D{row - 1})" : "0");
        ExcelExportService.SetFormulaAmt(ws.Cell(row, 5), row > start ? $"SUM(E{start}:E{row - 1})" : "0");

        ExcelExportService.WriteSheetFooter(ws, row + 1, setting, lang);
        return ExcelExportService.ToBytes(wb);
    }

    public static byte[] GenerateFixedAssetsPdf(Company co, IReadOnlyList<FixedAssetDto> items, string lang, SystemSetting? setting = null) =>
        FixedAssetExportService.GenerateFixedAssetsPdf(co, items, lang, setting);

    public static byte[] GenerateFixedAssetsXlsx(Company co, IReadOnlyList<FixedAssetDto> items, string lang, SystemSetting? setting = null) =>
        FixedAssetExportService.GenerateFixedAssetsXlsx(co, items, lang, setting);
}
