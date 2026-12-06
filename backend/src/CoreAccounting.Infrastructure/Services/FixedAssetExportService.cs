using ClosedXML.Excel;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CoreAccounting.Infrastructure.Services;

public static class FixedAssetExportService
{
    private static string Label(string id, string zh, string lang) => PdfDocumentLayout.Label(id, zh, lang);
    private static string SafeText(string? val) => ExcelExportService.SafeText(val);

    public static byte[] GenerateFixedAssetsPdf(Company co, IReadOnlyList<FixedAssetDto> items, string lang, SystemSetting? setting = null)
    {
        var cfg = setting ?? new SystemSetting();
        var activeItems = items.Where(x => x.Status == FixedAssetStatus.Active).ToList();
        var disposedItems = items.Where(x => x.Status == FixedAssetStatus.Disposed).ToList();
        var title = Label("Daftar Aset Tetap & Penyusutan Fiskal", "固定资产及税务折旧台账", lang);
        var subtitle = $"{Label("Aset Aktif", "在用资产", lang)}: {activeItems.Count}"
            + (disposedItems.Count > 0 ? $" | {Label("Dilepas", "已处置", lang)}: {disposedItems.Count}" : string.Empty);

        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(20);
            page.DefaultTextStyle(PdfDocumentLayout.BaseStyle(7.8f));
            page.Header().Element(c => PdfDocumentLayout.HeaderBlock(c, co, cfg, title, subtitle, lang));
            page.Content().PaddingTop(8).Table(t =>
            {
                t.ColumnsDefinition(cols =>
                {
                    cols.ConstantColumn(54);
                    cols.RelativeColumn(1.4f);
                    cols.ConstantColumn(62);
                    cols.ConstantColumn(64);
                    cols.ConstantColumn(58);
                    cols.ConstantColumn(50);
                    cols.ConstantColumn(86);
                    cols.ConstantColumn(86);
                    cols.ConstantColumn(86);
                });

                t.Header(h =>
                {
                    string[] hdrs =
                    [
                        Label("Kode", "编号", lang), Label("Nama Aset", "资产名称", lang),
                        Label("Kelompok", "折旧组别", lang), Label("Metode", "折旧方法", lang),
                        Label("Tgl Perolehan", "购置日期", lang), Label("Status", "状态", lang),
                        Label("Harga Perolehan", "资产原值", lang), Label("Akum. Penyusutan", "累计折旧", lang),
                        Label("Nilai Buku", "账面净值", lang)
                    ];
                    for (var hi = 0; hi < hdrs.Length; hi++)
                    {
                        var hc = h.Cell().Background("#F1F5F9").BorderBottom(0.75f).BorderColor("#CBD5E1").Padding(3);
                        if (hi >= 6) hc.AlignRight().Text(hdrs[hi]).SemiBold();
                        else hc.Text(hdrs[hi]).SemiBold();
                    }
                });

                foreach (var a in items)
                {
                    var statusText = ExportLocalizationHelper.FixedAssetStatusLabel(a.Status, lang);
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(a.AssetCode);
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(Label(a.NameId, a.NameZh, lang));
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(a.DepreciationGroupCode);
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(ExportLocalizationHelper.DepreciationMethodLabel(a.DepreciationMethod, lang));
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(a.AcquisitionDate.ToString("yyyy-MM-dd"));
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(statusText);
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => PdfDocumentLayout.CellAmt(c, a.AcquisitionCost));
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => PdfDocumentLayout.CellAmt(c, a.AccumulatedDepreciation));
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => PdfDocumentLayout.CellAmt(c, a.CurrentBookValue, true));
                }

                t.Cell().ColumnSpan(6).Background("#EFF6FF").Padding(4).Text(Label("Total Aset Tetap Aktif (Sesuai Neraca)", "在用固定资产合计（与资产负债表一致）", lang)).SemiBold();
                t.Cell().Background("#EFF6FF").Element(c => PdfDocumentLayout.CellAmt(c, activeItems.Sum(x => x.AcquisitionCost), true));
                t.Cell().Background("#EFF6FF").Element(c => PdfDocumentLayout.CellAmt(c, activeItems.Sum(x => x.AccumulatedDepreciation), true));
                t.Cell().Background("#EFF6FF").Element(c => PdfDocumentLayout.CellAmt(c, activeItems.Sum(x => x.CurrentBookValue), true));

