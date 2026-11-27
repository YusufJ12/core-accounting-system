using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CoreAccounting.Application.Common.Models;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CoreAccounting.Tests;

public class Phase16BrandLogosTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private const string SamplePng =
        "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=";

    private static UpdateSystemSettingsRequest ToUpdateReq(
        SystemSettingsDto s,
        string? appLogo,
        string? favicon,
        bool updateLogos) => new(
            s.AppNameId,
            s.AppNameZh,
            s.AppSubtitleId,
            s.AppSubtitleZh,
            s.BrandShortCode,
            s.FirmNameId,
            s.FirmNameZh,
            s.FirmLicenseNo,
            s.FirmNpwp,
            s.FirmAddress,
            s.FirmEmail,
            s.FirmPhone,
            s.FooterTextId,
            s.FooterTextZh,
            s.SupportContact,
            s.PdfFooterNoteId,
            s.PdfFooterNoteZh,
            s.DefaultSignatoryName,
            s.DefaultSignatoryTitleId,
            s.DefaultSignatoryTitleZh,
            s.DefaultCurrencyCode,
            s.DefaultFiscalYear,
            s.FiscalYearMin,
            s.FiscalYearMax,
            s.ShowLoginDemoPanel,
            s.SystemAnnouncementId,
            s.SystemAnnouncementZh,
            s.DefaultExportLangMode,
            s.ShowPdfAddresses,
            s.ShowPdfSignatureBlock,
            s.IdleTimeoutMinutes,
            appLogo,
            favicon,
            updateLogos);

    [Fact]
    public async Task SystemSettingsLogos_ShouldValidatePersistExposePubliclyAndRenderPdf()
    {
        var sup = factory.CreateClient();
        var loginRes = await sup.PostAsJsonAsync("/api/auth/login", new LoginRequest("supervisor@kkp-nusantara.id", "Pajak#2026!"));
        loginRes.EnsureSuccessStatusCode();
        var auth = await loginRes.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        sup.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);

        var initial = await sup.GetFromJsonAsync<SystemSettingsDto>("/api/system-settings", JsonOptions);
        Assert.NotNull(initial);

        try
        {
            var badRes = await sup.PutAsJsonAsync("/api/system-settings", ToUpdateReq(initial!, "data:text/plain;base64,SGVsbG8=", null, true));
            Assert.Equal(HttpStatusCode.BadRequest, badRes.StatusCode);

            var okRes = await sup.PutAsJsonAsync("/api/system-settings", ToUpdateReq(initial, SamplePng, SamplePng, true));
            okRes.EnsureSuccessStatusCode();
            var saved = await okRes.Content.ReadFromJsonAsync<SystemSettingsDto>(JsonOptions);
            Assert.Equal(SamplePng, saved!.AppLogoDataUrl);
            Assert.Equal(SamplePng, saved.FaviconDataUrl);

            var anon = factory.CreateClient();
            var pub = await anon.GetFromJsonAsync<PublicSystemSettingsDto>("/api/system-settings/public", JsonOptions);
            Assert.Equal(SamplePng, pub!.AppLogoDataUrl);
            Assert.Equal(SamplePng, pub.FaviconDataUrl);

            var favPngRes = await anon.GetAsync("/api/system-settings/favicon");
            favPngRes.EnsureSuccessStatusCode();
            Assert.Equal("image/png", favPngRes.Content.Headers.ContentType?.MediaType);
            Assert.NotEmpty(await favPngRes.Content.ReadAsByteArrayAsync());

            var clearRes = await sup.PutAsJsonAsync("/api/system-settings", ToUpdateReq(initial, null, null, true));
            clearRes.EnsureSuccessStatusCode();
            var favSvgRes = await anon.GetAsync("/api/system-settings/favicon");
            favSvgRes.EnsureSuccessStatusCode();
            Assert.Equal("image/svg+xml", favSvgRes.Content.Headers.ContentType?.MediaType);
            Assert.Contains("<svg", await favSvgRes.Content.ReadAsStringAsync());

            var pdfReq = new HttpRequestMessage(HttpMethod.Get, "/api/exports/letterhead-preview/pdf?lang=id");
            pdfReq.Headers.Add("X-Company-Id", "11111111-1111-1111-1111-111111111101");
            var pdfRes = await sup.SendAsync(pdfReq);
            pdfRes.EnsureSuccessStatusCode();
            var pdfBytes = await pdfRes.Content.ReadAsByteArrayAsync();
            Assert.StartsWith("%PDF", Encoding.ASCII.GetString(pdfBytes.AsSpan(0, Math.Min(4, pdfBytes.Length))));
        }
        finally
        {
            await sup.PutAsJsonAsync("/api/system-settings", ToUpdateReq(initial!, initial.AppLogoDataUrl, initial.FaviconDataUrl, true));
        }
    }
}
