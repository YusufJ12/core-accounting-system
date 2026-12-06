using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CoreAccounting.Tests;

public class Phase29RevisionTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private async Task<HttpClient> LoginAsync(string email, string password)
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));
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

    private async Task<(CompanyDto Company, List<AccountDto> Accounts)> CreateTempCompanyAsync(HttpClient sup, string tag)
    {
        var code = $"{tag}{Guid.NewGuid():N}"[..10].ToUpperInvariant();
        var createRes = await sup.PostAsJsonAsync("/api/companies", new CreateCompanyRequest(
            code, $"PT {tag} {code}", "测试公司", "01.777.888.9-000.000",
            IndustryType.Trading, true, TaxRegime.GeneralArt17, null, true, new DateOnly(2026, 1, 1), "Jakarta"));
        createRes.EnsureSuccessStatusCode();
        var co = (await createRes.Content.ReadFromJsonAsync<CompanyDto>(JsonOptions))!;

        var tpls = await sup.GetFromJsonAsync<List<CoaTemplateSummaryDto>>("/api/masters/coa-templates", JsonOptions);
        (await SendCoAsync(sup, HttpMethod.Post, "/api/accounts/apply-template", co.Id,
            JsonContent.Create(new ApplyCoaTemplateRequest(tpls!.First().Id)))).EnsureSuccessStatusCode();

        var accs = await (await SendCoAsync(sup, HttpMethod.Get, "/api/accounts", co.Id))
            .Content.ReadFromJsonAsync<List<AccountDto>>(JsonOptions);
        return (co, accs!);
    }

    private async Task CleanupCompanyAndUserAsync(Guid companyId, Guid userId = default)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CoreAccountingDbContext>();
        var tc = scope.ServiceProvider.GetRequiredService<CoreAccounting.Application.Common.Interfaces.ITenantContext>();
        tc.SetBypassRls(true);
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM journal_entries WHERE company_id = {companyId}");
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM accounts WHERE company_id = {companyId}");
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM companies WHERE id = {companyId}");
        if (userId != Guid.Empty)
            await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM users WHERE id = {userId}");
    }

    [Fact]
    public async Task ClientInput_ShouldFlexiblyUpdateOpeningBalances_WhenPeriodOpen()
    {
        var sup = await LoginAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");
        var (co, accs) = await CreateTempCompanyAsync(sup, "P29OB");
        Guid userId = Guid.Empty;
        try
        {
            var email = $"p29_ob_{Guid.NewGuid():N}"[..16] + "@test.local";
            var uRes = await sup.PostAsJsonAsync("/api/users", new CreateUserRequest(
                email, "Client OB Flex", "ClientOB#2026!",
                UserOriginType.ExternalClient, SystemRole.ClientUser, "id",
                [new UserCompanyAssignmentRequest(co.Id, CompanyRole.ClientInput)]));
            uRes.EnsureSuccessStatusCode();
            userId = (await uRes.Content.ReadFromJsonAsync<UserSummaryDto>(JsonOptions))!.Id;

            var debitAcc = accs.First(a => !a.IsHeader && a.ReportPosition == ReportPosition.BalanceSheet && a.NormalBalance == NormalBalance.Debit);
            var creditAcc = accs.First(a => !a.IsHeader && a.ReportPosition == ReportPosition.BalanceSheet && a.NormalBalance == NormalBalance.Credit);

            var client = await LoginAsync(email, "ClientOB#2026!");
            // Save partial Draft first
            var draftRes = await SendCoAsync(client, HttpMethod.Put, "/api/opening-balances", co.Id,
                JsonContent.Create(new SaveOpeningBalanceRequest([new(debitAcc.Id, 5_000_000m, 0m)], false)));
            Assert.Equal(HttpStatusCode.OK, draftRes.StatusCode);

            // Submit balanced -> PendingReview (RequireClientReview=true)
            var submitRes = await SendCoAsync(client, HttpMethod.Put, "/api/opening-balances", co.Id,
                JsonContent.Create(new SaveOpeningBalanceRequest(
                    [new(debitAcc.Id, 12_000_000m, 0m), new(creditAcc.Id, 0m, 12_000_000m)], true)));
            Assert.Equal(HttpStatusCode.OK, submitRes.StatusCode);
        }
        finally
        {
            await CleanupCompanyAndUserAsync(co.Id, userId);
        }
    }

    [Fact]
    public async Task ExternalClient_ShouldNotSeeLineNotes_AndIncludeNotesToggleShouldWorkOnExports()
    {
        var sup = await LoginAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");
        var (co, accs) = await CreateTempCompanyAsync(sup, "P29NT");
        Guid userId = Guid.Empty;
        try
        {
            var leaf = accs.Where(a => !a.IsHeader).Take(2).ToList();
            var secretNote = "INTERNAL-SECRET-LINE-NOTE-991";
            var createJ = await SendCoAsync(sup, HttpMethod.Post, "/api/journals", co.Id,
                JsonContent.Create(new SaveJournalEntryRequest(
                    new DateOnly(2026, 1, 15), "REF-NT-1", "Header Transaksi Publik", true,
                    [
                        new SaveJournalLineInput(leaf[0].Id, null, secretNote, 1_000_000m, 0m, null),
                        new SaveJournalLineInput(leaf[1].Id, null, secretNote, 0m, 1_000_000m, null)
                    ])));
            createJ.EnsureSuccessStatusCode();
            var jDto = (await createJ.Content.ReadFromJsonAsync<JournalEntryDto>(JsonOptions))!;

            var email = $"p29_nt_{Guid.NewGuid():N}"[..16] + "@test.local";
            var uRes = await sup.PostAsJsonAsync("/api/users", new CreateUserRequest(
                email, "Client Viewer Note", "ClientNT#2026!",
                UserOriginType.ExternalClient, SystemRole.ClientUser, "id",
                [new UserCompanyAssignmentRequest(co.Id, CompanyRole.ClientViewer)]));
            uRes.EnsureSuccessStatusCode();
            userId = (await uRes.Content.ReadFromJsonAsync<UserSummaryDto>(JsonOptions))!.Id;

            var ext = await LoginAsync(email, "ClientNT#2026!");
            var extDetail = await (await SendCoAsync(ext, HttpMethod.Get, $"/api/journals/{jDto.Id}", co.Id))
                .Content.ReadFromJsonAsync<JournalEntryDto>(JsonOptions);
            Assert.All(extDetail!.Lines, l => Assert.Equal(string.Empty, l.Description));

            var extGl = await (await SendCoAsync(ext, HttpMethod.Get, "/api/reports/general-ledger?year=2026&fromMonth=1&toMonth=12", co.Id))
                .Content.ReadFromJsonAsync<GeneralLedgerReportDto>(JsonOptions);
            Assert.DoesNotContain(extGl!.Accounts.SelectMany(a => a.Mutations), m => m.Description.Contains(secretNote));

            // Internal export with includeNotes=false & includeNotes=true both return valid PDF bytes
            var pdfNoNotes = await (await SendCoAsync(sup, HttpMethod.Get, $"/api/exports/journal-voucher/pdf?journalId={jDto.Id}&year=2026&lang=id&includeNotes=false", co.Id))
                .Content.ReadAsByteArrayAsync();
            var pdfWithNotes = await (await SendCoAsync(sup, HttpMethod.Get, $"/api/exports/journal-voucher/pdf?journalId={jDto.Id}&year=2026&lang=id&includeNotes=true", co.Id))
                .Content.ReadAsByteArrayAsync();
            Assert.Equal("%PDF", Encoding.ASCII.GetString(pdfNoNotes, 0, 4));
            Assert.Equal("%PDF", Encoding.ASCII.GetString(pdfWithNotes, 0, 4));
        }
        finally
        {
            await CleanupCompanyAndUserAsync(co.Id, userId);
        }
    }

    [Fact]
    public async Task IncomeStatement_ShouldExcludeOpeningBalanceByDefault_AndIncludeWhenFalse()
    {
        var sup = await LoginAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");
        var (co, accs) = await CreateTempCompanyAsync(sup, "P29PL");
        try
        {
            var bsAcc = accs.First(a => !a.IsHeader && a.ReportPosition == ReportPosition.BalanceSheet);
            var revAcc = accs.First(a => !a.IsHeader && a.ReportPosition == ReportPosition.IncomeStatement && a.NormalBalance == NormalBalance.Credit);

            // Seed an OpeningBalance entry that touches a Revenue account directly in DB to test partial toggle
            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<CoreAccountingDbContext>();
                var tc = scope.ServiceProvider.GetRequiredService<CoreAccounting.Application.Common.Interfaces.ITenantContext>();
                tc.SetBypassRls(true);
                var obId = Guid.NewGuid();
                db.JournalEntries.Add(new JournalEntry
                {
                    Id = obId, CompanyId = co.Id, JournalNumber = "OB-202601-999",
                    EntryDate = new DateOnly(2026, 1, 1), Year = 2026, Month = 1,
                    ReferenceNo = "OB-PL", SourceType = JournalSourceType.OpeningBalance,
                    Status = JournalStatus.Posted, Description = "OB with Revenue",
                    TotalDebit = 2_000_000m, TotalCredit = 2_000_000m,
                    CreatedByUserId = Guid.NewGuid(), CreatedByName = "Seeder", CreatedByOrigin = UserOriginType.InternalFirm,
                    Lines =
                    [
                        new JournalLine { Id = Guid.NewGuid(), CompanyId = co.Id, JournalEntryId = obId, LineNo = 1, AccountId = bsAcc.Id, Debit = 2_000_000m, Credit = 0m },
                        new JournalLine { Id = Guid.NewGuid(), CompanyId = co.Id, JournalEntryId = obId, LineNo = 2, AccountId = revAcc.Id, Debit = 0m, Credit = 2_000_000m }
                    ]
                });
                await db.SaveChangesAsync();
            }

            var partial = await (await SendCoAsync(sup, HttpMethod.Get, "/api/reports/income-statement?year=2026&fromMonth=1&toMonth=12", co.Id))
                .Content.ReadFromJsonAsync<IncomeStatementReportDto>(JsonOptions);
            Assert.Equal(0m, partial!.TotalOperatingRevenue);

            var withOb = await (await SendCoAsync(sup, HttpMethod.Get, "/api/reports/income-statement?year=2026&fromMonth=1&toMonth=12&excludeOpeningBalance=false", co.Id))
                .Content.ReadFromJsonAsync<IncomeStatementReportDto>(JsonOptions);
            Assert.Equal(2_000_000m, withOb!.TotalOperatingRevenue);

            // Also verify partial vs YTD accumulation when fromMonth > 1 (Feb only vs Jan+Feb)
            var janJournal = await SendCoAsync(sup, HttpMethod.Post, "/api/journals", co.Id,
                JsonContent.Create(new SaveJournalEntryRequest(
                    new DateOnly(2026, 1, 20), "REF-JAN", "Jan Rev", true,
                    [new(bsAcc.Id, null, "Jan", 500_000m, 0m, null), new(revAcc.Id, null, "Jan", 0m, 500_000m, null)])));
            janJournal.EnsureSuccessStatusCode();
            var febJournal = await SendCoAsync(sup, HttpMethod.Post, "/api/journals", co.Id,
                JsonContent.Create(new SaveJournalEntryRequest(
                    new DateOnly(2026, 2, 10), "REF-FEB", "Feb Rev", true,
                    [new(bsAcc.Id, null, "Feb", 300_000m, 0m, null), new(revAcc.Id, null, "Feb", 0m, 300_000m, null)])));
            febJournal.EnsureSuccessStatusCode();

            var febPartial = await (await SendCoAsync(sup, HttpMethod.Get, "/api/reports/income-statement?year=2026&fromMonth=2&toMonth=2&excludeOpeningBalance=true", co.Id))
                .Content.ReadFromJsonAsync<IncomeStatementReportDto>(JsonOptions);
            Assert.Equal(300_000m, febPartial!.TotalOperatingRevenue);

            var febWithOb = await (await SendCoAsync(sup, HttpMethod.Get, "/api/reports/income-statement?year=2026&fromMonth=2&toMonth=2&excludeOpeningBalance=false", co.Id))
                .Content.ReadFromJsonAsync<IncomeStatementReportDto>(JsonOptions);
            Assert.Equal(2_800_000m, febWithOb!.TotalOperatingRevenue);

            var glPdf = await (await SendCoAsync(sup, HttpMethod.Get, "/api/exports/general-ledger/pdf?year=2026&fromMonth=1&toMonth=12&lang=id", co.Id))
                .Content.ReadAsByteArrayAsync();
            Assert.Equal("%PDF", Encoding.ASCII.GetString(glPdf, 0, 4));
        }
        finally
        {
            await CleanupCompanyAndUserAsync(co.Id);
        }
    }

    [Fact]
    public async Task CoaTemplateCrud_ShouldCreateGetUpdateDelete()
    {
        var sup = await LoginAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");
        var code = $"P29TPL{Guid.NewGuid():N}"[..12].ToUpperInvariant();
        Guid createdId = Guid.Empty;
        try
        {
            var accTypes = await sup.GetFromJsonAsync<List<AccountTypeDto>>("/api/masters/account-types", JsonOptions);
            var t1 = accTypes!.First().Code;
            var t2 = accTypes!.Last().Code;

            var createRes = await sup.PostAsJsonAsync("/api/masters/coa-templates", new SaveCoaTemplateRequest(
                code, "Template Kustom P29", "自定义模板 P29", IndustryType.Service, "Desc ID", "Desc ZH",
                [new SaveCoaTemplateItemInput("111", null, "Kas Kustom", "现金", t1, false, FiscalCategory.DeductibleNormal, null, 1)]));
            Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
            var created = (await createRes.Content.ReadFromJsonAsync<CoaTemplateDetailDto>(JsonOptions))!;
            createdId = created.Id;

            var fetched = await sup.GetFromJsonAsync<CoaTemplateDetailDto>($"/api/masters/coa-templates/{createdId}", JsonOptions);
            Assert.Single(fetched!.Items);

            var updRes = await sup.PutAsJsonAsync($"/api/masters/coa-templates/{createdId}", new SaveCoaTemplateRequest(
                code, "Template Kustom Updated", "自定义模板更新", IndustryType.Service, "Desc", "Desc",
                [
                    new SaveCoaTemplateItemInput("111", null, "Kas Kustom", "现金", t1, false, FiscalCategory.DeductibleNormal, null, 1),
                    new SaveCoaTemplateItemInput("411", null, "Pendapatan Jasa", "服务收入", t2, false, FiscalCategory.DeductibleNormal, null, 2)
                ]));
            Assert.Equal(HttpStatusCode.OK, updRes.StatusCode);
            var updated = (await updRes.Content.ReadFromJsonAsync<CoaTemplateDetailDto>(JsonOptions))!;
            Assert.Equal(2, updated.Items.Count);

            var delRes = await sup.DeleteAsync($"/api/masters/coa-templates/{createdId}");
            Assert.Equal(HttpStatusCode.NoContent, delRes.StatusCode);
            createdId = Guid.Empty;
        }
        finally
        {
            if (createdId != Guid.Empty)
                await sup.DeleteAsync($"/api/masters/coa-templates/{createdId}");
        }
    }
}
