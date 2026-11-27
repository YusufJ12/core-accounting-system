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

public class Phase12CompanyStatsAndUxTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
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

    [Fact]
    public async Task GetCompanies_ShouldExposeReadinessAndPendingReviewCounts_ForCkpAndSbm()
    {
        var client = await CreateAuthorizedClientAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");
        var companies = await client.GetFromJsonAsync<List<CompanyDto>>("/api/companies", JsonOptions);
        Assert.NotNull(companies);

        var ckp = companies!.Single(c => c.Id == CkpId);
        Assert.True(ckp.AccountsCount >= 50);
        Assert.True(ckp.PostedJournalsCount >= 19);
        Assert.True(ckp.PendingReviewCount >= 1);

        var sbm = companies.Single(c => c.Id == SbmId);
        Assert.True(sbm.AccountsCount >= 30);
        Assert.True(sbm.HasOpeningBalance);
        Assert.True(sbm.PostedJournalsCount > 0);

        // Verify PUT /api/companies/{id} also preserves computed readiness stats
        var putRes = await client.PutAsJsonAsync($"/api/companies/{ckp.Id}", new UpdateCompanyRequest(
            ckp.Name,
            ckp.NameZh,
            ckp.Npwp,
            ckp.IndustryType,
            ckp.IsPkp,
            ckp.TaxRegime,
            ckp.UmkmStartYear,
            ckp.RequireClientReview,
            ckp.OpeningBalanceDate,
            ckp.Address,
            ckp.IsActive,
            ckp.City,
            ckp.SignatoryName,
            ckp.SignatoryTitleId,
            ckp.SignatoryTitleZh));
        putRes.EnsureSuccessStatusCode();
        var updated = await putRes.Content.ReadFromJsonAsync<CompanyDto>(JsonOptions);
        Assert.Equal(ckp.AccountsCount, updated!.AccountsCount);
        Assert.Equal(ckp.HasOpeningBalance, updated.HasOpeningBalance);
        Assert.Equal(ckp.PostedJournalsCount, updated.PostedJournalsCount);
        Assert.Equal(ckp.PendingReviewCount, updated.PendingReviewCount);
    }

    [Fact]
    public async Task NewCompany_ShouldReportZeroReadinessStats_AndIncrementWhenAccountAdded()
    {
        var sup = await CreateAuthorizedClientAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");
        var code = $"UX{Random.Shared.Next(1000, 9999)}";
        Guid createdId = Guid.Empty;

        try
        {
            var createRes = await sup.PostAsJsonAsync("/api/companies", new CreateCompanyRequest(
                code, "PT. Uji Statistik Kesiapan", "测试就绪企业",
                "09.888.777.6-501.000", IndustryType.Service, false, TaxRegime.GeneralArt17,
                null, true, new DateOnly(2026, 1, 1), "Surabaya"));
            Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
            var created = await createRes.Content.ReadFromJsonAsync<CompanyDto>(JsonOptions);
            Assert.NotNull(created);
            createdId = created!.Id;

            Assert.Equal(0, created.AccountsCount);
            Assert.False(created.HasOpeningBalance);
            Assert.Equal(0, created.PostedJournalsCount);
            Assert.Equal(0, created.PendingReviewCount);

            var types = await sup.GetFromJsonAsync<List<AccountTypeDto>>("/api/masters/account-types", JsonOptions);
            var gaType = types!.Single(t => t.Code == "GA_EXP");

            var addAccReq = new HttpRequestMessage(HttpMethod.Post, "/api/accounts")
            {
                Content = JsonContent.Create(new CreateAccountRequest(
                    "619", null, "Beban Operasional", "营业费用", gaType.Id, NormalBalance.Debit, false, FiscalCategory.DeductibleNormal, null))
            };
            addAccReq.Headers.Add("X-Company-Id", createdId.ToString());
            var addAccRes = await sup.SendAsync(addAccReq);
            Assert.Equal(HttpStatusCode.Created, addAccRes.StatusCode);

            var listAfter = await sup.GetFromJsonAsync<List<CompanyDto>>("/api/companies", JsonOptions);
            var refreshed = listAfter!.Single(c => c.Id == createdId);
            Assert.Equal(1, refreshed.AccountsCount);
            Assert.False(refreshed.HasOpeningBalance);
            Assert.Equal(0, refreshed.PostedJournalsCount);
            Assert.Equal(0, refreshed.PendingReviewCount);
        }
        finally
        {
            if (createdId != Guid.Empty)
            {
                using var scope = factory.Services.CreateScope();
                var tc = scope.ServiceProvider.GetRequiredService<ITenantContext>();
                var db = scope.ServiceProvider.GetRequiredService<CoreAccountingDbContext>();
                tc.SetBypassRls(true);
                await db.Database.ExecuteSqlRawAsync("DELETE FROM accounts WHERE company_id = {0}", createdId);
                await db.Database.ExecuteSqlRawAsync("DELETE FROM audit_logs WHERE company_id = {0}", createdId);
                await db.Database.ExecuteSqlRawAsync("DELETE FROM companies WHERE id = {0}", createdId);
            }
        }
    }
}
