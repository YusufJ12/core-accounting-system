using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Infrastructure.Auth;
using CoreAccounting.Infrastructure.Persistence;
using CoreAccounting.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CoreAccounting.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection is missing.");

        services.AddScoped<ITenantContext, TenantContext>();
        services.AddScoped<TenantRlsConnectionInterceptor>();

        services.AddDbContext<CoreAccountingDbContext>((sp, options) =>
        {
            var interceptor = sp.GetRequiredService<TenantRlsConnectionInterceptor>();
            options.UseNpgsql(connectionString)
                   .AddInterceptors(interceptor);
        });

        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();
        services.AddSingleton<IUserSessionCache, InMemoryUserSessionCache>();
        services.AddSingleton<IJournalImportQueue, JournalImportQueue>();
        services.AddSingleton<IAccountTranslationService, GeminiAccountTranslationService>();
        services.AddHostedService<JournalImportBackgroundWorker>();

        return services;
    }
}
