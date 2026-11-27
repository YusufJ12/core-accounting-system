using System.Text;
using System.Text.Json.Serialization;
using CoreAccounting.Api.Endpoints;
using CoreAccounting.Api.Security;
using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Infrastructure;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

var jwtSecret = builder.Configuration["Jwt:Secret"]
    ?? throw new InvalidOperationException("Jwt:Secret is missing.");
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "CoreAccountingSystem";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "CoreAccountingSystemUsers";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret))
        };
    });

builder.Services.AddAuthorization();

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:3180"];

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CoreAccountingDbContext>();
    var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();
    var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
    tenantContext.SetBypassRls(true);
    await db.Database.OpenConnectionAsync();
    try
    {
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_lock(20261126);");
        try
        {
            await RlsSchemaInitializer.EnsureSchemaAndRlsAsync(db);
            await DatabaseSeeder.SeedAsync(db, tenantContext, hasher, builder.Configuration);
        }
        finally
        {
            await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_unlock(20261126);");
        }
    }
    finally
    {
        await db.Database.CloseConnectionAsync();
    }
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<TenantContextMiddleware>();

app.MapGet("/api/health", async (CoreAccountingDbContext db, ITenantContext tenantContext, CancellationToken ct) =>
{
    tenantContext.SetBypassRls(true);
    await db.Database.OpenConnectionAsync(ct);
    var version = db.Database.GetDbConnection().ServerVersion;
    await db.Database.CloseConnectionAsync();
    return Results.Ok(new { status = "ok", database = "postgresql", version });
});

app.MapAuthEndpoints();
app.MapCompanyEndpoints();
app.MapUserEndpoints();
app.MapPeriodAndAuditEndpoints();
app.MapMasterDataEndpoints();
app.MapTaxAndSptMasterEndpoints();
app.MapAccountEndpoints();
app.MapProjectEndpoints();
app.MapOpeningBalanceEndpoints();
app.MapJournalEndpoints();
app.MapWorksheetEndpoints();
app.MapImportEndpoints();
app.MapReportEndpoints();
app.MapInventoryClosingEndpoints();
app.MapFirmDashboardEndpoints();
app.MapFixedAssetEndpoints();
app.MapTaxWorksheetEndpoints();
app.MapExportEndpoints();
app.MapSystemSettingsEndpoints();

app.Run();

public partial class Program;
