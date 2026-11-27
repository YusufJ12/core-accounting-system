using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CoreAccounting.Application.Common.Models;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CoreAccounting.Tests;

public class Phase10ModalAndDocumentSettingsTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly Guid CkpId = Guid.Parse("11111111-1111-1111-1111-111111111101");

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
    public async Task CompanySignatoryFields_ShouldPersistOnUpdateAndRestoreCleanly()
    {
        var sup = await CreateAuthorizedClientAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");
        var companies = await sup.GetFromJsonAsync<List<CompanyDto>>("/api/companies", JsonOptions);
        var ckp = companies!.First(c => c.Id == CkpId);

        try
        {
            var putRes = await sup.PutAsJsonAsync($"/api/companies/{CkpId}", new UpdateCompanyRequest(
                ckp.Name,
                ckp.NameZh,
                ckp.Npwp,
                ckp.IndustryType,
                ckp.IsPkp,
                ckp.TaxRegime,
                ckp.UmkmStartYear,
                ckp.RequireClientReview,
                ckp.OpeningBalanceDate,
                ckp.Address,
                ckp.IsActive,
                "Surabaya",
                "Ir. Budi Santoso",
                "Direktur Operasional",
                "运营总监"));
            putRes.EnsureSuccessStatusCode();

            var updated = await putRes.Content.ReadFromJsonAsync<CompanyDto>(JsonOptions);
            Assert.NotNull(updated);
            Assert.Equal("Surabaya", updated!.City);
            Assert.Equal("Ir. Budi Santoso", updated.SignatoryName);
            Assert.Equal("Direktur Operasional", updated.SignatoryTitleId);
            Assert.Equal("运营总监", updated.SignatoryTitleZh);
        }
        finally
        {
            await sup.PutAsJsonAsync($"/api/companies/{CkpId}", new UpdateCompanyRequest(
                ckp.Name,
                ckp.NameZh,
                ckp.Npwp,
                ckp.IndustryType,
                ckp.IsPkp,
                ckp.TaxRegime,
                ckp.UmkmStartYear,
                ckp.RequireClientReview,
                ckp.OpeningBalanceDate,
                ckp.Address,
                ckp.IsActive,
                ckp.City,
                ckp.SignatoryName,
                ckp.SignatoryTitleId,
                ckp.SignatoryTitleZh));
        }
    }

    [Fact]
    public async Task SystemSettingsDocumentAndSessionPreferences_AndLetterheadPreviewPdf_ShouldWork()
    {
        var anon = factory.CreateClient();
        var sup = await CreateAuthorizedClientAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");
        var current = await sup.GetFromJsonAsync<SystemSettingsDto>("/api/system-settings", JsonOptions);
        Assert.NotNull(current);

        try
        {
            var putRes = await sup.PutAsJsonAsync("/api/system-settings", new UpdateSystemSettingsRequest(
                current!.AppNameId,
                current.AppNameZh,
                current.AppSubtitleId,
                current.AppSubtitleZh,
                current.BrandShortCode,
                current.FirmNameId,
                current.FirmNameZh,
                current.FirmLicenseNo,
                current.FirmNpwp,
                current.FirmAddress,
                current.FirmEmail,
                current.FirmPhone,
                current.FooterTextId,
                current.FooterTextZh,
                current.SupportContact,
                current.PdfFooterNoteId,
                current.PdfFooterNoteZh,
                current.DefaultSignatoryName,
                current.DefaultSignatoryTitleId,
                current.DefaultSignatoryTitleZh,
                current.DefaultCurrencyCode,
                current.DefaultFiscalYear,
                current.FiscalYearMin,
                current.FiscalYearMax,
                current.ShowLoginDemoPanel,
                current.SystemAnnouncementId,
                current.SystemAnnouncementZh,
                "bilingual",
                false,
                false,
                60));
            putRes.EnsureSuccessStatusCode();

            var updated = await putRes.Content.ReadFromJsonAsync<SystemSettingsDto>(JsonOptions);
            Assert.NotNull(updated);
            Assert.Equal("bilingual", updated!.DefaultExportLangMode);
            Assert.False(updated.ShowPdfAddresses);
            Assert.False(updated.ShowPdfSignatureBlock);
            Assert.Equal(60, updated.IdleTimeoutMinutes);

            var pub = await anon.GetFromJsonAsync<PublicSystemSettingsDto>("/api/system-settings/public", JsonOptions);
            Assert.NotNull(pub);
            Assert.Equal("bilingual", pub!.DefaultExportLangMode);
            Assert.Equal(60, pub.IdleTimeoutMinutes);

            var previewReq = new HttpRequestMessage(HttpMethod.Get, "/api/exports/letterhead-preview/pdf?lang=bilingual");
            previewReq.Headers.Add("X-Company-Id", CkpId.ToString());
            var previewRes = await sup.SendAsync(previewReq);
            Assert.Equal(HttpStatusCode.OK, previewRes.StatusCode);
            var bytes = await previewRes.Content.ReadAsByteArrayAsync();
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(bytes, 0, 5));
        }
        finally
        {
            await sup.PutAsJsonAsync("/api/system-settings", new UpdateSystemSettingsRequest(
                current!.AppNameId,
                current.AppNameZh,
                current.AppSubtitleId,
                current.AppSubtitleZh,
                current.BrandShortCode,
                current.FirmNameId,
                current.FirmNameZh,
                current.FirmLicenseNo,
                current.FirmNpwp,
                current.FirmAddress,
                current.FirmEmail,
                current.FirmPhone,
                current.FooterTextId,
                current.FooterTextZh,
                current.SupportContact,
                current.PdfFooterNoteId,
                current.PdfFooterNoteZh,
                current.DefaultSignatoryName,
                current.DefaultSignatoryTitleId,
                current.DefaultSignatoryTitleZh,
                current.DefaultCurrencyCode,
                current.DefaultFiscalYear,
                current.FiscalYearMin,
                current.FiscalYearMax,
                current.ShowLoginDemoPanel,
                current.SystemAnnouncementId,
                current.SystemAnnouncementZh,
                current.DefaultExportLangMode,
                current.ShowPdfAddresses,
                current.ShowPdfSignatureBlock,
                current.IdleTimeoutMinutes));
        }
    }
}