                if (disposedItems.Count > 0)
                {
                    t.Cell().ColumnSpan(6).Background("#F8FAFC").Padding(3).Text(Label($"Catatan: Aset Dilepas ({disposedItems.Count} unit, tidak termasuk saldo Neraca)", $"备注：已处置资产（{disposedItems.Count}项，不计入资产负债表余额）", lang)).FontColor("#475569");
                    t.Cell().Background("#F8FAFC").Element(c => PdfDocumentLayout.CellAmt(c, disposedItems.Sum(x => x.AcquisitionCost)));
                    t.Cell().Background("#F8FAFC").Element(c => PdfDocumentLayout.CellAmt(c, disposedItems.Sum(x => x.AccumulatedDepreciation)));
                    t.Cell().Background("#F8FAFC").Element(c => PdfDocumentLayout.CellAmt(c, 0m));
                }
            });
            page.Footer().Element(c => PdfDocumentLayout.FooterBlock(c, cfg, lang));
        })).GeneratePdf();
    }

    public static byte[] GenerateFixedAssetsXlsx(Company co, IReadOnlyList<FixedAssetDto> items, string lang, SystemSetting? setting = null)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add(ExportLocalizationHelper.SheetName("AsetTetap", "固定资产台账", lang));
        ws.Cell(1, 1).Value = ExcelExportService.CompanyHeader(co, lang);
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(2, 1).Value = Label("Daftar Aset Tetap", "固定资产台账", lang);

        string[] hdrs =
        [
            Label("Kode Aset", "资产编号", lang), Label("Nama Aset", "资产名称", lang),
            Label("Kelompok", "折旧组别", lang), Label("Metode", "折旧方法", lang),
            Label("Tgl Perolehan", "购置日期", lang), Label("Harga Perolehan", "资产原值", lang),
            Label("Akum. Penyusutan", "累计折旧", lang), Label("Nilai Buku", "账面净值", lang),
            Label("Status", "状态", lang)
        ];
        for (var i = 0; i < hdrs.Length; i++) ws.Cell(4, i + 1).Value = hdrs[i];
        ws.Range(4, 1, 4, hdrs.Length).Style.Font.Bold = true;
        ws.Range(4, 1, 4, hdrs.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#F1F5F9");
        ws.SheetView.FreezeRows(4);

        var activeLbl = ExportLocalizationHelper.FixedAssetStatusLabel(FixedAssetStatus.Active, lang);
        var disposedLbl = ExportLocalizationHelper.FixedAssetStatusLabel(FixedAssetStatus.Disposed, lang);
        var row = 5;
        var start = 5;
        foreach (var a in items)
        {
            ws.Cell(row, 1).Value = SafeText(a.AssetCode);
            ws.Cell(row, 2).Value = SafeText(Label(a.NameId, a.NameZh, lang));
            ws.Cell(row, 3).Value = SafeText(a.DepreciationGroupCode);
            ws.Cell(row, 4).Value = SafeText(ExportLocalizationHelper.DepreciationMethodLabel(a.DepreciationMethod, lang));
            ws.Cell(row, 5).Value = a.AcquisitionDate.ToString("yyyy-MM-dd");
            ExcelExportService.SetAmt(ws.Cell(row, 6), a.AcquisitionCost);
            ExcelExportService.SetAmt(ws.Cell(row, 7), a.AccumulatedDepreciation);
            ExcelExportService.SetAmt(ws.Cell(row, 8), a.CurrentBookValue, true);
            ws.Cell(row, 9).Value = SafeText(ExportLocalizationHelper.FixedAssetStatusLabel(a.Status, lang));
            row++;
        }

        var end = row - 1;
        ws.Cell(row, 5).Value = Label("Total Aset Aktif", "在用资产合计", lang);
        ws.Cell(row, 5).Style.Font.Bold = true;
        for (var c = 6; c <= 8; c++)
        {
            var col = XLHelper.GetColumnLetterFromNumber(c);
            ExcelExportService.SetFormulaAmt(ws.Cell(row, c), end >= start ? $"SUMIF(I{start}:I{end},\"{activeLbl}\",{col}{start}:{col}{end})" : "0");
        }
        ws.Range(row, 1, row, 9).Style.Fill.BackgroundColor = XLColor.FromHtml("#EFF6FF");

        if (items.Any(x => x.Status == FixedAssetStatus.Disposed))
        {
            row++;
            ws.Cell(row, 5).Value = Label("Total Aset Dilepas (Catatan)", "已处置资产（备注）", lang);
            for (var c = 6; c <= 8; c++)
            {
                var col = XLHelper.GetColumnLetterFromNumber(c);
                ExcelExportService.SetFormulaAmt(ws.Cell(row, c), end >= start ? $"SUMIF(I{start}:I{end},\"{disposedLbl}\",{col}{start}:{col}{end})" : "0", false);
            }
        }

        ExcelExportService.WriteSheetFooter(ws, row + 1, setting, lang);
        return ExcelExportService.ToBytes(wb);
    }
}
