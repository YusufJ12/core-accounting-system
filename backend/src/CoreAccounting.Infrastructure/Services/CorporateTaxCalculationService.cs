using System.Text.Json;
using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Services;

public static class CorporateTaxCalculationService
{
    public static async Task<CorporateTaxComputationDto> ComputeAsync(
        CoreAccountingDbContext db,
        ITenantContext tenantContext,
        Guid companyId,
        int taxYear,
        CancellationToken ct)
    {
        var company = await db.Companies.AsNoTracking().FirstAsync(c => c.Id == companyId, ct);
        var yearEnd = new DateOnly(taxYear, 12, 31);

        var pphUmumRule = await db.TaxRegulations
            .AsNoTracking()
            .Where(r => r.RuleCode == "PPH_BADAN_UMUM" && r.EffectiveFrom <= yearEnd && (r.EffectiveTo == null || r.EffectiveTo >= yearEnd))
            .OrderByDescending(r => r.EffectiveFrom)
            .FirstOrDefaultAsync(ct);

        var umkmRule = await db.TaxRegulations
            .AsNoTracking()
            .Where(r => r.RuleCode == "PPH_UMKM_PP55" && r.EffectiveFrom <= yearEnd && (r.EffectiveTo == null || r.EffectiveTo >= yearEnd))
            .OrderByDescending(r => r.EffectiveFrom)
            .FirstOrDefaultAsync(ct);

        var existingWs = await db.AnnualTaxWorksheets.AsNoTracking().FirstOrDefaultAsync(w => w.TaxYear == taxYear, ct);
        if (existingWs is { IsLocked: true } && !string.IsNullOrWhiteSpace(existingWs.SnapshotJson))
        {
            var frozen = JsonSerializer.Deserialize<AnnualClosingSnapshotDto>(existingWs.SnapshotJson);
            if (frozen?.TaxComputation is not null)
                return frozen.TaxComputation;
        }

        var accounts = await db.Accounts
            .Include(a => a.AccountType)
            .Include(a => a.SptMapping)
            .Where(a => !a.IsHeader)
            .OrderBy(a => a.Code)
            .AsNoTracking()
            .ToListAsync(ct);

        var lines = await db.JournalLines
            .Where(l => l.JournalEntry!.Status == JournalStatus.Posted && l.JournalEntry.Year == taxYear)
            .Select(l => new
            {
                l.AccountId,
                l.Debit,
                l.Credit,
                l.FiscalOverrideCategory,
                l.JournalEntry!.SourceType
            })
            .ToListAsync(ct);

        var lineByAcc = lines.GroupBy(l => l.AccountId).ToDictionary(g => g.Key, g => g.ToList());

        decimal turnover = 0m, finalTurnover = 0m, nonFinalTurnover = 0m, art31EGrossTurnover = 0m, commercialProfit = 0m;
        decimal autoPos = 0m, autoNeg = 0m;
        var reconciliations = new List<FiscalReconciliationAccountLineDto>();

        // Exclude IncomeTaxExpense (e.g., 911 Beban PPh Badan) from CommercialProfitBeforeTax per SPT 1771 Lampiran I.
        foreach (var acc in accounts.Where(a =>
            a.AccountType!.ReportPosition == ReportPosition.IncomeStatement
            && a.AccountType.ReportSection != ReportSection.IncomeTaxExpense))
        {
            if (!lineByAcc.TryGetValue(acc.Id, out var accLines)) continue;
            var sec = acc.AccountType!.ReportSection;
            var isRevSide = sec is ReportSection.OperatingRevenue or ReportSection.OtherIncome;

            decimal comTotal = 0m, pos = 0m, neg = 0m;
            foreach (var l in accLines)
            {
                var amt = isRevSide ? (l.Credit - l.Debit) : (l.Debit - l.Credit);
                if (amt == 0m) continue;
                comTotal += amt;
                var fc = l.FiscalOverrideCategory ?? acc.FiscalCategory;

                if (sec == ReportSection.OperatingRevenue)
                {
                    turnover += amt;
                    if (fc == FiscalCategory.FinalTax) finalTurnover += amt;
                    else if (fc != FiscalCategory.NonTaxable) nonFinalTurnover += amt;
                    if (fc != FiscalCategory.NonTaxable) art31EGrossTurnover += amt;
                }
                else if (sec == ReportSection.OtherIncome && fc != FiscalCategory.NonTaxable)
                {
                    art31EGrossTurnover += amt;
                }

                if (isRevSide)
                {
                    if (fc is FiscalCategory.FinalTax or FiscalCategory.NonTaxable) neg += amt;
                }
                else
                {
                    if (fc is FiscalCategory.NonDeductible100 or FiscalCategory.FinalTax) pos += amt;
                    else if (fc == FiscalCategory.NonDeductible50) pos += Math.Round(amt * 0.5m, 2, MidpointRounding.AwayFromZero);
                }
            }

            if (comTotal == 0m && pos == 0m && neg == 0m) continue;

            commercialProfit += isRevSide ? comTotal : -comTotal;
            autoPos += pos;
            autoNeg += neg;

            var fiscalAmt = isRevSide ? (comTotal - neg) : (comTotal - pos);
            var effectiveFc = accLines.Select(x => x.FiscalOverrideCategory).FirstOrDefault(x => x.HasValue) ?? acc.FiscalCategory;
            var (reasonCode, reasonZh) = ExportLocalizationHelper.FiscalReasonPair(effectiveFc, sec);

            reconciliations.Add(new FiscalReconciliationAccountLineDto(
                acc.Id, acc.Code, acc.NameId, acc.NameZh, sec, effectiveFc, comTotal, pos, neg, fiscalAmt, reasonCode, reasonZh));
        }

        // Prepayments recorded in GL (any TAX_PREPAID account, excluding OpeningBalance rollover lines)
        decimal ledger22 = 0m, ledger23 = 0m, ledger25 = 0m;
        foreach (var acc in accounts.Where(a => a.AccountType!.Code == "TAX_PREPAID"))
        {
            if (!lineByAcc.TryGetValue(acc.Id, out var accLines)) continue;
            var net = accLines.Where(l => l.SourceType != JournalSourceType.OpeningBalance).Sum(l => l.Debit - l.Credit);
            if (net == 0m) continue;
            switch (CorporateTaxRegimeHelper.DetectPrepaidPphArticle(acc))
            {
                case 22: ledger22 += net; break;
                case 23: ledger23 += net; break;
                case 25: ledger25 += net; break;
            }
        }

        var manualAdjustments = existingWs != null && !string.IsNullOrWhiteSpace(existingWs.ManualAdjustmentsJson)
            ? JsonSerializer.Deserialize<List<ManualFiscalAdjustmentDto>>(existingWs.ManualAdjustmentsJson) ?? []
            : [];

        var totalPos = autoPos + manualAdjustments.Sum(m => m.PositiveCorrection);
        var totalNeg = autoNeg + manualAdjustments.Sum(m => m.NegativeCorrection);
        var fiscalNetIncome = commercialProfit + totalPos - totalNeg;

        var roundUnit = pphUmumRule?.PkpRoundingUnit ?? 1000m;
        var stdRate = pphUmumRule?.StandardRatePercent ?? 22m;
        var facDiscount = pphUmumRule?.FacilityDiscountPercent ?? 50m;
        var facRate = stdRate * (100m - facDiscount) / 100m;
        var smallLimit = pphUmumRule?.SmallTurnoverLimit ?? 4_800_000_000m;
        var capLimit = pphUmumRule?.FacilityTurnoverCap ?? 50_000_000_000m;
        var umkmRatePercent = umkmRule?.StandardRatePercent ?? 0.5m;

        var regimeRes = CorporateTaxRegimeHelper.ResolveEffectiveRegime(
            company, taxYear, art31EGrossTurnover, smallLimit, pphUmumRule, umkmRule);
        var effectiveRegime = regimeRes.EffectiveRegime;

        // 5-Year Fiscal Loss Compensation (FIFO) accounting for prior closed-year utilizations
        var lossRows = await db.TaxLossCarryforwards
            .Include(l => l.Utilizations)
            .Where(l => l.LossYear < taxYear && l.ExpiresInYear >= taxYear)
            .OrderBy(l => l.LossYear)
            .AsNoTracking()
            .ToListAsync(ct);

        var remainingFiscalIncome = Math.Max(0m, fiscalNetIncome);
        var lossUsages = new List<LossCompensationUsageDto>();
        decimal totalLossCompensated = 0m;

        foreach (var lr in lossRows)
        {
            var priorUtilized = lr.UsedAmountPriorYears + lr.Utilizations.Where(u => u.TaxYear < taxYear).Sum(u => u.UsedAmount);
            var available = Math.Max(0m, lr.InitialLossAmount - priorUtilized);
            var used = effectiveRegime == TaxRegime.UmkmFinalPp55 ? 0m : Math.Min(available, remainingFiscalIncome);
            remainingFiscalIncome -= used;
            totalLossCompensated += used;
            lossUsages.Add(new LossCompensationUsageDto(lr.LossYear, lr.ExpiresInYear, available, used, available - used, lr.Id));
        }

        var pkpRounded = remainingFiscalIncome <= 0m
            ? 0m
            : Math.Floor(remainingFiscalIncome / roundUnit) * roundUnit;

        decimal facPkp = 0m, nonFacPkp = pkpRounded, corporateTax = 0m, umkmEstimate = 0m;
        if (effectiveRegime == TaxRegime.UmkmFinalPp55)
        {
            umkmEstimate = Math.Round(Math.Max(0m, nonFinalTurnover) * (umkmRatePercent / 100m), 2, MidpointRounding.AwayFromZero);
            facPkp = 0m;
            nonFacPkp = 0m;
        }
        else if (pkpRounded > 0m)
        {
            if (art31EGrossTurnover <= smallLimit)
            {
                facPkp = pkpRounded;
                nonFacPkp = 0m;
            }
            else if (art31EGrossTurnover <= capLimit && art31EGrossTurnover > 0m)
            {
                facPkp = Math.Round((smallLimit / art31EGrossTurnover) * pkpRounded, 0, MidpointRounding.AwayFromZero);
                nonFacPkp = Math.Max(0m, pkpRounded - facPkp);
            }

            corporateTax = Math.Round(facPkp * (facRate / 100m) + nonFacPkp * (stdRate / 100m), 2, MidpointRounding.AwayFromZero);
        }

        var cr22 = existingWs?.CreditPph22 ?? ledger22;
        var cr23 = existingWs?.CreditPph23 ?? ledger23;
        var cr24 = existingWs?.CreditPph24 ?? 0m;
        var cr25 = existingWs?.CreditPph25 ?? ledger25;
        var totalCredits = cr22 + cr23 + cr24 + cr25;

        var settlement = effectiveRegime == TaxRegime.UmkmFinalPp55
            ? (totalCredits > 0m ? -totalCredits : 0m)
            : corporateTax - totalCredits;
        var status = effectiveRegime == TaxRegime.UmkmFinalPp55
            ? (totalCredits > 0m ? "LebihBayar_PPh28A" : "Final_UMKM_PP55")
            : (settlement > 0m ? "KurangBayar_PPh29" : settlement < 0m ? "LebihBayar_PPh28A" : "Nihil");

        var estMonthlyPph25 = effectiveRegime == TaxRegime.UmkmFinalPp55
            ? 0m
            : Math.Round(Math.Max(0m, corporateTax - cr22 - cr23 - cr24) / 12m, 2, MidpointRounding.AwayFromZero);

        return new CorporateTaxComputationDto(
            taxYear, effectiveRegime, regimeRes.AppliedRegulationRef,
            turnover, finalTurnover, nonFinalTurnover, commercialProfit,
            reconciliations, manualAdjustments, totalPos, totalNeg, fiscalNetIncome,
            lossUsages, totalLossCompensated, pkpRounded, facPkp, nonFacPkp,
            stdRate, facRate, corporateTax, umkmEstimate,
            ledger22, ledger23, ledger25, cr22, cr23, cr24, cr25, totalCredits,
            settlement, status, estMonthlyPph25, existingWs?.Notes,
            roundUnit, smallLimit, capLimit, umkmRatePercent, art31EGrossTurnover,
            regimeRes.UmkmExpiredWarning, regimeRes.RegimeStatusNoteId, regimeRes.RegimeStatusNoteZh);
    }
}
