using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClosedXML.Excel;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CoreAccounting.Tests;

public class Phase31CoaImportAndWorksheetTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly Guid CkpId = Guid.Parse("11111111-1111-1111-1111-111111111101");

    private async Task<HttpClient> CreateSupervisorClientAsync()
    {
        var client = factory.CreateClient();
        var res = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("supervisor@kkp-nusantara.id", "Pajak#2026!"));
        res.EnsureSuccessStatusCode();
        var auth = await res.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
        client.DefaultRequestHeaders.Add("X-Company-Id", CkpId.ToString());
        return client;
    }

    [Fact]
    public void CoaImportHelper_ResolvesIndonesianAndEnglishAliases()
    {
        var allTypes = new List<AccountType>
        {
            new() { Id = Guid.NewGuid(), Code = "CASH", NameId = "Kas & Setara Kas", NameZh = "现金及现金等价物", NormalBalance = NormalBalance.Debit },
            new() { Id = Guid.NewGuid(), Code = "BANK", NameId = "Bank", NameZh = "银行存款", NormalBalance = NormalBalance.Debit },
            new() { Id = Guid.NewGuid(), Code = "AR", NameId = "Piutang Usaha", NameZh = "应收账款", NormalBalance = NormalBalance.Debit },
            new() { Id = Guid.NewGuid(), Code = "AP", NameId = "Utang Usaha", NameZh = "应付账款", NormalBalance = NormalBalance.Credit },
            new() { Id = Guid.NewGuid(), Code = "GA_EXP", NameId = "Beban Administrasi & Umum", NameZh = "管理费用", NormalBalance = NormalBalance.Debit }
        };
        var byCode = allTypes.ToDictionary(t => t.Code, t => t, StringComparer.OrdinalIgnoreCase);

        Assert.Equal("CASH", CoaImportHelper.ResolveAccountType("Kas", byCode, allTypes)?.Code);
        Assert.Equal("BANK", CoaImportHelper.ResolveAccountType("bank", byCode, allTypes)?.Code);
        Assert.Equal("AR", CoaImportHelper.ResolveAccountType("Piutang", byCode, allTypes)?.Code);
        Assert.Equal("AP", CoaImportHelper.ResolveAccountType("Hutang Usaha", byCode, allTypes)?.Code);
        Assert.Equal("GA_EXP", CoaImportHelper.ResolveAccountType("Beban", byCode, allTypes)?.Code);
        Assert.Null(CoaImportHelper.ResolveAccountType("TIDAK_ADA", byCode, allTypes));

        Assert.Equal(NormalBalance.Debit, CoaImportHelper.ParseNormalBalance("D", NormalBalance.Credit));
        Assert.Equal(NormalBalance.Credit, CoaImportHelper.ParseNormalBalance("Kredit", NormalBalance.Debit));
        Assert.Equal("库存现金", CoaImportHelper.SuggestNameZh("Kas", allTypes[0]));
    }

    [Fact]
    public async Task CoaExcelImport_AcceptsIndonesianTypeNamesAndBlankMandarin()
    {
        var client = await CreateSupervisorClientAsync();
        var suffix = Random.Shared.Next(1000, 9999);
        var codes = new[] { $"911-{suffix}", $"912-{suffix}", $"913-{suffix}" };

        try
        {
            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add("IMPORT_COA");
            string[] hdrs = ["KodeAkun", "KodeInduk", "NamaId", "NamaZh", "KodeTipeAkun", "SaldoNormal", "Header", "KategoriFiskal"];
            for (var i = 0; i < hdrs.Length; i++) ws.Cell(1, i + 1).Value = hdrs[i];

            // Row 2: Indonesian type "Kas" + blank NamaZh
            ws.Cell(2, 1).Value = codes[0];
            ws.Cell(2, 3).Value = "Kas Proyek Test";
            ws.Cell(2, 4).Value = "";
            ws.Cell(2, 5).Value = "Kas";
            ws.Cell(2, 6).Value = "Debit";
            ws.Cell(2, 7).Value = "N";

            // Row 3: Indonesian type "Hutang Usaha" + "Kredit" + blank NamaZh
            ws.Cell(3, 1).Value = codes[1];
            ws.Cell(3, 3).Value = "Utang Usaha Test";
            ws.Cell(3, 4).Value = "";
            ws.Cell(3, 5).Value = "Hutang Usaha";
            ws.Cell(3, 6).Value = "Kredit";
            ws.Cell(3, 7).Value = "N";

            // Row 4: "BANK"
            ws.Cell(4, 1).Value = codes[2];
            ws.Cell(4, 3).Value = "Bank Test";
            ws.Cell(4, 4).Value = "测试银行";
            ws.Cell(4, 5).Value = "BANK";
            ws.Cell(4, 6).Value = "D";
            ws.Cell(4, 7).Value = "N";

            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            ms.Position = 0;

            using var form = new MultipartFormDataContent();
            var fileContent = new ByteArrayContent(ms.ToArray());
            fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
            form.Add(fileContent, "file", "test-coa.xlsx");

            var res = await client.PostAsync("/api/imports/coa", form);
            res.EnsureSuccessStatusCode();
            var body = await res.Content.ReadFromJsonAsync<CoaExcelImportResultDto>(JsonOptions);
            Assert.NotNull(body);
            Assert.Equal(3, body!.CreatedCount);
            Assert.Empty(body.Errors);
        }
        finally
        {
            var accounts = await client.GetFromJsonAsync<List<AccountDto>>("/api/accounts", JsonOptions);
            if (accounts is not null)
            {
                foreach (var acc in accounts.Where(a => codes.Contains(a.Code)))
                    await client.DeleteAsync($"/api/accounts/{acc.Id}");
            }
        }
    }

    [Fact]
    public async Task JournalTemplateAndWorksheet10Exports_UseClearGroupedAndOptionalHeaders()
    {
        var client = await CreateSupervisorClientAsync();

        var csvRes = await client.GetAsync("/api/imports/template-csv?lang=id&year=2026");
        csvRes.EnsureSuccessStatusCode();
        var csv = await csvRes.Content.ReadAsStringAsync();
        Assert.Contains("KodeProyek (Opsional)", csv);

        var xlsxRes = await client.GetAsync("/api/exports/worksheet-10col/xlsx?year=2026&fromMonth=1&toMonth=12&lang=id");
        xlsxRes.EnsureSuccessStatusCode();
        using var wsStream = new MemoryStream(await xlsxRes.Content.ReadAsByteArrayAsync());
        using var wb = new XLWorkbook(wsStream);
        var ws = wb.Worksheet(1);
        Assert.Equal("Saldo Awal", ws.Cell(4, 3).GetString());
        Assert.Equal("Mutasi Periode", ws.Cell(4, 5).GetString());
        Assert.Equal("Saldo Akhir", ws.Cell(4, 7).GetString());
        Assert.Equal("Laba Rugi", ws.Cell(4, 9).GetString());
        Assert.Equal("Neraca", ws.Cell(4, 11).GetString());
        Assert.Equal("Debit", ws.Cell(5, 3).GetString());
        Assert.Equal("Kredit", ws.Cell(5, 4).GetString());

        var pdfRes = await client.GetAsync("/api/exports/worksheet-10col/pdf?year=2026&fromMonth=1&toMonth=12&lang=id");
        pdfRes.EnsureSuccessStatusCode();
        var pdfBytes = await pdfRes.Content.ReadAsByteArrayAsync();
        Assert.True(pdfBytes.Length > 500);
        Assert.Equal("%PDF", Encoding.ASCII.GetString(pdfBytes, 0, 4));
    }

    [Fact]
    public async Task GeminiAccountTranslation_BuildsCorrectEndpointsAndSuggestsZh()
    {
        Assert.Equal(
            "https://aiplatform.googleapis.com/v1/publishers/google/models/gemini-2.5-flash-lite:generateContent",
            GeminiAccountTranslationService.BuildEndpointUrl("AQ.test_key", "gemini-2.5-flash-lite"));
        Assert.Equal(
            "https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash-lite:generateContent",
            GeminiAccountTranslationService.BuildEndpointUrl("AIzaTestKey", "gemini-2.5-flash-lite"));

        var client = await CreateSupervisorClientAsync();
        var res = await client.PostAsJsonAsync("/api/accounts/suggest-zh", new SuggestAccountNameZhRequest("Iuran Lingkungan Kompleks", null));
        Assert.True(
            res.StatusCode is System.Net.HttpStatusCode.OK or System.Net.HttpStatusCode.ServiceUnavailable,
            $"Unexpected status: {res.StatusCode}");

        if (res.StatusCode == System.Net.HttpStatusCode.OK)
        {
            var dto = await res.Content.ReadFromJsonAsync<SuggestAccountNameZhResponse>(JsonOptions);
            Assert.NotNull(dto);
            Assert.Equal("ai", dto!.Source);
            Assert.False(string.IsNullOrWhiteSpace(dto.NameZh));
        }
    }
}
