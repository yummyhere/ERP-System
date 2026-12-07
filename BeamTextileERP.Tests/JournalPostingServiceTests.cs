using BeamTextileERP.Application.Accounting;
using BeamTextileERP.Domain.Accounting;
using BeamTextileERP.Infrastructure.Accounting;
using BeamTextileERP.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Tests;

public sealed class JournalPostingServiceTests
{
    [Fact]
    public async Task PostAsync_BalancedVoucher_CreatesPostedVoucher()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<BeamDbContext>().UseSqlite(connection).Options;
        await using var db = new BeamDbContext(options);
        await db.Database.EnsureCreatedAsync();

        var debit = new Account { Code = "1001", Name = "Test Debit", AccountType = AccountType.Assets };
        var credit = new Account { Code = "4001", Name = "Test Credit", AccountType = AccountType.Revenue };
        db.Accounts.AddRange(debit, credit);
        await db.SaveChangesAsync();

        var service = new JournalPostingService(db);
        var id = await service.PostAsync(
            "JV-TEST-001",
            DateTime.UtcNow,
            "Balanced test",
            "Test",
            null,
            new[]
            {
                new JournalLineRequest(debit.Id, 250m, 0m),
                new JournalLineRequest(credit.Id, 0m, 250m)
            });

        var voucher = await db.JournalVouchers.Include(x => x.Lines).SingleAsync(x => x.Id == id);
        Assert.Equal(VoucherStatus.Posted, voucher.Status);
        Assert.Equal(250m, voucher.Lines.Sum(x => x.Debit));
        Assert.Equal(250m, voucher.Lines.Sum(x => x.Credit));
    }

    [Fact]
    public async Task PostAsync_UnbalancedVoucher_IsRejected()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<BeamDbContext>().UseSqlite(connection).Options;
        await using var db = new BeamDbContext(options);
        await db.Database.EnsureCreatedAsync();

        var debit = new Account { Code = "1002", Name = "Test Debit", AccountType = AccountType.Assets };
        var credit = new Account { Code = "4002", Name = "Test Credit", AccountType = AccountType.Revenue };
        db.Accounts.AddRange(debit, credit);
        await db.SaveChangesAsync();

        var service = new JournalPostingService(db);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.PostAsync(
            "JV-TEST-002",
            DateTime.UtcNow,
            "Unbalanced test",
            "Test",
            null,
            new[]
            {
                new JournalLineRequest(debit.Id, 100m, 0m),
                new JournalLineRequest(credit.Id, 0m, 90m)
            }));
    }
}
