using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CoreAccounting.Tests;

public class Phase4ReportsAndDashboardTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly Guid CkpId = Guid.Parse("11111111-1111-1111-1111-111111111101");
    private static readonly Guid SbmId = Guid.Parse("11111111-1111-1111-1111-111111111102");
    private static readonly Guid MjnId = Guid.Parse("11111111-1111-1111-1111-111111111103");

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
    public async Task CkpFinancialStatements_ShouldMatchExactExcelTotalsAndBalanceSheet()
    {
        var client = await CreateAuthorizedClientAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");

        var ws10 = await GetScopedAsync<Worksheet10ReportDto>(client, "/api/reports/worksheet-10col?year=2026&fromMonth=1&toMonth=1", CkpId);
        Assert.Equal(1_698_339_877.1400m, ws10.TotalMutationDebit);
        Assert.Equal(1_698_339_877.1400m, ws10.TotalMutationCredit);
        Assert.Equal(644_692_043.8400m, ws10.TotalEndingDebit);
        Assert.Equal(644_692_043.8400m, ws10.TotalEndingCredit);
        Assert.Equal(-352_447_822.9000m, ws10.NetProfitOrLoss);
        Assert.Equal(ws10.FinalIncomeDebit, ws10.FinalIncomeCredit);
        Assert.Equal(ws10.FinalBalanceDebit, ws10.FinalBalanceCredit);

        var pl = await GetScopedAsync<IncomeStatementReportDto>(client, "/api/reports/income-statement?year=2026&fromMonth=1&toMonth=1", CkpId);
        Assert.Equal(-352_447_822.9000m, pl.NetProfit);

        var bs = await GetScopedAsync<BalanceSheetReportDto>(client, "/api/reports/balance-sheet?year=2026&asOfMonth=1", CkpId);
        Assert.True(bs.IsBalanced);
        Assert.Equal(0m, bs.Difference);
        Assert.Equal(-352_447_822.9000m, bs.CurrentPeriodNetProfit);

        var gl = await GetScopedAsync<GeneralLedgerReportDto>(client, "/api/reports/general-ledger?year=2026&fromMonth=1&toMonth=1", CkpId);
        var kas = gl.Accounts.Single(a => a.AccountCode == "111");
        Assert.Equal(139_758_055.0000m, kas.EndingBalance);
    }

    [Fact]
    public async Task SbmManufacturingStatements_ShouldComputeCogmCogsAndBalancedBalanceSheet()
    {
        var client = await CreateAuthorizedClientAsync("akuntan@kkp-nusantara.id", "Pajak#2026!");

        var pl = await GetScopedAsync<IncomeStatementReportDto>(client, "/api/reports/income-statement?year=2026&fromMonth=1&toMonth=1", SbmId);
        Assert.Equal(1_450_000_000m, pl.TotalOperatingRevenue);
        Assert.Equal(490_000_000m, pl.CogsBreakdown.RawMaterialUsed); // 420M + 70M stock opname
        Assert.Equal(185_000_000m, pl.CogsBreakdown.DirectLabor);
        Assert.Equal(65_000_000m, pl.CogsBreakdown.FactoryOverhead);
        Assert.Equal(740_000_000m, pl.CogsBreakdown.TotalCogs);
        Assert.Equal(710_000_000m, pl.GrossProfit);
        Assert.Equal(615_000_000m, pl.NetProfit);

        var matrix = await GetScopedAsync<IncomeStatement12MonthDto>(client, "/api/reports/income-statement-12m?year=2026", SbmId);
        Assert.Equal(1_450_000_000m, matrix.MonthlyRevenueTotals[0]);
        Assert.Equal(740_000_000m, matrix.MonthlyCogsTotals[0]);
        Assert.Equal(615_000_000m, matrix.AnnualNetProfit);

        var bs = await GetScopedAsync<BalanceSheetReportDto>(client, "/api/reports/balance-sheet?year=2026&asOfMonth=1", SbmId);
        Assert.True(bs.IsBalanced);
        Assert.Equal(0m, bs.Difference);
        Assert.Equal(615_000_000m, bs.CurrentPeriodNetProfit);
    }

    [Fact]
    public async Task InventoryClosing_ShouldGenerateAutoJournal_AndForbidExternalClient()
    {
        var clientUser = await CreateAuthorizedClientAsync("admin@citrakurnia.co.id", "Klien#2026!");
        var accountsCkp = await GetScopedAsync<List<AccountDto>>(clientUser, "/api/accounts", CkpId);

        var forbiddenPost = new HttpRequestMessage(HttpMethod.Post, "/api/inventory-closings")
        {
            Content = JsonContent.Create(new SaveInventoryClosingRequest(2026, 2, accountsCkp.First().Id, accountsCkp.Last().Id, 1000m, null))
        };
        forbiddenPost.Headers.Add("X-Company-Id", CkpId.ToString());
        Assert.Equal(HttpStatusCode.Forbidden, (await clientUser.SendAsync(forbiddenPost)).StatusCode);

        var accountant = await CreateAuthorizedClientAsync("akuntan@kkp-nusantara.id", "Pajak#2026!");
        var sbmAccs = await GetScopedAsync<List<AccountDto>>(accountant, "/api/accounts", SbmId);
        var rm = sbmAccs.Single(a => a.Code == "114-1");
        var cogsRm = sbmAccs.Single(a => a.Code == "510");

        var postReq = new HttpRequestMessage(HttpMethod.Post, "/api/inventory-closings")
        {
            Content = JsonContent.Create(new SaveInventoryClosingRequest(2026, 2, rm.Id, cogsRm.Id, 850_000_000m, "Opname Feb 2026"))
        };
        postReq.Headers.Add("X-Company-Id", SbmId.ToString());
        var postRes = await accountant.SendAsync(postReq);
        Assert.Equal(HttpStatusCode.Created, postRes.StatusCode);

        var overview = await GetScopedAsync<InventoryClosingOverviewDto>(accountant, "/api/inventory-closings?year=2026&asOfMonth=2", SbmId);
        var febClosing = overview.History.Single(h => h.Month == 2);
        Assert.Equal(880_000_000m, febClosing.OpeningBookValue);
        Assert.Equal(850_000_000m, febClosing.EndingStockValue);
        Assert.Equal(-30_000_000m, febClosing.AdjustmentAmount);
        Assert.NotNull(febClosing.JournalEntryId);

        var bsFeb = await GetScopedAsync<BalanceSheetReportDto>(accountant, "/api/reports/balance-sheet?year=2026&asOfMonth=2", SbmId);
        Assert.Equal(850_000_000m, bsFeb.CurrentAssets.Single(a => a.AccountCode == "114-1").Amount);
        Assert.True(bsFeb.IsBalanced);

        var delReq = new HttpRequestMessage(HttpMethod.Delete, $"/api/inventory-closings/{febClosing.Id}");
        delReq.Headers.Add("X-Company-Id", SbmId.ToString());
        Assert.Equal(HttpStatusCode.NoContent, (await accountant.SendAsync(delReq)).StatusCode);
    }

    [Fact]
    public async Task FirmDashboardAndReports_ShouldRespect2DRbacIsolation()
    {
        var sup = await CreateAuthorizedClientAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");
        var dashSup = await sup.GetFromJsonAsync<FirmDashboardDto>("/api/firm-dashboard?year=2026", JsonOptions);
        Assert.NotNull(dashSup);
        Assert.True(dashSup!.TotalCompanies >= 3);
        Assert.Contains(dashSup.Companies, c => c.CompanyId == MjnId && c.HealthStatus == "EmptyCoa");
        Assert.True(dashSup.TotalPendingReviews >= 1);

        var acc = await CreateAuthorizedClientAsync("akuntan@kkp-nusantara.id", "Pajak#2026!");
        var dashAcc = await acc.GetFromJsonAsync<FirmDashboardDto>("/api/firm-dashboard?year=2026", JsonOptions);
        Assert.DoesNotContain(dashAcc!.Companies, c => c.CompanyId == MjnId);
        Assert.Contains(dashAcc.Companies, c => c.CompanyId == CkpId);

        var viewer = await CreateAuthorizedClientAsync("investor@citrakurnia.co.id", "Klien#2026!");
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.GetAsync("/api/firm-dashboard?year=2026")).StatusCode);

        var ckpReport = await GetScopedAsync<BalanceSheetReportDto>(viewer, "/api/reports/balance-sheet?year=2026&asOfMonth=1", CkpId);
        Assert.True(ckpReport.IsBalanced);

        var crossReq = new HttpRequestMessage(HttpMethod.Get, "/api/reports/balance-sheet?year=2026&asOfMonth=1");
        crossReq.Headers.Add("X-Company-Id", SbmId.ToString());
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.SendAsync(crossReq)).StatusCode);
    }

    [Fact]
    public async Task PostgresRls_ShouldIsolateInventoryClosingsBetweenCompanies()
    {
        _ = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var tc = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        var db = scope.ServiceProvider.GetRequiredService<CoreAccountingDbContext>();

        tc.SetCompany(CkpId);
        await db.Database.CloseConnectionAsync();
        Assert.Empty(await db.InventoryClosings.ToListAsync());

        tc.SetCompany(SbmId);
        await db.Database.CloseConnectionAsync();
        Assert.NotEmpty(await db.InventoryClosings.ToListAsync());
    }
}
