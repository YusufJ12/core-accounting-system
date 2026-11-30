using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CoreAccounting.Tests;

public class Phase24TaxAccuracyAndAssetLifecycleTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private async Task<HttpClient> LoginSupervisorAsync()
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/auth/login", new LoginRequest("supervisor@kkp-nusantara.id", "Pajak#2026!"));
        res.EnsureSuccessStatusCode();
        var auth = await res.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
        return c;
    }

    private static Task<HttpResponseMessage> SendCoAsync(
        HttpClient client, HttpMethod method, string path, Guid companyId, HttpContent? content = null)
    {
        var req = new HttpRequestMessage(method, path) { Content = content };
        req.Headers.Add("X-Company-Id", companyId.ToString());
        return client.SendAsync(req);
    }

    private async Task<(CompanyDto Company, List<AccountDto> Accounts)> CreateTempCompanyAsync(
        HttpClient sup, string tag, TaxRegime regime, int? umkmStartYear)
    {
        var code = $"{tag}{Guid.NewGuid():N}"[..10].ToUpperInvariant();
        var createRes = await sup.PostAsJsonAsync("/api/companies", new CreateCompanyRequest(
            code, $"PT {tag} {code}", "测试税务公司", "01.444.555.6-000.000",
            IndustryType.Trading, true, regime, umkmStartYear, false, new DateOnly(2026, 1, 1), "Jakarta"));
        createRes.EnsureSuccessStatusCode();
        var co = (await createRes.Content.ReadFromJsonAsync<CompanyDto>(JsonOptions))!;

        var tpls = await sup.GetFromJsonAsync<List<CoaTemplateSummaryDto>>("/api/masters/coa-templates", JsonOptions);
        (await SendCoAsync(sup, HttpMethod.Post, "/api/accounts/apply-template", co.Id,
            JsonContent.Create(new ApplyCoaTemplateRequest(tpls!.First().Id)))).EnsureSuccessStatusCode();

        var accs = await (await SendCoAsync(sup, HttpMethod.Get, "/api/accounts", co.Id))
            .Content.ReadFromJsonAsync<List<AccountDto>>(JsonOptions);
        return (co, accs!);
    }

    private async Task CleanupCompanyAsync(Guid companyId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CoreAccountingDbContext>();
        var tc = scope.ServiceProvider.GetRequiredService<CoreAccounting.Application.Common.Interfaces.ITenantContext>();
        tc.SetBypassRls(true);
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM fixed_assets WHERE company_id = {companyId}");
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM inventory_closings WHERE company_id = {companyId}");
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM worksheet_templates WHERE company_id = {companyId}");
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM journal_entries WHERE company_id = {companyId}");
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM companies WHERE id = {companyId}");
    }

    [Fact]
    public async Task CorporateTax_ShouldExcludeIncomeTaxExpense_HandleUmkmExpiry_TrackLossUtilization_AndAutoCreatePeriods()
    {
        var sup = await LoginSupervisorAsync();
        var (co, accs) = await CreateTempCompanyAsync(sup, "P24T", TaxRegime.UmkmFinalPp55, 2024);

        try
        {
            var leaf = accs.Where(a => !a.IsHeader).ToList();
            var cash = leaf.First(a => a.ReportSection == ReportSection.CurrentAsset && a.NormalBalance == NormalBalance.Debit);
            var rev = leaf.First(a => a.ReportSection == ReportSection.OperatingRevenue);
            var taxExp = leaf.FirstOrDefault(a => a.ReportSection == ReportSection.IncomeTaxExpense);
            if (taxExp is null)
            {
                var accTypes = await sup.GetFromJsonAsync<List<AccountTypeDto>>("/api/masters/account-types", JsonOptions);
                var taxType = accTypes!.First(x => x.ReportSection == ReportSection.IncomeTaxExpense);
                var createTaxAcc = await SendCoAsync(sup, HttpMethod.Post, "/api/accounts", co.Id, JsonContent.Create(
                    new CreateAccountRequest("911", null, "Beban PPh Badan", "所得税费用", taxType.Id, NormalBalance.Debit, false, FiscalCategory.NonDeductible100, null)));
                createTaxAcc.EnsureSuccessStatusCode();
                taxExp = (await createTaxAcc.Content.ReadFromJsonAsync<AccountDto>(JsonOptions))!;
            }

            // Post 1B non-final revenue, 200M final revenue (line-level override), and 50M IncomeTaxExpense
            var jv1 = await SendCoAsync(sup, HttpMethod.Post, "/api/journals", co.Id, JsonContent.Create(
                new SaveJournalEntryRequest(new DateOnly(2026, 3, 10), "REV-MIX", "Mix Revenue", true, [
                    new(cash.Id, null, "Cash", 1_200_000_000m, 0m, null),
                    new(rev.Id, null, "Non-final sales", 0m, 1_000_000_000m, FiscalCategory.DeductibleNormal),
                    new(rev.Id, null, "Final sales", 0m, 200_000_000m, FiscalCategory.FinalTax)
                ])));
            jv1.EnsureSuccessStatusCode();

            var jv2 = await SendCoAsync(sup, HttpMethod.Post, "/api/journals", co.Id, JsonContent.Create(
                new SaveJournalEntryRequest(new DateOnly(2026, 12, 20), "TAX-911", "Accrued Income Tax", true, [
                    new(taxExp.Id, null, "Beban PPh", 50_000_000m, 0m, null),
                    new(cash.Id, null, "Bayar PPh", 0m, 50_000_000m, null)
                ])));
            jv2.EnsureSuccessStatusCode();

            // 1. Active UMKM (2024..2026 for PT): 0.5% ONLY on 1B non-final, IncomeTaxExpense excluded from CommercialProfitBeforeTax
            var umkmTax = await (await SendCoAsync(sup, HttpMethod.Get, "/api/tax-worksheets?year=2026", co.Id))
                .Content.ReadFromJsonAsync<CorporateTaxComputationDto>(JsonOptions);
            Assert.Equal(TaxRegime.UmkmFinalPp55, umkmTax!.AppliedRegime);
            Assert.Equal(1_200_000_000m, umkmTax.CommercialProfitBeforeTax);
            Assert.Equal(200_000_000m, umkmTax.FinalTaxedTurnover);
            Assert.Equal(1_000_000_000m, umkmTax.NonFinalTurnover);
            Assert.Equal(5_000_000m, umkmTax.UmkmFinalTaxEstimate);
            Assert.Equal("Final_UMKM_PP55", umkmTax.SettlementStatus);
            Assert.Equal(0m, umkmTax.EstimatedNextYearMonthlyPph25);
            Assert.Null(umkmTax.UmkmExpiredWarning);

            // 2. Expire PT PP 55 window (UmkmStartYear = 2023 -> expired in 2026) => switches to GeneralArt17 + warning
            var updRes = await sup.PutAsJsonAsync($"/api/companies/{co.Id}", new UpdateCompanyRequest(
                co.Name, co.NameZh, co.Npwp, co.IndustryType, co.IsPkp, TaxRegime.UmkmFinalPp55, 2023,
                co.RequireClientReview, co.OpeningBalanceDate, co.Address, true, co.City, co.SignatoryName, co.SignatoryTitleId, co.SignatoryTitleZh));
            updRes.EnsureSuccessStatusCode();

            // Register 2025 fiscal loss 300M
            (await SendCoAsync(sup, HttpMethod.Post, "/api/tax-worksheets/loss-carryforwards", co.Id,
                JsonContent.Create(new SaveTaxLossCarryforwardRequest(2025, 300_000_000m, 0m, "Rugi 2025"))))
                .EnsureSuccessStatusCode();

            var expiredTax = await (await SendCoAsync(sup, HttpMethod.Get, "/api/tax-worksheets?year=2026", co.Id))
                .Content.ReadFromJsonAsync<CorporateTaxComputationDto>(JsonOptions);
            Assert.Equal(TaxRegime.GeneralArt17, expiredTax!.AppliedRegime);
            Assert.False(string.IsNullOrWhiteSpace(expiredTax.UmkmExpiredWarning));
            Assert.Equal(1_000_000_000m, expiredTax.FiscalNetIncome);
            Assert.Equal(300_000_000m, expiredTax.TotalLossCompensated);
            Assert.Equal(700_000_000m, expiredTax.TaxableIncomePkpRounded);
            Assert.Equal(77_000_000m, expiredTax.CorporateTaxPayable);

            // 3. Close 2026 persists TaxLossUtilization; Reopen 2026 rolls it back cleanly
            (await SendCoAsync(sup, HttpMethod.Post, "/api/periods/close-year?year=2026", co.Id)).EnsureSuccessStatusCode();
            var lossesAfterClose = await (await SendCoAsync(sup, HttpMethod.Get, "/api/tax-worksheets/loss-carryforwards", co.Id))
                .Content.ReadFromJsonAsync<List<TaxLossCarryforwardDto>>(JsonOptions);
            Assert.NotNull(lossesAfterClose);
            Assert.Equal(300_000_000m, lossesAfterClose.Single(x => x.LossYear == 2025).UsedAmountPriorYears);
            Assert.Equal(0m, lossesAfterClose.Single(x => x.LossYear == 2025).RemainingAvailable);

            (await SendCoAsync(sup, HttpMethod.Post, "/api/periods/reopen-year?year=2026", co.Id)).EnsureSuccessStatusCode();
            var lossesAfterReopen = await (await SendCoAsync(sup, HttpMethod.Get, "/api/tax-worksheets/loss-carryforwards", co.Id))
                .Content.ReadFromJsonAsync<List<TaxLossCarryforwardDto>>(JsonOptions);
            Assert.Equal(300_000_000m, lossesAfterReopen!.Single(x => x.LossYear == 2025).RemainingAvailable);

            // 4. GET /api/periods?year=2028 auto-creates 12 Open periods
            var p2028 = await (await SendCoAsync(sup, HttpMethod.Get, "/api/periods?year=2028", co.Id))
                .Content.ReadFromJsonAsync<List<FiscalPeriodDto>>(JsonOptions);
            Assert.Equal(12, p2028!.Count);
            Assert.All(p2028, p => Assert.Equal(FiscalPeriodStatus.Open, p.Status));
        }
        finally
        {
            await CleanupCompanyAsync(co.Id);
        }
    }

    [Fact]
    public async Task FixedAsset_MigrationInitialAccum_ChronologicalGuard_UndoDispose_AndInventoryValidation_ShouldWork()
    {
        var sup = await LoginSupervisorAsync();
        var (co, accs) = await CreateTempCompanyAsync(sup, "P24A", TaxRegime.GeneralArt17, null);

        try
        {
            var leaf = accs.Where(a => !a.IsHeader).ToList();
            var cash = leaf.First(a => a.ReportSection == ReportSection.CurrentAsset && a.NormalBalance == NormalBalance.Debit);
            var fixedAcc = leaf.First(a => a.ReportSection == ReportSection.FixedAsset);
            var accumAcc = leaf.First(a => a.ReportSection == ReportSection.ContraAsset);
            var depExp = leaf.First(a => a.ReportSection == ReportSection.GeneralAdminExpense);
            var gainLoss = leaf.First(a => a.ReportSection == ReportSection.OtherIncome);
            var cogsAcc = leaf.First(a => a.ReportSection is ReportSection.CogsPurchase or ReportSection.CogsDirect or ReportSection.CogsRawMaterial);
            var groups = await sup.GetFromJsonAsync<List<FiscalDepreciationGroupDto>>("/api/masters/depreciation-groups", JsonOptions);
            var grp4y = groups!.First(g => g.UsefulLifeYears == 4 && g.AssetKind == DepreciationAssetKind.TangibleNonBuilding);

            // 1. Migrated asset with 12M initial accumulated depreciation (12 months prior)
            var createFa = await SendCoAsync(sup, HttpMethod.Post, "/api/fixed-assets", co.Id, JsonContent.Create(
                new CreateFixedAssetRequest("FA-MIG1", "Mesin Migrasi", "迁移设备", grp4y.Id, DepreciationMethod.StraightLine,
                    AssetCostAllocation.GeneralAdmin, new DateOnly(2025, 1, 1), 48_000_000m, 0m,
                    fixedAcc.Id, accumAcc.Id, depExp.Id, null, 12_000_000m, 12)));
            createFa.EnsureSuccessStatusCode();
            var fa = (await createFa.Content.ReadFromJsonAsync<FixedAssetDto>(JsonOptions))!;
            Assert.Equal(12_000_000m, fa.AccumulatedDepreciation);
            Assert.Equal(36_000_000m, fa.CurrentBookValue);

            // 2. Run Feb 2026 => 1M dep (accum 13M, NBV 35M), then out-of-order Jan 2026 MUST fail
            (await SendCoAsync(sup, HttpMethod.Post, "/api/fixed-assets/run-depreciation", co.Id,
                JsonContent.Create(new RunMonthlyDepreciationRequest(2026, 2)))).EnsureSuccessStatusCode();
            var outOfOrderDep = await SendCoAsync(sup, HttpMethod.Post, "/api/fixed-assets/run-depreciation", co.Id,
                JsonContent.Create(new RunMonthlyDepreciationRequest(2026, 1)));
            Assert.Equal(HttpStatusCode.BadRequest, outOfOrderDep.StatusCode);

            // 3. Disposal before Feb depreciation MUST fail; disposal on Feb 28 succeeds with Gain 5M (40M - 35M)
            var badDisp = await SendCoAsync(sup, HttpMethod.Post, $"/api/fixed-assets/{fa.Id}/dispose", co.Id, JsonContent.Create(
                new DisposeFixedAssetRequest(new DateOnly(2026, 1, 15), cash.Id, 40_000_000m, gainLoss.Id, "Bad date")));
            Assert.Equal(HttpStatusCode.BadRequest, badDisp.StatusCode);

            var dispRes = await SendCoAsync(sup, HttpMethod.Post, $"/api/fixed-assets/{fa.Id}/dispose", co.Id, JsonContent.Create(
                new DisposeFixedAssetRequest(new DateOnly(2026, 2, 28), cash.Id, 40_000_000m, gainLoss.Id, "Jual")));
            dispRes.EnsureSuccessStatusCode();
            var disposed = (await dispRes.Content.ReadFromJsonAsync<FixedAssetDto>(JsonOptions))!;
            Assert.Equal(FixedAssetStatus.Disposed, disposed.Status);
            Assert.Equal(5_000_000m, disposed.DisposalGainLoss);

            // 4. Undo disposal restores Active status & NBV 35M
            var undoRes = await SendCoAsync(sup, HttpMethod.Post, $"/api/fixed-assets/{fa.Id}/undo-dispose", co.Id);
            undoRes.EnsureSuccessStatusCode();
            var restored = (await undoRes.Content.ReadFromJsonAsync<FixedAssetDto>(JsonOptions))!;
            Assert.Equal(FixedAssetStatus.Active, restored.Status);
            Assert.Null(restored.DisposedDate);
            Assert.Equal(35_000_000m, restored.CurrentBookValue);

            // 5. Inventory closing validates COGS account type and chronological order
            var badInv = await SendCoAsync(sup, HttpMethod.Post, "/api/inventory-closings", co.Id, JsonContent.Create(
                new SaveInventoryClosingRequest(2026, 2, cash.Id, depExp.Id, 10_000_000m, "Wrong COGS")));
            Assert.Equal(HttpStatusCode.BadRequest, badInv.StatusCode);

            (await SendCoAsync(sup, HttpMethod.Post, "/api/inventory-closings", co.Id, JsonContent.Create(
                new SaveInventoryClosingRequest(2026, 2, cash.Id, cogsAcc.Id, 10_000_000m, "Opname Feb"))))
                .EnsureSuccessStatusCode();

            var olderInv = await SendCoAsync(sup, HttpMethod.Post, "/api/inventory-closings", co.Id, JsonContent.Create(
                new SaveInventoryClosingRequest(2026, 1, cash.Id, cogsAcc.Id, 8_000_000m, "Backdated Jan")));
            Assert.Equal(HttpStatusCode.BadRequest, olderInv.StatusCode);
        }
        finally
        {
            await CleanupCompanyAsync(co.Id);
        }
    }
}
