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

public class Phase5FixedAssetAndTaxTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly Guid CkpId = Guid.Parse("11111111-1111-1111-1111-111111111101");
    private static readonly Guid SbmId = Guid.Parse("11111111-1111-1111-1111-111111111102");

    private async Task<HttpClient> CreateAuthorizedClientAsync(string email, string password)
    {
        var client = factory.CreateClient();
        var res = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));
        res.EnsureSuccessStatusCode();
        var auth = await res.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
        return client;
    }

    private static async Task<T> GetScopedAsync<T>(HttpClient client, string url, Guid companyId)
    {
        var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Add("X-Company-Id", companyId.ToString());
        var res = await client.SendAsync(req);
        res.EnsureSuccessStatusCode();
        return (await res.Content.ReadFromJsonAsync<T>(JsonOptions))!;
    }

    [Fact]
    public async Task FixedAssetDepreciation_ShouldValidateBuildingMethod_AndGenerateAutoJournal()
    {
        var acc = await CreateAuthorizedClientAsync("akuntan@kkp-nusantara.id", "Pajak#2026!");
        var groups = await acc.GetFromJsonAsync<List<FiscalDepreciationGroupDto>>("/api/masters/depreciation-groups", JsonOptions);
        var bgn = groups!.Single(g => g.Code == "BGN_PERM");
        var sbmAccs = await GetScopedAsync<List<AccountDto>>(acc, "/api/accounts", SbmId);

        // Building cannot use DecliningBalance
        var invalidBgn = new HttpRequestMessage(HttpMethod.Post, "/api/fixed-assets")
        {
            Content = JsonContent.Create(new CreateFixedAssetRequest(
                "TEST-BGN", "Gudang Uji", "测试仓库", bgn.Id, DepreciationMethod.DecliningBalance,
                AssetCostAllocation.FactoryOverhead, new DateOnly(2026, 2, 1), 1_000_000_000m, 0m,
                sbmAccs.Single(a => a.Code == "122").Id,
                sbmAccs.Single(a => a.Code == "122-1").Id,
                sbmAccs.Single(a => a.Code == "532").Id,
                null))
        };
        invalidBgn.Headers.Add("X-Company-Id", SbmId.ToString());
        Assert.Equal(HttpStatusCode.BadRequest, (await acc.SendAsync(invalidBgn)).StatusCode);

        // Run Feb 2026 depreciation on SBM (960M / 96m = 10M + 48M / 48m = 1M => 11M total)
        var runReq = new HttpRequestMessage(HttpMethod.Post, "/api/fixed-assets/run-depreciation")
        {
            Content = JsonContent.Create(new RunMonthlyDepreciationRequest(2026, 2))
        };
        runReq.Headers.Add("X-Company-Id", SbmId.ToString());
        var runRes = await acc.SendAsync(runReq);
        runRes.EnsureSuccessStatusCode();
        var resDto = await runRes.Content.ReadFromJsonAsync<RunDepreciationResultDto>(JsonOptions);

        Assert.Equal(2, resDto!.ProcessedAssetsCount);
        Assert.Equal(11_000_000m, resDto.TotalDepreciationAmount);
        Assert.NotNull(resDto.JournalEntryId);

        // Cleanup Feb test depreciation so DB stays clean for other phase tests
        using var scope = factory.Services.CreateScope();
        var tc = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        var db = scope.ServiceProvider.GetRequiredService<CoreAccountingDbContext>();
        tc.SetBypassRls(true);
        await db.Database.ExecuteSqlRawAsync("DELETE FROM asset_depreciation_entries WHERE journal_entry_id = {0}", resDto.JournalEntryId!.Value);
        await db.Database.ExecuteSqlRawAsync("DELETE FROM journal_entries WHERE id = {0}", resDto.JournalEntryId!.Value);
    }

    [Fact]
    public async Task FixedAssetDisposal_ShouldGenerateBalancedGainLossJournal()
    {
        var acc = await CreateAuthorizedClientAsync("akuntan@kkp-nusantara.id", "Pajak#2026!");
        var groups = await acc.GetFromJsonAsync<List<FiscalDepreciationGroupDto>>("/api/masters/depreciation-groups", JsonOptions);
        var kel1 = groups!.Single(g => g.Code == "KEL_1");
        var sbmAccs = await GetScopedAsync<List<AccountDto>>(acc, "/api/accounts", SbmId);

        var createReq = new HttpRequestMessage(HttpMethod.Post, "/api/fixed-assets")
        {
            Content = JsonContent.Create(new CreateFixedAssetRequest(
                $"DSP-{Guid.NewGuid():N}"[..12].ToUpperInvariant(),
                "Laptop Uji Jual", "测试笔记本", kel1.Id, DepreciationMethod.StraightLine,
                AssetCostAllocation.GeneralAdmin, new DateOnly(2026, 3, 1), 24_000_000m, 0m,
                sbmAccs.Single(a => a.Code == "121").Id,
                sbmAccs.Single(a => a.Code == "121-1").Id,
                sbmAccs.Single(a => a.Code == "630").Id,
                null))
        };
        createReq.Headers.Add("X-Company-Id", SbmId.ToString());
        var createRes = await acc.SendAsync(createReq);
        createRes.EnsureSuccessStatusCode();
        var asset = await createRes.Content.ReadFromJsonAsync<FixedAssetDto>(JsonOptions);

        // Dispose immediately for 26M => NBV 24M => Gain +2M
        var dispReq = new HttpRequestMessage(HttpMethod.Post, $"/api/fixed-assets/{asset!.Id}/dispose")
        {
            Content = JsonContent.Create(new DisposeFixedAssetRequest(
                new DateOnly(2026, 3, 20),
                sbmAccs.Single(a => a.Code == "112").Id,
                26_000_000m,
                sbmAccs.Single(a => a.Code == "710").Id,
                "Jual unit uji"))
        };
        dispReq.Headers.Add("X-Company-Id", SbmId.ToString());
        var dispRes = await acc.SendAsync(dispReq);
        dispRes.EnsureSuccessStatusCode();
        var disposed = await dispRes.Content.ReadFromJsonAsync<FixedAssetDto>(JsonOptions);

        Assert.Equal(FixedAssetStatus.Disposed, disposed!.Status);
        Assert.Equal(2_000_000m, disposed.DisposalGainLoss);

        using var scope = factory.Services.CreateScope();
        var tc = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        var db = scope.ServiceProvider.GetRequiredService<CoreAccountingDbContext>();
        tc.SetBypassRls(true);
        var assetEntity = await db.FixedAssets.FirstAsync(f => f.Id == asset.Id);
        if (assetEntity.DisposalJournalEntryId.HasValue)
            await db.Database.ExecuteSqlRawAsync("DELETE FROM journal_entries WHERE id = {0}", assetEntity.DisposalJournalEntryId.Value);
        await db.Database.ExecuteSqlRawAsync("DELETE FROM fixed_assets WHERE id = {0}", asset.Id);
    }

    [Fact]
    public async Task CkpAndSbmTaxWorksheets_ShouldComputeFiscalReconciliationArt31EAndPph29()
    {
        var sup = await CreateAuthorizedClientAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");

        // 1. CKP Final Art. 4(2) + Non-Deductible PPh 21
        var ckpTax = await GetScopedAsync<CorporateTaxComputationDto>(sup, "/api/tax-worksheets?year=2026", CkpId);
        Assert.Equal(-352_447_822.9000m, ckpTax.CommercialProfitBeforeTax);
        Assert.Equal(142_869_500.0000m, ckpTax.FinalTaxedTurnover);
        Assert.Equal(-83_555_615.0000m, ckpTax.FiscalNetIncome);
        Assert.Equal(0m, ckpTax.CorporateTaxPayable);

        // 2. SBM Art. 31E 50% Discount + Manual PMK Adj (+15M) + 2024 Loss (100M) + Credits (47M) => PPh 29 11.3M
        var sbmTax = await GetScopedAsync<CorporateTaxComputationDto>(sup, "/api/tax-worksheets?year=2026", SbmId);
        Assert.Equal(1_450_000_000m, sbmTax.CommercialTurnover);
        Assert.Equal(615_000_000m, sbmTax.CommercialProfitBeforeTax);
        Assert.Equal(630_000_000m, sbmTax.FiscalNetIncome);
        Assert.Equal(100_000_000m, sbmTax.TotalLossCompensated);
        Assert.Equal(530_000_000m, sbmTax.TaxableIncomePkpRounded);
        Assert.Equal(530_000_000m, sbmTax.Facility31EPkp);
        Assert.Equal(0m, sbmTax.NonFacilityPkp);
        Assert.Equal(58_300_000m, sbmTax.CorporateTaxPayable);
        Assert.Equal(47_000_000m, sbmTax.TotalTaxCredits);
        Assert.Equal(11_300_000m, sbmTax.UnderOrOverPaymentAmount);
        Assert.Equal("KurangBayar_PPh29", sbmTax.SettlementStatus);
    }

    [Fact]
    public async Task Fase5RbacAndRls_ShouldBlockClientInput_AllowClientViewerRead_AndIsolateTables()
    {
        var clientInput = await CreateAuthorizedClientAsync("admin@citrakurnia.co.id", "Klien#2026!");
        var inpReq = new HttpRequestMessage(HttpMethod.Get, "/api/tax-worksheets?year=2026");
        inpReq.Headers.Add("X-Company-Id", CkpId.ToString());
        Assert.Equal(HttpStatusCode.Forbidden, (await clientInput.SendAsync(inpReq)).StatusCode);

        var viewer = await CreateAuthorizedClientAsync("investor@citrakurnia.co.id", "Klien#2026!");
        var viewerRead = await GetScopedAsync<CorporateTaxComputationDto>(viewer, "/api/tax-worksheets?year=2026", CkpId);
        Assert.Equal(0m, viewerRead.CorporateTaxPayable);

        var viewerMutate = new HttpRequestMessage(HttpMethod.Put, "/api/tax-worksheets?year=2026")
        {
            Content = JsonContent.Create(new SaveAnnualTaxWorksheetRequest([], 0m, 0m, 0m, 0m, null))
        };
        viewerMutate.Headers.Add("X-Company-Id", CkpId.ToString());
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.SendAsync(viewerMutate)).StatusCode);

        using var scope = factory.Services.CreateScope();
        var tc = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        var db = scope.ServiceProvider.GetRequiredService<CoreAccountingDbContext>();
        tc.SetCompany(CkpId);
        await db.Database.CloseConnectionAsync();

        var ckpAssets = await db.FixedAssets.ToListAsync();
        Assert.All(ckpAssets, a => Assert.Equal(CkpId, a.CompanyId));
        Assert.Empty(await db.TaxLossCarryforwards.ToListAsync());
    }
}
