using CoreAccounting.Domain.Entities;
using CoreAccounting.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CoreAccounting.Infrastructure.Persistence.Seeders;

public static class Phase4SampleDataSeeder
{
    private static readonly Guid SbmId = Guid.Parse("11111111-1111-1111-1111-111111111102");
    private static readonly Guid AccntId = Guid.Parse("22222222-2222-2222-2222-222222222202");

    public static async Task SeedAsync(CoreAccountingDbContext db, CancellationToken ct = default)
    {
        if (await db.InventoryClosings.AnyAsync(ct)) return;

        var sbmAcc = await db.Accounts.Where(a => a.CompanyId == SbmId).ToDictionaryAsync(a => a.Code, a => a.Id, ct);
        if (!sbmAcc.ContainsKey("114-1") || !sbmAcc.ContainsKey("510")) return;

        var now = DateTimeOffset.UtcNow;
        var jan31 = new DateOnly(2026, 1, 31);

        var e1Id = Guid.NewGuid();
        var e2Id = Guid.NewGuid();
        var eInvId = Guid.NewGuid();

        db.JournalEntries.AddRange(
            new JournalEntry
            {
                Id = e1Id,
                CompanyId = SbmId,
                JournalNumber = "JV-202601-0001",
                EntryDate = jan31,
                Year = 2026,
                Month = 1,
                ReferenceNo = "SBM-SALES-JAN26",
                SourceType = JournalSourceType.GeneralJournal,
                Status = JournalStatus.Posted,
                Description = "Penjualan Baja Konstruksi Januari 2026",
                TotalDebit = 1_450_000_000m,
                TotalCredit = 1_450_000_000m,
                CreatedByUserId = AccntId,
                CreatedByName = "Rina Wijaya, S.Ak",
                CreatedByOrigin = UserOriginType.InternalFirm,
                ReviewedByUserId = AccntId,
                ReviewedByName = "Rina Wijaya, S.Ak",
                ReviewedAt = now,
                CreatedAt = now,
                UpdatedAt = now,
                Lines =
                [
                    new JournalLine { Id = Guid.NewGuid(), CompanyId = SbmId, JournalEntryId = e1Id, LineNo = 1, AccountId = sbmAcc["112"], Description = "Penerimaan Bank Penjualan Baja", Debit = 1_450_000_000m, Credit = 0m },
                    new JournalLine { Id = Guid.NewGuid(), CompanyId = SbmId, JournalEntryId = e1Id, LineNo = 2, AccountId = sbmAcc["410"], Description = "Pendapatan Penjualan Produk Baja", Debit = 0m, Credit = 1_450_000_000m }
                ]
            },
            new JournalEntry
            {
                Id = e2Id,
                CompanyId = SbmId,
                JournalNumber = "JV-202601-0002",
                EntryDate = jan31,
                Year = 2026,
                Month = 1,
                ReferenceNo = "SBM-PROD-JAN26",
                SourceType = JournalSourceType.GeneralJournal,
                Status = JournalStatus.Posted,
                Description = "Pembelian Bahan Baku, BTKL, BOP Listrik, & Gaji Kantor Jan 2026",
                TotalDebit = 765_000_000m,
                TotalCredit = 765_000_000m,
                CreatedByUserId = AccntId,
                CreatedByName = "Rina Wijaya, S.Ak",
                CreatedByOrigin = UserOriginType.InternalFirm,
                ReviewedByUserId = AccntId,
                ReviewedByName = "Rina Wijaya, S.Ak",
                ReviewedAt = now,
                CreatedAt = now,
                UpdatedAt = now,
                Lines =
                [
                    new JournalLine { Id = Guid.NewGuid(), CompanyId = SbmId, JournalEntryId = e2Id, LineNo = 1, AccountId = sbmAcc["510"], Description = "Pemakaian Bahan Baku Tambahan", Debit = 420_000_000m, Credit = 0m },
                    new JournalLine { Id = Guid.NewGuid(), CompanyId = SbmId, JournalEntryId = e2Id, LineNo = 2, AccountId = sbmAcc["520"], Description = "Upah Tenaga Kerja Langsung Pabrik", Debit = 185_000_000m, Credit = 0m },
                    new JournalLine { Id = Guid.NewGuid(), CompanyId = SbmId, JournalEntryId = e2Id, LineNo = 3, AccountId = sbmAcc["531"], Description = "BOP Listrik & Energi Pabrik", Debit = 65_000_000m, Credit = 0m },
                    new JournalLine { Id = Guid.NewGuid(), CompanyId = SbmId, JournalEntryId = e2Id, LineNo = 4, AccountId = sbmAcc["610"], Description = "Beban Gaji Staf Kantor", Debit = 95_000_000m, Credit = 0m },
                    new JournalLine { Id = Guid.NewGuid(), CompanyId = SbmId, JournalEntryId = e2Id, LineNo = 5, AccountId = sbmAcc["112"], Description = "Pembayaran via Bank Operasional", Debit = 0m, Credit = 765_000_000m }
                ]
            },
            new JournalEntry
            {
                Id = eInvId,
                CompanyId = SbmId,
                JournalNumber = "INV-202601-0001",
                EntryDate = jan31,
                Year = 2026,
                Month = 1,
                ReferenceNo = "OPNAME-2026-01",
                SourceType = JournalSourceType.InventoryClosing,
                Status = JournalStatus.Posted,
                Description = "Penyesuaian Persediaan Akhir Bahan Baku Januari 2026 (Stock Opname)",
                TotalDebit = 70_000_000m,
                TotalCredit = 70_000_000m,
                CreatedByUserId = AccntId,
                CreatedByName = "Rina Wijaya, S.Ak",
                CreatedByOrigin = UserOriginType.InternalFirm,
                ReviewedByUserId = AccntId,
                ReviewedByName = "Rina Wijaya, S.Ak",
                ReviewedAt = now,
                CreatedAt = now,
                UpdatedAt = now,
                Lines =
                [
                    new JournalLine { Id = Guid.NewGuid(), CompanyId = SbmId, JournalEntryId = eInvId, LineNo = 1, AccountId = sbmAcc["510"], Description = "Pemakaian Bahan Baku (Selisih Stock Opname)", Debit = 70_000_000m, Credit = 0m },
                    new JournalLine { Id = Guid.NewGuid(), CompanyId = SbmId, JournalEntryId = eInvId, LineNo = 2, AccountId = sbmAcc["114-1"], Description = "Penyesuaian Persediaan Bahan Baku Akhir", Debit = 0m, Credit = 70_000_000m }
                ]
            });

        db.InventoryClosings.Add(new InventoryClosing
        {
            Id = Guid.NewGuid(),
            CompanyId = SbmId,
            Year = 2026,
            Month = 1,
            ClosingDate = jan31,
            InventoryAccountId = sbmAcc["114-1"],
            CogsAccountId = sbmAcc["510"],
            OpeningBookValue = 950_000_000m,
            EndingStockValue = 880_000_000m,
            AdjustmentAmount = -70_000_000m,
            Notes = "Stock opname gudang bahan baku baja akhir Januari 2026",
            JournalEntryId = eInvId,
            CreatedByUserId = AccntId,
            CreatedByName = "Rina Wijaya, S.Ak",
            CreatedAt = now
        });

        await db.SaveChangesAsync(ct);
    }
}
