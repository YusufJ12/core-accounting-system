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
using CoreAccounting.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CoreAccounting.Tests;

public class Phase9DocumentPrintExportImportTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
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

    private static async Task<HttpResponseMessage> GetScopedAsync(HttpClient client, string url, Guid companyId)
    {
        var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Add("X-Company-Id", companyId.ToString());
        return await client.SendAsync(req);
    }

    [Fact]
    public async Task UniversalExports_ShouldSupportAllReportTypesAndChineseLocalization()
    {
        var sup = await CreateAuthorizedClientAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");

        // 1. Worksheet 10-col Excel in ZH preserves sheet name while localizing headers
        var ws10Res = await GetScopedAsync(sup, "/api/exports/worksheet-10col/xlsx?year=2026&fromMonth=1&toMonth=1&lang=zh", CkpId);
        Assert.Equal(HttpStatusCode.OK, ws10Res.StatusCode);
        using (var ms = new MemoryStream(await ws10Res.Content.ReadAsByteArrayAsync()))
        using (var wb = new XLWorkbook(ms))
        {
            var ws = wb.Worksheet("十栏工作底稿");
            Assert.Equal("期初余额", ws.Cell(4, 3).GetString());
            Assert.Equal("借方", ws.Cell(5, 3).GetString());
        }

        // 2. Get a real CKP journal id for single voucher PDF
        var jList = await (await GetScopedAsync(sup, "/api/journals?year=2026&month=1&page=1&pageSize=1", CkpId))
            .Content.ReadFromJsonAsync<JournalListSummaryDto>(JsonOptions);
        var jId = jList!.Items.First().Id;

        foreach (var pdfUrl in new[]
        {
            "/api/exports/income-statement-12m/pdf?year=2026&lang=zh",
            "/api/exports/journals/pdf?year=2026&month=1&lang=bilingual",
            $"/api/exports/journal-voucher/pdf?journalId={jId}&year=2026&lang=bilingual",
            "/api/exports/coa/pdf?year=2026&lang=zh",
            "/api/exports/opening-balances/pdf?year=2026&lang=id",
            "/api/exports/fixed-assets/pdf?year=2026&lang=bilingual",
        })
        {
            var res = await GetScopedAsync(sup, pdfUrl, CkpId);
            Assert.Equal(HttpStatusCode.OK, res.StatusCode);
            var bytes = await res.Content.ReadAsByteArrayAsync();
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(bytes, 0, 5));
        }

        foreach (var xlsxUrl in new[]
        {
            "/api/exports/income-statement-12m/xlsx?year=2026&lang=zh",
            "/api/exports/coa/xlsx?year=2026&lang=bilingual",
            "/api/exports/opening-balances/xlsx?year=2026&lang=id",
            "/api/exports/fixed-assets/xlsx?year=2026&lang=zh",
        })
        {
            var res = await GetScopedAsync(sup, xlsxUrl, SbmId);
            Assert.Equal(HttpStatusCode.OK, res.StatusCode);
            using var ms = new MemoryStream(await res.Content.ReadAsByteArrayAsync());
            using var wb = new XLWorkbook(ms);
            Assert.NotEmpty(wb.Worksheets);
        }
    }

    [Fact]
    public async Task ContextualTemplates_AndCoaExcelRoundTripImport_ShouldWorkForActiveCompany()
    {
        var sup = await CreateAuthorizedClientAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");

        // 1. Contextual SBM journal template must include SBM's real accounts and reference sheet in Chinese
        var tplRes = await GetScopedAsync(sup, "/api/imports/template-xlsx?lang=zh&year=2026", SbmId);
        Assert.Equal(HttpStatusCode.OK, tplRes.StatusCode);
        using (var ms = new MemoryStream(await tplRes.Content.ReadAsByteArrayAsync()))
        using (var wb = new XLWorkbook(ms))
        {
            var mainWs = wb.Worksheet("IMPORT_JURNAL");
            Assert.Equal("日期", mainWs.Cell(1, 1).GetString());
            Assert.True(wb.Worksheets.TryGetWorksheet("科目与项目参考", out _));
        }

        // 2. CoA Excel template -> modify and import a temporary account into SBM -> cleanup
        var coaTplRes = await GetScopedAsync(sup, "/api/imports/coa-template-xlsx?lang=id", SbmId);
        Assert.Equal(HttpStatusCode.OK, coaTplRes.StatusCode);
        var testCode = "111-P9";

        try
        {
            byte[] modifiedBytes;
            using (var ms = new MemoryStream(await coaTplRes.Content.ReadAsByteArrayAsync()))
            using (var wb = new XLWorkbook(ms))
            {
                var ws = wb.Worksheet("IMPORT_COA");
                ws.Cell(2, 1).Value = testCode;
                ws.Cell(2, 2).Value = "";
                ws.Cell(2, 3).Value = "Kas Uji Fase 9";
                ws.Cell(2, 4).Value = "第九阶段测试现金";
                ws.Cell(2, 5).Value = "CASH";
                ws.Cell(2, 6).Value = "Debit";
                ws.Cell(2, 7).Value = "N";
                ws.Cell(2, 8).Value = "DeductibleNormal";
                using var outMs = new MemoryStream();
                wb.SaveAs(outMs);
                modifiedBytes = outMs.ToArray();
            }

            using var content = new MultipartFormDataContent();
            content.Add(new ByteArrayContent(modifiedBytes), "file", "coa-p9.xlsx");
            var req = new HttpRequestMessage(HttpMethod.Post, "/api/imports/coa") { Content = content };
            req.Headers.Add("X-Company-Id", SbmId.ToString());
            var impRes = await sup.SendAsync(req);
            impRes.EnsureSuccessStatusCode();
            var dto = await impRes.Content.ReadFromJsonAsync<CoaExcelImportResultDto>(JsonOptions);
            Assert.True(dto!.CreatedCount >= 1);

            var accs = await (await GetScopedAsync(sup, "/api/accounts", SbmId))
                .Content.ReadFromJsonAsync<List<AccountDto>>(JsonOptions);
            Assert.Contains(accs!, a => a.Code == testCode && a.NameZh == "第九阶段测试现金");
        }
        finally
        {
            using var scope = factory.Services.CreateScope();
            var tc = scope.ServiceProvider.GetRequiredService<ITenantContext>();
            var db = scope.ServiceProvider.GetRequiredService<CoreAccountingDbContext>();
            tc.SetBypassRls(true);
            await db.Database.ExecuteSqlRawAsync("DELETE FROM accounts WHERE company_id = {0} AND code IN ({1}, '112-9', '621-9')", SbmId, testCode);
        }
    }
}
