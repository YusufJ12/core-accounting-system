using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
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

public class Phase15UsernameAuthTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    [Fact]
    public async Task LoginAndProfileUpdate_ShouldWorkWithUsernameOrEmail()
    {
        var anon = factory.CreateClient();

        // 1. Login supervisor via email to discover its backfilled username, then verify login via username
        var emailLogin = await anon.PostAsJsonAsync("/api/auth/login", new LoginRequest("supervisor@kkp-nusantara.id", "Pajak#2026!"));
        emailLogin.EnsureSuccessStatusCode();
        var supAuth = await emailLogin.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(supAuth);
        Assert.False(string.IsNullOrWhiteSpace(supAuth!.User.Username));

        var unameLogin = await anon.PostAsJsonAsync("/api/auth/login", new LoginRequest(supAuth.User.Username, "Pajak#2026!"));
        unameLogin.EnsureSuccessStatusCode();
        var supByUname = await unameLogin.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.Equal(supAuth.User.Id, supByUname!.User.Id);

        // 2. Create temporary staff user with explicit custom username and test login + profile username change
        var supClient = factory.CreateClient();
        supClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", supAuth.AccessToken);

        var suffix = Random.Shared.Next(1000, 9999);
        var initialUsername = $"staf_uji_{suffix}";
        var initialEmail = $"staf.uji.{suffix}@kkp-nusantara.id";
        Guid createdUserId = Guid.Empty;

        try
        {
            var createRes = await supClient.PostAsJsonAsync("/api/users", new CreateUserRequest(
                initialEmail,
                "Staf Uji Username",
                "Sandi#2026!",
                UserOriginType.InternalFirm,
                SystemRole.FirmStaff,
                "id",
                [],
                null,
                initialUsername));
            Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
            var created = await createRes.Content.ReadFromJsonAsync<UserSummaryDto>(JsonOptions);
            Assert.NotNull(created);
            createdUserId = created!.Id;
            Assert.Equal(initialUsername, created.Username);

            // Login with username (including uppercase whitespace trimming test)
            var staffUnameRes = await anon.PostAsJsonAsync("/api/auth/login", new LoginRequest($"  {initialUsername.ToUpperInvariant()} ", "Sandi#2026!"));
            staffUnameRes.EnsureSuccessStatusCode();
            var staffAuth = await staffUnameRes.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
            Assert.Equal(createdUserId, staffAuth!.User.Id);
            Assert.Equal(initialUsername, staffAuth.User.Username);

            var staffClient = factory.CreateClient();
            staffClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", staffAuth.AccessToken);

            // Reject invalid username containing space and @
            var badProfileRes = await staffClient.PutAsJsonAsync("/api/auth/profile", new UpdateMyProfileRequest(
                "Staf Uji Username",
                initialEmail,
                "id",
                null,
                false,
                "a b@c"));
            Assert.Equal(HttpStatusCode.BadRequest, badProfileRes.StatusCode);

            // Update username cleanly via profile endpoint
            var nextUsername = $"staf_baru_{suffix}";
            var okProfileRes = await staffClient.PutAsJsonAsync("/api/auth/profile", new UpdateMyProfileRequest(
                "Staf Uji Username",
                initialEmail,
                "id",
                null,
                false,
                nextUsername));
            okProfileRes.EnsureSuccessStatusCode();
            var updatedProfile = await okProfileRes.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
            Assert.Equal(nextUsername, updatedProfile!.User.Username);

            // Old username no longer works; new username logs in cleanly
            var oldFailRes = await anon.PostAsJsonAsync("/api/auth/login", new LoginRequest(initialUsername, "Sandi#2026!"));
            Assert.Equal(HttpStatusCode.Unauthorized, oldFailRes.StatusCode);

            var newOkRes = await anon.PostAsJsonAsync("/api/auth/login", new LoginRequest(nextUsername, "Sandi#2026!"));
            newOkRes.EnsureSuccessStatusCode();
        }
        finally
        {
            if (createdUserId != Guid.Empty)
            {
                using var scope = factory.Services.CreateScope();
                var tc = scope.ServiceProvider.GetRequiredService<ITenantContext>();
                var db = scope.ServiceProvider.GetRequiredService<CoreAccountingDbContext>();
                tc.SetBypassRls(true);
                await db.Database.ExecuteSqlRawAsync("DELETE FROM audit_logs WHERE user_id = {0} OR entity_id = {1}", createdUserId, createdUserId.ToString());
                await db.Database.ExecuteSqlRawAsync("DELETE FROM users WHERE id = {0}", createdUserId);
            }
        }
    }
}
