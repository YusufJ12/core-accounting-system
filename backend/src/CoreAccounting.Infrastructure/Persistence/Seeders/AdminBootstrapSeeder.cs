using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace CoreAccounting.Infrastructure.Persistence.Seeders;

public static class AdminBootstrapSeeder
{
    public static async Task SeedIfEmptyAsync(
        CoreAccountingDbContext db,
        IPasswordHasher passwordHasher,
        IConfiguration? configuration,
        CancellationToken ct = default)
    {
        if (await db.Users.AnyAsync(ct)) return;

        var adminEmail = configuration?["Seed:AdminEmail"];
        if (string.IsNullOrWhiteSpace(adminEmail))
            throw new InvalidOperationException("Seed:AdminEmail wajib diset saat bootstrap produksi pertama kali.");

        var adminName = configuration?["Seed:AdminFullName"];
        if (string.IsNullOrWhiteSpace(adminName)) adminName = "Administrator Utama KKP";

        var adminPassword = configuration?["Seed:AdminPassword"];
        if (!PasswordPolicyValidation.TryValidate(adminPassword, out var passErr)
            || string.Equals(adminPassword, "Pajak#2026!", StringComparison.Ordinal)
            || adminPassword!.StartsWith("GantiDengan", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Seed:AdminPassword tidak valid untuk bootstrap produksi ({passErr ?? "jangan gunakan kata sandi contoh/default"}).");
        }

        var rawUsername = configuration?["Seed:AdminUsername"];
        var adminUsername = UsernameValidation.TryNormalize(rawUsername, out var parsedUname, out _)
            ? parsedUname
            : UsernameValidation.DeriveFromEmail(adminEmail);

        db.Users.Add(new User
        {
            Id = Guid.Parse("22222222-2222-2222-2222-222222222201"),
            Username = adminUsername,
            Email = adminEmail.Trim().ToLowerInvariant(),
            FullName = adminName.Trim(),
            PasswordHash = passwordHasher.Hash(adminPassword!),
            OriginType = UserOriginType.InternalFirm,
            SystemRole = SystemRole.FirmOwner,
            PreferredLanguage = "id",
            IsActive = true,
            TokenVersion = 1,
            CreatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync(ct);
    }
}
