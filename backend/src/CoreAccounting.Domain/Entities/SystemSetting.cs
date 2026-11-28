namespace CoreAccounting.Domain.Entities;

public sealed class SystemSetting
{
    public static readonly Guid SingletonId = Guid.Parse("00000000-0000-0000-0000-000000000001");

    public Guid Id { get; set; } = SingletonId;
    public string AppNameId { get; set; } = "CoreAccounting";
    public string AppNameZh { get; set; } = "CoreAccounting";
    public string AppSubtitleId { get; set; } = "Sistem Pembukuan Multi-Entitas & Kertas Kerja Pajak";
    public string AppSubtitleZh { get; set; } = "多企业核心账务与税务工作底稿系统";
    public string BrandShortCode { get; set; } = "CA";
    public string? AppLogoDataUrl { get; set; }
    public string? FaviconDataUrl { get; set; }

    public string FirmNameId { get; set; } = "KKP Nusantara & Rekan";
    public string FirmNameZh { get; set; } = "努山塔拉税务师事务所";
    public string FirmLicenseNo { get; set; } = "KIP-2841/PJ/2026";
    public string FirmNpwp { get; set; } = "09.112.334.5-012.000";
    public string FirmAddress { get; set; } = "Jl. Jenderal Sudirman Kav. 45, Jakarta Selatan";
    public string FirmEmail { get; set; } = "info@kkp-nusantara.id";
    public string FirmPhone { get; set; } = "+62 21 5500 1234";

    public string FooterTextId { get; set; } = "Hak Cipta Dilindungi. Sistem Akuntansi & Kertas Kerja Pajak Terpadu.";
    public string FooterTextZh { get; set; } = "版权所有 · 多企业核心账务与税务工作底稿系统";
    public string SupportContact { get; set; } = "yusuf.jaelani@nexspherestudio.com";

    public string PdfFooterNoteId { get; set; } = "Kertas kerja pembukuan & perpajakan terverifikasi sistem";
    public string PdfFooterNoteZh { get; set; } = "系统核验账务与税务工作底稿";
    public string DefaultSignatoryName { get; set; } = string.Empty;
    public string DefaultSignatoryTitleId { get; set; } = "Konsultan Pajak Terdaftar";
    public string DefaultSignatoryTitleZh { get; set; } = "注册税务师";

    public string DefaultCurrencyCode { get; set; } = "IDR";
    public int DefaultFiscalYear { get; set; } = 2026;
    public int FiscalYearMin { get; set; } = 2024;
    public int FiscalYearMax { get; set; } = 2028;
    public bool ShowLoginDemoPanel { get; set; } = false;
    public string? SystemAnnouncementId { get; set; }
    public string? SystemAnnouncementZh { get; set; }
    public string DefaultExportLangMode { get; set; } = "auto";
    public bool ShowPdfAddresses { get; set; } = true;
    public bool ShowPdfSignatureBlock { get; set; } = true;
    public int IdleTimeoutMinutes { get; set; } = 30;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid? UpdatedByUserId { get; set; }
}
