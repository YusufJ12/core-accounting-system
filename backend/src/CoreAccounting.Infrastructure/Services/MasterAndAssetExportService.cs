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
                string[] hdrs =
                [
                    Label("Kode", "代码", lang),
                    Label("Induk", "上级", lang),
                    Label("Nama Akun", "科目名称", lang),
                    Label("Tipe Akun", "科目类别", lang),
                    Label("Normal", "余额方向", lang),
                    Label("Header", "标题科目", lang),
                    Label("Kategori Fiskal", "税务分类", lang)
                ];
                foreach (var h in hdrs) t.Cell().Background("#F1F5F9").BorderBottom(0.75f).BorderColor("#CBD5E1").Padding(3).Text(h).SemiBold();

                foreach (var a in items)
                {
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(a.Code).SemiBold();
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(a.ParentCode ?? "-");
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(Label(a.NameId, a.NameZh, lang));
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(Label(a.AccountTypeNameId, a.AccountTypeNameZh, lang));
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(a.NormalBalance.ToString());
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(a.IsHeader ? "Y" : "-");
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(a.FiscalCategory.ToString());
                }
            });
            page.Footer().Element(c => PdfExportService.FooterBlock(c, cfg, lang));
        })).GeneratePdf();
    }

    public static byte[] GenerateCoaXlsx(Company co, IReadOnlyList<AccountDto> items, string lang, SystemSetting? setting = null)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("DaftarAkun");
        ws.Cell(1, 1).Value = ExcelExportService.CompanyHeader(co, lang);
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(2, 1).Value = Label("Daftar Akun (Chart of Accounts)", "会计科目表", lang);

        string[] hdrs =
        [
            Label("Kode", "科目代码", lang),
            Label("Induk", "上级代码", lang),
            Label("Nama Akun (ID)", "印尼语名称", lang),
            Label("Nama Akun (中文)", "中文名称", lang),
            Label("Kode Tipe", "类别代码", lang),
            Label("Tipe Akun", "科目类别", lang),
            Label("Saldo Normal", "余额方向", lang),
            Label("Header", "标题科目", lang),
            Label("Kategori Fiskal", "税务分类", lang),
            Label("Kode SPT", "申报表映射", lang)
        ];
        for (var i = 0; i < hdrs.Length; i++) ws.Cell(4, i + 1).Value = hdrs[i];
        ws.Range(4, 1, 4, hdrs.Length).Style.Font.Bold = true;
        ws.Range(4, 1, 4, hdrs.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#F1F5F9");
        ws.SheetView.FreezeRows(4);

        var row = 5;
        foreach (var a in items)
        {
            ws.Cell(row, 1).Value = a.Code;
            ws.Cell(row, 2).Value = a.ParentCode ?? string.Empty;
            ws.Cell(row, 3).Value = a.NameId;
            ws.Cell(row, 4).Value = a.NameZh;
            ws.Cell(row, 5).Value = a.AccountTypeCode;
            ws.Cell(row, 6).Value = Label(a.AccountTypeNameId, a.AccountTypeNameZh, lang);
            ws.Cell(row, 7).Value = a.NormalBalance.ToString();
            ws.Cell(row, 8).Value = a.IsHeader ? "Y" : "N";
            ws.Cell(row, 9).Value = a.FiscalCategory.ToString();
            ws.Cell(row, 10).Value = a.SptMappingCode ?? string.Empty;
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
                    string[] hdrs = [Label("Kode", "代码", lang), Label("Nama Akun", "会计科目", lang), Label("Debit", "借方", lang), Label("Kredit", "贷方", lang)];
                    foreach (var h in hdrs) t.Cell().Background("#F1F5F9").BorderBottom(0.75f).BorderColor("#CBD5E1").Padding(3).Text(h).SemiBold();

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
        var ws = wb.Worksheets.Add("SaldoAwal");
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
            ws.Cell(row, 1).Value = item.AccountCode;
            ws.Cell(row, 2).Value = Label(item.NameId, item.NameZh, lang);
            ws.Cell(row, 3).Value = item.NormalBalance.ToString();
            ExcelExportService.SetAmt(ws.Cell(row, 4), item.Debit);
            ExcelExportService.SetAmt(ws.Cell(row, 5), item.Credit);
            row++;
        }

        ws.Cell(row, 2).Value = Label("Total", "合计", lang);
        ws.Cell(row, 2).Style.Font.Bold = true;
        ws.Cell(row, 4).FormulaA1 = row - 1 >= start ? $"SUM(D{start}:D{row - 1})" : "0";
        ws.Cell(row, 4).Style.NumberFormat.Format = ExcelExportService.IdrFormat;
        ws.Cell(row, 4).Style.Font.Bold = true;
        ws.Cell(row, 5).FormulaA1 = row - 1 >= start ? $"SUM(E{start}:E{row - 1})" : "0";
        ws.Cell(row, 5).Style.NumberFormat.Format = ExcelExportService.IdrFormat;
        ws.Cell(row, 5).Style.Font.Bold = true;

        ExcelExportService.WriteSheetFooter(ws, row + 1, setting, lang);
        return ExcelExportService.ToBytes(wb);
    }

    public static byte[] GenerateFixedAssetsPdf(Company co, IReadOnlyList<FixedAssetDto> items, string lang, SystemSetting? setting = null)
    {
        var cfg = setting ?? new SystemSetting();
        var title = Label("Daftar Aset Tetap & Penyusutan Fiskal", "固定资产及税务折旧台账", lang);
        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(20);
            page.DefaultTextStyle(PdfExportService.BaseStyle(8f));
            page.Header().Element(c => PdfExportService.HeaderBlock(c, co, cfg, title, $"{Label("Jumlah Aset", "资产数量", lang)}: {items.Count}", lang));
            page.Content().PaddingTop(8).Table(t =>
            {
                t.ColumnsDefinition(cols =>
                {
                    cols.ConstantColumn(58);
                    cols.RelativeColumn(1.5f);
                    cols.ConstantColumn(68);
                    cols.ConstantColumn(68);
                    cols.ConstantColumn(64);
                    cols.ConstantColumn(90);
                    cols.ConstantColumn(90);
                    cols.ConstantColumn(90);
                });
                string[] hdrs =
                [
                    Label("Kode", "编号", lang),
                    Label("Nama Aset", "资产名称", lang),
                    Label("Kelompok", "折旧组别", lang),
                    Label("Metode", "折旧方法", lang),
                    Label("Tgl Perolehan", "购置日期", lang),
                    Label("Harga Perolehan", "资产原值", lang),
                    Label("Akum. Penyusutan", "累计折旧", lang),
                    Label("Nilai Buku", "账面净值", lang)
                ];
                foreach (var h in hdrs) t.Cell().Background("#F1F5F9").BorderBottom(0.75f).BorderColor("#CBD5E1").Padding(3).Text(h).SemiBold();

                foreach (var a in items)
                {
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(a.AssetCode);
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(Label(a.NameId, a.NameZh, lang));
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(a.DepreciationGroupCode);
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(a.DepreciationMethod.ToString());
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(a.AcquisitionDate.ToString("yyyy-MM-dd"));
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => PdfExportService.CellAmt(c, a.AcquisitionCost));
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => PdfExportService.CellAmt(c, a.AccumulatedDepreciation));
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => PdfExportService.CellAmt(c, a.CurrentBookValue, true));
                }

                t.Cell().ColumnSpan(5).Background("#EFF6FF").Padding(4).Text(Label("Total Aset Tetap", "固定资产合计", lang)).SemiBold();
                t.Cell().Background("#EFF6FF").Element(c => PdfExportService.CellAmt(c, items.Sum(x => x.AcquisitionCost), true));
                t.Cell().Background("#EFF6FF").Element(c => PdfExportService.CellAmt(c, items.Sum(x => x.AccumulatedDepreciation), true));
                t.Cell().Background("#EFF6FF").Element(c => PdfExportService.CellAmt(c, items.Sum(x => x.CurrentBookValue), true));
            });
            page.Footer().Element(c => PdfExportService.FooterBlock(c, cfg, lang));
        })).GeneratePdf();
    }

    public static byte[] GenerateFixedAssetsXlsx(Company co, IReadOnlyList<FixedAssetDto> items, string lang, SystemSetting? setting = null)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("AsetTetap");
        ws.Cell(1, 1).Value = ExcelExportService.CompanyHeader(co, lang);
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(2, 1).Value = Label("Daftar Aset Tetap", "固定资产台账", lang);

        string[] hdrs =
        [
            Label("Kode Aset", "资产编号", lang),
            Label("Nama Aset", "资产名称", lang),
            Label("Kelompok", "折旧组别", lang),
            Label("Metode", "折旧方法", lang),
            Label("Tgl Perolehan", "购置日期", lang),
            Label("Harga Perolehan", "资产原值", lang),
            Label("Akum. Penyusutan", "累计折旧", lang),
            Label("Nilai Buku", "账面净值", lang),
            Label("Status", "状态", lang)
        ];
        for (var i = 0; i < hdrs.Length; i++) ws.Cell(4, i + 1).Value = hdrs[i];
        ws.Range(4, 1, 4, hdrs.Length).Style.Font.Bold = true;
        ws.Range(4, 1, 4, hdrs.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#F1F5F9");
        ws.SheetView.FreezeRows(4);

        var row = 5;
        var start = 5;
        foreach (var a in items)
        {
            ws.Cell(row, 1).Value = a.AssetCode;
            ws.Cell(row, 2).Value = Label(a.NameId, a.NameZh, lang);
            ws.Cell(row, 3).Value = a.DepreciationGroupCode;
            ws.Cell(row, 4).Value = a.DepreciationMethod.ToString();
            ws.Cell(row, 5).Value = a.AcquisitionDate.ToString("yyyy-MM-dd");
            ExcelExportService.SetAmt(ws.Cell(row, 6), a.AcquisitionCost);
            ExcelExportService.SetAmt(ws.Cell(row, 7), a.AccumulatedDepreciation);
            ExcelExportService.SetAmt(ws.Cell(row, 8), a.CurrentBookValue, true);
            ws.Cell(row, 9).Value = a.Status.ToString();
            row++;
        }

        ws.Cell(row, 5).Value = Label("Total", "合计", lang);
        ws.Cell(row, 5).Style.Font.Bold = true;
        for (var c = 6; c <= 8; c++)
        {
            var col = XLHelper.GetColumnLetterFromNumber(c);
            ws.Cell(row, c).FormulaA1 = row - 1 >= start ? $"SUM({col}{start}:{col}{row - 1})" : "0";
            ws.Cell(row, c).Style.NumberFormat.Format = ExcelExportService.IdrFormat;
            ws.Cell(row, c).Style.Font.Bold = true;
        }

        ExcelExportService.WriteSheetFooter(ws, row + 1, setting, lang);
        return ExcelExportService.ToBytes(wb);
    }
}
