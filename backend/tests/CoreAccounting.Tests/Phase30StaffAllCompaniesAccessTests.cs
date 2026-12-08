using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CoreAccounting.Tests;

public class Phase30StaffAllCompaniesAccessTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private async Task<HttpClient> LoginAsync(string email, string password)
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));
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

    [Fact]
    public async Task FirmStaff_WithAllCompaniesFlag_ShouldAccessExistingAndNewCompanies_UntilRevoked()
    {
        var sup = await LoginAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");
        var email = $"p30_staff_{Guid.NewGuid():N}"[..16] + "@test.local";
        Guid staffId = Guid.Empty;
        Guid newCompanyId = Guid.Empty;

        try
        {
            var createStaff = await sup.PostAsJsonAsync("/api/users", new CreateUserRequest(
                email, "Staff All PT", "StaffAll#2026!",
                UserOriginType.InternalFirm, SystemRole.FirmStaff, "id",
                [], null, null, HasAllCompaniesAccess: true));
            Assert.Equal(HttpStatusCode.Created, createStaff.StatusCode);
            var staffDto = (await createStaff.Content.ReadFromJsonAsync<UserSummaryDto>(JsonOptions))!;
            staffId = staffDto.Id;
            Assert.True(staffDto.HasAllCompaniesAccess);
            Assert.Empty(staffDto.CompanyAccesses);

            var staff = await LoginAsync(email, "StaffAll#2026!");
            var listBefore = await staff.GetFromJsonAsync<List<CompanyDto>>("/api/companies", JsonOptions);
            Assert.NotNull(listBefore);
            Assert.True(listBefore!.Count >= 3);
            Assert.All(listBefore, c => Assert.Equal(CompanyRole.FirmAccountant, c.EffectiveRole));

            // Create a brand new company AFTER staff was created -> staff must see it automatically
            var code = $"P30{Guid.NewGuid():N}"[..10].ToUpperInvariant();
            var createCo = await sup.PostAsJsonAsync("/api/companies", new CreateCompanyRequest(
                code, $"PT Phase30 {code}", "测试全公司权限", "01.999.888.7-000.000",
                IndustryType.Trading, true, TaxRegime.GeneralArt17, null, true, new DateOnly(2026, 1, 1), "Jakarta"));
            createCo.EnsureSuccessStatusCode();
            var newCo = (await createCo.Content.ReadFromJsonAsync<CompanyDto>(JsonOptions))!;
            newCompanyId = newCo.Id;

            var listAfter = await staff.GetFromJsonAsync<List<CompanyDto>>("/api/companies", JsonOptions);
            Assert.Contains(listAfter!, c => c.Id == newCompanyId && c.EffectiveRole == CompanyRole.FirmAccountant);

            // Staff can access tenant-scoped endpoints on the newly created company
            var accRes = await SendCoAsync(staff, HttpMethod.Get, "/api/accounts", newCompanyId);
            Assert.Equal(HttpStatusCode.OK, accRes.StatusCode);

            var dashRes = await staff.GetAsync("/api/firm-dashboard?year=2026");
            Assert.Equal(HttpStatusCode.OK, dashRes.StatusCode);

            // Supervisor-only endpoints remain forbidden for FirmStaff
            Assert.Equal(HttpStatusCode.Forbidden, (await staff.GetAsync("/api/users")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await staff.GetAsync("/api/system-settings")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await staff.PostAsJsonAsync("/api/companies", new CreateCompanyRequest(
                "NOPE", "PT Nope", "不可", "01.000.000.0-000.000", IndustryType.Trading, true, TaxRegime.GeneralArt17, null, true, new DateOnly(2026, 1, 1), "Jakarta"))).StatusCode);

            // Turn OFF HasAllCompaniesAccess with empty list -> Fail-Closed (0 companies)
            var revokeRes = await sup.PutAsJsonAsync($"/api/users/{staffId}", new UpdateUserMasterRequest(
                "Staff All PT", email, "id", true, null, [], null, false, null, SystemRole.FirmStaff, HasAllCompaniesAccess: false));
            Assert.Equal(HttpStatusCode.NoContent, revokeRes.StatusCode);

            var listRevoked = await staff.GetFromJsonAsync<List<CompanyDto>>("/api/companies", JsonOptions);
            Assert.Empty(listRevoked!);
            Assert.Equal(HttpStatusCode.Forbidden, (await SendCoAsync(staff, HttpMethod.Get, "/api/accounts", newCompanyId)).StatusCode);
        }
        finally
        {
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<CoreAccountingDbContext>();
            var tc = scope.ServiceProvider.GetRequiredService<CoreAccounting.Application.Common.Interfaces.ITenantContext>();
            tc.SetBypassRls(true);
            if (newCompanyId != Guid.Empty)
                await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM companies WHERE id = {newCompanyId}");
            if (staffId != Guid.Empty)
                await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM users WHERE id = {staffId}");
        }
    }

    [Fact]
    public async Task ExternalClient_ShouldRejectHasAllCompaniesAccess()
    {
        var sup = await LoginAsync("supervisor@kkp-nusantara.id", "Pajak#2026!");
        var email = $"p30_ext_{Guid.NewGuid():N}"[..16] + "@test.local";

        var createExt = await sup.PostAsJsonAsync("/api/users", new CreateUserRequest(
            email, "External Bad Flag", "ExtBad#2026!",
            UserOriginType.ExternalClient, SystemRole.ClientUser, "id",
            [], null, null, HasAllCompaniesAccess: true));
        Assert.Equal(HttpStatusCode.BadRequest, createExt.StatusCode);
    }
}
