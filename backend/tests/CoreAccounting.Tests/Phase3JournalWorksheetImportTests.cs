using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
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

public class Phase3JournalWorksheetImportTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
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
    public async Task SeededCkpJan2026Journals_ShouldMatchExcelTotal_AndRolloverBalanceInto2027()
    {
        var client = await CreateAuthorizedClientAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");

        var janReq = new HttpRequestMessage(HttpMethod.Get, "/api/journals?year=2026&month=1");
        janReq.Headers.Add("X-Company-Id", CkpId.ToString());
        var janRes = await client.SendAsync(janReq);
        janRes.EnsureSuccessStatusCode();
        var summary = await janRes.Content.ReadFromJsonAsync<JournalListSummaryDto>(JsonOptions);

        Assert.NotNull(summary);
        Assert.Equal(19, summary!.PostedCount);
        Assert.Equal(1_698_339_877.1400m, summary.TotalPostedDebit);
        Assert.Equal(1_698_339_877.1400m, summary.TotalPostedCredit);

        var rollReq = new HttpRequestMessage(HttpMethod.Get, "/api/opening-balances/rollover-preview?targetYear=2027");
        rollReq.Headers.Add("X-Company-Id", CkpId.ToString());
        var rollRes = await client.SendAsync(rollReq);
        rollRes.EnsureSuccessStatusCode();
        var rollover = await rollRes.Content.ReadFromJsonAsync<RolloverPreviewDto>(JsonOptions);

        Assert.NotNull(rollover);
        Assert.Equal(-352_447_822.9000m, rollover!.PriorYearsNetProfit);
        Assert.Equal("312", rollover.RetainedEarningsAccountCode);
        Assert.Equal(rollover.TotalDebit, rollover.TotalCredit);
        Assert.True(rollover.TotalDebit > 0m);
    }

    [Fact]
    public async Task JournalValidation_ShouldRejectUnbalancedHeaderOrLockedPeriod_WhileAllowingDraft()
    {
        var client = await CreateAuthorizedClientAsync("akuntan@kkp-nusantara.id", "Pajak#2026!");

        var accReq = new HttpRequestMessage(HttpMethod.Get, "/api/accounts");
        accReq.Headers.Add("X-Company-Id", SbmId.ToString());
        var accounts = await (await client.SendAsync(accReq)).Content.ReadFromJsonAsync<List<AccountDto>>(JsonOptions);
        Assert.NotNull(accounts);
        var cash = accounts.Single(a => a.Code == "111");
        var bank = accounts.Single(a => a.Code == "112");
        var headerInv = accounts.Single(a => a.Code == "114" && a.IsHeader);

        // 1. Unbalanced submit must fail
        var badBalance = new HttpRequestMessage(HttpMethod.Post, "/api/journals")
        {
            Content = JsonContent.Create(new SaveJournalEntryRequest(
                new DateOnly(2026, 2, 10), "TEST-UNBAL", "Tidak imbang", true,
                [
                    new SaveJournalLineInput(cash.Id, null, "Kas", 100_000m, 0m, null),
                    new SaveJournalLineInput(bank.Id, null, "Bank", 0m, 90_000m, null)
                ]))
        };
        badBalance.Headers.Add("X-Company-Id", SbmId.ToString());
        Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(badBalance)).StatusCode);

        // 2. Posting directly to header account must fail
        var badHeader = new HttpRequestMessage(HttpMethod.Post, "/api/journals")
        {
            Content = JsonContent.Create(new SaveJournalEntryRequest(
                new DateOnly(2026, 2, 10), "TEST-HDR", "Akun Header", true,
                [
                    new SaveJournalLineInput(headerInv.Id, null, "Header Inv", 50_000m, 0m, null),
                    new SaveJournalLineInput(cash.Id, null, "Kas", 0m, 50_000m, null)
                ]))
        };
        badHeader.Headers.Add("X-Company-Id", SbmId.ToString());
        Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(badHeader)).StatusCode);

        // 3. Draft save succeeds
        var draftReq = new HttpRequestMessage(HttpMethod.Post, "/api/journals")
        {
            Content = JsonContent.Create(new SaveJournalEntryRequest(
                new DateOnly(2026, 2, 10), "TEST-DRAFT", "Draft valid", false,
                [new SaveJournalLineInput(cash.Id, null, "Kas", 100_000m, 0m, null)]))
        };
        draftReq.Headers.Add("X-Company-Id", SbmId.ToString());
        var draftRes = await client.SendAsync(draftReq);
        Assert.Equal(HttpStatusCode.Created, draftRes.StatusCode);
        var draftDto = await draftRes.Content.ReadFromJsonAsync<JournalEntryDto>(JsonOptions);
        Assert.Equal(JournalStatus.Draft, draftDto!.Status);

        // Cleanup
        var delReq = new HttpRequestMessage(HttpMethod.Delete, $"/api/journals/{draftDto.Id}");
        delReq.Headers.Add("X-Company-Id", SbmId.ToString());
        Assert.Equal(HttpStatusCode.NoContent, (await client.SendAsync(delReq)).StatusCode);
    }

    [Fact]
    public async Task ClientInputWorkflow_ShouldForcePendingReview_AndRequireConsultantApproval()
    {
        var viewer = await CreateAuthorizedClientAsync("investor@citrakurnia.co.id", "Klien#2026!");
        var clientAdmin = await CreateAuthorizedClientAsync("admin@citrakurnia.co.id", "Klien#2026!");
        var accountant = await CreateAuthorizedClientAsync("akuntan@kkp-nusantara.id", "Pajak#2026!");

        var accReq = new HttpRequestMessage(HttpMethod.Get, "/api/accounts");
        accReq.Headers.Add("X-Company-Id", CkpId.ToString());
        var accounts = await (await clientAdmin.SendAsync(accReq)).Content.ReadFromJsonAsync<List<AccountDto>>(JsonOptions);
        Assert.NotNull(accounts);
        var bankIpl = accounts.Single(a => a.Code == "112-1.2");
        var revIpl = accounts.Single(a => a.Code == "416");

        var payload = new SaveJournalEntryRequest(
            new DateOnly(2026, 2, 12), "TEST-CLIENT-IPL", "Setoran IPL Klien Test", true,
            [
                new SaveJournalLineInput(bankIpl.Id, null, "Masuk Bank IPL", 450_000m, 0m, null),
                new SaveJournalLineInput(revIpl.Id, null, "Pendapatan IPL", 0m, 450_000m, null)
            ]);

        // Viewer must get 403
        var viewerPost = new HttpRequestMessage(HttpMethod.Post, "/api/journals") { Content = JsonContent.Create(payload) };
        viewerPost.Headers.Add("X-Company-Id", CkpId.ToString());
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.SendAsync(viewerPost)).StatusCode);

        // ClientInput gets forced to PendingReview
        var clientPost = new HttpRequestMessage(HttpMethod.Post, "/api/journals") { Content = JsonContent.Create(payload) };
        clientPost.Headers.Add("X-Company-Id", CkpId.ToString());
        var createdRes = await clientAdmin.SendAsync(clientPost);
        Assert.Equal(HttpStatusCode.Created, createdRes.StatusCode);
        var created = await createdRes.Content.ReadFromJsonAsync<JournalEntryDto>(JsonOptions);
        Assert.Equal(JournalStatus.PendingReview, created!.Status);

        // ClientInput cannot self-approve
        var selfApprove = new HttpRequestMessage(HttpMethod.Post, $"/api/journals/{created.Id}/approve")
        {
            Content = JsonContent.Create(new ReviewJournalRequest("Self"))
        };
        selfApprove.Headers.Add("X-Company-Id", CkpId.ToString());
        Assert.Equal(HttpStatusCode.Forbidden, (await clientAdmin.SendAsync(selfApprove)).StatusCode);

        // Consultant approves to Posted
        var approveReq = new HttpRequestMessage(HttpMethod.Post, $"/api/journals/{created.Id}/approve")
        {
            Content = JsonContent.Create(new ReviewJournalRequest("Bukti rekening koran sesuai"))
        };
        approveReq.Headers.Add("X-Company-Id", CkpId.ToString());
        var approveRes = await accountant.SendAsync(approveReq);
        Assert.Equal(HttpStatusCode.OK, approveRes.StatusCode);
        var approved = await approveRes.Content.ReadFromJsonAsync<JournalEntryDto>(JsonOptions);
        Assert.Equal(JournalStatus.Posted, approved!.Status);

        // Cleanup
        var delReq = new HttpRequestMessage(HttpMethod.Delete, $"/api/journals/{created.Id}");
        delReq.Headers.Add("X-Company-Id", CkpId.ToString());
        await accountant.SendAsync(delReq);
    }

    [Fact]
    public async Task MatrixWorksheet_AndBackgroundBulkCsvImport_ShouldCreateBalancedJournals()
    {
        var accountant = await CreateAuthorizedClientAsync("akuntan@kkp-nusantara.id", "Pajak#2026!");

        // 1. Matrix Worksheet submit on SBM
        var tplReq = new HttpRequestMessage(HttpMethod.Get, "/api/worksheets/templates");
        tplReq.Headers.Add("X-Company-Id", SbmId.ToString());
        var templates = await (await accountant.SendAsync(tplReq)).Content.ReadFromJsonAsync<List<WorksheetTemplateDto>>(JsonOptions);
        var sbmKas = templates!.Single(t => t.Code == "WS_SBM_KAS");
        var colBahan = sbmKas.Columns.First();

        var wsReq = new HttpRequestMessage(HttpMethod.Post, $"/api/worksheets/templates/{sbmKas.Id}/submit")
        {
            Content = JsonContent.Create(new SubmitWorksheetRequest(
                "Summary",
                new DateOnly(2026, 2, 14),
                "WS-TEST-01",
                "Test Kertas Kerja Kas Pabrik",
                [
                    new WorksheetRowInput(
                        new DateOnly(2026, 2, 14),
                        "WS-R1",
                        "Beli pelat baja",
                        null,
                        [new WorksheetCellAmount(colBahan.Id, 1_250_000m)])
                ]))
        };
        wsReq.Headers.Add("X-Company-Id", SbmId.ToString());
        var wsRes = await accountant.SendAsync(wsReq);
        wsRes.EnsureSuccessStatusCode();
        var wsResult = await wsRes.Content.ReadFromJsonAsync<WorksheetSubmitResultDto>(JsonOptions);
        Assert.Equal(1, wsResult!.CreatedJournalsCount);
        Assert.Equal(1_250_000m, wsResult.TotalAmount);
        Assert.Equal(JournalSourceType.CashBankWorksheet, wsResult.Journals[0].SourceType);

        // 2. Non-blocking CSV bulk import on SBM
        var uniqueRef = $"IMP-{Guid.NewGuid():N}"[..12];
        var csvBody =
            "Tanggal,NoRef,Keterangan,KodeAkun,KodeProyek,Debit,Kredit\n" +
            $"2026-02-15,{uniqueRef},Terima Kas Penjualan,111,OFFICE,750000,0\n" +
            $"2026-02-15,{uniqueRef},Penjualan Produk,410,OFFICE,0,750000\n";

        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(Encoding.UTF8.GetBytes(csvBody)), "file", "import-test.csv");
        var impReq = new HttpRequestMessage(HttpMethod.Post, "/api/imports/journals") { Content = form };
        impReq.Headers.Add("X-Company-Id", SbmId.ToString());
        var impRes = await accountant.SendAsync(impReq);
        Assert.Equal(HttpStatusCode.Accepted, impRes.StatusCode);
        var job = await impRes.Content.ReadFromJsonAsync<ImportJobDto>(JsonOptions);

        ImportJobDto? finalJob = null;
        for (var i = 0; i < 25; i++)
        {
            await Task.Delay(150);
            var pollReq = new HttpRequestMessage(HttpMethod.Get, $"/api/imports/{job!.Id}");
            pollReq.Headers.Add("X-Company-Id", SbmId.ToString());
            finalJob = await (await accountant.SendAsync(pollReq)).Content.ReadFromJsonAsync<ImportJobDto>(JsonOptions);
            if (finalJob!.Status is ImportJobStatus.Completed or ImportJobStatus.CompletedWithErrors or ImportJobStatus.Failed)
                break;
        }
        Assert.NotNull(finalJob);
        Assert.Equal(ImportJobStatus.Completed, finalJob!.Status);
        Assert.Equal(1, finalJob.CreatedJournalsCount);

        // Cleanup created test rows
        using var scope = factory.Services.CreateScope();
        var tc = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        var db = scope.ServiceProvider.GetRequiredService<CoreAccountingDbContext>();
        tc.SetBypassRls(true);
        await db.Database.ExecuteSqlRawAsync("DELETE FROM journal_entries WHERE id = {0}", wsResult.Journals[0].Id);
        await db.Database.ExecuteSqlRawAsync("DELETE FROM journal_entries WHERE company_id = {0} AND reference_no = {1}", SbmId, uniqueRef);
        await db.Database.ExecuteSqlRawAsync("DELETE FROM import_jobs WHERE id = {0}", job!.Id);
    }

    [Fact]
    public async Task PostgresRls_ShouldIsolateJournalsBetweenCompanies()
    {
        _ = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var tc = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        var db = scope.ServiceProvider.GetRequiredService<CoreAccountingDbContext>();

        tc.SetCompany(SbmId);
        await db.Database.CloseConnectionAsync();

        var entries = await db.JournalEntries.ToListAsync();
        var lines = await db.JournalLines.ToListAsync();
        Assert.NotEmpty(entries);
        Assert.All(entries, e => Assert.Equal(SbmId, e.CompanyId));
        Assert.All(lines, l => Assert.Equal(SbmId, l.CompanyId));
        Assert.DoesNotContain(entries, e => e.ReferenceNo == "BANK MANDIRI" || e.ReferenceNo == "IPL-FEB-01");
    }
}
