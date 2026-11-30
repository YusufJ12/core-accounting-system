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

public class Phase20TaxWorksheetSaveTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    [Fact]
    public async Task PutTaxWorksheet_ShouldSaveManualAdjustment_ComputeArt31E_AndPersistCredits()
    {
        var sup = factory.CreateClient();
        var loginRes = await sup.PostAsJsonAsync("/api/auth/login", new LoginRequest("supervisor@kkp-nusantara.id", "Pajak#2026!"));
        loginRes.EnsureSuccessStatusCode();
        var auth = await loginRes.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        sup.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);

        var code = $"TX{Random.Shared.Next(1000, 9999)}";
        Guid companyId = Guid.Empty;

        try
        {
            var createRes = await sup.PostAsJsonAsync("/api/companies", new CreateCompanyRequest(
                code, "PT. Uji Rekonsiliasi Plastik", "测试税务调节公司",
                "02.814.920.5-412.000", IndustryType.Manufacturing, true, TaxRegime.GeneralArt17,
                null, true, new DateOnly(2026, 1, 1), "Tangerang", "Tangerang", "Hendra"));
            Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
            companyId = (await createRes.Content.ReadFromJsonAsync<CompanyDto>(JsonOptions))!.Id;

            var templates = await sup.GetFromJsonAsync<List<CoaTemplateSummaryDto>>("/api/masters/coa-templates", JsonOptions);
            var mfgTpl = templates!.Single(t => t.Code == "TPL_MANUFACTURING");
            var applyReq = new HttpRequestMessage(HttpMethod.Post, "/api/accounts/apply-template")
            {
                Content = JsonContent.Create(new ApplyCoaTemplateRequest(mfgTpl.Id))
            };
            applyReq.Headers.Add("X-Company-Id", companyId.ToString());
            (await sup.SendAsync(applyReq)).EnsureSuccessStatusCode();

            var accReq = new HttpRequestMessage(HttpMethod.Get, "/api/accounts");
            accReq.Headers.Add("X-Company-Id", companyId.ToString());
            var accs = (await (await sup.SendAsync(accReq)).Content.ReadFromJsonAsync<List<AccountDto>>(JsonOptions))!
                .ToDictionary(a => a.Code, a => a.Id);

            // Post journal matching Plastic Manufacturing commercial profit = 461,750,000 + prepaid PPh 22 (15M) + PPh 25 (10M)
            var jvReq = new HttpRequestMessage(HttpMethod.Post, "/api/journals")
            {
                Content = JsonContent.Create(new SaveJournalEntryRequest(
                    new DateOnly(2026, 1, 31), "UJI-TAX-01", "Transaksi Pabrik Plastik", true,
                    [
                        new SaveJournalLineInput(accs["112"], null, "Kas/Bank Masuk Bersih", 436_750_000m, 0m, null),
                        new SaveJournalLineInput(accs["116-2"], null, "PPh 22 Impor", 15_000_000m, 0m, null),
                        new SaveJournalLineInput(accs["116-4"], null, "PPh 25 Januari", 10_000_000m, 0m, null),
                        new SaveJournalLineInput(accs["510"], null, "HPP & Biaya Usaha", 1_040_000_000m, 0m, null),
                        new SaveJournalLineInput(accs["690"], null, "Denda Pajak", 2_000_000m, 0m, null),
                        new SaveJournalLineInput(accs["722"], null, "Pajak Bunga Bank", 1_000_000m, 0m, null),
                        new SaveJournalLineInput(accs["721"], null, "Adm Bank", 250_000m, 0m, null),
                        new SaveJournalLineInput(accs["410"], null, "Penjualan Produk", 0m, 1_500_000_000m, null),
                        new SaveJournalLineInput(accs["710"], null, "Bunga Bank", 0m, 5_000_000m, null)
                    ]))
            };
            jvReq.Headers.Add("X-Company-Id", companyId.ToString());
            (await sup.SendAsync(jvReq)).EnsureSuccessStatusCode();

            var getReq = new HttpRequestMessage(HttpMethod.Get, "/api/tax-worksheets?year=2026");
            getReq.Headers.Add("X-Company-Id", companyId.ToString());
            var initial = await (await sup.SendAsync(getReq)).Content.ReadFromJsonAsync<CorporateTaxComputationDto>(JsonOptions);
            Assert.Equal(461_750_000m, initial!.CommercialProfitBeforeTax);
            Assert.Equal(15_000_000m, initial.CreditPph22);
            Assert.Equal(10_000_000m, initial.CreditPph25);

            var putReq = new HttpRequestMessage(HttpMethod.Put, "/api/tax-worksheets?year=2026")
            {
                Content = JsonContent.Create(new SaveAnnualTaxWorksheetRequest(
                    [new ManualFiscalAdjustmentDto("ADJ-1", "Biaya Jamuan Buyer Plastik", "SE-27/PJ.22/1986", 3_250_000m, 0m)],
                    15_000_000m, 0m, 0m, 10_000_000m, "Rekonsiliasi Januari 2026"))
            };
            putReq.Headers.Add("X-Company-Id", companyId.ToString());
            var putRes = await sup.SendAsync(putReq);
            putRes.EnsureSuccessStatusCode();

            var updated = await putRes.Content.ReadFromJsonAsync<CorporateTaxComputationDto>(JsonOptions);
            Assert.Equal(463_000_000m, updated!.FiscalNetIncome);
            Assert.Equal(50_930_000m, updated.CorporateTaxPayable);
            Assert.Equal(25_000_000m, updated.TotalTaxCredits);
            Assert.Equal(25_930_000m, updated.UnderOrOverPaymentAmount);
            Assert.Equal("KurangBayar_PPh29", updated.SettlementStatus);

            var reloadReq = new HttpRequestMessage(HttpMethod.Get, "/api/tax-worksheets?year=2026");
            reloadReq.Headers.Add("X-Company-Id", companyId.ToString());
            var reloaded = await (await sup.SendAsync(reloadReq)).Content.ReadFromJsonAsync<CorporateTaxComputationDto>(JsonOptions);
            Assert.Single(reloaded!.ManualAdjustments);
            Assert.Equal(25_930_000m, reloaded.UnderOrOverPaymentAmount);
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
