using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CoreAccounting.Tests;

public class AuthRbacRlsTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly Guid CkpId = Guid.Parse("11111111-1111-1111-1111-111111111101");
    private static readonly Guid SbmId = Guid.Parse("11111111-1111-1111-1111-111111111102");
    private static readonly Guid MjnId = Guid.Parse("11111111-1111-1111-1111-111111111103");

    private async Task<AuthResponse> LoginAsync(HttpClient client, string email, string password)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));
        response.EnsureSuccessStatusCode();
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(auth);
        return auth!;
    }

    [Fact]
    public async Task HealthEndpoint_ShouldReturnOkWithPostgresql18()
    {
        var client = factory.CreateClient();
        var response = await client.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithInvalidPassword_ShouldReturnUnauthorized()
    {
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("supervisor@kkp-nusantara.id", "WrongPass!"));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Supervisor_ShouldSeeAllThreeSeededCompanies()
    {
        var client = factory.CreateClient();
        var auth = await LoginAsync(client, "supervisor@kkp-nusantara.id", "Pajak#2026!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

        var companies = await client.GetFromJsonAsync<List<CompanyDto>>("/api/companies", JsonOptions);
        Assert.NotNull(companies);
        Assert.True(companies!.Count >= 3);
        Assert.Contains(companies, c => c.Code == "CKP");
        Assert.Contains(companies, c => c.Code == "SBM");
        Assert.Contains(companies, c => c.Code == "MJN");
    }

    [Fact]
    public async Task ExternalClient_ShouldBeStrictlyIsolatedToOwnCompany()
    {
        var client = factory.CreateClient();
        var auth = await LoginAsync(client, "admin@citrakurnia.co.id", "Klien#2026!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

        // 1. Only sees PT. Citra Kurnia Propertindo (CKP)
        var companies = await client.GetFromJsonAsync<List<CompanyDto>>("/api/companies", JsonOptions);
        Assert.NotNull(companies);
        Assert.Single(companies!);
        Assert.Equal("CKP", companies[0].Code);

        // 2. Can read CKP periods
        var okReq = new HttpRequestMessage(HttpMethod.Get, "/api/periods?year=2026");
        okReq.Headers.Add("X-Company-Id", CkpId.ToString());
        var okRes = await client.SendAsync(okReq);
        Assert.Equal(HttpStatusCode.OK, okRes.StatusCode);

        // 3. Cannot access PT. Sinar Baja Manufaktur (SBM) periods -> 403 Forbidden
        var forbiddenPeriodReq = new HttpRequestMessage(HttpMethod.Get, "/api/periods?year=2026");
        forbiddenPeriodReq.Headers.Add("X-Company-Id", SbmId.ToString());
        var forbiddenPeriodRes = await client.SendAsync(forbiddenPeriodReq);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenPeriodRes.StatusCode);

        // 4. Cannot access consultant user management -> 403 Forbidden
        var usersRes = await client.GetAsync("/api/users");
        Assert.Equal(HttpStatusCode.Forbidden, usersRes.StatusCode);

        // 5. Cannot access audit logs -> 403 Forbidden
        var auditReq = new HttpRequestMessage(HttpMethod.Get, "/api/audit-logs");
        auditReq.Headers.Add("X-Company-Id", CkpId.ToString());
        var auditRes = await client.SendAsync(auditReq);
        Assert.Equal(HttpStatusCode.Forbidden, auditRes.StatusCode);
    }

    [Fact]
    public async Task PostgresRls_ShouldFilterFiscalPeriodsWithoutLinqWhereClause()
    {
        // Ensure server startup / schema init ran
        _ = factory.CreateClient();

        using var scope = factory.Services.CreateScope();
        var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        var db = scope.ServiceProvider.GetRequiredService<CoreAccountingDbContext>();

        tenantContext.SetCompany(CkpId);
        await db.Database.CloseConnectionAsync();

        // Query ALL FiscalPeriods without .Where(p => p.CompanyId == CkpId)
        var periods = await db.FiscalPeriods.ToListAsync();

        Assert.Equal(12, periods.Count);
        Assert.All(periods, p => Assert.Equal(CkpId, p.CompanyId));
    }

    [Fact]
    public async Task FirmStaff_ShouldOnlySeeAssignedCompanies()
    {
        var client = factory.CreateClient();
        var auth = await LoginAsync(client, "akuntan@kkp-nusantara.id", "Pajak#2026!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

        var companies = await client.GetFromJsonAsync<List<CompanyDto>>("/api/companies", JsonOptions);
        Assert.NotNull(companies);
        Assert.Equal(2, companies!.Count);
        Assert.Contains(companies, c => c.Code == "CKP");
        Assert.Contains(companies, c => c.Code == "SBM");
        Assert.DoesNotContain(companies, c => c.Code == "MJN");

        var mjnReq = new HttpRequestMessage(HttpMethod.Get, "/api/periods?year=2026");
        mjnReq.Headers.Add("X-Company-Id", MjnId.ToString());
        var mjnRes = await client.SendAsync(mjnReq);
        Assert.Equal(HttpStatusCode.Forbidden, mjnRes.StatusCode);
    }
}
