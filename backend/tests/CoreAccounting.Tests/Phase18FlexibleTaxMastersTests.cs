using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CoreAccounting.Tests;

public class Phase18FlexibleTaxMastersTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    [Fact]
    public async Task Supervisor_ShouldCreateAndEditCustomDepGroups_AccountTypes_SptMappings_AndRegulations()
    {
        var sup = factory.CreateClient();
        var loginRes = await sup.PostAsJsonAsync("/api/auth/login", new LoginRequest("supervisor@kkp-nusantara.id", "Pajak#2026!"));
        loginRes.EnsureSuccessStatusCode();
        var auth = await loginRes.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        sup.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);

        Guid depId = Guid.Empty;
        Guid accTypeId = Guid.Empty;
        Guid sptId = Guid.Empty;

        try
        {
            // 1. Custom 25-year Building depreciation group enforces Straight-Line only
            var depCode = $"BGN25_{Random.Shared.Next(100, 999)}";
            var depRes = await sup.PostAsJsonAsync("/api/masters/depreciation-groups", new SaveDepreciationGroupRequest(
                depCode, "Bangunan Pabrik Beton 25 Thn", "25年混凝土厂房",
                DepreciationAssetKind.Building, 25, null, 10m,
                new DateOnly(2024, 1, 1), null, "PMK No. 72 Tahun 2023"));
            Assert.Equal(HttpStatusCode.Created, depRes.StatusCode);
            var dep = await depRes.Content.ReadFromJsonAsync<FiscalDepreciationGroupDto>(JsonOptions);
            depId = dep!.Id;
            Assert.Equal(4.0000m, dep.StraightLineRatePercent);
            Assert.Null(dep.DecliningBalanceRatePercent);

            var depPutRes = await sup.PutAsJsonAsync($"/api/masters/depreciation-groups/{depId}", new SaveDepreciationGroupRequest(
                depCode, "Bangunan Pabrik Beton Khusus", "25年专用厂房",
                DepreciationAssetKind.Building, 25, 4m, 8m,
                new DateOnly(2024, 1, 1), null, "PMK No. 72 Tahun 2023 Ps. 6"));
            depPutRes.EnsureSuccessStatusCode();

            // 2. Account Type: section/position mismatch fails 400; valid custom EXP_MEAL_50 succeeds
            var badTypeRes = await sup.PostAsJsonAsync("/api/masters/account-types", new CreateAccountTypeRequest(
                "BAD_SEC", "Invalid Section", "无效", NormalBalance.Debit,
                ReportPosition.BalanceSheet, ReportSection.GeneralAdminExpense, FiscalCategory.DeductibleNormal, 900));
            Assert.Equal(HttpStatusCode.BadRequest, badTypeRes.StatusCode);

            var typeCode = $"MEAL50_{Random.Shared.Next(100, 999)}";
            var typeRes = await sup.PostAsJsonAsync("/api/masters/account-types", new CreateAccountTypeRequest(
                typeCode, "Beban Makan & Entertainment 50%", "餐饮招待费(50%扣除)", NormalBalance.Debit,
                ReportPosition.IncomeStatement, ReportSection.GeneralAdminExpense, FiscalCategory.NonDeductible50, 195));
            Assert.Equal(HttpStatusCode.Created, typeRes.StatusCode);
            var createdType = await typeRes.Content.ReadFromJsonAsync<AccountTypeDto>(JsonOptions);
            accTypeId = createdType!.Id;

            var typePutRes = await sup.PutAsJsonAsync($"/api/masters/account-types/{accTypeId}", new UpdateAccountTypeRequest(
                "Beban Natura/Makan 50%", "员工餐饮补贴(50%)", NormalBalance.Debit,
                ReportPosition.IncomeStatement, ReportSection.GeneralAdminExpense, FiscalCategory.NonDeductible50, 196, true));
            typePutRes.EnsureSuccessStatusCode();

            // System account type retains structural NormalBalance/Position even if PUT tries changing it
            var types = await sup.GetFromJsonAsync<List<AccountTypeDto>>("/api/masters/account-types", JsonOptions);
            var cashType = types!.Single(t => t.Code == "CASH");
            var sysPut = await sup.PutAsJsonAsync($"/api/masters/account-types/{cashType.Id}", new UpdateAccountTypeRequest(
                cashType.NameId, cashType.NameZh, NormalBalance.Credit,
                ReportPosition.IncomeStatement, ReportSection.GeneralAdminExpense, cashType.DefaultFiscalCategory, cashType.SortOrder, false));
            sysPut.EnsureSuccessStatusCode();
            var updatedCash = await sysPut.Content.ReadFromJsonAsync<AccountTypeDto>(JsonOptions);
            Assert.Equal(NormalBalance.Debit, updatedCash!.NormalBalance);
            Assert.Equal(ReportPosition.BalanceSheet, updatedCash.ReportPosition);
            Assert.True(updatedCash.IsActive);

            // 3. SPT Mapping Create & Edit
            var sptCode = $"SPT_8A_{Random.Shared.Next(100, 999)}";
            var sptRes = await sup.PostAsJsonAsync("/api/masters/spt-mappings", new SaveSptMappingRequest(
                sptCode, "Lampiran 8A-1 Beban Maklon", "8A-1 委外加工成本", ReportPosition.IncomeStatement, 65));
            Assert.Equal(HttpStatusCode.Created, sptRes.StatusCode);
            var spt = await sptRes.Content.ReadFromJsonAsync<SptAccountMappingDto>(JsonOptions);
            sptId = spt!.Id;

            var sptPutRes = await sup.PutAsJsonAsync($"/api/masters/spt-mappings/{sptId}", new SaveSptMappingRequest(
                sptCode, "Lampiran 8A-1 Subkontrak Pabrik", "8A-1 委外加工费", ReportPosition.IncomeStatement, 66));
            sptPutRes.EnsureSuccessStatusCode();

            // 4. Edit existing Tax Regulation round-trip without altering values
            var regs = await sup.GetFromJsonAsync<List<TaxRegulationDto>>("/api/masters/tax-regulations", JsonOptions);
            var pphUmum = regs!.First(r => r.RuleCode == "PPH_BADAN_UMUM");
            var regPut = await sup.PutAsJsonAsync($"/api/masters/tax-regulations/{pphUmum.Id}", new UpdateTaxRegulationRequest(
                pphUmum.NameId, pphUmum.NameZh, pphUmum.RegulationRef, pphUmum.EffectiveFrom, pphUmum.EffectiveTo,
                pphUmum.StandardRatePercent, pphUmum.SmallTurnoverLimit, pphUmum.FacilityTurnoverCap,
                pphUmum.FacilityDiscountPercent, pphUmum.DppFactorNumerator, pphUmum.DppFactorDenominator,
                pphUmum.PkpRoundingUnit, pphUmum.Notes));
            regPut.EnsureSuccessStatusCode();
        }
        finally
        {
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<CoreAccountingDbContext>();
            var tenant = scope.ServiceProvider.GetRequiredService<ITenantContext>();
            tenant.SetBypassRls(true);
            if (depId != Guid.Empty) await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM fiscal_depreciation_groups WHERE id = {depId}");
            if (accTypeId != Guid.Empty) await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM account_types WHERE id = {accTypeId}");
            if (sptId != Guid.Empty) await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM spt_account_mappings WHERE id = {sptId}");
        }
    }

    [Fact]
    public async Task FixedAssetMonthlyDepreciation_ShouldRunAndReverseCleanly()
    {
        var sup = factory.CreateClient();
        var loginRes = await sup.PostAsJsonAsync("/api/auth/login", new LoginRequest("supervisor@kkp-nusantara.id", "Pajak#2026!"));
        loginRes.EnsureSuccessStatusCode();
        var auth = await loginRes.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        sup.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);

        const string sbmId = "11111111-1111-1111-1111-111111111102";
        var runReq = new HttpRequestMessage(HttpMethod.Post, "/api/fixed-assets/run-depreciation")
        {
            Content = JsonContent.Create(new RunMonthlyDepreciationRequest(2026, 6))
        };
        runReq.Headers.Add("X-Company-Id", sbmId);
        var runRes = await sup.SendAsync(runReq);
        runRes.EnsureSuccessStatusCode();
        var runDto = await runRes.Content.ReadFromJsonAsync<RunDepreciationResultDto>(JsonOptions);
        Assert.True(runDto!.ProcessedAssetsCount > 0);

        var revReq = new HttpRequestMessage(HttpMethod.Delete, "/api/fixed-assets/depreciation?year=2026&month=6");
        revReq.Headers.Add("X-Company-Id", sbmId);
        var revRes = await sup.SendAsync(revReq);
        revRes.EnsureSuccessStatusCode();

        var checkReq = new HttpRequestMessage(HttpMethod.Get, "/api/fixed-assets");
        checkReq.Headers.Add("X-Company-Id", sbmId);
        var assets = await (await sup.SendAsync(checkReq)).Content.ReadFromJsonAsync<List<FixedAssetDto>>(JsonOptions);
        Assert.DoesNotContain(assets!, a => a.Entries.Any(e => e.Year == 2026 && e.Month == 6));
    }
}
