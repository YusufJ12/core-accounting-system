using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Infrastructure.Services;

internal static class ExportLocalizationHelper
{
    private static string Label(string id, string zh, string lang) => PdfDocumentLayout.Label(id, zh, lang);

    public static string SheetName(string idName, string zhName, string lang) =>
        lang.Equals("zh", StringComparison.OrdinalIgnoreCase) ? zhName : idName;

    public static string YesNo(bool val, string lang) => val
        ? Label("Ya", "是", lang)
        : Label("Tidak", "否", lang);

    public static string NormalBalanceLabel(NormalBalance nb, string lang) => nb switch
    {
        NormalBalance.Debit => Label("Debit", "借方", lang),
        NormalBalance.Credit => Label("Kredit", "贷方", lang),
        _ => nb.ToString()
    };

    public static string FiscalCategoryLabel(FiscalCategory fc, string lang) => fc switch
    {
        FiscalCategory.DeductibleNormal => Label("Fiskal Normal", "税前可扣除", lang),
        FiscalCategory.NonDeductible100 => Label("Koreksi +100%", "100%不可扣除", lang),
        FiscalCategory.NonDeductible50 => Label("Koreksi +50%", "50%不可扣除", lang),
        FiscalCategory.FinalTax => Label("PPh Final", "最终税", lang),
        FiscalCategory.NonTaxable => Label("Bukan Objek Pajak", "免税/非应税", lang),
        _ => fc.ToString()
    };

    public static string JournalStatusLabel(JournalStatus st, string lang) => st switch
    {
        JournalStatus.Posted => Label("Diposting", "已过账", lang),
        JournalStatus.PendingReview => Label("Menunggu Review", "待审核", lang),
        JournalStatus.Draft => Label("Draft", "草稿", lang),
        JournalStatus.Rejected => Label("Ditolak", "已退回", lang),
        _ => st.ToString()
    };

    public static string JournalSourceLabel(JournalSourceType src, string lang) => src switch
    {
        JournalSourceType.GeneralJournal => Label("Jurnal Umum", "普通记账凭证", lang),
        JournalSourceType.OpeningBalance => Label("Saldo Awal", "期初余额", lang),
        JournalSourceType.CashBankWorksheet => Label("Kertas Kerja Kas/Bank", "现金银行工作底稿", lang),
        JournalSourceType.BulkImport => Label("Import Massal", "批量导入", lang),
        JournalSourceType.DepreciationAuto => Label("Penyusutan Aset", "固定资产折旧", lang),
        JournalSourceType.InventoryClosing => Label("Penyesuaian Persediaan", "期末存货结转", lang),
        JournalSourceType.YearEndRollover => Label("Rollover Akhir Tahun", "年终结转", lang),
        _ => src.ToString()
    };

    public static string DepreciationMethodLabel(DepreciationMethod m, string lang) => m switch
    {
        DepreciationMethod.StraightLine => Label("Garis Lurus", "直线法", lang),
        DepreciationMethod.DecliningBalance => Label("Saldo Menurun", "余额递减法", lang),
        _ => m.ToString()
    };

    public static string FixedAssetStatusLabel(FixedAssetStatus st, string lang) => st switch
    {
        FixedAssetStatus.Active => Label("Aktif", "在用", lang),
        FixedAssetStatus.Disposed => Label("Dilepas", "已处置", lang),
        _ => st.ToString()
    };

    public static string UserOriginLabel(UserOriginType origin, string lang) => origin switch
    {
        UserOriginType.InternalFirm => Label("Internal KKP", "事务所内部", lang),
        UserOriginType.ExternalClient => Label("Eksternal Klien", "客户外部", lang),
        _ => origin.ToString()
    };

    public static (string Id, string Zh) FiscalReasonPair(FiscalCategory fc, ReportSection sec)
    {
        var isRevSide = sec is ReportSection.OperatingRevenue or ReportSection.OtherIncome;
        return fc switch
        {
            FiscalCategory.FinalTax => isRevSide
                ? ("Koreksi Negatif PPh Final 4(2)", "最终所得税负调（第4条第2款）")
                : ("Koreksi Positif Biaya Terkait Penghasilan Final", "最终税相关费用正调"),
            FiscalCategory.NonTaxable => ("Bukan Objek Pajak (Pasal 4 ayat 3)", "免税/非应税收入（第4条第3款）"),
            FiscalCategory.NonDeductible100 => ("Koreksi Positif +100% (Pasal 9 UU PPh)", "100%纳税调增（所得税法第9条）"),
            FiscalCategory.NonDeductible50 => ("Koreksi Positif +50% (KEP-220/PJ./2002)", "50%纳税调增（KEP-220/PJ./2002）"),
            _ => ("Fiskal Normal (Deductible)", "税法正常可扣除")
        };
    }

    public static string FiscalReasonLabel(FiscalCategory fc, ReportSection sec, string? fallbackId, string lang)
    {
        var (id, zh) = FiscalReasonPair(fc, sec);
        return Label(string.IsNullOrWhiteSpace(fallbackId) ? id : fallbackId, zh, lang);
    }
}
