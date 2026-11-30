using System.Text.RegularExpressions;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Infrastructure.Services;

internal sealed record EffectiveTaxRegimeResolution(
    TaxRegime EffectiveRegime,
    string AppliedRegulationRef,
    string? UmkmExpiredWarning,
    string? RegimeStatusNoteId,
    string? RegimeStatusNoteZh);

internal static partial class CorporateTaxRegimeHelper
{
    [GeneratedRegex(@"\b(CV|FIRMA|KOPERASI)\b", RegexOptions.IgnoreCase)]
    private static partial Regex FourYearEntityRegex();

    [GeneratedRegex(@"\b22\b")]
    private static partial Regex Art22Regex();

    [GeneratedRegex(@"\b23\b")]
    private static partial Regex Art23Regex();

    [GeneratedRegex(@"\b25\b")]
    private static partial Regex Art25Regex();

    public static int? DetectPrepaidPphArticle(Account acc)
    {
        var haystack = $"{acc.NameId} {acc.NameZh} {acc.SptMapping?.Code} {acc.SptMapping?.NameId}";
        if (Art22Regex().IsMatch(haystack) || acc.Code == "116-2") return 22;
        if (Art23Regex().IsMatch(haystack) || acc.Code == "116-3") return 23;
        if (Art25Regex().IsMatch(haystack) || acc.Code == "116-4") return 25;
        return null;
    }

    public static EffectiveTaxRegimeResolution ResolveEffectiveRegime(
        Company company,
        int taxYear,
        decimal art31EGrossTurnover,
        decimal smallLimit,
        TaxRegulation? pphUmumRule,
        TaxRegulation? umkmRule)
    {
        var umumRef = pphUmumRule?.RegulationRef ?? "UU HPP (Pasal 17 & Pasal 31E)";
        var umkmRef = umkmRule?.RegulationRef ?? "PP No. 55 Tahun 2022";

        if (company.TaxRegime == TaxRegime.UmkmFinalPp55)
        {
            var isFourYearEntity = FourYearEntityRegex().IsMatch(company.Name);
            var maxYears = isFourYearEntity ? 4 : 3;
            var timeExpired = company.UmkmStartYear.HasValue && taxYear >= company.UmkmStartYear.Value + maxYears;
            var capExceeded = art31EGrossTurnover > smallLimit;

            if (timeExpired || capExceeded)
            {
                var reasonId = capExceeded
                    ? $"Peredaran bruto tahun {taxYear} melebihi batas UMKM Rp {smallLimit:N0}; wajib beralih ke Tarif Umum Pasal 17/31E."
                    : $"Masa fasilitas PP 55 ({maxYears} tahun sejak {company.UmkmStartYear}) berakhir sebelum tahun pajak {taxYear}; otomatis beralih ke Tarif Umum Pasal 17/31E.";
                var reasonZh = capExceeded
                    ? $"{taxYear}年度营业额已超过小微企业上限 Rp {smallLimit:N0}，已自动切换为一般企业所得税（第17/31E条）。"
                    : $"PP 55 小微企业优惠期限（自 {company.UmkmStartYear} 年起 {maxYears} 年）已于 {taxYear} 年度届满，已自动切换为一般税率（第17/31E条）。";
                return new EffectiveTaxRegimeResolution(TaxRegime.GeneralArt17, umumRef, reasonId, reasonId, reasonZh);
            }

            var yearsLeftInfoId = company.UmkmStartYear.HasValue
                ? $" (berlaku s/d tahun pajak {company.UmkmStartYear.Value + maxYears - 1})"
                : string.Empty;
            var yearsLeftInfoZh = company.UmkmStartYear.HasValue
                ? $"（适用至 {company.UmkmStartYear.Value + maxYears - 1} 年度）"
                : string.Empty;

            return new EffectiveTaxRegimeResolution(
                TaxRegime.UmkmFinalPp55,
                umkmRef,
                null,
                $"Skema PPh Final UMKM PP 55 (0,5%) dikenakan hanya atas peredaran bruto non-final{yearsLeftInfoId}. PPh Badan Pasal 17 Nihil.",
                $"小微企业最终所得税 PP 55（0.5%）仅针对非最终税营业额计征{yearsLeftInfoZh}，一般企业所得税为 0。");
        }

        if (company.TaxRegime == TaxRegime.DominantFinalArt4_2)
        {
            return new EffectiveTaxRegimeResolution(
                TaxRegime.DominantFinalArt4_2,
                $"PPh Final Pasal 4(2) & {umumRef}",
                null,
                "Rezim Dominan PPh Final Pasal 4(2): Penghasilan & biaya bertanda Final dikoreksi otomatis; PPh Badan Pasal 17/31E hanya atas penghasilan neto fiskal non-final.",
                "主导最终所得税（第4条第2款）模式：已标记最终税的收入与成本已自动纳税调整，仅对非最终税应税所得计征第17/31E条企业所得税。");
        }

        return new EffectiveTaxRegimeResolution(TaxRegime.GeneralArt17, umumRef, null, null, null);
    }
}
