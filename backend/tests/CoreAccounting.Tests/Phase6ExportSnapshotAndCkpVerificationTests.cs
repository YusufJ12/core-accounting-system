using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClosedXML.Excel;
using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CoreAccounting.Tests;

public class Phase6ExportSnapshotAndCkpVerificationTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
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

    private static async Task<HttpResponseMessage> GetScopedRawAsync(HttpClient client, string url, Guid companyId)
    {
        var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Add("X-Company-Id", companyId.ToString());
        return await client.SendAsync(req);
    }

    [Fact]
    public async Task CkpFullCrossVerification_ShouldMatchAllRealClientExcelMetrics()
    {
        var sup = await CreateAuthorizedClientAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");

        var gl = await (await GetScopedRawAsync(sup, "/api/reports/general-ledger?year=2026&fromMonth=1&toMonth=1", CkpId))
            .Content.ReadFromJsonAsync<GeneralLedgerReportDto>(JsonOptions);
        Assert.Equal(139_758_055.00m, gl!.Accounts.Single(a => a.AccountCode == "111").EndingBalance);
        Assert.Equal(-86_684_314.72m, gl.Accounts.Single(a => a.AccountCode == "112-1").EndingBalance);
        Assert.Equal(4_540_138.82m, gl.Accounts.Single(a => a.AccountCode == "112-1.2").EndingBalance);
        Assert.Equal(-410_000_000.00m, gl.Accounts.Single(a => a.AccountCode == "120").EndingBalance);

        var pl = await (await GetScopedRawAsync(sup, "/api/reports/income-statement?year=2026&fromMonth=1&toMonth=1", CkpId))
            .Content.ReadFromJsonAsync<IncomeStatementReportDto>(JsonOptions);
        Assert.Equal(-352_447_822.90m, pl!.NetProfit);

        var bs = await (await GetScopedRawAsync(sup, "/api/reports/balance-sheet?year=2026&asOfMonth=1", CkpId))
            .Content.ReadFromJsonAsync<BalanceSheetReportDto>(JsonOptions);
        Assert.True(bs!.IsBalanced);
        Assert.Equal(0m, bs.Difference);
    }

    [Fact]
    public async Task BilingualAndMandarinPdfExports_ShouldGenerateValidPdfForReports()
    {
        var viewer = await CreateAuthorizedClientAsync("investor@citrakurnia.co.id", "Klien#2026!");

        foreach (var path in new[]
        {
            "/api/exports/income-statement/pdf?year=2026&fromMonth=1&toMonth=1&lang=zh",
            "/api/exports/balance-sheet/pdf?year=2026&asOfMonth=1&lang=bilingual",
            "/api/exports/worksheet-10col/pdf?year=2026&fromMonth=1&toMonth=1&lang=id",
            "/api/exports/tax-reconciliation/pdf?year=2026&lang=bilingual"
        })
        {
            var res = await GetScopedRawAsync(viewer, path, CkpId);
            Assert.Equal(HttpStatusCode.OK, res.StatusCode);
            Assert.Equal("application/pdf", res.Content.Headers.ContentType?.MediaType);
            var bytes = await res.Content.ReadAsByteArrayAsync();
            Assert.True(bytes.Length > 2000);
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(bytes, 0, 5));
        }

        // ClientInput cannot export tax reconciliation
        var clientInput = await CreateAuthorizedClientAsync("admin@citrakurnia.co.id", "Klien#2026!");
        Assert.Equal(HttpStatusCode.Forbidden, (await GetScopedRawAsync(clientInput, "/api/exports/tax-reconciliation/pdf?year=2026", CkpId)).StatusCode);
    }

    [Fact]
    public async Task ClosedXmlExcelExports_ShouldContainChineseLabelsFormulasAndNumbers()
    {
        var sup = await CreateAuthorizedClientAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");
        var res = await GetScopedRawAsync(sup, "/api/exports/income-statement/xlsx?year=2026&fromMonth=1&toMonth=1&lang=bilingual", CkpId);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);

        var bytes = await res.Content.ReadAsByteArrayAsync();
        using var ms = new MemoryStream(bytes);
        using var wb = new XLWorkbook(ms);
        var ws = wb.Worksheet("LabaRugi");

        Assert.Contains("奇特拉库尼亚置业有限公司", ws.Cell(1, 1).GetString());
        var hasFormula = ws.CellsUsed(c => c.HasFormula).Any(c => c.FormulaA1.Contains("SUM("));
        Assert.True(hasFormula);
    }

    [Fact]
    public async Task AnnualClosingSnapshot_ShouldFreezeYear2025AndRejectEdits()
    {
        var sup = await CreateAuthorizedClientAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");

        var closeReq = new HttpRequestMessage(HttpMethod.Post, "/api/periods/close-year?year=2025");
        closeReq.Headers.Add("X-Company-Id", SbmId.ToString());
        var closeRes = await sup.SendAsync(closeReq);
        closeRes.EnsureSuccessStatusCode();
        var closedStatus = await closeRes.Content.ReadFromJsonAsync<AnnualClosingStatusDto>(JsonOptions);
        Assert.True(closedStatus!.IsLocked);
        Assert.Equal(12, closedStatus.LockedPeriodsCount);

        // Editing locked annual tax worksheet must fail
        var editReq = new HttpRequestMessage(HttpMethod.Put, "/api/tax-worksheets?year=2025")
        {
            Content = JsonContent.Create(new SaveAnnualTaxWorksheetRequest([], 0m, 0m, 0m, 0m, "Should fail"))
        };
        editReq.Headers.Add("X-Company-Id", SbmId.ToString());
        Assert.Equal(HttpStatusCode.BadRequest, (await sup.SendAsync(editReq)).StatusCode);

        // Cleanup 2025 test snapshot & periods
        using var scope = factory.Services.CreateScope();
        var tc = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        var db = scope.ServiceProvider.GetRequiredService<CoreAccountingDbContext>();
        tc.SetBypassRls(true);
        await db.Database.ExecuteSqlRawAsync("DELETE FROM annual_tax_worksheets WHERE company_id = {0} AND tax_year = 2025", SbmId);
        await db.Database.ExecuteSqlRawAsync("DELETE FROM fiscal_periods WHERE company_id = {0} AND year = 2025", SbmId);
    }
}
