using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Application.Common.Models;
using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using CoreAccounting.Infrastructure.Persistence.Seeders;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace CoreAccounting.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(
        CoreAccountingDbContext db,
        ITenantContext tenantContext,
        IPasswordHasher passwordHasher,
        IConfiguration? configuration = null,
        CancellationToken ct = default)
    {
        tenantContext.SetBypassRls(true);

        var seedSampleData = !string.Equals(configuration?["Seed:SampleData"], "false", StringComparison.OrdinalIgnoreCase);

        if (!await db.SystemSettings.AnyAsync(ct))
        {
            db.SystemSettings.Add(new SystemSetting
            {
                Id = SystemSetting.SingletonId,
                ShowLoginDemoPanel = seedSampleData,
                UpdatedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync(ct);
        }

        await GlobalMasterSeeder.SeedAsync(db, ct);
        await CoaTemplateSeeder.SeedAsync(db, ct);

        if (seedSampleData)
        {
            if (!await db.Users.AnyAsync(ct))
            {
                await SeedPhase1UsersAndCompaniesAsync(db, passwordHasher, ct);
            }

            await CompanyCoaAndProjectSeeder.SeedAsync(db, ct);
            await CompanyJournalAndWorksheetSeeder.SeedAsync(db, ct);
            await Phase4SampleDataSeeder.SeedAsync(db, ct);
            await Phase5SampleDataSeeder.SeedAsync(db, ct);
            return;
        }

        if (!await db.Users.AnyAsync(ct))
        {
            var adminEmail = configuration?["Seed:AdminEmail"];
            if (string.IsNullOrWhiteSpace(adminEmail)) adminEmail = "supervisor@kkp-nusantara.id";
            var adminName = configuration?["Seed:AdminFullName"];
            if (string.IsNullOrWhiteSpace(adminName)) adminName = "Administrator Utama KKP";
            var adminPassword = configuration?["Seed:AdminPassword"];
            if (string.IsNullOrWhiteSpace(adminPassword)) adminPassword = "Pajak#2026!";
            var rawUsername = configuration?["Seed:AdminUsername"];
            var adminUsername = UsernameValidation.TryNormalize(rawUsername, out var parsedUname, out _)
                ? parsedUname
                : UsernameValidation.DeriveFromEmail(adminEmail);

            db.Users.Add(new User
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222201"),
                Username = adminUsername,
                Email = adminEmail.Trim(),
                FullName = adminName.Trim(),
                PasswordHash = passwordHasher.Hash(adminPassword),
                OriginType = UserOriginType.InternalFirm,
                SystemRole = SystemRole.FirmSupervisor,
                PreferredLanguage = "id",
                IsActive = true,
                CreatedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync(ct);
        }
    }

    private static async Task SeedPhase1UsersAndCompaniesAsync(
        CoreAccountingDbContext db,
        IPasswordHasher passwordHasher,
        CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;

        var ckp = new Company
        {
            Id = Guid.Parse("11111111-1111-1111-1111-111111111101"),
            Code = "CKP",
            Name = "PT. Citra Kurnia Propertindo",
            NameZh = "奇特拉库尼亚置业有限公司",
            Npwp = "01.234.567.8-508.000",
            IndustryType = IndustryType.PropertyConstruction,
            IsPkp = true,
            TaxRegime = TaxRegime.DominantFinalArt4_2,
            RequireClientReview = true,
            FiscalYearStartMonth = 1,
            OpeningBalanceDate = new DateOnly(2026, 1, 1),
            Address = "Semarang, Jawa Tengah",
            IsActive = true,
            CreatedAt = now
        };

        var sbm = new Company
        {
            Id = Guid.Parse("11111111-1111-1111-1111-111111111102"),
            Code = "SBM",
            Name = "PT. Sinar Baja Manufaktur",
            NameZh = "鑫达钢铁制造有限公司",
            Npwp = "02.889.112.4-609.000",
            IndustryType = IndustryType.Manufacturing,
            IsPkp = true,
            TaxRegime = TaxRegime.GeneralArt17,
            RequireClientReview = true,
            FiscalYearStartMonth = 1,
            OpeningBalanceDate = new DateOnly(2026, 1, 1),
            Address = "Kawasan Industri Cikarang, Jawa Barat",
            IsActive = true,
            CreatedAt = now
        };

        var mjn = new Company
        {
            Id = Guid.Parse("11111111-1111-1111-1111-111111111103"),
            Code = "MJN",
            Name = "CV. Maju Jaya Niaga",
            NameZh = "宏达商贸合伙企业",
            Npwp = "03.445.991.2-504.000",
            IndustryType = IndustryType.Trading,
            IsPkp = false,
            TaxRegime = TaxRegime.UmkmFinalPp55,
            UmkmStartYear = 2025,
            RequireClientReview = false,
            FiscalYearStartMonth = 1,
            OpeningBalanceDate = new DateOnly(2026, 1, 1),
            Address = "Surabaya, Jawa Timur",
            IsActive = true,
            CreatedAt = now
        };

        db.Companies.AddRange(ckp, sbm, mjn);

        foreach (var company in new[] { ckp, sbm, mjn })
        {
            for (var month = 1; month <= 12; month++)
            {
                db.FiscalPeriods.Add(new FiscalPeriod
                {
                    Id = Guid.NewGuid(),
                    CompanyId = company.Id,
                    Year = 2026,
                    Month = month,
                    Status = FiscalPeriodStatus.Open
                });
            }
        }

        var supervisor = new User
        {
            Id = Guid.Parse("22222222-2222-2222-2222-222222222201"),
            Username = "supervisor",
            Email = "supervisor@kkp-nusantara.id",
            FullName = "Budi Santoso, BKP",
            PasswordHash = passwordHasher.Hash("Pajak#2026!"),
            OriginType = UserOriginType.InternalFirm,
            SystemRole = SystemRole.FirmSupervisor,
            PreferredLanguage = "id",
            IsActive = true,
            CreatedAt = now
        };

        var accountant = new User
        {
            Id = Guid.Parse("22222222-2222-2222-2222-222222222202"),
            Username = "akuntan",
            Email = "akuntan@kkp-nusantara.id",
            FullName = "Rina Wijaya, S.Ak",
            PasswordHash = passwordHasher.Hash("Pajak#2026!"),
            OriginType = UserOriginType.InternalFirm,
            SystemRole = SystemRole.FirmStaff,
            PreferredLanguage = "id",
            IsActive = true,
            CreatedAt = now
        };

        var clientAdmin = new User
        {
            Id = Guid.Parse("22222222-2222-2222-2222-222222222203"),
            Username = "admin_ckp",
            Email = "admin@citrakurnia.co.id",
            FullName = "Sari Dewi (Admin PT CKP)",
            PasswordHash = passwordHasher.Hash("Klien#2026!"),
            OriginType = UserOriginType.ExternalClient,
            SystemRole = SystemRole.ClientUser,
            PreferredLanguage = "id",
            IsActive = true,
            CreatedAt = now
        };

        var clientInvestor = new User
        {
            Id = Guid.Parse("22222222-2222-2222-2222-222222222204"),
            Username = "investor_ckp",
            Email = "investor@citrakurnia.co.id",
            FullName = "Chen Wei / 陈伟",
            PasswordHash = passwordHasher.Hash("Klien#2026!"),
            OriginType = UserOriginType.ExternalClient,
            SystemRole = SystemRole.ClientUser,
            PreferredLanguage = "zh",
            IsActive = true,
            CreatedAt = now
        };

        db.Users.AddRange(supervisor, accountant, clientAdmin, clientInvestor);

        db.UserCompanyAccesses.AddRange(
            new UserCompanyAccess { Id = Guid.NewGuid(), UserId = accountant.Id, CompanyId = ckp.Id, CompanyRole = CompanyRole.FirmAccountant, CreatedAt = now },
            new UserCompanyAccess { Id = Guid.NewGuid(), UserId = accountant.Id, CompanyId = sbm.Id, CompanyRole = CompanyRole.FirmAccountant, CreatedAt = now },
            new UserCompanyAccess { Id = Guid.NewGuid(), UserId = clientAdmin.Id, CompanyId = ckp.Id, CompanyRole = CompanyRole.ClientInput, CreatedAt = now },
            new UserCompanyAccess { Id = Guid.NewGuid(), UserId = clientInvestor.Id, CompanyId = ckp.Id, CompanyRole = CompanyRole.ClientViewer, CreatedAt = now }
        );

        db.AuditLogs.AddRange(
            new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = ckp.Id,
                UserId = supervisor.Id,
                ActorName = supervisor.FullName,
                ActorOrigin = UserOriginType.InternalFirm,
                Action = "COMPANY_INITIALIZED",
                EntityName = "Company",
                EntityId = ckp.Id.ToString(),
                Summary = "Inisialisasi entitas PT. Citra Kurnia Propertindo dan 12 periode buku 2026",
                CreatedAt = now
            },
            new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = sbm.Id,
                UserId = supervisor.Id,
                ActorName = supervisor.FullName,
                ActorOrigin = UserOriginType.InternalFirm,
                Action = "COMPANY_INITIALIZED",
                EntityName = "Company",
                EntityId = sbm.Id.ToString(),
                Summary = "Inisialisasi entitas PT. Sinar Baja Manufaktur dan 12 periode buku 2026",
                CreatedAt = now
            },
            new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = mjn.Id,
                UserId = supervisor.Id,
                ActorName = supervisor.FullName,
                ActorOrigin = UserOriginType.InternalFirm,
                Action = "COMPANY_INITIALIZED",
                EntityName = "Company",
                EntityId = mjn.Id.ToString(),
                Summary = "Inisialisasi entitas CV. Maju Jaya Niaga dan 12 periode buku 2026",
                CreatedAt = now
            }
        );

        await db.SaveChangesAsync(ct);
    }
}
