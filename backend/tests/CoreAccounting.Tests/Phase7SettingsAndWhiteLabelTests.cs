using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Enums;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CoreAccounting.Tests;

public class Phase7SettingsAndWhiteLabelTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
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
    public async Task WhiteLabelSystemSettings_SupervisorCanUpdateAndExternalClientForbidden()
    {
        var anon = factory.CreateClient();
        var initialPublic = await anon.GetFromJsonAsync<PublicSystemSettingsDto>("/api/system-settings/public", JsonOptions);
        Assert.NotNull(initialPublic);
        Assert.False(string.IsNullOrWhiteSpace(initialPublic!.AppNameId));
        Assert.False(string.IsNullOrWhiteSpace(initialPublic.FooterTextId));

        var sup = await CreateAuthorizedClientAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");
        var clientUser = await CreateAuthorizedClientAsync("admin@citrakurnia.co.id", "Klien#2026!");

        var currentFull = await sup.GetFromJsonAsync<SystemSettingsDto>("/api/system-settings", JsonOptions);
        Assert.NotNull(currentFull);

        var forbiddenRes = await clientUser.PutAsJsonAsync("/api/system-settings", new UpdateSystemSettingsRequest(
            "HackedApp", "HackedApp", "Sub", "Sub", "HK", "Firm", "Firm", "", "", "", "", "", "Footer", "Footer", "", "", "", "", "", "", "IDR", 2026, 2024, 2028, false, null, null));
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenRes.StatusCode);

        try
        {
            var updateReq = new UpdateSystemSettingsRequest(
                "FinTax Konsultan Pro",
                "FinTax 财税专家",
                "Platform Kertas Kerja Konsultan Pajak",
                "税务师事务所综合底稿平台",
                "FTX",
                "KKP Mitra Pajak Utama",
                "美达税务师事务所",
                "KIP-9988/PJ/2026",
                "01.999.888.7-011.000",
                "Jl. Gatot Subroto No. 88, Jakarta",
                "halo@mitrapajak.co.id",
                "+62 21 7788 9900",
                "Hak Cipta KKP Mitra Pajak Utama.",
                "版权所有 美达税务师事务所",
                "helpdesk@mitrapajak.co.id",
                "Dokumen Kertas Kerja Resmi KKP Mitra Pajak Utama",
                "美达税务师事务所正式工作底稿",
                "Drs. Hendra Pratama, BKP",
                "Managing Partner",
                "管理合伙人",
                "IDR",
                2026,
                2023,
                2029,
                false,
                "Periode pelaporan SPT Tahunan sedang berlangsung.",
                "年度企业所得税汇算清缴进行中。");

            var putRes = await sup.PutAsJsonAsync("/api/system-settings", updateReq);
            putRes.EnsureSuccessStatusCode();

            var updatedPublic = await anon.GetFromJsonAsync<PublicSystemSettingsDto>("/api/system-settings/public", JsonOptions);
            Assert.Equal("FinTax Konsultan Pro", updatedPublic!.AppNameId);
            Assert.Equal("FTX", updatedPublic.BrandShortCode);
            Assert.Equal("KKP Mitra Pajak Utama", updatedPublic.FirmNameId);
            Assert.False(updatedPublic.ShowLoginDemoPanel);
            Assert.Empty(updatedPublic.DemoAccounts);

            var pdfReq = new HttpRequestMessage(HttpMethod.Get, "/api/exports/income-statement/pdf?year=2026&fromMonth=1&toMonth=1&lang=bilingual");
            pdfReq.Headers.Add("X-Company-Id", CkpId.ToString());
            var pdfRes = await sup.SendAsync(pdfReq);
            pdfRes.EnsureSuccessStatusCode();
            var pdfBytes = await pdfRes.Content.ReadAsByteArrayAsync();
            Assert.True(pdfBytes.Length > 1500);
        }
        finally
        {
            await sup.PutAsJsonAsync("/api/system-settings", new UpdateSystemSettingsRequest(
                currentFull!.AppNameId,
                currentFull.AppNameZh,
                currentFull.AppSubtitleId,
                currentFull.AppSubtitleZh,
                currentFull.BrandShortCode,
                currentFull.FirmNameId,
                currentFull.FirmNameZh,
                currentFull.FirmLicenseNo,
                currentFull.FirmNpwp,
                currentFull.FirmAddress,
                currentFull.FirmEmail,
                currentFull.FirmPhone,
                currentFull.FooterTextId,
                currentFull.FooterTextZh,
                currentFull.SupportContact,
                currentFull.PdfFooterNoteId,
                currentFull.PdfFooterNoteZh,
                currentFull.DefaultSignatoryName,
                currentFull.DefaultSignatoryTitleId,
                currentFull.DefaultSignatoryTitleZh,
                currentFull.DefaultCurrencyCode,
                currentFull.DefaultFiscalYear,
                currentFull.FiscalYearMin,
                currentFull.FiscalYearMax,
                currentFull.ShowLoginDemoPanel,
                currentFull.SystemAnnouncementId,
                currentFull.SystemAnnouncementZh));
        }
    }

    [Fact]
    public async Task UserProfileAndMasterEdit_ShouldAllowRenamingUserAndChangingPassword()
    {
        var sup = await CreateAuthorizedClientAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");
        var uniqueEmail = $"staf.{Guid.NewGuid():N}@kkp-nusantara.id"[..34];

        var createRes = await sup.PostAsJsonAsync("/api/users", new CreateUserRequest(
            uniqueEmail,
            "Nama Awal Staf",
            "Awal#2026!",
            UserOriginType.InternalFirm,
            SystemRole.FirmStaff,
            "id",
            [new UserCompanyAssignmentRequest(CkpId, CompanyRole.FirmAccountant)]));
        createRes.EnsureSuccessStatusCode();
        var created = await createRes.Content.ReadFromJsonAsync<UserSummaryDto>(JsonOptions);

        var staffClient = await CreateAuthorizedClientAsync(uniqueEmail, "Awal#2026!");
        var profRes = await staffClient.PutAsJsonAsync("/api/auth/profile", new UpdateMyProfileRequest(
            "Yusuf Konsultan, BKP",
            uniqueEmail,
            "zh"));
        profRes.EnsureSuccessStatusCode();
        var refreshedAuth = await profRes.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.Equal("Yusuf Konsultan, BKP", refreshedAuth!.User.FullName);
        Assert.Equal("zh", refreshedAuth.User.PreferredLanguage);

        var passRes = await staffClient.PutAsJsonAsync("/api/auth/password", new ChangeMyPasswordRequest(
            "Awal#2026!",
            "Baru#2026!"));
        passRes.EnsureSuccessStatusCode();

        var relogin = await CreateAuthorizedClientAsync(uniqueEmail, "Baru#2026!");
        var me = await relogin.GetFromJsonAsync<UserProfileDto>("/api/auth/me", JsonOptions);
        Assert.Equal("Yusuf Konsultan, BKP", me!.FullName);

        var masterEditRes = await sup.PutAsJsonAsync($"/api/users/{created!.Id}", new UpdateUserMasterRequest(
            "Yusuf Partner Utama, BKP",
            uniqueEmail,
            "id",
            false,
            null,
            [new UserCompanyAssignmentRequest(CkpId, CompanyRole.FirmAccountant)]));
        Assert.Equal(HttpStatusCode.NoContent, masterEditRes.StatusCode);
    }
}
