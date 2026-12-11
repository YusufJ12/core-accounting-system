using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using CoreAccounting.Api.Endpoints;
using CoreAccounting.Api.Security;
using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Infrastructure;
using CoreAccounting.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

DotEnvLoader.LoadOptionalAiEnv();

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

var jwtSecret = builder.Configuration["Jwt:Secret"];
if (string.IsNullOrWhiteSpace(jwtSecret) || jwtSecret.Length < 32)
{
    throw new InvalidOperationException("Jwt:Secret wajib dikonfigurasi dengan minimal 32 karakter.");
}

if (!builder.Environment.IsDevelopment()
    && (jwtSecret.Contains("DevOnly", StringComparison.OrdinalIgnoreCase)
        || jwtSecret.Contains("GantiDengan", StringComparison.OrdinalIgnoreCase)
        || jwtSecret.Contains("ChangeMe", StringComparison.OrdinalIgnoreCase)
        || jwtSecret.Equals("CoreAccountingSystem_SuperSecret_JWT_Key_2026_Min32Chars!", StringComparison.Ordinal)))
{
    throw new InvalidOperationException("Jwt:Secret tidak boleh menggunakan nilai bawaan/contoh pada lingkungan produksi.");
}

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

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 2;
});

var loginPermitLimit = builder.Configuration.GetValue<int?>("RateLimit:LoginPermitLimit")
    ?? (builder.Environment.IsDevelopment() ? 500 : 15);
var publicPermitLimit = builder.Configuration.GetValue<int?>("RateLimit:PublicPermitLimit")
    ?? (builder.Environment.IsDevelopment() ? 1000 : 120);

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (ctx, ct) =>
    {
        ctx.HttpContext.Response.ContentType = "application/json";
        await ctx.HttpContext.Response.WriteAsJsonAsync(
            new { message = "Terlalu banyak permintaan dari alamat IP Anda. Silakan tunggu beberapa saat." },
            ct);
    };

    options.AddPolicy("auth-login", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = loginPermitLimit,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.AddPolicy("public-read", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = publicPermitLimit,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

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

app.UseForwardedHeaders();
app.UseExceptionHandler(errApp => errApp.Run(async context =>
{
    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
    context.Response.ContentType = "application/json";
    await context.Response.WriteAsJsonAsync(new
    {
        message = "Terjadi kesalahan internal server. Silakan coba lagi atau hubungi administrator."
    });
}));

app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        var headers = context.Response.Headers;
        headers.TryAdd("X-Content-Type-Options", "nosniff");
        headers.TryAdd("X-Frame-Options", "DENY");
        headers.TryAdd("Referrer-Policy", "strict-origin-when-cross-origin");
        headers.TryAdd("Permissions-Policy", "camera=(), microphone=(), geolocation=()");
        return Task.CompletedTask;
    });
    await next();
});

app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseMiddleware<UserSessionGuardMiddleware>();
app.UseAuthorization();
app.UseMiddleware<TenantContextMiddleware>();

app.MapGet("/api/health", async (CoreAccountingDbContext db, ITenantContext tenantContext, CancellationToken ct) =>
{
    tenantContext.SetBypassRls(true);
    await db.Database.OpenConnectionAsync(ct);
    await db.Database.CloseConnectionAsync();
    return Results.Ok(new { status = "ok", database = "postgresql" });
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
