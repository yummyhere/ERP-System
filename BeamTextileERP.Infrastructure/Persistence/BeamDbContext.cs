using BeamTextileERP.Domain.Accounting;
using BeamTextileERP.Domain.Administration;
using BeamTextileERP.Domain.Masters;
using BeamTextileERP.Domain.Operations;
using BeamTextileERP.Domain.Security;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Infrastructure.Persistence;

public sealed class BeamDbContext : DbContext, IDataProtectionKeyContext
{
    public BeamDbContext(DbContextOptions<BeamDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<FabricItem> FabricItems => Set<FabricItem>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<JournalVoucher> JournalVouchers => Set<JournalVoucher>();
    public DbSet<JournalVoucherLine> JournalVoucherLines => Set<JournalVoucherLine>();
    public DbSet<SalesInvoice> SalesInvoices => Set<SalesInvoice>();
    public DbSet<SalesInvoiceLine> SalesInvoiceLines => Set<SalesInvoiceLine>();
    public DbSet<PurchaseInvoice> PurchaseInvoices => Set<PurchaseInvoice>();
    public DbSet<PurchaseInvoiceLine> PurchaseInvoiceLines => Set<PurchaseInvoiceLine>();
    public DbSet<InventoryMovement> InventoryMovements => Set<InventoryMovement>();
    public DbSet<ProcessingOrder> ProcessingOrders => Set<ProcessingOrder>();
    public DbSet<CashBankTransaction> CashBankTransactions => Set<CashBankTransaction>();
    public DbSet<TaxConfiguration> TaxConfigurations => Set<TaxConfiguration>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<AppSetting> AppSettings => Set<AppSetting>();
    public DbSet<BackupRecord> BackupRecords => Set<BackupRecord>();
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Role>().HasIndex(x => x.Name).IsUnique();
        modelBuilder.Entity<User>().HasIndex(x => x.Username).IsUnique();
        modelBuilder.Entity<Customer>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<Supplier>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<FabricItem>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<Account>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<JournalVoucher>().HasIndex(x => x.VoucherNumber).IsUnique();
        modelBuilder.Entity<SalesInvoice>().HasIndex(x => x.InvoiceNumber).IsUnique();
        modelBuilder.Entity<PurchaseInvoice>().HasIndex(x => x.InvoiceNumber).IsUnique();
        modelBuilder.Entity<ProcessingOrder>().HasIndex(x => x.OrderNumber).IsUnique();
        modelBuilder.Entity<CashBankTransaction>().HasIndex(x => x.VoucherNumber).IsUnique();
        modelBuilder.Entity<TaxConfiguration>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<AppSetting>().HasIndex(x => x.Key).IsUnique();

        modelBuilder.Entity<User>().HasOne(x => x.Role).WithMany(x => x.Users).HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Account>().HasOne(x => x.ParentAccount).WithMany().HasForeignKey(x => x.ParentAccountId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<JournalVoucherLine>().HasOne(x => x.JournalVoucher).WithMany(x => x.Lines).HasForeignKey(x => x.JournalVoucherId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<JournalVoucherLine>().HasOne(x => x.Account).WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<SalesInvoice>().HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<SalesInvoiceLine>().HasOne(x => x.SalesInvoice).WithMany(x => x.Lines).HasForeignKey(x => x.SalesInvoiceId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<SalesInvoiceLine>().HasOne(x => x.FabricItem).WithMany().HasForeignKey(x => x.FabricItemId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<PurchaseInvoice>().HasOne(x => x.Supplier).WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<PurchaseInvoiceLine>().HasOne(x => x.PurchaseInvoice).WithMany(x => x.Lines).HasForeignKey(x => x.PurchaseInvoiceId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<PurchaseInvoiceLine>().HasOne(x => x.FabricItem).WithMany().HasForeignKey(x => x.FabricItemId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<InventoryMovement>().HasOne(x => x.FabricItem).WithMany().HasForeignKey(x => x.FabricItemId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ProcessingOrder>().HasOne(x => x.FabricItem).WithMany().HasForeignKey(x => x.FabricItemId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<CashBankTransaction>().HasOne(x => x.Account).WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<CashBankTransaction>().HasOne(x => x.OffsetAccount).WithMany().HasForeignKey(x => x.OffsetAccountId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<TaxConfiguration>().HasOne(x => x.Account).WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);

        foreach (var property in modelBuilder.Model.GetEntityTypes()
                     .SelectMany(entity => entity.GetProperties())
                     .Where(property => property.ClrType == typeof(decimal)))
        {
            property.SetPrecision(18);
            property.SetScale(4);
        }
    }
}
