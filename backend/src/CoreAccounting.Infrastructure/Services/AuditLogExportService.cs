using ClosedXML.Excel;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CoreAccounting.Infrastructure.Services;

public static class AuditLogExportService
{
    private static string Label(string id, string zh, string lang) => PdfExportService.Label(id, zh, lang);
    private static string SafeText(string? val) => ExcelExportService.SafeText(val);

    public static byte[] GenerateAuditLogsPdf(
        Company co,
        IReadOnlyList<AuditLogDto> items,
        string filterSubtitle,
        string lang,
        SystemSetting? setting = null)
    {
        var cfg = setting ?? new SystemSetting();
        var title = Label("Jejak Audit Sistem (Audit Trail)", "系统审计日志 (Audit Trail)", lang);
        var subtitle = $"{filterSubtitle} | {Label("Total Catatan", "记录总数", lang)}: {items.Count}";

        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(18);
            page.DefaultTextStyle(PdfExportService.BaseStyle(7.5f));
            page.Header().Element(c => PdfExportService.HeaderBlock(c, co, cfg, title, subtitle, lang));
            page.Content().PaddingTop(8).Table(t =>
            {
                t.ColumnsDefinition(cols =>
                {
                    cols.ConstantColumn(86);
                    cols.ConstantColumn(105);
                    cols.ConstantColumn(118);
                    cols.ConstantColumn(78);
                    cols.RelativeColumn(1.8f);
                    cols.RelativeColumn(1.1f);
                });
                t.Header(h =>
                {
                    string[] hdrs =
                    [
                        Label("Waktu (UTC)", "时间 (UTC)", lang),
                        Label("Pengguna", "操作人", lang),
                        Label("Aksi", "操作类型", lang),
                        Label("Entitas", "对象", lang),
                        Label("Ringkasan Aktivitas", "操作摘要", lang),
                        Label("Detail JSON", "变更详情", lang)
                    ];
                    foreach (var lbl in hdrs)
                        h.Cell().Background("#F1F5F9").BorderBottom(0.75f).BorderColor("#CBD5E1").Padding(3).Text(lbl).SemiBold();
                });

                foreach (var a in items)
                {
                    var detailPreview = string.IsNullOrWhiteSpace(a.DetailJson)
                        ? "-"
                        : (a.DetailJson.Length > 140 ? a.DetailJson[..140] + "..." : a.DetailJson);
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(a.CreatedAt.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss"));
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text($"{a.ActorName}\n({ExportLocalizationHelper.UserOriginLabel(a.ActorOrigin, lang)})");
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(a.Action).SemiBold();
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(a.EntityName);
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(a.Summary);
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(2.5f).Text(detailPreview).FontSize(6.5f).FontColor("#475569");
                }
            });
            page.Footer().Element(c => PdfExportService.FooterBlock(c, cfg, lang));
        })).GeneratePdf();
    }

    public static byte[] GenerateAuditLogsXlsx(
        Company co,
        IReadOnlyList<AuditLogDto> items,
        string filterSubtitle,
        string lang,
        SystemSetting? setting = null)
    {
        using var wb = new XLWorkbook();
        var sheetName = lang.Equals("zh", StringComparison.OrdinalIgnoreCase) ? "审计日志" : "AuditLog";
        var ws = wb.Worksheets.Add(sheetName);
        ws.Cell(1, 1).Value = ExcelExportService.CompanyHeader(co, lang);
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(2, 1).Value = $"{Label("Jejak Audit Sistem", "系统审计日志", lang)} | {filterSubtitle}";

        string[] hdrs =
        [
            Label("Waktu (UTC)", "时间 (UTC)", lang),
            Label("Pengguna", "操作人", lang),
            Label("Asal Akun", "账号来源", lang),
            Label("Aksi", "操作类型", lang),
            Label("Entitas", "对象", lang),
            Label("ID Entitas", "对象ID", lang),
            Label("Ringkasan", "操作摘要", lang),
            Label("Detail JSON", "变更详情 JSON", lang)
        ];
        for (var i = 0; i < hdrs.Length; i++) ws.Cell(4, i + 1).Value = hdrs[i];
        ws.Range(4, 1, 4, hdrs.Length).Style.Font.Bold = true;
        ws.Range(4, 1, 4, hdrs.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#F1F5F9");
        ws.SheetView.FreezeRows(4);

        var row = 5;
        foreach (var a in items)
        {
            ws.Cell(row, 1).Value = a.CreatedAt.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss");
            ws.Cell(row, 2).Value = SafeText(a.ActorName);
            ws.Cell(row, 3).Value = SafeText(ExportLocalizationHelper.UserOriginLabel(a.ActorOrigin, lang));
            ws.Cell(row, 4).Value = SafeText(a.Action);
            ws.Cell(row, 5).Value = SafeText(a.EntityName);
            ws.Cell(row, 6).Value = SafeText(a.EntityId);
            ws.Cell(row, 7).Value = SafeText(a.Summary);
            ws.Cell(row, 8).Value = SafeText(a.DetailJson);
            row++;
        }

        ExcelExportService.WriteSheetFooter(ws, row + 1, setting, lang);
        return ExcelExportService.ToBytes(wb);
    }
}
