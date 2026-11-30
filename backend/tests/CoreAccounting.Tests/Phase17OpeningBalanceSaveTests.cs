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

public class Phase17OpeningBalanceSaveTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    [Fact]
    public async Task OpeningBalances_ShouldSaveDraftUnbalanced_PostBalanced_AndAllowUpdates()
    {
        var sup = factory.CreateClient();
        var loginRes = await sup.PostAsJsonAsync("/api/auth/login", new LoginRequest("supervisor@kkp-nusantara.id", "Pajak#2026!"));
        loginRes.EnsureSuccessStatusCode();
        var auth = await loginRes.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        sup.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);

        var code = $"OB{Random.Shared.Next(1000, 9999)}";
        Guid companyId = Guid.Empty;

        try
        {
            var createRes = await sup.PostAsJsonAsync("/api/companies", new CreateCompanyRequest(
                code, "PT. Uji Saldo Awal Plastik", "测试塑料制造公司",
                "01.999.888.7-412.000", IndustryType.Manufacturing, true, TaxRegime.GeneralArt17,
                null, true, new DateOnly(2026, 1, 1), "Tangerang", "Tangerang", "Hendra"));
            Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
            var company = await createRes.Content.ReadFromJsonAsync<CompanyDto>(JsonOptions);
            companyId = company!.Id;

            var templates = await sup.GetFromJsonAsync<List<CoaTemplateSummaryDto>>("/api/masters/coa-templates", JsonOptions);
            var mfgTpl = templates!.Single(t => t.Code == "TPL_MANUFACTURING");
            var applyReq = new HttpRequestMessage(HttpMethod.Post, "/api/accounts/apply-template")
            {
                Content = JsonContent.Create(new ApplyCoaTemplateRequest(mfgTpl.Id))
            };
            applyReq.Headers.Add("X-Company-Id", companyId.ToString());
            (await sup.SendAsync(applyReq)).EnsureSuccessStatusCode();

            var sheetReq = new HttpRequestMessage(HttpMethod.Get, "/api/opening-balances");
            sheetReq.Headers.Add("X-Company-Id", companyId.ToString());
            var sheet = await (await sup.SendAsync(sheetReq)).Content.ReadFromJsonAsync<OpeningBalanceSheetDto>(JsonOptions);
            Assert.NotNull(sheet);

            var cash = sheet!.Rows.Single(r => r.AccountCode == "111");
            var machine = sheet.Rows.Single(r => r.AccountCode == "121");
            var accumDep = sheet.Rows.Single(r => r.AccountCode == "121-1");
            var equity = sheet.Rows.Single(r => r.AccountCode == "300");

            // 1. Draft save (unbalanced single line)
            var draftReq = new HttpRequestMessage(HttpMethod.Put, "/api/opening-balances")
            {
                Content = JsonContent.Create(new SaveOpeningBalanceRequest(
                    [new SaveOpeningBalanceLineInput(cash.AccountId, 25_000_000m, 0m)],
                    SubmitForPosting: false))
            };
            draftReq.Headers.Add("X-Company-Id", companyId.ToString());
            var draftRes = await sup.SendAsync(draftReq);
            draftRes.EnsureSuccessStatusCode();

            var afterDraftReq = new HttpRequestMessage(HttpMethod.Get, "/api/opening-balances");
            afterDraftReq.Headers.Add("X-Company-Id", companyId.ToString());
            var afterDraft = await (await sup.SendAsync(afterDraftReq)).Content.ReadFromJsonAsync<OpeningBalanceSheetDto>(JsonOptions);
            Assert.Equal(JournalStatus.Draft, afterDraft!.Status);
            Assert.Equal(25_000_000m, afterDraft.TotalDebit);
            Assert.Equal(0m, afterDraft.TotalCredit);

            // 2. Balanced post including contra-asset on credit
            var postReq = new HttpRequestMessage(HttpMethod.Put, "/api/opening-balances")
            {
                Content = JsonContent.Create(new SaveOpeningBalanceRequest(
                    [
                        new SaveOpeningBalanceLineInput(cash.AccountId, 25_000_000m, 0m),
                        new SaveOpeningBalanceLineInput(machine.AccountId, 200_000_000m, 0m),
                        new SaveOpeningBalanceLineInput(accumDep.AccountId, 0m, 50_000_000m),
                        new SaveOpeningBalanceLineInput(equity.AccountId, 0m, 175_000_000m)
                    ],
                    SubmitForPosting: true))
            };
            postReq.Headers.Add("X-Company-Id", companyId.ToString());
            var postRes = await sup.SendAsync(postReq);
            postRes.EnsureSuccessStatusCode();

            // 3. Second PUT updating an already-Posted opening balance
            var updateReq = new HttpRequestMessage(HttpMethod.Put, "/api/opening-balances")
            {
                Content = JsonContent.Create(new SaveOpeningBalanceRequest(
                    [
                        new SaveOpeningBalanceLineInput(cash.AccountId, 30_000_000m, 0m),
                        new SaveOpeningBalanceLineInput(equity.AccountId, 0m, 30_000_000m)
                    ],
                    SubmitForPosting: true))
            };
            updateReq.Headers.Add("X-Company-Id", companyId.ToString());
            var updateRes = await sup.SendAsync(updateReq);
            updateRes.EnsureSuccessStatusCode();

            var finalReq = new HttpRequestMessage(HttpMethod.Get, "/api/opening-balances");
            finalReq.Headers.Add("X-Company-Id", companyId.ToString());
            var finalSheet = await (await sup.SendAsync(finalReq)).Content.ReadFromJsonAsync<OpeningBalanceSheetDto>(JsonOptions);
            Assert.Equal(JournalStatus.Posted, finalSheet!.Status);
            Assert.Equal(30_000_000m, finalSheet.TotalDebit);
            Assert.Equal(30_000_000m, finalSheet.TotalCredit);
        }
        finally
        {
            if (companyId != Guid.Empty)
            {
                using var scope = factory.Services.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<CoreAccountingDbContext>();
                var tenant = scope.ServiceProvider.GetRequiredService<ITenantContext>();
                tenant.SetBypassRls(true);
                await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM journal_entries WHERE company_id = {companyId}");
                await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM companies WHERE id = {companyId}");
            }
        }
    }
}
