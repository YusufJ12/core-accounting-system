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
        tenantContext.SetBypassRls(true);
        await db.Database.CloseConnectionAsync();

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

        tenantContext.SetCompany(companyId);
        await db.Database.CloseConnectionAsync();

        var existingWs = await db.AnnualTaxWorksheets.AsNoTracking().FirstOrDefaultAsync(w => w.TaxYear == taxYear, ct);
        if (existingWs is { IsLocked: true } && !string.IsNullOrWhiteSpace(existingWs.SnapshotJson))
        {
            var frozen = JsonSerializer.Deserialize<AnnualClosingSnapshotDto>(existingWs.SnapshotJson);
            if (frozen?.TaxComputation is not null)
                return frozen.TaxComputation;
        }

        var accounts = await db.Accounts
            .Include(a => a.AccountType)
            .Where(a => !a.IsHeader && a.IsActive)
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
                l.FiscalOverrideCategory
            })
            .ToListAsync(ct);

        var accById = accounts.ToDictionary(a => a.Id);
        var lineByAcc = lines.GroupBy(l => l.AccountId).ToDictionary(g => g.Key, g => g.ToList());

        decimal turnover = 0m, finalTurnover = 0m, nonFinalTurnover = 0m, commercialProfit = 0m;
        decimal autoPos = 0m, autoNeg = 0m;
        var reconciliations = new List<FiscalReconciliationAccountLineDto>();

        foreach (var acc in accounts.Where(a => a.AccountType!.ReportPosition == ReportPosition.IncomeStatement))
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

            if (comTotal == 0m) continue;

            if (sec == ReportSection.OperatingRevenue)
            {
                turnover += comTotal;
                if (acc.FiscalCategory == FiscalCategory.FinalTax) finalTurnover += comTotal;
                else nonFinalTurnover += comTotal;
            }

            commercialProfit += isRevSide ? comTotal : -comTotal;
            autoPos += pos;
            autoNeg += neg;

            var fiscalAmt = isRevSide ? (comTotal - neg) : (comTotal - pos);
            var effectiveFc = accLines.Select(x => x.FiscalOverrideCategory).FirstOrDefault(x => x.HasValue) ?? acc.FiscalCategory;
            var reasonCode = effectiveFc switch
            {
                FiscalCategory.FinalTax => isRevSide ? "Koreksi Negatif PPh Final 4(2)" : "Koreksi Positif Biaya Terkait Penghasilan Final",
                FiscalCategory.NonTaxable => "Bukan Objek Pajak (Pasal 4 ayat 3)",
                FiscalCategory.NonDeductible100 => "Koreksi Positif +100% (Pasal 9 UU PPh)",
                FiscalCategory.NonDeductible50 => "Koreksi Positif +50% (KEP-220/PJ./2002)",
                _ => "Fiskal Normal (Deductible)"
            };

            reconciliations.Add(new FiscalReconciliationAccountLineDto(
                acc.Id, acc.Code, acc.NameId, acc.NameZh, sec, effectiveFc, comTotal, pos, neg, fiscalAmt, reasonCode));
        }

        // Prepayments recorded in GL (e.g., 116-2, 116-3, 116-4)
        decimal ledger22 = 0m, ledger23 = 0m, ledger25 = 0m;
        foreach (var acc in accounts.Where(a => a.AccountType!.Code == "TAX_PREPAID" && a.Code.StartsWith("116-")))
        {
            if (!lineByAcc.TryGetValue(acc.Id, out var accLines)) continue;
            var net = accLines.Sum(l => l.Debit - l.Credit);
            if (acc.Code == "116-2" || acc.NameId.Contains("22")) ledger22 += net;
            else if (acc.Code == "116-3" || acc.NameId.Contains("23")) ledger23 += net;
            else if (acc.Code == "116-4" || acc.NameId.Contains("25")) ledger25 += net;
        }

        var ws = await db.AnnualTaxWorksheets.AsNoTracking().FirstOrDefaultAsync(w => w.TaxYear == taxYear, ct);
        var manualAdjustments = new List<ManualFiscalAdjustmentDto>();
        if (ws != null && !string.IsNullOrWhiteSpace(ws.ManualAdjustmentsJson))
        {
            manualAdjustments = JsonSerializer.Deserialize<List<ManualFiscalAdjustmentDto>>(ws.ManualAdjustmentsJson) ?? [];
        }

        var totalPos = autoPos + manualAdjustments.Sum(m => m.PositiveCorrection);
        var totalNeg = autoNeg + manualAdjustments.Sum(m => m.NegativeCorrection);
        var fiscalNetIncome = commercialProfit + totalPos - totalNeg;

        // 5-Year Fiscal Loss Compensation (FIFO)
        var lossRows = await db.TaxLossCarryforwards
            .Where(l => l.LossYear < taxYear && l.ExpiresInYear >= taxYear)
            .OrderBy(l => l.LossYear)
            .AsNoTracking()
            .ToListAsync(ct);

        var remainingFiscalIncome = Math.Max(0m, fiscalNetIncome);
        var lossUsages = new List<LossCompensationUsageDto>();
        decimal totalLossCompensated = 0m;

        foreach (var lr in lossRows)
        {
            var available = Math.Max(0m, lr.InitialLossAmount - lr.UsedAmountPriorYears);
            var used = company.TaxRegime == TaxRegime.UmkmFinalPp55 ? 0m : Math.Min(available, remainingFiscalIncome);
            remainingFiscalIncome -= used;
            totalLossCompensated += used;
            lossUsages.Add(new LossCompensationUsageDto(lr.LossYear, lr.ExpiresInYear, available, used, available - used));
        }

        var roundUnit = pphUmumRule?.PkpRoundingUnit ?? 1000m;
        var pkpRounded = remainingFiscalIncome <= 0m
            ? 0m
            : Math.Floor(remainingFiscalIncome / roundUnit) * roundUnit;

        var stdRate = pphUmumRule?.StandardRatePercent ?? 22m;
        var facDiscount = pphUmumRule?.FacilityDiscountPercent ?? 50m;
        var facRate = stdRate * (100m - facDiscount) / 100m;
        var smallLimit = pphUmumRule?.SmallTurnoverLimit ?? 4_800_000_000m;
        var capLimit = pphUmumRule?.FacilityTurnoverCap ?? 50_000_000_000m;

        decimal facPkp = 0m, nonFacPkp = pkpRounded, corporateTax = 0m, umkmEstimate = 0m;
        string appliedRef = pphUmumRule?.RegulationRef ?? "UU HPP (Pasal 17 & Pasal 31E)";

        if (company.TaxRegime == TaxRegime.UmkmFinalPp55)
        {
            var umkmRate = (umkmRule?.StandardRatePercent ?? 0.5m) / 100m;
            umkmEstimate = Math.Round(turnover * umkmRate, 2, MidpointRounding.AwayFromZero);
            appliedRef = umkmRule?.RegulationRef ?? "PP No. 55 Tahun 2022";
            facPkp = 0m;
            nonFacPkp = 0m;
        }
        else if (pkpRounded > 0m)
        {
            if (turnover <= smallLimit)
            {
                facPkp = pkpRounded;
                nonFacPkp = 0m;
            }
            else if (turnover <= capLimit)
            {
                facPkp = Math.Round((smallLimit / turnover) * pkpRounded, 0, MidpointRounding.AwayFromZero);
                nonFacPkp = Math.Max(0m, pkpRounded - facPkp);
            }

            corporateTax = Math.Round(facPkp * (facRate / 100m) + nonFacPkp * (stdRate / 100m), 2, MidpointRounding.AwayFromZero);
        }

        var cr22 = ws?.CreditPph22 ?? ledger22;
        var cr23 = ws?.CreditPph23 ?? ledger23;
        var cr24 = ws?.CreditPph24 ?? 0m;
        var cr25 = ws?.CreditPph25 ?? ledger25;
        var totalCredits = cr22 + cr23 + cr24 + cr25;
        var settlement = corporateTax - totalCredits;
        var status = settlement > 0m ? "KurangBayar_PPh29" : settlement < 0m ? "LebihBayar_PPh28A" : "Nihil";

        var basePph25Next = Math.Max(0m, corporateTax - cr22 - cr23 - cr24);
        var estMonthlyPph25 = Math.Round(basePph25Next / 12m, 2, MidpointRounding.AwayFromZero);

        return new CorporateTaxComputationDto(
            taxYear,
            company.TaxRegime,
            appliedRef,
            turnover,
            finalTurnover,
            nonFinalTurnover,
            commercialProfit,
            reconciliations,
            manualAdjustments,
            totalPos,
            totalNeg,
            fiscalNetIncome,
            lossUsages,
            totalLossCompensated,
            pkpRounded,
            facPkp,
            nonFacPkp,
            stdRate,
            facRate,
            corporateTax,
            umkmEstimate,
            ledger22,
            ledger23,
            ledger25,
            cr22,
            cr23,
            cr24,
            cr25,
            totalCredits,
            settlement,
            status,
            estMonthlyPph25,
            ws?.Notes);
    }
}
