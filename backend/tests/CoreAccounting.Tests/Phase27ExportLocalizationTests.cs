using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClosedXML.Excel;
using CoreAccounting.Application.Common.Models;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CoreAccounting.Tests;

public class Phase27ExportLocalizationTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly Guid SbmId = Guid.Parse("11111111-1111-1111-1111-111111111102");
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private async Task<HttpClient> LoginSupervisorAsync()
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/auth/login", new LoginRequest("supervisor@kkp-nusantara.id", "Pajak#2026!"));
        res.EnsureSuccessStatusCode();
        var auth = await res.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
        return c;
    }

    private static Task<HttpResponseMessage> GetCoAsync(HttpClient client, string path, Guid companyId)
    {
        var req = new HttpRequestMessage(HttpMethod.Get, path);
        req.Headers.Add("X-Company-Id", companyId.ToString());
        return client.SendAsync(req);
    }

    [Fact]
    public async Task TaxWorksheet_And_InventoryClosing_Dtos_Return_Mandarin_Fields()
    {
        using var client = await LoginSupervisorAsync();

        var twRes = await GetCoAsync(client, "/api/tax-worksheets?year=2026", SbmId);
        Assert.Equal(HttpStatusCode.OK, twRes.StatusCode);
        var tw = await twRes.Content.ReadFromJsonAsync<CorporateTaxComputationDto>(JsonOptions);
        Assert.NotNull(tw);
        Assert.NotEmpty(tw!.AccountReconciliations);
        Assert.All(tw.AccountReconciliations, r => Assert.False(string.IsNullOrWhiteSpace(r.ReasonZh)));

        var invRes = await GetCoAsync(client, "/api/inventory-closings?year=2026&asOfMonth=1", SbmId);
        Assert.Equal(HttpStatusCode.OK, invRes.StatusCode);
        var inv = await invRes.Content.ReadFromJsonAsync<InventoryClosingOverviewDto>(JsonOptions);
        Assert.NotNull(inv);
        Assert.NotEmpty(inv!.History);
        Assert.All(inv.History, h => Assert.False(string.IsNullOrWhiteSpace(h.CogsAccountNameZh)));
    }

    [Fact]
    public async Task Mandarin_Excel_Exports_Use_Localized_SheetNames_And_Enums()
    {
        using var client = await LoginSupervisorAsync();

        using (var wb = await DownloadWorkbookAsync(client, "/api/exports/income-statement/xlsx?year=2026&fromMonth=1&toMonth=12&lang=zh", SbmId))
        {
            Assert.Equal("利润表", wb.Worksheets.First().Name);
        }

        using (var wb = await DownloadWorkbookAsync(client, "/api/exports/balance-sheet/xlsx?year=2026&asOfMonth=12&lang=zh", SbmId))
        {
            Assert.Equal("资产负债表", wb.Worksheets.First().Name);
        }

        using (var wb = await DownloadWorkbookAsync(client, "/api/exports/coa/xlsx?year=2026&lang=zh", SbmId))
        {
            var ws = wb.Worksheets.First();
            Assert.Equal("会计科目表", ws.Name);
            var texts = ws.CellsUsed().Select(c => c.GetString()).ToList();
            Assert.Contains(texts, s => s == "借方" || s == "贷方");
            Assert.DoesNotContain(texts, s => s == "DeductibleNormal" || s == "NonDeductible100");
        }

        using (var wb = await DownloadWorkbookAsync(client, "/api/exports/fixed-assets/xlsx?year=2026&lang=zh", SbmId))
        {
            var ws = wb.Worksheets.First();
            Assert.Equal("固定资产台账", ws.Name);
            var texts = ws.CellsUsed().Select(c => c.GetString()).ToList();
            Assert.Contains(texts, s => s == "直线法" || s == "双倍余额递减法");
            Assert.Contains(texts, s => s == "在用");
            Assert.DoesNotContain(texts, s => s == "StraightLine" || s == "Active");
            var formulas = ws.CellsUsed().Where(c => c.HasFormula).Select(c => c.FormulaA1).ToList();
            Assert.Contains(formulas, f => f.Contains("SUMIF") && f.Contains("\"在用\""));
        }

        using (var wb = await DownloadWorkbookAsync(client, "/api/exports/journals/xlsx?year=2026&lang=zh", SbmId))
        {
            var ws = wb.Worksheets.First();
            Assert.Equal("记账凭证序时账", ws.Name);
            var texts = ws.CellsUsed().Select(c => c.GetString()).ToList();
            Assert.Contains(texts, s => s == "已过账");
            Assert.DoesNotContain(texts, s => s == "Posted" || s == "GeneralJournal");
        }

        using (var wb = await DownloadWorkbookAsync(client, "/api/exports/audit-logs/xlsx?year=2026&lang=zh", SbmId))
        {
            Assert.Equal("审计日志", wb.Worksheets.First().Name);
        }
    }

    private static async Task<XLWorkbook> DownloadWorkbookAsync(HttpClient client, string url, Guid companyId)
    {
        var res = await GetCoAsync(client, url, companyId);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var bytes = await res.Content.ReadAsByteArrayAsync();
        return new XLWorkbook(new MemoryStream(bytes));
    }
}
