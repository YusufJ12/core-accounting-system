using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClosedXML.Excel;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CoreAccounting.Tests;

public class Phase26CrudReversalAndAuditLogTests(WebApplicationFactory<Program> factory)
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
            code, $"PT {tag} {code}", "测试公司", "01.666.777.8-000.000",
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

    private async Task CleanupCompanyAsync(Guid companyId, Guid? userId = null)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CoreAccountingDbContext>();
        var tc = scope.ServiceProvider.GetRequiredService<CoreAccounting.Application.Common.Interfaces.ITenantContext>();
        tc.SetBypassRls(true);
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM fixed_assets WHERE company_id = {companyId}");
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM inventory_closings WHERE company_id = {companyId}");
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM worksheet_templates WHERE company_id = {companyId}");
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM journal_entries WHERE company_id = {companyId}");
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM audit_logs WHERE company_id = {companyId}");
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM companies WHERE id = {companyId}");
        if (userId.HasValue)
            await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM users WHERE id = {userId.Value}");
    }

    [Fact]
    public async Task JournalReverse_ClientSelfDelete_AndCompanyArchive_ShouldWork()
    {
        var sup = await LoginAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");
        var (co, accs) = await CreateTempCompanyAsync(sup, "P26J");
        Guid? clientUserId = null;

        try
        {
            var leaf = accs.Where(a => !a.IsHeader).ToList();
            var cash = leaf.First(a => a.ReportSection == ReportSection.CurrentAsset && a.NormalBalance == NormalBalance.Debit);
            var rev = leaf.First(a => a.ReportSection == ReportSection.OperatingRevenue);

            // 1) Post a journal with FiscalOverrideCategory and reverse it
            var postRes = await SendCoAsync(sup, HttpMethod.Post, "/api/journals", co.Id, JsonContent.Create(
                new SaveJournalEntryRequest(new DateOnly(2026, 3, 15), "REF-REV1", "Penjualan Maret", true,
                [
                    new SaveJournalLineInput(cash.Id, null, "Kas Masuk", 2_500_000m, 0m, null),
                    new SaveJournalLineInput(rev.Id, null, "Penjualan", 0m, 2_500_000m, FiscalCategory.FinalTax)
                ])));
            postRes.EnsureSuccessStatusCode();
            var orig = (await postRes.Content.ReadFromJsonAsync<JournalEntryDto>(JsonOptions))!;

            var revRes = await SendCoAsync(sup, HttpMethod.Post, $"/api/journals/{orig.Id}/reverse", co.Id,
                JsonContent.Create(new ReverseJournalRequest(new DateOnly(2026, 3, 16), "Batal penjualan")));
            Assert.Equal(HttpStatusCode.Created, revRes.StatusCode);
            var reversed = (await revRes.Content.ReadFromJsonAsync<JournalEntryDto>(JsonOptions))!;
            Assert.StartsWith("REV-202603-", reversed.JournalNumber);
            Assert.Equal($"REV-{orig.JournalNumber}", reversed.ReferenceNo);
            Assert.Equal(JournalStatus.Posted, reversed.Status);
            Assert.Equal(2_500_000m, reversed.Lines.Single(l => l.AccountId == cash.Id).Credit);
            Assert.Equal(2_500_000m, reversed.Lines.Single(l => l.AccountId == rev.Id).Debit);
            Assert.Equal(FiscalCategory.FinalTax, reversed.Lines.Single(l => l.AccountId == rev.Id).FiscalOverrideCategory);

            // 2) ClientInput self-delete own Draft allowed, deleting Supervisor's Posted blocked (403)
            var email = $"p26client_{Guid.NewGuid():N}"[..18] + "@test.local";
            var userRes = await sup.PostAsJsonAsync("/api/users", new CreateUserRequest(
                email, "Client Tester", "Client#2026!", UserOriginType.ExternalClient, SystemRole.ClientUser, "id",
                [new UserCompanyAssignmentRequest(co.Id, CompanyRole.ClientInput)]));
            userRes.EnsureSuccessStatusCode();
            var createdUser = (await userRes.Content.ReadFromJsonAsync<UserSummaryDto>(JsonOptions))!;
            clientUserId = createdUser.Id;

            var cli = await LoginAsync(email, "Client#2026!");
            var draftRes = await SendCoAsync(cli, HttpMethod.Post, "/api/journals", co.Id, JsonContent.Create(
                new SaveJournalEntryRequest(new DateOnly(2026, 3, 18), "CLI-D1", "Draft Klien", false,
                [
                    new SaveJournalLineInput(cash.Id, null, "Kas", 100_000m, 0m, null),
                    new SaveJournalLineInput(rev.Id, null, "Rev", 0m, 100_000m, null)
                ])));
            draftRes.EnsureSuccessStatusCode();
            var draft = (await draftRes.Content.ReadFromJsonAsync<JournalEntryDto>(JsonOptions))!;

            var delOwn = await SendCoAsync(cli, HttpMethod.Delete, $"/api/journals/{draft.Id}", co.Id);
            Assert.Equal(HttpStatusCode.NoContent, delOwn.StatusCode);

            var delPosted = await SendCoAsync(cli, HttpMethod.Delete, $"/api/journals/{orig.Id}", co.Id);
            Assert.Equal(HttpStatusCode.Forbidden, delPosted.StatusCode);

            // 3) Archive company and verify ?includeInactive=true for Supervisor vs hidden by default
            var archiveRes = await sup.PutAsJsonAsync($"/api/companies/{co.Id}", new UpdateCompanyRequest(
                co.Name, co.NameZh, co.Npwp, co.IndustryType, co.IsPkp, co.TaxRegime, co.UmkmStartYear,
                co.RequireClientReview, co.OpeningBalanceDate, co.Address, false));
            archiveRes.EnsureSuccessStatusCode();

            var activeList = await sup.GetFromJsonAsync<List<CompanyDto>>("/api/companies", JsonOptions);
            Assert.DoesNotContain(activeList!, c => c.Id == co.Id);

            var allList = await sup.GetFromJsonAsync<List<CompanyDto>>("/api/companies?includeInactive=true", JsonOptions);
            Assert.Contains(allList!, c => c.Id == co.Id && !c.IsActive);

            // Client user must never see inactive companies even with ?includeInactive=true
            var cliList = await cli.GetFromJsonAsync<List<CompanyDto>>("/api/companies?includeInactive=true", JsonOptions);
            Assert.DoesNotContain(cliList!, c => c.Id == co.Id);
        }
        finally
        {
            await CleanupCompanyAsync(co.Id, clientUserId);
        }
    }

    [Fact]
    public async Task SafeDeletes_PutEndpoints_AndAuditLogPagedExport_ShouldWork()
    {
        var sup = await LoginAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");
        var (co, accs) = await CreateTempCompanyAsync(sup, "P26C");
        Guid? customMasterTypeId = null;

        try
        {
            var leaf = accs.Where(a => !a.IsHeader).ToList();
            var cash = leaf.First(a => a.ReportSection == ReportSection.CurrentAsset && a.NormalBalance == NormalBalance.Debit);
            var rev = leaf.First(a => a.ReportSection == ReportSection.OperatingRevenue);
            var invAcc = leaf.First(a => a.AccountTypeCode.StartsWith("INV", StringComparison.OrdinalIgnoreCase));
            var cogsAcc = leaf.First(a => a.ReportSection.ToString().StartsWith("Cogs", StringComparison.OrdinalIgnoreCase));

            // Create 2 projects: one used in a journal, one unused
            var pUsed = await (await SendCoAsync(sup, HttpMethod.Post, "/api/projects", co.Id,
                JsonContent.Create(new CreateProjectRequest("PRJ-U", "Proyek Dipakai", null, "Umum")))).Content.ReadFromJsonAsync<CompanyProjectDto>(JsonOptions);
            var pFree = await (await SendCoAsync(sup, HttpMethod.Post, "/api/projects", co.Id,
                JsonContent.Create(new CreateProjectRequest("PRJ-F", "Proyek Bebas", null, "Umum")))).Content.ReadFromJsonAsync<CompanyProjectDto>(JsonOptions);

            (await SendCoAsync(sup, HttpMethod.Post, "/api/journals", co.Id, JsonContent.Create(
                new SaveJournalEntryRequest(new DateOnly(2026, 2, 10), "USE-1", "Pakai akun & proyek", true,
                [
                    new SaveJournalLineInput(cash.Id, pUsed!.Id, "Debit", 500_000m, 0m, null),
                    new SaveJournalLineInput(rev.Id, null, "Kredit", 0m, 500_000m, null)
                ])))).EnsureSuccessStatusCode();

            // Safe DELETE blocks in-use account/project (400), allows unused account/project (204)
            Assert.Equal(HttpStatusCode.BadRequest, (await SendCoAsync(sup, HttpMethod.Delete, $"/api/accounts/{cash.Id}", co.Id)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await SendCoAsync(sup, HttpMethod.Delete, $"/api/projects/{pUsed.Id}", co.Id)).StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, (await SendCoAsync(sup, HttpMethod.Delete, $"/api/projects/{pFree!.Id}", co.Id)).StatusCode);

            var unusedAcc = leaf.First(a => a.Id != cash.Id && a.Id != rev.Id && a.Id != invAcc.Id && a.Id != cogsAcc.Id);
            Assert.Equal(HttpStatusCode.NoContent, (await SendCoAsync(sup, HttpMethod.Delete, $"/api/accounts/{unusedAcc.Id}", co.Id)).StatusCode);

            // Worksheet template create -> deactivate -> delete
            var tplRes = await SendCoAsync(sup, HttpMethod.Post, "/api/worksheets/templates", co.Id, JsonContent.Create(
                new SaveWorksheetTemplateRequest("WS-P26", "Kas Kecil Test", "备用金测试", cash.Id, null,
                    [new SaveWorksheetColumnInput("Pendapatan", "收入", rev.Id, WorksheetDirection.Inflow)], true)));
            tplRes.EnsureSuccessStatusCode();
            var tpl = (await tplRes.Content.ReadFromJsonAsync<WorksheetTemplateDto>(JsonOptions))!;
            Assert.Equal(HttpStatusCode.NoContent, (await SendCoAsync(sup, HttpMethod.Delete, $"/api/worksheets/templates/{tpl.Id}", co.Id)).StatusCode);

            // Inventory closing POST + PUT update
            var invPost = await SendCoAsync(sup, HttpMethod.Post, "/api/inventory-closings", co.Id, JsonContent.Create(
                new SaveInventoryClosingRequest(2026, 2, invAcc.Id, cogsAcc.Id, 1_000_000m, "Opname Awal")));
            invPost.EnsureSuccessStatusCode();
            var invCreated = await invPost.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
            var invId = invCreated.GetProperty("id").GetGuid();

            var invPut = await SendCoAsync(sup, HttpMethod.Put, $"/api/inventory-closings/{invId}", co.Id,
                JsonContent.Create(new UpdateInventoryClosingRequest(1_250_000m, "Opname Revisi")));
            invPut.EnsureSuccessStatusCode();
            var invUpdated = (await invPut.Content.ReadFromJsonAsync<InventoryClosingDto>(JsonOptions))!;
            Assert.Equal(1_250_000m, invUpdated.EndingStockValue);
            Assert.Equal("Opname Revisi", invUpdated.Notes);

            // Tax loss carryforward POST + PUT update
            var cfPost = await SendCoAsync(sup, HttpMethod.Post, "/api/tax-worksheets/loss-carryforwards", co.Id,
                JsonContent.Create(new SaveTaxLossCarryforwardRequest(2024, 10_000_000m, 1_000_000m, "SPT 2024")));
            cfPost.EnsureSuccessStatusCode();
            var cf = (await cfPost.Content.ReadFromJsonAsync<TaxLossCarryforwardDto>(JsonOptions))!;
            var cfPut = await SendCoAsync(sup, HttpMethod.Put, $"/api/tax-worksheets/loss-carryforwards/{cf.Id}", co.Id,
                JsonContent.Create(new SaveTaxLossCarryforwardRequest(2024, 12_000_000m, 2_000_000m, "Pembetulan SPT 2024")));
            cfPut.EnsureSuccessStatusCode();
            var cfUpdated = (await cfPut.Content.ReadFromJsonAsync<TaxLossCarryforwardDto>(JsonOptions))!;
            Assert.Equal(10_000_000m, cfUpdated.RemainingAvailable);

            // Master custom AccountType create -> safe delete (and system AccountType blocked)
            var sysTypes = await sup.GetFromJsonAsync<List<AccountTypeDto>>("/api/masters/account-types", JsonOptions);
            var sysType = sysTypes!.First(x => x.IsSystem);
            Assert.Equal(HttpStatusCode.BadRequest, (await sup.DeleteAsync($"/api/masters/account-types/{sysType.Id}")).StatusCode);

            var customCode = $"P26T{Guid.NewGuid():N}"[..10].ToUpperInvariant();
            var ctRes = await sup.PostAsJsonAsync("/api/masters/account-types", new CreateAccountTypeRequest(
                customCode, "Tipe Uji P26", "测试类别", NormalBalance.Debit, ReportPosition.BalanceSheet,
                ReportSection.CurrentAsset, FiscalCategory.DeductibleNormal, 999));
            ctRes.EnsureSuccessStatusCode();
            var ctDto = (await ctRes.Content.ReadFromJsonAsync<AccountTypeDto>(JsonOptions))!;
            customMasterTypeId = ctDto.Id;
            Assert.Equal(HttpStatusCode.NoContent, (await sup.DeleteAsync($"/api/masters/account-types/{ctDto.Id}")).StatusCode);
            customMasterTypeId = null;

            // Audit log paged filter + Excel & PDF export
            var pagedRes = await SendCoAsync(sup, HttpMethod.Get,
                "/api/audit-logs/paged?page=1&pageSize=10&action=INVENTORY_CLOSING_UPDATED&search=Opname", co.Id);
            pagedRes.EnsureSuccessStatusCode();
            var pageDto = (await pagedRes.Content.ReadFromJsonAsync<AuditLogPageDto>(JsonOptions))!;
            Assert.True(pageDto.TotalCount >= 1);
            Assert.All(pageDto.Items, x => Assert.Equal("INVENTORY_CLOSING_UPDATED", x.Action));
            Assert.Contains("INVENTORY_CLOSING_UPDATED", pageDto.AvailableActions);

            var xlsxRes = await SendCoAsync(sup, HttpMethod.Get,
                "/api/exports/audit-logs/xlsx?action=INVENTORY_CLOSING_UPDATED&lang=zh", co.Id);
            xlsxRes.EnsureSuccessStatusCode();
            using var wb = new XLWorkbook(new MemoryStream(await xlsxRes.Content.ReadAsByteArrayAsync()));
            Assert.Equal("审计日志", wb.Worksheets.First().Name);

            var pdfRes = await SendCoAsync(sup, HttpMethod.Get,
                "/api/exports/audit-logs/pdf?action=INVENTORY_CLOSING_UPDATED&lang=id", co.Id);
            pdfRes.EnsureSuccessStatusCode();
            var pdfBytes = await pdfRes.Content.ReadAsByteArrayAsync();
            Assert.True(pdfBytes.Length > 1000);
        }
        finally
        {
            if (customMasterTypeId.HasValue)
                await sup.DeleteAsync($"/api/masters/account-types/{customMasterTypeId.Value}");
            await CleanupCompanyAsync(co.Id);
        }
    }
}
