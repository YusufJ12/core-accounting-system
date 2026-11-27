using System.Globalization;
using CoreAccounting.Domain.Entities;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CoreAccounting.Infrastructure.Services;

public static class PdfDocumentLayout
{
    private static readonly CultureInfo IdCulture = CultureInfo.GetCultureInfo("id-ID");

    static PdfDocumentLayout()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var fontDir = Path.Combine(AppContext.BaseDirectory, "Resources", "Fonts");
        if (Directory.Exists(fontDir))
        {
            foreach (var file in Directory.GetFiles(fontDir, "*.*").Where(f => f.EndsWith(".ttf") || f.EndsWith(".otf")))
            {
                using var stream = File.OpenRead(file);
                FontManager.RegisterFont(stream);
            }
        }
    }

    internal static TextStyle BaseStyle(float size = 8.5f) =>
        TextStyle.Default
            .FontFamily("Noto Sans SC", "Noto Sans CJK SC", "Microsoft YaHei", "SimSun")
            .FontSize(size)
            .FontColor("#0F172A");

    internal static string Label(string id, string zh, string lang) => lang.ToLowerInvariant() switch
    {
        "zh" => string.IsNullOrWhiteSpace(zh) ? id : zh,
        "bilingual" => string.IsNullOrWhiteSpace(zh) || zh == id ? id : $"{id} / {zh}",
        _ => id
    };

    internal static string Fmt(decimal val) =>
        val < 0m ? $"({Math.Abs(val).ToString("#,##0.00", IdCulture)})" : val.ToString("#,##0.00", IdCulture);

    internal static void CellAmt(IContainer c, decimal val, bool bold = false)
    {
        var txt = c.AlignRight().PaddingVertical(2).PaddingHorizontal(4).Text(Fmt(val));
        if (bold) txt.SemiBold();
        if (val < 0m) txt.FontColor("#B91C1C");
    }

    private static byte[]? TryDecodeRasterLogo(string? dataUrl)
    {
        if (string.IsNullOrWhiteSpace(dataUrl)) return null;
        string? b64 = null;
        if (dataUrl.StartsWith("data:image/png;base64,", StringComparison.OrdinalIgnoreCase))
            b64 = dataUrl["data:image/png;base64,".Length..];
        else if (dataUrl.StartsWith("data:image/jpeg;base64,", StringComparison.OrdinalIgnoreCase))
            b64 = dataUrl["data:image/jpeg;base64,".Length..];
        if (string.IsNullOrWhiteSpace(b64)) return null;

        var buf = new byte[(b64.Length * 3) / 4 + 4];
        return Convert.TryFromBase64String(b64, buf, out var written) && written > 0
            ? buf[..written]
            : null;
    }

    internal static void HeaderBlock(IContainer c, Company co, SystemSetting s, string title, string subtitle, string lang)
    {
        var coName = Label(co.Name, co.NameZh ?? string.Empty, lang);
        var firmLabel = Label(s.FirmNameId, s.FirmNameZh, lang);
        var licPart = string.IsNullOrWhiteSpace(s.FirmLicenseNo) ? string.Empty : $" ({s.FirmLicenseNo})";
        var logoBytes = TryDecodeRasterLogo(s.AppLogoDataUrl);

        c.PaddingBottom(8).BorderBottom(1).BorderColor("#CBD5E1").Column(col =>
        {
            col.Item().Row(r =>
            {
                r.RelativeItem().Column(left =>
                {
                    left.Item().Text(coName).FontSize(12).SemiBold().FontColor("#1E3A8A");
                    if (s.ShowPdfAddresses && !string.IsNullOrWhiteSpace(co.Address))
                        left.Item().Text(co.Address).FontSize(7f).FontColor("#475569");
                });
                r.ConstantItem(230).AlignRight().Column(right =>
                {
                    if (logoBytes is not null)
                        right.Item().AlignRight().PaddingBottom(2).Height(20).Image(logoBytes).FitHeight();
                    right.Item().AlignRight().Text($"{firmLabel}{licPart}").FontSize(7.5f).SemiBold().FontColor("#334155");
                    if (s.ShowPdfAddresses && !string.IsNullOrWhiteSpace(s.FirmAddress))
                        right.Item().AlignRight().Text(s.FirmAddress).FontSize(6.5f).FontColor("#475569");
                    if (s.ShowPdfAddresses && !string.IsNullOrWhiteSpace(s.FirmNpwp))
                        right.Item().AlignRight().Text($"NPWP KKP: {s.FirmNpwp}").FontSize(6.5f).FontColor("#475569");
                });
            });
            col.Item().PaddingTop(3).Text(title).FontSize(10.5f).SemiBold();
            col.Item().Text($"{subtitle} | NPWP: {co.Npwp} | {Label("Mata Uang", "币种", lang)}: {s.DefaultCurrencyCode}").FontSize(7.5f).FontColor("#475569");
        });
    }

    internal static void SignatureBlock(IContainer c, Company co, SystemSetting s, DateOnly reportDate, string lang)
    {
        if (!s.ShowPdfSignatureBlock) return;
        var cityPrefix = string.IsNullOrWhiteSpace(co.City) ? string.Empty : $"{co.City}, ";
        var dateLine = $"{cityPrefix}{reportDate:yyyy-MM-dd}";
        var firmTitle = Label(s.DefaultSignatoryTitleId, s.DefaultSignatoryTitleZh, lang);
        var clientTitle = Label(co.SignatoryTitleId, co.SignatoryTitleZh, lang);
        var coName = Label(co.Name, co.NameZh ?? string.Empty, lang);
        var firmName = Label(s.FirmNameId, s.FirmNameZh, lang);

        c.PaddingTop(14).Column(col =>
        {
            col.Item().AlignRight().Text(dateLine).FontSize(8f).FontColor("#475569");
            col.Item().PaddingTop(6).Row(r =>
            {
                r.RelativeItem().Column(left =>
                {
                    left.Item().AlignCenter().Text(Label("Disusun Oleh (Konsultan Pajak)", "编制方（税务师事务所）", lang)).FontSize(7.5f).FontColor("#475569");
                    left.Item().AlignCenter().Text(firmName).FontSize(7.5f).SemiBold();
                    left.Item().Height(34);
                    left.Item().AlignCenter().Text(string.IsNullOrWhiteSpace(s.DefaultSignatoryName) ? "( ______________________ )" : s.DefaultSignatoryName).SemiBold();
                    left.Item().AlignCenter().Text(firmTitle).FontSize(7.5f).FontColor("#475569");
                });
                r.ConstantItem(36);
                r.RelativeItem().Column(right =>
                {
                    right.Item().AlignCenter().Text(Label("Disetujui Oleh (Perusahaan)", "批准方（企业管理层）", lang)).FontSize(7.5f).FontColor("#475569");
                    right.Item().AlignCenter().Text(coName).FontSize(7.5f).SemiBold();
                    right.Item().Height(34);
                    right.Item().AlignCenter().Text(string.IsNullOrWhiteSpace(co.SignatoryName) ? "( ______________________ )" : co.SignatoryName).SemiBold();
                    right.Item().AlignCenter().Text(clientTitle).FontSize(7.5f).FontColor("#475569");
                });
            });
        });
    }

    internal static void FooterBlock(IContainer c, SystemSetting s, string lang)
    {
        var appName = Label(s.AppNameId, s.AppNameZh, lang);
        var note = Label(s.PdfFooterNoteId, s.PdfFooterNoteZh, lang);
        var sig = string.IsNullOrWhiteSpace(s.DefaultSignatoryName)
            ? string.Empty
            : $" | {s.DefaultSignatoryName} ({Label(s.DefaultSignatoryTitleId, s.DefaultSignatoryTitleZh, lang)})";

        c.PaddingTop(6).BorderTop(0.5f).BorderColor("#E2E8F0").Row(r =>
        {
            r.RelativeItem().Text($"{note}{sig}").FontSize(7f).FontColor("#475569");
            r.ConstantItem(160).AlignRight().Text(x =>
            {
                x.DefaultTextStyle(BaseStyle(7f).FontColor("#475569"));
                x.Span($"{appName} | ");
                x.CurrentPageNumber();
                x.Span("/");
                x.TotalPages();
            });
        });
    }

    public static byte[] GenerateSampleLetterheadPdf(Company co, SystemSetting s, string lang)
    {
        var title = Label("Contoh Tata Letak Kop Surat & Tanda Tangan Resmi", "正式公文抬头与签章样式预览", lang);
        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(24);
            page.DefaultTextStyle(BaseStyle(8.5f));
            page.Header().Element(c => HeaderBlock(c, co, s, title, Label("Pratinjau Pengaturan Dokumen", "系统文档设置实时预览", lang), lang));
            page.Content().PaddingTop(12).Column(col =>
            {
                col.Spacing(10);
                col.Item().Table(t =>
                {
                    t.ColumnsDefinition(cols => { cols.ConstantColumn(65); cols.RelativeColumn(); cols.ConstantColumn(120); });
                    t.Cell().Background("#F1F5F9").Padding(4).Text(Label("Kode", "代码", lang)).SemiBold();
                    t.Cell().Background("#F1F5F9").Padding(4).Text(Label("Keterangan Contoh", "示例科目", lang)).SemiBold();
                    t.Cell().Background("#F1F5F9").AlignRight().Padding(4).Text(Label("Jumlah (IDR)", "金额 (IDR)", lang)).SemiBold();

                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(4).Text("111");
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(4).Text(Label("Kas & Setara Kas", "库存现金及银行存款", lang));
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => CellAmt(c, 150_000_000m));

                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(4).Text("313");
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(4).Text(Label("Laba / (Rugi) Periode Berjalan", "本年净利润 / 亏损", lang));
                    t.Cell().BorderBottom(0.5f).BorderColor("#E2E8F0").Element(c => CellAmt(c, -25_500_000m));
                });
                col.Item().Element(c => SignatureBlock(c, co, s, DateOnly.FromDateTime(DateTime.Today), lang));
            });
            page.Footer().Element(c => FooterBlock(c, s, lang));
        })).GeneratePdf();
    }
}
