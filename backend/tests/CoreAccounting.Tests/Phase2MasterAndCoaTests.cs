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

public class Phase2MasterAndCoaTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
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

    [Fact]
    public async Task SeededCkpAccounts_ShouldContain51RealAccountsWithChineseLabelsAndFiscalTags()
    {
        var client = await CreateAuthorizedClientAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");

        var accReq = new HttpRequestMessage(HttpMethod.Get, "/api/accounts");
        accReq.Headers.Add("X-Company-Id", CkpId.ToString());
        var accRes = await client.SendAsync(accReq);
        accRes.EnsureSuccessStatusCode();
        var accounts = await accRes.Content.ReadFromJsonAsync<List<AccountDto>>(JsonOptions);

        Assert.NotNull(accounts);
        Assert.Equal(51, accounts!.Count);

        var bankIpl = accounts.Single(a => a.Code == "112-1.2");
        Assert.Equal("112-1", bankIpl.ParentCode);
        Assert.False(string.IsNullOrWhiteSpace(bankIpl.NameZh));

        var denda = accounts.Single(a => a.Code == "526");
        Assert.Equal(FiscalCategory.NonDeductible100, denda.FiscalCategory);

        var bunga = accounts.Single(a => a.Code == "413");
        Assert.Equal(FiscalCategory.FinalTax, bunga.FiscalCategory);

        var ppnOut = accounts.Single(a => a.Code == "117");
        Assert.Equal(NormalBalance.Credit, ppnOut.NormalBalance);

        var projReq = new HttpRequestMessage(HttpMethod.Get, "/api/projects");
        projReq.Headers.Add("X-Company-Id", CkpId.ToString());
        var projRes = await client.SendAsync(projReq);
        projRes.EnsureSuccessStatusCode();
        var projects = await projRes.Content.ReadFromJsonAsync<List<CompanyProjectDto>>(JsonOptions);
        Assert.NotNull(projects);
        Assert.Contains(projects!, p => p.Code == "KAV-22");
    }

    [Fact]
    public async Task EffectiveDatedTaxRegulations_ShouldResolveCorrectPpnRateByDate()
    {
        var client = await CreateAuthorizedClientAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");

        var rules2023 = await client.GetFromJsonAsync<List<TaxRegulationDto>>("/api/masters/tax-regulations?asOfDate=2023-06-15", JsonOptions);
        var ppn2023 = rules2023!.Single(r => r.RuleCode == "PPN_STANDARD");
        Assert.Equal(11.0000m, ppn2023.StandardRatePercent);
        Assert.Equal(1, ppn2023.DppFactorNumerator);
        Assert.Equal(1, ppn2023.DppFactorDenominator);

        var rules2026 = await client.GetFromJsonAsync<List<TaxRegulationDto>>("/api/masters/tax-regulations?asOfDate=2026-06-15", JsonOptions);
        var ppn2026 = rules2026!.Single(r => r.RuleCode == "PPN_STANDARD");
        Assert.Equal(12.0000m, ppn2026.StandardRatePercent);
        Assert.Equal(11, ppn2026.DppFactorNumerator);
        Assert.Equal(12, ppn2026.DppFactorDenominator);
    }

    [Fact]
    public async Task CreatingNewTaxRegulationVersion_ShouldAutoClosePreviousOpenVersion()
    {
        var client = await CreateAuthorizedClientAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");
        var ruleCode = $"TEST_RULE_{Guid.NewGuid():N}"[..16].ToUpperInvariant();

        var v1Res = await client.PostAsJsonAsync("/api/masters/tax-regulations", new CreateTaxRegulationRequest(
            ruleCode, "Aturan V1", "规则第一版", "PMK-V1",
            new DateOnly(2024, 1, 1), null, 10m, null, null, null, 1, 1, 1000m, null, null));
        Assert.Equal(HttpStatusCode.Created, v1Res.StatusCode);

        var v2Res = await client.PostAsJsonAsync("/api/masters/tax-regulations", new CreateTaxRegulationRequest(
            ruleCode, "Aturan V2", "规则第二版", "PMK-V2",
            new DateOnly(2028, 1, 1), null, 15m, null, null, null, 1, 1, 1000m, null, null));
        Assert.Equal(HttpStatusCode.Created, v2Res.StatusCode);

        var hist2026 = await client.GetFromJsonAsync<List<TaxRegulationDto>>("/api/masters/tax-regulations?asOfDate=2026-06-01", JsonOptions);
        var resolved2026 = hist2026!.Single(r => r.RuleCode == ruleCode);
        Assert.Equal(10m, resolved2026.StandardRatePercent);
        Assert.Equal(new DateOnly(2027, 12, 31), resolved2026.EffectiveTo);

        var future2028 = await client.GetFromJsonAsync<List<TaxRegulationDto>>("/api/masters/tax-regulations?asOfDate=2028-02-01", JsonOptions);
        var resolved2028 = future2028!.Single(r => r.RuleCode == ruleCode);
        Assert.Equal(15m, resolved2028.StandardRatePercent);

        using var scope = factory.Services.CreateScope();
        var tc = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        var db = scope.ServiceProvider.GetRequiredService<CoreAccountingDbContext>();
        tc.SetBypassRls(true);
        await db.Database.ExecuteSqlRawAsync("DELETE FROM tax_regulations WHERE rule_code = {0}", ruleCode);
    }

    [Fact]
    public async Task PostgresRls_ShouldIsolateAccountsAndProjectsBetweenCompanies()
    {
        _ = factory.CreateClient();

        using var scope = factory.Services.CreateScope();
        var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        var db = scope.ServiceProvider.GetRequiredService<CoreAccountingDbContext>();

        tenantContext.SetCompany(SbmId);
        await db.Database.CloseConnectionAsync();

        var accounts = await db.Accounts.ToListAsync();
        var projects = await db.CompanyProjects.ToListAsync();

        Assert.NotEmpty(accounts);
        Assert.All(accounts, a => Assert.Equal(SbmId, a.CompanyId));
        Assert.Contains(accounts, a => a.Code == "114-1"); // Manufacturing raw material
        Assert.All(projects, p => Assert.Equal(SbmId, p.CompanyId));
        Assert.DoesNotContain(projects, p => p.Code == "KAV-22");
    }

    [Fact]
    public async Task CoaOperations_ShouldWorkForInternalFirm_AndForbidExternalClient()
    {
        // External client can read own CoA, but cannot mutate or read templates
        var clientUser = await CreateAuthorizedClientAsync("admin@citrakurnia.co.id", "Klien#2026!");
        var readReq = new HttpRequestMessage(HttpMethod.Get, "/api/accounts");
        readReq.Headers.Add("X-Company-Id", CkpId.ToString());
        Assert.Equal(HttpStatusCode.OK, (await clientUser.SendAsync(readReq)).StatusCode);

        var tplForbidden = await clientUser.GetAsync("/api/masters/coa-templates");
        Assert.Equal(HttpStatusCode.Forbidden, tplForbidden.StatusCode);

        var copyForbidden = new HttpRequestMessage(HttpMethod.Post, "/api/accounts/copy-from-company")
        {
            Content = JsonContent.Create(new CopyCoaFromCompanyRequest(SbmId))
        };
        copyForbidden.Headers.Add("X-Company-Id", CkpId.ToString());
        Assert.Equal(HttpStatusCode.Forbidden, (await clientUser.SendAsync(copyForbidden)).StatusCode);

        // Supervisor creates a new company and copies CoA from SBM or applies template
        var sup = await CreateAuthorizedClientAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");
        var newCoRes = await sup.PostAsJsonAsync("/api/companies", new CreateCompanyRequest(
            $"TST{Random.Shared.Next(100, 999)}", "PT. Uji Salin Akun", "测试企业",
            "09.111.222.3-401.000", IndustryType.Trading, true, TaxRegime.GeneralArt17,
            null, true, new DateOnly(2026, 1, 1), "Jakarta"));
        newCoRes.EnsureSuccessStatusCode();
        var newCo = await newCoRes.Content.ReadFromJsonAsync<CompanyDto>(JsonOptions);

        // Copy CoA from SBM -> new company
        var copyReq = new HttpRequestMessage(HttpMethod.Post, "/api/accounts/copy-from-company")
        {
            Content = JsonContent.Create(new CopyCoaFromCompanyRequest(SbmId))
        };
        copyReq.Headers.Add("X-Company-Id", newCo!.Id.ToString());
        var copyRes = await sup.SendAsync(copyReq);
        copyRes.EnsureSuccessStatusCode();
        var copySummary = await copyRes.Content.ReadFromJsonAsync<CoaBulkResultDto>(JsonOptions);
        Assert.True(copySummary!.AddedCount >= 30);

        // Open Akun (create custom expense account) on new company
        var types = await sup.GetFromJsonAsync<List<AccountTypeDto>>("/api/masters/account-types", JsonOptions);
        var gaType = types!.Single(t => t.Code == "GA_EXP");

        var openReq = new HttpRequestMessage(HttpMethod.Post, "/api/accounts")
        {
            Content = JsonContent.Create(new CreateAccountRequest(
                "619-1", null, "Biaya Jamuan Khusus", "招待费用",
                gaType.Id, NormalBalance.Debit, false, FiscalCategory.NonDeductible100, null))
        };
        openReq.Headers.Add("X-Company-Id", newCo.Id.ToString());
        var openRes = await sup.SendAsync(openReq);
        Assert.Equal(HttpStatusCode.Created, openRes.StatusCode);

        // Keep MJN untouched in this test so UI still shows empty CoA onboarding option
        Assert.NotEqual(MjnId, newCo.Id);

        using var scope = factory.Services.CreateScope();
        var tc = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        var db = scope.ServiceProvider.GetRequiredService<CoreAccountingDbContext>();
        tc.SetBypassRls(true);
        await db.Database.ExecuteSqlRawAsync("DELETE FROM accounts WHERE company_id = {0}", newCo.Id);
        await db.Database.ExecuteSqlRawAsync("DELETE FROM audit_logs WHERE company_id = {0}", newCo.Id);
        await db.Database.ExecuteSqlRawAsync("DELETE FROM companies WHERE id = {0}", newCo.Id);
    }
}
