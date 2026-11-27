using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CoreAccounting.Application.Common.Models;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CoreAccounting.Tests;

public class Phase11ShellAndAvatarTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private const string SamplePngAvatar =
        "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=";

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
    public async Task ProfileAvatarUploadValidationAndClear_ShouldPersistAndRestoreCleanly()
    {
        var client = await CreateAuthorizedClientAsync("akuntan@kkp-nusantara.id", "Pajak#2026!");
        var initial = await client.GetFromJsonAsync<UserProfileDto>("/api/auth/me", JsonOptions);
        Assert.NotNull(initial);

        try
        {
            var badRes = await client.PutAsJsonAsync("/api/auth/profile", new UpdateMyProfileRequest(
                initial!.FullName,
                initial.Email,
                initial.PreferredLanguage,
                "data:text/plain;base64,SGVsbG8=",
                true));
            Assert.Equal(HttpStatusCode.BadRequest, badRes.StatusCode);

            var okRes = await client.PutAsJsonAsync("/api/auth/profile", new UpdateMyProfileRequest(
                initial.FullName,
                initial.Email,
                initial.PreferredLanguage,
                SamplePngAvatar,
                true));
            okRes.EnsureSuccessStatusCode();
            var updatedAuth = await okRes.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
            Assert.Equal(SamplePngAvatar, updatedAuth!.User.AvatarDataUrl);

            var meAfter = await client.GetFromJsonAsync<UserProfileDto>("/api/auth/me", JsonOptions);
            Assert.Equal(SamplePngAvatar, meAfter!.AvatarDataUrl);

            var sup = await CreateAuthorizedClientAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");
            var list = await sup.GetFromJsonAsync<List<UserSummaryDto>>("/api/users", JsonOptions);
            Assert.Equal(SamplePngAvatar, list!.First(u => u.Id == initial.Id).AvatarDataUrl);

            var clearRes = await client.PutAsJsonAsync("/api/auth/profile", new UpdateMyProfileRequest(
                initial.FullName,
                initial.Email,
                initial.PreferredLanguage,
                null,
                true));
            clearRes.EnsureSuccessStatusCode();
            var cleared = await clearRes.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
            Assert.Null(cleared!.User.AvatarDataUrl);
        }
        finally
        {
            await client.PutAsJsonAsync("/api/auth/profile", new UpdateMyProfileRequest(
                initial!.FullName,
                initial.Email,
                initial.PreferredLanguage,
                initial.AvatarDataUrl,
                true));
        }
    }

    [Fact]
    public async Task SupervisorUpdateUserAvatar_ShouldPersistAndClearCleanly()
    {
        var sup = await CreateAuthorizedClientAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");
        var users = await sup.GetFromJsonAsync<List<UserSummaryDto>>("/api/users", JsonOptions);
        var target = users!.First(u => u.Email == "admin@citrakurnia.co.id");

        var assignments = target.CompanyAccesses
            .Select(a => new UserCompanyAssignmentRequest(a.CompanyId, a.CompanyRole))
            .ToList();

        try
        {
            var putRes = await sup.PutAsJsonAsync($"/api/users/{target.Id}", new UpdateUserMasterRequest(
                target.FullName,
                target.Email,
                target.PreferredLanguage,
                target.IsActive,
                null,
                assignments,
                SamplePngAvatar,
                true));
            putRes.EnsureSuccessStatusCode();

            var refreshed = await sup.GetFromJsonAsync<List<UserSummaryDto>>("/api/users", JsonOptions);
            Assert.Equal(SamplePngAvatar, refreshed!.First(u => u.Id == target.Id).AvatarDataUrl);
        }
        finally
        {
            await sup.PutAsJsonAsync($"/api/users/{target.Id}", new UpdateUserMasterRequest(
                target.FullName,
                target.Email,
                target.PreferredLanguage,
                target.IsActive,
                null,
                assignments,
                target.AvatarDataUrl,
                true));
        }
    }
}
