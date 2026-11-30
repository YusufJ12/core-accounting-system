using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClosedXML.Excel;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using CoreAccounting.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CoreAccounting.Tests;

public class Phase23AccountingAndExportIntegrityTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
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

    private static Task<HttpResponseMessage> SendCoAsync(
        HttpClient client, HttpMethod method, string path, Guid companyId, HttpContent? content = null)
    {
        var req = new HttpRequestMessage(method, path) { Content = content };
        req.Headers.Add("X-Company-Id", companyId.ToString());
        return client.SendAsync(req);
    }

    private async Task<(CompanyDto Company, List<AccountDto> Accounts)> CreateTempCompanyWithCoaAsync(HttpClient sup, string tag)
    {
        var code = $"{tag}{Guid.NewGuid():N}"[..10].ToUpperInvariant();
        var createRes = await sup.PostAsJsonAsync("/api/companies", new CreateCompanyRequest(
            code, $"PT {tag} {code}", "测试公司", "01.222.333.4-000.000",
            IndustryType.Trading, true, TaxRegime.GeneralArt17, null, false, new DateOnly(2026, 1, 1), "Jakarta"));
        createRes.EnsureSuccessStatusCode();
        var co = (await createRes.Content.ReadFromJsonAsync<CompanyDto>(JsonOptions))!;

        var tpls = await sup.GetFromJsonAsync<List<CoaTemplateSummaryDto>>("/api/masters/coa-templates", JsonOptions);
        (await SendCoAsync(sup, HttpMethod.Post, "/api/accounts/apply-template", co.Id,
            JsonContent.Create(new ApplyCoaTemplateRequest(tpls!.First().Id)))).EnsureSuccessStatusCode();

        var accs = await (await SendCoAsync(sup, HttpMethod.Get, "/api/accounts", co.Id))
            .Content.ReadFromJsonAsync<List<AccountDto>>(JsonOptions);
        return (co, accs!);
    }

    private async Task CleanupCompanyAsync(Guid companyId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CoreAccountingDbContext>();
        var tc = scope.ServiceProvider.GetRequiredService<CoreAccounting.Application.Common.Interfaces.ITenantContext>();
        tc.SetBypassRls(true);
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM worksheet_templates WHERE company_id = {companyId}");
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM journal_entries WHERE company_id = {companyId}");
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM companies WHERE id = {companyId}");
    }

    [Fact]
    public async Task IncomeStatementRange_InactiveAccount_12MonthMatrix_AndFrozenSnapshot_ShouldStayAccurate()
    {
        var sup = await LoginSupervisorAsync();
        var (co, accs) = await CreateTempCompanyWithCoaAsync(sup, "P23R");

        try
        {
            var leaf = accs.Where(a => !a.IsHeader).ToList();
            var cash = leaf.First(a => a.ReportSection == ReportSection.CurrentAsset && a.NormalBalance == NormalBalance.Debit);
            var secondAsset = leaf.First(a => a.ReportSection == ReportSection.CurrentAsset && a.NormalBalance == NormalBalance.Debit && a.Id != cash.Id);
            var rev = leaf.First(a => a.ReportSection == ReportSection.OperatingRevenue);
            var opEx = leaf.First(a => a.ReportSection == ReportSection.GeneralAdminExpense);
            var otherInc = leaf.First(a => a.ReportSection == ReportSection.OtherIncome);

            async Task PostJv(DateOnly d, string r, Guid dr, Guid cr, decimal amt)
            {
                var resp = await SendCoAsync(sup, HttpMethod.Post, "/api/journals", co.Id, JsonContent.Create(
                    new SaveJournalEntryRequest(d, r, r, true, [
                        new(dr, null, r, amt, 0m, null),
                        new(cr, null, r, 0m, amt, null)
                    ])));
                resp.EnsureSuccessStatusCode();
            }

            await PostJv(new DateOnly(2026, 1, 10), "REV-JAN", cash.Id, rev.Id, 10_000_000m);
            await PostJv(new DateOnly(2026, 2, 10), "REV-FEB", cash.Id, rev.Id, 5_000_000m);
            await PostJv(new DateOnly(2026, 1, 15), "EXP-JAN", opEx.Id, cash.Id, 1_000_000m);
            await PostJv(new DateOnly(2026, 2, 15), "EXP-FEB-REV", cash.Id, opEx.Id, 1_000_000m);
            await PostJv(new DateOnly(2026, 2, 20), "OTH-FEB", cash.Id, otherInc.Id, 2_000_000m);
            await PostJv(new DateOnly(2026, 1, 25), "ASSET-MOVE", secondAsset.Id, cash.Id, 3_000_000m);

            // Deactivate secondAsset after posting to verify historical balance remains included.
            var deactRes = await SendCoAsync(sup, HttpMethod.Put, $"/api/accounts/{secondAsset.Id}", co.Id, JsonContent.Create(
                new UpdateAccountRequest(secondAsset.ParentId, secondAsset.NameId, secondAsset.NameZh, secondAsset.AccountTypeId,
                    secondAsset.NormalBalance, secondAsset.IsHeader, secondAsset.FiscalCategory, secondAsset.SptMappingId, false)));
            deactRes.EnsureSuccessStatusCode();

            // 1. Income Statement single-month range (Feb only, NOT YTD)
            var plFeb = await (await SendCoAsync(sup, HttpMethod.Get, "/api/reports/income-statement?year=2026&fromMonth=2&toMonth=2", co.Id))
                .Content.ReadFromJsonAsync<IncomeStatementReportDto>(JsonOptions);
            Assert.Equal(5_000_000m, plFeb!.TotalOperatingRevenue);
            Assert.Equal(-1_000_000m, plFeb.TotalOperatingExpense);
            Assert.Equal(2_000_000m, plFeb.NetOtherIncomeExpense);
            Assert.Equal(8_000_000m, plFeb.NetProfit);

            var plYear = await (await SendCoAsync(sup, HttpMethod.Get, "/api/reports/income-statement?year=2026&fromMonth=1&toMonth=12", co.Id))
                .Content.ReadFromJsonAsync<IncomeStatementReportDto>(JsonOptions);
            Assert.Equal(15_000_000m, plYear!.TotalOperatingRevenue);
            Assert.False(plYear.IsFrozenSnapshot);

            // 2. Balance Sheet & Worksheet 10 remain balanced despite inactive account
            var bs = await (await SendCoAsync(sup, HttpMethod.Get, "/api/reports/balance-sheet?year=2026&asOfMonth=12", co.Id))
                .Content.ReadFromJsonAsync<BalanceSheetReportDto>(JsonOptions);
            Assert.True(bs!.IsBalanced);
            Assert.Equal(0m, bs.Difference);
            Assert.Contains(bs.CurrentAssets, x => x.AccountId == secondAsset.Id && x.Amount == 3_000_000m);

            var ws10 = await (await SendCoAsync(sup, HttpMethod.Get, "/api/reports/worksheet-10col?year=2026&fromMonth=1&toMonth=12", co.Id))
                .Content.ReadFromJsonAsync<Worksheet10ReportDto>(JsonOptions);
            Assert.Equal(ws10!.TotalEndingDebit, ws10.TotalEndingCredit);
            Assert.Equal(ws10.FinalBalanceDebit, ws10.FinalBalanceCredit);

            // 3. 12-Month Matrix reconciles Revenue - COGS - OpEx + OtherNet == NetProfit and keeps zero-net offsetting account
            var m12 = await (await SendCoAsync(sup, HttpMethod.Get, "/api/reports/income-statement-12m?year=2026", co.Id))
                .Content.ReadFromJsonAsync<IncomeStatement12MonthDto>(JsonOptions);
            Assert.Equal(2_000_000m, m12!.AnnualOtherNet);
            Assert.Equal(m12.MonthlyNetProfitTotals[1],
                m12.MonthlyRevenueTotals[1] - m12.MonthlyCogsTotals[1] - m12.MonthlyExpenseTotals[1] + m12.MonthlyOtherNetTotals![1]);
            var zeroNetExpRow = m12.Rows.Single(r => r.AccountId == opEx.Id);
            Assert.Equal(0m, zeroNetExpRow.AnnualTotal);
            Assert.Equal(1_000_000m, zeroNetExpRow.Months[0]);

            // 4. Annual close freezes snapshot across live report endpoints
            (await SendCoAsync(sup, HttpMethod.Post, "/api/periods/close-year?year=2026", co.Id)).EnsureSuccessStatusCode();
            var plFrozen = await (await SendCoAsync(sup, HttpMethod.Get, "/api/reports/income-statement?year=2026&fromMonth=1&toMonth=12", co.Id))
                .Content.ReadFromJsonAsync<IncomeStatementReportDto>(JsonOptions);
            var bsFrozen = await (await SendCoAsync(sup, HttpMethod.Get, "/api/reports/balance-sheet?year=2026&asOfMonth=12", co.Id))
                .Content.ReadFromJsonAsync<BalanceSheetReportDto>(JsonOptions);
            var wsFrozen = await (await SendCoAsync(sup, HttpMethod.Get, "/api/reports/worksheet-10col?year=2026&fromMonth=1&toMonth=12", co.Id))
                .Content.ReadFromJsonAsync<Worksheet10ReportDto>(JsonOptions);
            Assert.True(plFrozen!.IsFrozenSnapshot);
            Assert.True(bsFrozen!.IsFrozenSnapshot);
            Assert.True(wsFrozen!.IsFrozenSnapshot);

            // 5. Filtered exports return valid Excel workbooks & 12M export includes zero-net offsetting account
            var m12Xlsx = await SendCoAsync(sup, HttpMethod.Get, "/api/exports/income-statement-12m/xlsx?year=2026", co.Id);
            m12Xlsx.EnsureSuccessStatusCode();
            using (var wb = new XLWorkbook(new MemoryStream(await m12Xlsx.Content.ReadAsByteArrayAsync())))
            {
                var codes = wb.Worksheet(1).Column(1).CellsUsed().Select(c => c.GetString()).ToList();
                Assert.Contains(opEx.Code, codes);
            }

            var coaXlsx = await SendCoAsync(sup, HttpMethod.Get, "/api/exports/coa/xlsx?year=2026&position=BalanceSheet", co.Id);
            var jvXlsx = await SendCoAsync(sup, HttpMethod.Get, "/api/exports/journals/xlsx?year=2026&sourceType=GeneralJournal", co.Id);
            var wsXlsx = await SendCoAsync(sup, HttpMethod.Get, "/api/exports/worksheet-10col/xlsx?year=2026&fromMonth=1&toMonth=12&hideZero=true", co.Id);
            Assert.Equal(HttpStatusCode.OK, coaXlsx.StatusCode);
            Assert.Equal(HttpStatusCode.OK, jvXlsx.StatusCode);
            Assert.Equal(HttpStatusCode.OK, wsXlsx.StatusCode);
        }
        finally
        {
            await CleanupCompanyAsync(co.Id);
        }
    }

    [Fact]
    public async Task WorksheetPerRowSubmit_ShouldRollbackEntireBatch_WhenSecondRowHitsLockedPeriod()
    {
        var sup = await LoginSupervisorAsync();
        var (co, accs) = await CreateTempCompanyWithCoaAsync(sup, "P23W");

        try
        {
            var leaf = accs.Where(a => !a.IsHeader).ToList();
            var cash = leaf.First(a => a.ReportSection == ReportSection.CurrentAsset && a.NormalBalance == NormalBalance.Debit);
            var exp = leaf.First(a => a.ReportSection == ReportSection.GeneralAdminExpense);

            var tplRes = await SendCoAsync(sup, HttpMethod.Post, "/api/worksheets/templates", co.Id, JsonContent.Create(
                new SaveWorksheetTemplateRequest("KAS", "Kas Operasional", "日常现金", cash.Id, null,
                    [new SaveWorksheetColumnInput("Biaya", "费用", exp.Id, WorksheetDirection.Outflow)])));
            tplRes.EnsureSuccessStatusCode();
            var tpl = (await tplRes.Content.ReadFromJsonAsync<WorksheetTemplateDto>(JsonOptions))!;

            var periods = await (await SendCoAsync(sup, HttpMethod.Get, "/api/periods?year=2026", co.Id))
                .Content.ReadFromJsonAsync<List<FiscalPeriodDto>>(JsonOptions);
            var feb = periods!.Single(p => p.Month == 2);
            (await SendCoAsync(sup, HttpMethod.Post, $"/api/periods/{feb.Id}/lock", co.Id)).EnsureSuccessStatusCode();

            var submitRes = await SendCoAsync(sup, HttpMethod.Post, $"/api/worksheets/templates/{tpl.Id}/submit", co.Id, JsonContent.Create(
                new SubmitWorksheetRequest("PerRow", null, "WS", "Batch", [
                    new(new DateOnly(2026, 1, 10), "R1", "Row 1 Open", null, [new(tpl.Columns[0].Id, 500_000m)]),
                    new(new DateOnly(2026, 2, 10), "R2", "Row 2 Locked", null, [new(tpl.Columns[0].Id, 750_000m)])
                ])));
            Assert.Equal(HttpStatusCode.BadRequest, submitRes.StatusCode);

            var jvList = await (await SendCoAsync(sup, HttpMethod.Get, "/api/journals?year=2026", co.Id))
                .Content.ReadFromJsonAsync<JournalListSummaryDto>(JsonOptions);
            Assert.Equal(0, jvList!.TotalCount);
        }
        finally
        {
            await CleanupCompanyAsync(co.Id);
        }
    }

    [Fact]
    public void CsvParser_ExcelCircularFormula_FormulaInjection_AndCorruptLogoPdf_ShouldBeSafe()
    {
        var parsed = JournalImportFileParser.ParseCsvLine("2026-02-01,REF-1,\"Biaya, Jasa \"\"VIP\"\"\",521,,\"1.500.000,50\",0", ',');
        Assert.Equal(7, parsed.Count);
        Assert.Equal("Biaya, Jasa \"VIP\"", parsed[2]);
        Assert.True(JournalImportFileParser.TryParseAmount("1.500.000", out var v1) && v1 == 1_500_000m);
        Assert.True(JournalImportFileParser.TryParseAmount("1.500.000,50", out var v2) && v2 == 1_500_000.50m);
        Assert.True(JournalImportFileParser.TryParseAmount("1,250,000.25", out var v3) && v3 == 1_250_000.25m);
        Assert.True(JournalImportFileParser.TryParseAmount("1,500", out var v4) && v4 == 1_500m);
        Assert.True(JournalImportFileParser.TryParseAmount("0.125", out var v5) && v5 == 0.125m);
        Assert.False(JournalImportFileParser.TryParseAmount("bukan-angka", out _));

        var co = new Company { Code = "TST", Name = "=SUM(A1)", Npwp = "01.000.000.0-000.000" };
        var report = new IncomeStatementReportDto(
            2026, 1, 12,
            [new(Guid.NewGuid(), "411", "=HYPERLINK(\"http://x\")", "主营收入", ReportSection.OperatingRevenue, FiscalCategory.DeductibleNormal, 10_000_000m)],
            10_000_000m,
            [], new ManufacturingCogsBreakdownDto(0, 0, 0, 0, 0), 10_000_000m,
            [], 0m, 10_000_000m,
            [], 0m, 10_000_000m,
            [new(Guid.NewGuid(), "911", "Beban PPh Badan", "所得税费用", ReportSection.IncomeTaxExpense, FiscalCategory.NonDeductible100, 1_100_000m)],
            1_100_000m, 8_900_000m);

        var bytes = ExcelExportService.GenerateIncomeStatementXlsx(co, report, "id");
        using var wb = new XLWorkbook(new MemoryStream(bytes));
        var ws = wb.Worksheet(1);
        Assert.False(ws.Cell(1, 1).HasFormula);
        Assert.True(ws.Cell(1, 1).Style.IncludeQuotePrefix);
        Assert.Contains(ws.CellsUsed(), c => !c.HasFormula && c.Style.IncludeQuotePrefix && c.GetString().StartsWith("=HYPERLINK", StringComparison.Ordinal));
        Assert.Contains(ws.CellsUsed(), c => c.HasFormula && c.FormulaA1 == "0");
        Assert.DoesNotContain(ws.CellsUsed(), c => c.HasFormula && c.FormulaA1.Contains("SUM(C10:C9)"));
        var netFormulaCell = ws.CellsUsed().Last(c => c.HasFormula);
        Assert.Contains("-", netFormulaCell.FormulaA1);

        var badSetting = new SystemSetting { AppLogoDataUrl = "data:image/png;base64,iVBORw0KGgoAAAANSUhEUg==" };
        var pdfBytes = PdfDocumentLayout.GenerateSampleLetterheadPdf(co, badSetting, "id");
        Assert.Equal("%PDF", Encoding.ASCII.GetString(pdfBytes, 0, 4));
    }
}
