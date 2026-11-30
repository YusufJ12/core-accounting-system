using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Enums;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CoreAccounting.Tests;

public class Phase22SessionAndAuthHardeningTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly Guid CkpId = Guid.Parse("11111111-1111-1111-1111-111111111101");

    private async Task<HttpClient> LoginAsync(string email, string password, HttpClient? client = null)
    {
        var c = client ?? factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));
        res.EnsureSuccessStatusCode();
        var auth = await res.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
        return c;
    }

    private async Task<(UserSummaryDto User, string Password)> CreateTempUserAsync(
        HttpClient sup,
        UserOriginType origin,
        SystemRole sysRole,
        IReadOnlyList<UserCompanyAssignmentRequest> accesses)
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var email = $"p22_{suffix}@test.local";
        var password = $"P22Pass#{suffix}";
        var res = await sup.PostAsJsonAsync("/api/users", new CreateUserRequest(
            email,
            $"Phase22 User {suffix}",
            password,
            origin,
            sysRole,
            "id",
            accesses));
        res.EnsureSuccessStatusCode();
        var user = await res.Content.ReadFromJsonAsync<UserSummaryDto>(JsonOptions);
        return (user!, password);
    }

    [Fact]
    public async Task Logout_ShouldImmediatelyRevokeJwt_AcrossAllEndpoints()
    {
        var sup = await LoginAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");
        var (user, pw) = await CreateTempUserAsync(
            sup,
            UserOriginType.ExternalClient,
            SystemRole.ClientUser,
            [new UserCompanyAssignmentRequest(CkpId, CompanyRole.ClientInput)]);

        var client = await LoginAsync(user.Email, pw);
        var beforeOk = await client.GetAsync("/api/companies");
        Assert.Equal(HttpStatusCode.OK, beforeOk.StatusCode);

        var logoutRes = await client.PostAsync("/api/auth/logout", null);
        Assert.Equal(HttpStatusCode.NoContent, logoutRes.StatusCode);

        var afterCompanies = await client.GetAsync("/api/companies");
        Assert.Equal(HttpStatusCode.Unauthorized, afterCompanies.StatusCode);

        var journalReq = new HttpRequestMessage(HttpMethod.Get, "/api/journals?year=2026");
        journalReq.Headers.Add("X-Company-Id", CkpId.ToString());
        var afterJournals = await client.SendAsync(journalReq);
        Assert.Equal(HttpStatusCode.Unauthorized, afterJournals.StatusCode);
    }

    [Fact]
    public async Task DeactivatedUser_AndRoleDemotion_ShouldImmediatelyRevokeActiveJwt()
    {
        var sup = await LoginAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");
        var (staff, pw) = await CreateTempUserAsync(
            sup,
            UserOriginType.InternalFirm,
            SystemRole.FirmSupervisor,
            []);

        var staffClient = await LoginAsync(staff.Email, pw);
        Assert.Equal(HttpStatusCode.OK, (await staffClient.GetAsync("/api/companies")).StatusCode);

        // Demote FirmSupervisor -> FirmStaff: existing JWT must be rejected immediately (401)
        var demoteRes = await sup.PutAsJsonAsync($"/api/users/{staff.Id}", new UpdateUserMasterRequest(
            staff.FullName,
            staff.Email,
            "id",
            true,
            null,
            [new UserCompanyAssignmentRequest(CkpId, CompanyRole.FirmAccountant)],
            null,
            false,
            staff.Username,
            SystemRole.FirmStaff));
        Assert.Equal(HttpStatusCode.NoContent, demoteRes.StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await staffClient.GetAsync("/api/companies")).StatusCode);

        // Fresh login works under new role, then deactivation revokes it immediately
        var freshClient = await LoginAsync(staff.Email, pw);
        Assert.Equal(HttpStatusCode.OK, (await freshClient.GetAsync("/api/companies")).StatusCode);

        var deactivateRes = await sup.PutAsJsonAsync($"/api/users/{staff.Id}/company-access", new UpdateUserAccessRequest(
            false,
            [new UserCompanyAssignmentRequest(CkpId, CompanyRole.FirmAccountant)]));
        Assert.Equal(HttpStatusCode.NoContent, deactivateRes.StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await freshClient.GetAsync("/api/companies")).StatusCode);
    }

    [Fact]
    public async Task PasswordChange_ShouldRevokeOldJwt_AndReturnValidRotatedToken()
    {
        var sup = await LoginAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");
        var (user, pw) = await CreateTempUserAsync(
            sup,
            UserOriginType.ExternalClient,
            SystemRole.ClientUser,
            [new UserCompanyAssignmentRequest(CkpId, CompanyRole.ClientViewer)]);

        var oldSession = await LoginAsync(user.Email, pw);

        // Short password (< 8 chars) rejected
        var shortRes = await oldSession.PutAsJsonAsync("/api/auth/password", new ChangeMyPasswordRequest(pw, "Ab1234!"));
        Assert.Equal(HttpStatusCode.BadRequest, shortRes.StatusCode);

        // Valid change rotates token_version
        var newPw = "RotatedPass#2026!";
        var changeRes = await oldSession.PutAsJsonAsync("/api/auth/password", new ChangeMyPasswordRequest(pw, newPw));
        changeRes.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await changeRes.Content.ReadAsStringAsync());
        var rotatedToken = doc.RootElement.GetProperty("accessToken").GetString();
        Assert.False(string.IsNullOrWhiteSpace(rotatedToken));

        // Old token is immediately invalid (401)
        Assert.Equal(HttpStatusCode.Unauthorized, (await oldSession.GetAsync("/api/companies")).StatusCode);

        // New rotated token works immediately
        var newSession = factory.CreateClient();
        newSession.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", rotatedToken);
        Assert.Equal(HttpStatusCode.OK, (await newSession.GetAsync("/api/companies")).StatusCode);
    }

    [Fact]
    public async Task LoginLockout_AfterFiveFailures_ShouldReturn429()
    {
        var sup = await LoginAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");
        var (user, pw) = await CreateTempUserAsync(
            sup,
            UserOriginType.ExternalClient,
            SystemRole.ClientUser,
            [new UserCompanyAssignmentRequest(CkpId, CompanyRole.ClientViewer)]);

        var anon = factory.CreateClient();
        for (var i = 0; i < 5; i++)
        {
            var bad = await anon.PostAsJsonAsync("/api/auth/login", new LoginRequest(user.Email, "WrongPassword!99"));
            Assert.Equal(HttpStatusCode.Unauthorized, bad.StatusCode);
        }

        // Even with the right password, locked account returns 429
        var locked = await anon.PostAsJsonAsync("/api/auth/login", new LoginRequest(user.Email, pw));
        Assert.Equal(HttpStatusCode.TooManyRequests, locked.StatusCode);
    }

    [Fact]
    public async Task ProductionMode_ShouldHideDemoAccounts_StripHealthVersion_SetHeaders_AndRateLimitLogin()
    {
        await using var prodFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("Jwt:Secret", "ProdTestStrongRandomSecretKey_2026_Phase22_Verified_64Chars!!");
            builder.UseSetting("Seed:SampleData", "false");
            builder.UseSetting("Seed:AdminEmail", "owner@prod-test.local");
            builder.UseSetting("Seed:AdminPassword", "ProdOwner#Strong2026!");
            builder.UseSetting("RateLimit:LoginPermitLimit", "3");
            builder.UseSetting("Cors:AllowedOrigins:0", "https://accounting.example.com");
        });

        var client = prodFactory.CreateClient();

        // Security headers & redacted health response
        var healthRes = await client.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.OK, healthRes.StatusCode);
        Assert.Equal("nosniff", healthRes.Headers.GetValues("X-Content-Type-Options").First());
        Assert.Equal("DENY", healthRes.Headers.GetValues("X-Frame-Options").First());
        var healthBody = await healthRes.Content.ReadAsStringAsync();
        Assert.DoesNotContain("version", healthBody, StringComparison.OrdinalIgnoreCase);

        // Public settings MUST hide demo accounts in Production
        var pub = await client.GetFromJsonAsync<PublicSystemSettingsDto>("/api/system-settings/public", JsonOptions);
        Assert.NotNull(pub);
        Assert.False(pub!.ShowLoginDemoPanel);
        Assert.Empty(pub.DemoAccounts);

        // Rate limiter blocks 4th login attempt within window with 429
        for (var i = 0; i < 3; i++)
        {
            var attempt = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("nobody@prod-test.local", "Wrong#1234!"));
            Assert.Equal(HttpStatusCode.Unauthorized, attempt.StatusCode);
        }

        var throttled = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("nobody@prod-test.local", "Wrong#1234!"));
        Assert.Equal(HttpStatusCode.TooManyRequests, throttled.StatusCode);
    }
}
