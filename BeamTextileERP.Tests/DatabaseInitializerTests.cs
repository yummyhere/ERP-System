using BeamTextileERP.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Tests;

public sealed class DatabaseInitializerTests
{
    [Fact]
    public async Task InitializeAsync_FreshDatabase_SeedsAndCreatesAllNewTables()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<BeamDbContext>().UseSqlite(connection).Options;
        await using var db = new BeamDbContext(options);

        await DatabaseInitializer.InitializeAsync(db);

        Assert.True(await db.Roles.AnyAsync());
        Assert.True(await db.Accounts.AnyAsync());
        Assert.True(await db.Users.AnyAsync());
        Assert.True(await db.TaxConfigurations.AnyAsync());
        Assert.True(await db.AppSettings.AnyAsync());

        Assert.Equal(1, await db.SalesInvoices.CountAsync());
        Assert.Equal(1, await db.PurchaseInvoices.CountAsync());
        Assert.Equal(3, await db.InventoryMovements.CountAsync());
        Assert.Equal(0, await db.ProcessingOrders.CountAsync());
        Assert.Equal(0, await db.CashBankTransactions.CountAsync());
        Assert.Equal(0, await db.AuditLogs.CountAsync());
        Assert.Equal(0, await db.BackupRecords.CountAsync());
    }

    [Fact]
    public async Task InitializeAsync_ExistingLegacyDatabase_AddsNewTablesSafely()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<BeamDbContext>().UseSqlite(connection).Options;
        await using var db = new BeamDbContext(options);

        // Simulate legacy database with only original tables
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE "Roles" ("Id" INTEGER PRIMARY KEY AUTOINCREMENT, "Name" TEXT NOT NULL, "Description" TEXT NOT NULL, "CreatedAtUtc" TEXT NOT NULL, "UpdatedAtUtc" TEXT NULL);
            CREATE TABLE "Users" ("Id" INTEGER PRIMARY KEY AUTOINCREMENT, "Username" TEXT NOT NULL, "DisplayName" TEXT NOT NULL, "PasswordHash" TEXT NOT NULL, "RoleId" INTEGER NOT NULL, "IsActive" INTEGER NOT NULL, "CreatedAtUtc" TEXT NOT NULL, "UpdatedAtUtc" TEXT NULL);
            CREATE TABLE "Customers" ("Id" INTEGER PRIMARY KEY AUTOINCREMENT, "Code" TEXT NOT NULL, "Name" TEXT NOT NULL, "CreatedAtUtc" TEXT NOT NULL, "UpdatedAtUtc" TEXT NULL);
            CREATE TABLE "Suppliers" ("Id" INTEGER PRIMARY KEY AUTOINCREMENT, "Code" TEXT NOT NULL, "Name" TEXT NOT NULL, "CreatedAtUtc" TEXT NOT NULL, "UpdatedAtUtc" TEXT NULL);
            CREATE TABLE "FabricItems" ("Id" INTEGER PRIMARY KEY AUTOINCREMENT, "Code" TEXT NOT NULL, "Name" TEXT NOT NULL, "CreatedAtUtc" TEXT NOT NULL, "UpdatedAtUtc" TEXT NULL);
            CREATE TABLE "Accounts" ("Id" INTEGER PRIMARY KEY AUTOINCREMENT, "Code" TEXT NOT NULL, "Name" TEXT NOT NULL, "AccountType" INTEGER NOT NULL, "ParentAccountId" INTEGER NULL, "IsPostingAccount" INTEGER NOT NULL, "IsActive" INTEGER NOT NULL, "CreatedAtUtc" TEXT NOT NULL, "UpdatedAtUtc" TEXT NULL);
            CREATE TABLE "JournalVouchers" ("Id" INTEGER PRIMARY KEY AUTOINCREMENT, "VoucherNumber" TEXT NOT NULL, "VoucherDate" TEXT NOT NULL, "Description" TEXT NOT NULL, "SourceModule" TEXT NULL, "SourceRecordId" INTEGER NULL, "Status" INTEGER NOT NULL, "CreatedAtUtc" TEXT NOT NULL, "UpdatedAtUtc" TEXT NULL);
            CREATE TABLE "JournalVoucherLines" ("Id" INTEGER PRIMARY KEY AUTOINCREMENT, "JournalVoucherId" INTEGER NOT NULL, "AccountId" INTEGER NOT NULL, "Debit" TEXT NOT NULL, "Credit" TEXT NOT NULL, "Description" TEXT NULL, "CreatedAtUtc" TEXT NOT NULL, "UpdatedAtUtc" TEXT NULL);
            """);

        await DatabaseInitializer.InitializeAsync(db);

        Assert.True(await db.TaxConfigurations.AnyAsync());
        Assert.True(await db.AppSettings.AnyAsync());
        Assert.Equal(1, await db.SalesInvoices.CountAsync());
        Assert.Equal(1, await db.PurchaseInvoices.CountAsync());
        Assert.Equal(3, await db.InventoryMovements.CountAsync());
        Assert.Equal(0, await db.ProcessingOrders.CountAsync());
        Assert.Equal(0, await db.CashBankTransactions.CountAsync());
        Assert.Equal(0, await db.AuditLogs.CountAsync());
        Assert.Equal(0, await db.BackupRecords.CountAsync());
    }
}
