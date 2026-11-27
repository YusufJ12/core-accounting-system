using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClosedXML.Excel;
using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CoreAccounting.Tests;

public class Phase8IntegrityExportAndPaginationTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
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

    private static async Task<HttpResponseMessage> SendScopedAsync(HttpClient client, HttpMethod method, string url, Guid companyId, object? body = null)
    {
        var req = new HttpRequestMessage(method, url);
        req.Headers.Add("X-Company-Id", companyId.ToString());
        if (body != null) req.Content = JsonContent.Create(body);
        return await client.SendAsync(req);
    }

    [Fact]
    public async Task JournalPutAndDelete_ShouldEnforceOriginalPeriodLock_BlockSystemSourceTypes_AndWriteAuditLog()
    {
        var sup = await CreateAuthorizedClientAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");

        // 1. System-generated OpeningBalance / InventoryClosing journal cannot be edited or deleted manually from /api/journals
        var sbmSysList = await (await SendScopedAsync(sup, HttpMethod.Get, "/api/journals?sourceType=InventoryClosing", SbmId))
            .Content.ReadFromJsonAsync<JournalListSummaryDto>(JsonOptions);
        var sysJournal = Assert.Single(sbmSysList!.Items);

        var delObRes = await SendScopedAsync(sup, HttpMethod.Delete, $"/api/journals/{sysJournal.Id}", SbmId);
        Assert.Equal(HttpStatusCode.BadRequest, delObRes.StatusCode);

        var accounts = await (await SendScopedAsync(sup, HttpMethod.Get, "/api/accounts", SbmId))
            .Content.ReadFromJsonAsync<List<AccountDto>>(JsonOptions);
        var cash = accounts!.Single(a => a.Code == "111");
        var bank = accounts!.Single(a => a.Code == "112");

        Guid? tempJournalId = null;
        try
        {
            // 2. Create a temporary journal in 03/2027 on SBM, then update it -> must record JOURNAL_UPDATED AuditLog
            var createRes = await SendScopedAsync(sup, HttpMethod.Post, "/api/journals", SbmId, new SaveJournalEntryRequest(
                new DateOnly(2027, 3, 10),
                "P8-TEST-01",
                "Jurnal Awal P8",
                true,
                [
                    new SaveJournalLineInput(cash.Id, null, "Setor", 250_000m, 0m, null),
                    new SaveJournalLineInput(bank.Id, null, "Bank", 0m, 250_000m, null)
                ]));
            createRes.EnsureSuccessStatusCode();
            var created = await createRes.Content.ReadFromJsonAsync<JournalEntryDto>(JsonOptions);
            tempJournalId = created!.Id;

            var updateRes = await SendScopedAsync(sup, HttpMethod.Put, $"/api/journals/{tempJournalId}", SbmId, new SaveJournalEntryRequest(
                new DateOnly(2027, 3, 12),
                "P8-TEST-01-REV",
                "Jurnal Revisi P8",
                true,
                [
                    new SaveJournalLineInput(cash.Id, null, "Setor revisi", 300_000m, 0m, null),
                    new SaveJournalLineInput(bank.Id, null, "Bank revisi", 0m, 300_000m, null)
                ]));
            updateRes.EnsureSuccessStatusCode();

            var logs = await (await SendScopedAsync(sup, HttpMethod.Get, "/api/audit-logs?limit=20", SbmId))
                .Content.ReadFromJsonAsync<List<AuditLogDto>>(JsonOptions);
            Assert.Contains(logs!, l => l.Action == "JOURNAL_UPDATED" && l.EntityId == tempJournalId.ToString() && !string.IsNullOrWhiteSpace(l.DetailJson));

            // 3. Lock period 03/2027, then attempt to move journal from locked 03/2027 to open 04/2027 -> MUST fail!
            var periods = await (await SendScopedAsync(sup, HttpMethod.Get, "/api/periods?year=2027", SbmId))
                .Content.ReadFromJsonAsync<List<FiscalPeriodDto>>(JsonOptions);
            var march2027 = periods!.Single(p => p.Month == 3);

            var lockRes = await SendScopedAsync(sup, HttpMethod.Post, $"/api/periods/{march2027.Id}/lock", SbmId);
            lockRes.EnsureSuccessStatusCode();

            var bypassAttempt = await SendScopedAsync(sup, HttpMethod.Put, $"/api/journals/{tempJournalId}", SbmId, new SaveJournalEntryRequest(
                new DateOnly(2027, 4, 5),
                "P8-BYPASS",
                "Coba geser dari bulan terkunci",
                true,
                [
                    new SaveJournalLineInput(cash.Id, null, "Kas", 300_000m, 0m, null),
                    new SaveJournalLineInput(bank.Id, null, "Bank", 0m, 300_000m, null)
                ]));
            Assert.Equal(HttpStatusCode.BadRequest, bypassAttempt.StatusCode);
        }
        finally
        {
            using var scope = factory.Services.CreateScope();
            var tc = scope.ServiceProvider.GetRequiredService<ITenantContext>();
            var db = scope.ServiceProvider.GetRequiredService<CoreAccountingDbContext>();
            tc.SetBypassRls(true);
            if (tempJournalId.HasValue)
            {
                await db.Database.ExecuteSqlRawAsync("DELETE FROM journal_entries WHERE id = {0}", tempJournalId.Value);
            }
            await db.Database.ExecuteSqlRawAsync("DELETE FROM fiscal_periods WHERE company_id = {0} AND year = 2027", SbmId);
        }
    }

    [Fact]
    public async Task AnnualSnapshotLock_ShouldBlockSingleMonthUnlock_AndLossCarryforwardShouldWriteAuditLogs()
    {
        var sup = await CreateAuthorizedClientAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");

        try
        {
            var closeRes = await SendScopedAsync(sup, HttpMethod.Post, "/api/periods/close-year?year=2027", SbmId);
            closeRes.EnsureSuccessStatusCode();

            var periods = await (await SendScopedAsync(sup, HttpMethod.Get, "/api/periods?year=2027", SbmId))
                .Content.ReadFromJsonAsync<List<FiscalPeriodDto>>(JsonOptions);
            var jan = periods!.Single(p => p.Month == 1);

            var unlockSingleMonth = await SendScopedAsync(sup, HttpMethod.Post, $"/api/periods/{jan.Id}/unlock", SbmId);
            Assert.Equal(HttpStatusCode.BadRequest, unlockSingleMonth.StatusCode);

            var reopenRes = await SendScopedAsync(sup, HttpMethod.Post, "/api/periods/reopen-year?year=2027", SbmId);
            reopenRes.EnsureSuccessStatusCode();

            var unlockAfterReopen = await SendScopedAsync(sup, HttpMethod.Post, $"/api/periods/{jan.Id}/unlock", SbmId);
            unlockAfterReopen.EnsureSuccessStatusCode();

            // Loss carryforward create + delete audit logs
            var cfCreate = await SendScopedAsync(sup, HttpMethod.Post, "/api/tax-worksheets/loss-carryforwards", SbmId,
                new SaveTaxLossCarryforwardRequest(2020, 50_000_000m, 0m, "Uji Audit Rugi Fiskal"));
            cfCreate.EnsureSuccessStatusCode();
            var cfDto = await cfCreate.Content.ReadFromJsonAsync<TaxLossCarryforwardDto>(JsonOptions);

            var cfDel = await SendScopedAsync(sup, HttpMethod.Delete, $"/api/tax-worksheets/loss-carryforwards/{cfDto!.Id}", SbmId);
            Assert.Equal(HttpStatusCode.NoContent, cfDel.StatusCode);

            var logs = await (await SendScopedAsync(sup, HttpMethod.Get, "/api/audit-logs?limit=20", SbmId))
                .Content.ReadFromJsonAsync<List<AuditLogDto>>(JsonOptions);
            Assert.Contains(logs!, l => l.Action == "TAX_LOSS_CF_CREATED" && l.EntityId == cfDto.Id.ToString());
            Assert.Contains(logs!, l => l.Action == "TAX_LOSS_CF_DELETED" && l.EntityId == cfDto.Id.ToString());
        }
        finally
        {
            using var scope = factory.Services.CreateScope();
            var tc = scope.ServiceProvider.GetRequiredService<ITenantContext>();
            var db = scope.ServiceProvider.GetRequiredService<CoreAccountingDbContext>();
            tc.SetBypassRls(true);
            await db.Database.ExecuteSqlRawAsync("DELETE FROM annual_tax_worksheets WHERE company_id = {0} AND tax_year = 2027", SbmId);
            await db.Database.ExecuteSqlRawAsync("DELETE FROM fiscal_periods WHERE company_id = {0} AND year = 2027", SbmId);
            await db.Database.ExecuteSqlRawAsync("DELETE FROM tax_loss_carryforwards WHERE company_id = {0} AND loss_year = 2020", SbmId);
        }
    }

    [Fact]
    public async Task JournalPagination_AndGeneralLedgerJournalExports_ShouldWorkAccurately()
    {
        var sup = await CreateAuthorizedClientAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");

        var page1 = await (await SendScopedAsync(sup, HttpMethod.Get, "/api/journals?year=2026&month=1&page=1&pageSize=5", CkpId))
            .Content.ReadFromJsonAsync<JournalListSummaryDto>(JsonOptions);
        Assert.NotNull(page1);
        Assert.Equal(5, page1!.Items.Count);
        Assert.Equal(19, page1.FilteredCount);
        Assert.Equal(1, page1.Page);
        Assert.Equal(5, page1.PageSize);
        Assert.Equal(1_698_339_877.1400m, page1.TotalPostedDebit);

        var page4 = await (await SendScopedAsync(sup, HttpMethod.Get, "/api/journals?year=2026&month=1&page=4&pageSize=5", CkpId))
            .Content.ReadFromJsonAsync<JournalListSummaryDto>(JsonOptions);
        Assert.Equal(4, page4!.Items.Count);

        var glPdf = await SendScopedAsync(sup, HttpMethod.Get, "/api/exports/general-ledger/pdf?year=2026&fromMonth=1&toMonth=1&lang=bilingual", CkpId);
        Assert.Equal(HttpStatusCode.OK, glPdf.StatusCode);
        var pdfBytes = await glPdf.Content.ReadAsByteArrayAsync();
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdfBytes, 0, 5));

        var glXlsx = await SendScopedAsync(sup, HttpMethod.Get, "/api/exports/general-ledger/xlsx?year=2026&fromMonth=1&toMonth=1&lang=zh", CkpId);
        Assert.Equal(HttpStatusCode.OK, glXlsx.StatusCode);
        using (var ms = new MemoryStream(await glXlsx.Content.ReadAsByteArrayAsync()))
        using (var wb = new XLWorkbook(ms))
        {
            var ws = wb.Worksheet("BukuBesar");
            Assert.Contains("总分类账", ws.Cell(2, 1).GetString());
            Assert.Contains(ws.CellsUsed(c => c.HasFormula), c => c.FormulaA1.Contains("SUM("));
        }

        var jvXlsx = await SendScopedAsync(sup, HttpMethod.Get, "/api/exports/journals/xlsx?year=2026&month=1&lang=bilingual", CkpId);
        Assert.Equal(HttpStatusCode.OK, jvXlsx.StatusCode);
        using (var ms = new MemoryStream(await jvXlsx.Content.ReadAsByteArrayAsync()))
        using (var wb = new XLWorkbook(ms))
        {
            var ws = wb.Worksheet("DaftarJurnal");
            Assert.Contains(ws.CellsUsed(c => c.HasFormula), c => c.FormulaA1.Contains("SUM("));
        }
    }
}
