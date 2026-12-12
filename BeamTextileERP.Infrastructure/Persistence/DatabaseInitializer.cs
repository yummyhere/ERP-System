using BeamTextileERP.Domain.Accounting;
using BeamTextileERP.Domain.Administration;
using BeamTextileERP.Domain.Masters;
using BeamTextileERP.Domain.Operations;
using BeamTextileERP.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

namespace BeamTextileERP.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(BeamDbContext db)
    {
        if (db.Database.IsSqlite())
        {
            await db.Database.EnsureCreatedAsync();
            await EnsureAdditionalTablesAsync(db);
        }
        else
        {
            await EnsureRelationalSchemaAsync(db);
        }

        if (!await db.Roles.AnyAsync())
        {
            db.Roles.AddRange(
                new Role { Name = "ADMIN", Description = "Full application access" },
                new Role { Name = "OPERATIONAL", Description = "Limited operational access" });
            await db.SaveChangesAsync();
        }

        if (!await db.Accounts.AnyAsync())
        {
            db.Accounts.AddRange(
                new Account { Code = "1000", Name = "Assets", AccountType = AccountType.Assets, IsPostingAccount = false },
                new Account { Code = "1100", Name = "Cash in Hand", AccountType = AccountType.Assets },
                new Account { Code = "1200", Name = "Bank Accounts", AccountType = AccountType.Assets },
                new Account { Code = "1300", Name = "Customer Receivables", AccountType = AccountType.Assets },
                new Account { Code = "1400", Name = "Fabric Inventory", AccountType = AccountType.Assets },
                new Account { Code = "2000", Name = "Liabilities", AccountType = AccountType.Liabilities, IsPostingAccount = false },
                new Account { Code = "2100", Name = "Supplier Payables", AccountType = AccountType.Liabilities },
                new Account { Code = "2200", Name = "Output Sales Tax Payable", AccountType = AccountType.Liabilities },
                new Account { Code = "2300", Name = "Input Sales Tax Claimable", AccountType = AccountType.Assets },
                new Account { Code = "3000", Name = "Owner Equity", AccountType = AccountType.Equity },
                new Account { Code = "4000", Name = "Sales Revenue", AccountType = AccountType.Revenue },
                new Account { Code = "4100", Name = "Sales Returns", AccountType = AccountType.Revenue },
                new Account { Code = "5000", Name = "Cost of Goods Sold", AccountType = AccountType.Expenses },
                new Account { Code = "5100", Name = "Purchases", AccountType = AccountType.Expenses },
                new Account { Code = "5200", Name = "Processing Charges", AccountType = AccountType.Expenses },
                new Account { Code = "5300", Name = "Agent Commission Expense", AccountType = AccountType.Expenses });
            await db.SaveChangesAsync();
        }

        if (!await db.Users.AnyAsync())
        {
            var adminRole = await db.Roles.SingleAsync(x => x.Name == "ADMIN");
            db.Users.Add(new User
            {
                Username = "admin",
                DisplayName = "System Administrator",
                PasswordHash = BCrypt.Net.BCrypt.EnhancedHashPassword("Admin@123", workFactor: 12),
                RoleId = adminRole.Id,
                IsActive = true
            });
            await db.SaveChangesAsync();
        }

        if (!await db.TaxConfigurations.AnyAsync())
        {
            var outputTaxAccount = await db.Accounts.FirstOrDefaultAsync(x => x.Code == "2200");
            db.TaxConfigurations.AddRange(
                new TaxConfiguration
                {
                    Code = "GST-18",
                    Name = "Standard Sales Tax (Configurable)",
                    TaxType = "Sales Tax",
                    RatePercent = 18m,
                    AccountId = outputTaxAccount?.Id,
                    EffectiveFrom = DateTime.Today,
                    IsDefault = true,
                    IsActive = true,
                    Notes = "Placeholder rate - verify with tax consultant before production."
                },
                new TaxConfiguration
                {
                    Code = "EXEMPT",
                    Name = "Tax Exempt / Zero Rated",
                    TaxType = "Exempt",
                    RatePercent = 0m,
                    EffectiveFrom = DateTime.Today,
                    IsDefault = false,
                    IsActive = true,
                    Notes = "Zero tax rule."
                });
            await db.SaveChangesAsync();
        }

        if (!await db.AppSettings.AnyAsync())
        {
            db.AppSettings.AddRange(
                new AppSetting { Category = "Company", Key = "CompanyName", Value = "Beam Textile Mills", Description = "Legal company name shown on vouchers and reports" },
                new AppSetting { Category = "Company", Key = "CompanyNtn", Value = "0000000-0", Description = "National Tax Number (NTN)" },
                new AppSetting { Category = "Company", Key = "CompanyStrn", Value = "00-00-0000-000-00", Description = "Sales Tax Registration Number (STRN)" },
                new AppSetting { Category = "Company", Key = "CurrencyCode", Value = "PKR", Description = "Base functional accounting currency" },
                new AppSetting { Category = "Accounting", Key = "FiscalYearStart", Value = "01-Jul", Description = "Fiscal year start day and month" },
                new AppSetting { Category = "Accounting", Key = "AutoPostInvoices", Value = "true", Description = "Automatically post balanced journal vouchers on invoice save" },
                new AppSetting { Category = "Operations", Key = "SalesInvoicePrefix", Value = "SI-", Description = "Prefix for generated sales invoice numbers" },
                new AppSetting { Category = "Operations", Key = "PurchaseInvoicePrefix", Value = "PI-", Description = "Prefix for generated purchase invoice numbers" },
                new AppSetting { Category = "Inventory", Key = "DefaultWarehouse", Value = "Main Warehouse", Description = "Default warehouse for stock movements" });
            await db.SaveChangesAsync();
        }

        await SeedDemoDataAsync(db);
    }

    private static async Task EnsureRelationalSchemaAsync(BeamDbContext db)
    {
        await db.Database.EnsureCreatedAsync();
        try
        {
            _ = await db.Roles.AnyAsync();
        }
        catch
        {
            var creator = db.GetService<IRelationalDatabaseCreator>();
            await creator.CreateTablesAsync();
        }
    }

    private static async Task SeedDemoDataAsync(BeamDbContext db)
    {
        var hasTransactions = await db.SalesInvoices.AnyAsync() || await db.PurchaseInvoices.AnyAsync();
        if (hasTransactions)
            return;

        var customers = new[]
        {
            new Customer { Code = "CUST-001", Name = "Al Noor Textiles", ContactPerson = "Ahmed Raza", Phone = "0300-1112233", Address = "Ferozepur Road", City = "Lahore", CreditLimit = 500000m, CreditDays = 30, OpeningBalance = 75000m, IsActive = true },
            new Customer { Code = "CUST-002", Name = "Silkway Traders", ContactPerson = "Sana Malik", Phone = "0321-4455667", Address = "Saddar", City = "Karachi", CreditLimit = 350000m, CreditDays = 15, OpeningBalance = 42000m, IsActive = true },
            new Customer { Code = "CUST-003", Name = "Modern Fabrics", ContactPerson = "Usman Tariq", Phone = "0333-7788990", Address = "Railway Road", City = "Gujranwala", CreditLimit = 250000m, CreditDays = 30, OpeningBalance = 0m, IsActive = true }
        };

        var suppliers = new[]
        {
            new Supplier { Code = "SUP-001", Name = "National Yarn Mills", ContactPerson = "Bilal Khan", Phone = "042-111-900-900", Address = "Industrial Estate", Ntn = "1234567-8", PaymentTermsDays = 30, OpeningBalance = 95000m, IsActive = true },
            new Supplier { Code = "SUP-002", Name = "Premium Dye Works", ContactPerson = "Hina Shah", Phone = "0322-2223344", Address = "Kot Lakhpat", Ntn = "7654321-2", PaymentTermsDays = 15, OpeningBalance = 35000m, IsActive = true },
            new Supplier { Code = "SUP-003", Name = "Star Fabric Trading", ContactPerson = "Kashif Ali", Phone = "0312-5556677", Address = "Anarkali", PaymentTermsDays = 7, OpeningBalance = 0m, IsActive = true }
        };

        var fabrics = new[]
        {
            new FabricItem { Code = "FAB-001", Name = "Cotton Lawn Plain", Quality = "Premium", Construction = "Plain Weave", BaseUnit = "Meters", PurchaseRate = 280m, SellingRate = 360m, ReorderLevel = 500m, IsActive = true },
            new FabricItem { Code = "FAB-002", Name = "Cotton Twill", Quality = "Standard", Construction = "Twill", BaseUnit = "Meters", PurchaseRate = 350m, SellingRate = 470m, ReorderLevel = 300m, IsActive = true },
            new FabricItem { Code = "FAB-003", Name = "Viscose Jacquard", Quality = "Premium", Construction = "Jacquard", BaseUnit = "Meters", PurchaseRate = 420m, SellingRate = 575m, ReorderLevel = 250m, IsActive = true }
        };

        var customerCodes = new HashSet<string>(await db.Customers.Select(x => x.Code).ToListAsync(), StringComparer.OrdinalIgnoreCase);
        var supplierCodes = new HashSet<string>(await db.Suppliers.Select(x => x.Code).ToListAsync(), StringComparer.OrdinalIgnoreCase);
        var fabricCodes = new HashSet<string>(await db.FabricItems.Select(x => x.Code).ToListAsync(), StringComparer.OrdinalIgnoreCase);

        db.Customers.AddRange(customers.Where(x => !customerCodes.Contains(x.Code)));
        db.Suppliers.AddRange(suppliers.Where(x => !supplierCodes.Contains(x.Code)));
        db.FabricItems.AddRange(fabrics.Where(x => !fabricCodes.Contains(x.Code)));
        await db.SaveChangesAsync();

        var demoCustomer = await db.Customers.FirstOrDefaultAsync(x => x.Code == "CUST-001") ?? await db.Customers.FirstAsync();
        var demoSupplier = await db.Suppliers.FirstOrDefaultAsync(x => x.Code == "SUP-001") ?? await db.Suppliers.FirstAsync();
        var demoFabrics = await db.FabricItems.Where(x => x.Code.StartsWith("FAB-")).OrderBy(x => x.Code).ToListAsync();
        if (demoFabrics.Count == 0)
            return;
        if (demoFabrics.Count < 3)
            demoFabrics.AddRange(await db.FabricItems.Where(x => !demoFabrics.Contains(x)).OrderBy(x => x.Name).Take(3 - demoFabrics.Count).ToListAsync());

        var today = DateTime.Today;

        db.InventoryMovements.AddRange(
            new InventoryMovement { MovementDate = today.AddDays(-25), FabricItemId = demoFabrics[0].Id, MovementType = InventoryMovementType.Opening, ReferenceNumber = "OPEN-FAB-001", Warehouse = "Main Warehouse", QuantityIn = 1200m, QuantityOut = 0m, UnitCost = demoFabrics[0].PurchaseRate, TotalCost = 1200m * demoFabrics[0].PurchaseRate, Remarks = "Demo opening stock" },
            new InventoryMovement { MovementDate = today.AddDays(-20), FabricItemId = demoFabrics[1].Id, MovementType = InventoryMovementType.Opening, ReferenceNumber = "OPEN-FAB-002", Warehouse = "Main Warehouse", QuantityIn = 800m, QuantityOut = 0m, UnitCost = demoFabrics[1].PurchaseRate, TotalCost = 800m * demoFabrics[1].PurchaseRate, Remarks = "Demo opening stock" },
            new InventoryMovement { MovementDate = today.AddDays(-10), FabricItemId = demoFabrics[2].Id, MovementType = InventoryMovementType.Opening, ReferenceNumber = "OPEN-FAB-003", Warehouse = "Main Warehouse", QuantityIn = 500m, QuantityOut = 0m, UnitCost = demoFabrics[2].PurchaseRate, TotalCost = 500m * demoFabrics[2].PurchaseRate, Remarks = "Demo opening stock" });

        var purchase = new PurchaseInvoice
        {
            InvoiceNumber = "PI-DEMO-001",
            InvoiceDate = today.AddDays(-12),
            DueDate = today.AddDays(18),
            SupplierId = demoSupplier.Id,
            Subtotal = 280000m,
            TaxRate = 18m,
            TaxAmount = 50400m,
            TotalAmount = 330400m,
            PaidAmount = 100000m,
            Status = DocumentStatus.Posted,
            Notes = "Demo purchase invoice"
        };
        purchase.Lines.Add(new PurchaseInvoiceLine { FabricItemId = demoFabrics[0].Id, Quantity = 1000m, UnitCost = demoFabrics[0].PurchaseRate, LineTotal = 1000m * demoFabrics[0].PurchaseRate });

        var sale = new SalesInvoice
        {
            InvoiceNumber = "SI-DEMO-001",
            InvoiceDate = today.AddDays(-7),
            DueDate = today.AddDays(23),
            CustomerId = demoCustomer.Id,
            Subtotal = 180000m,
            TaxRate = 18m,
            TaxAmount = 32400m,
            TotalAmount = 212400m,
            ReceivedAmount = 50000m,
            Status = DocumentStatus.Posted,
            Notes = "Demo sales invoice"
        };
        sale.Lines.Add(new SalesInvoiceLine { FabricItemId = demoFabrics[0].Id, Quantity = 500m, UnitPrice = demoFabrics[0].SellingRate, LineTotal = 500m * demoFabrics[0].SellingRate });

        db.PurchaseInvoices.Add(purchase);
        db.SalesInvoices.Add(sale);
        await db.SaveChangesAsync();
    }

    private static async Task EnsureAdditionalTablesAsync(BeamDbContext db)
    {
        await EnsureLegacyMasterColumnsAsync(db);

        var statements = new[]
        {
            """
            CREATE TABLE IF NOT EXISTS "SalesInvoices" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_SalesInvoices" PRIMARY KEY AUTOINCREMENT,
                "InvoiceNumber" TEXT NOT NULL,
                "InvoiceDate" TEXT NOT NULL,
                "DueDate" TEXT NOT NULL,
                "CustomerId" INTEGER NOT NULL,
                "Subtotal" TEXT NOT NULL,
                "TaxRate" TEXT NOT NULL,
                "TaxAmount" TEXT NOT NULL,
                "TotalAmount" TEXT NOT NULL,
                "ReceivedAmount" TEXT NOT NULL,
                "Status" INTEGER NOT NULL,
                "Notes" TEXT NULL,
                "CreatedAtUtc" TEXT NOT NULL,
                "UpdatedAtUtc" TEXT NULL,
                CONSTRAINT "FK_SalesInvoices_Customers_CustomerId" FOREIGN KEY ("CustomerId") REFERENCES "Customers" ("Id") ON DELETE RESTRICT
            );
            """,
            """CREATE UNIQUE INDEX IF NOT EXISTS "IX_SalesInvoices_InvoiceNumber" ON "SalesInvoices" ("InvoiceNumber");""",
            """
            CREATE TABLE IF NOT EXISTS "SalesInvoiceLines" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_SalesInvoiceLines" PRIMARY KEY AUTOINCREMENT,
                "SalesInvoiceId" INTEGER NOT NULL,
                "FabricItemId" INTEGER NOT NULL,
                "Quantity" TEXT NOT NULL,
                "UnitPrice" TEXT NOT NULL,
                "LineTotal" TEXT NOT NULL,
                "Description" TEXT NULL,
                "CreatedAtUtc" TEXT NOT NULL,
                "UpdatedAtUtc" TEXT NULL,
                CONSTRAINT "FK_SalesInvoiceLines_SalesInvoices_SalesInvoiceId" FOREIGN KEY ("SalesInvoiceId") REFERENCES "SalesInvoices" ("Id") ON DELETE CASCADE,
                CONSTRAINT "FK_SalesInvoiceLines_FabricItems_FabricItemId" FOREIGN KEY ("FabricItemId") REFERENCES "FabricItems" ("Id") ON DELETE RESTRICT
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "PurchaseInvoices" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_PurchaseInvoices" PRIMARY KEY AUTOINCREMENT,
                "InvoiceNumber" TEXT NOT NULL,
                "InvoiceDate" TEXT NOT NULL,
                "DueDate" TEXT NOT NULL,
                "SupplierId" INTEGER NOT NULL,
                "Subtotal" TEXT NOT NULL,
                "TaxRate" TEXT NOT NULL,
                "TaxAmount" TEXT NOT NULL,
                "TotalAmount" TEXT NOT NULL,
                "PaidAmount" TEXT NOT NULL,
                "Status" INTEGER NOT NULL,
                "Notes" TEXT NULL,
                "CreatedAtUtc" TEXT NOT NULL,
                "UpdatedAtUtc" TEXT NULL,
                CONSTRAINT "FK_PurchaseInvoices_Suppliers_SupplierId" FOREIGN KEY ("SupplierId") REFERENCES "Suppliers" ("Id") ON DELETE RESTRICT
            );
            """,
            """CREATE UNIQUE INDEX IF NOT EXISTS "IX_PurchaseInvoices_InvoiceNumber" ON "PurchaseInvoices" ("InvoiceNumber");""",
            """
            CREATE TABLE IF NOT EXISTS "PurchaseInvoiceLines" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_PurchaseInvoiceLines" PRIMARY KEY AUTOINCREMENT,
                "PurchaseInvoiceId" INTEGER NOT NULL,
                "FabricItemId" INTEGER NOT NULL,
                "Quantity" TEXT NOT NULL,
                "UnitCost" TEXT NOT NULL,
                "LineTotal" TEXT NOT NULL,
                "Description" TEXT NULL,
                "CreatedAtUtc" TEXT NOT NULL,
                "UpdatedAtUtc" TEXT NULL,
                CONSTRAINT "FK_PurchaseInvoiceLines_PurchaseInvoices_PurchaseInvoiceId" FOREIGN KEY ("PurchaseInvoiceId") REFERENCES "PurchaseInvoices" ("Id") ON DELETE CASCADE,
                CONSTRAINT "FK_PurchaseInvoiceLines_FabricItems_FabricItemId" FOREIGN KEY ("FabricItemId") REFERENCES "FabricItems" ("Id") ON DELETE RESTRICT
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "InventoryMovements" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_InventoryMovements" PRIMARY KEY AUTOINCREMENT,
                "MovementDate" TEXT NOT NULL,
                "FabricItemId" INTEGER NOT NULL,
                "MovementType" INTEGER NOT NULL,
                "ReferenceNumber" TEXT NOT NULL,
                "Warehouse" TEXT NOT NULL,
                "QuantityIn" TEXT NOT NULL,
                "QuantityOut" TEXT NOT NULL,
                "UnitCost" TEXT NOT NULL,
                "TotalCost" TEXT NOT NULL,
                "Remarks" TEXT NULL,
                "CreatedAtUtc" TEXT NOT NULL,
                "UpdatedAtUtc" TEXT NULL,
                CONSTRAINT "FK_InventoryMovements_FabricItems_FabricItemId" FOREIGN KEY ("FabricItemId") REFERENCES "FabricItems" ("Id") ON DELETE RESTRICT
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "ProcessingOrders" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ProcessingOrders" PRIMARY KEY AUTOINCREMENT,
                "OrderNumber" TEXT NOT NULL,
                "OrderDate" TEXT NOT NULL,
                "ProcessorName" TEXT NOT NULL,
                "FabricItemId" INTEGER NOT NULL,
                "ProcessType" TEXT NOT NULL,
                "InputQuantity" TEXT NOT NULL,
                "OutputQuantity" TEXT NOT NULL,
                "WastageQuantity" TEXT NOT NULL,
                "ProcessingRate" TEXT NOT NULL,
                "ProcessingCost" TEXT NOT NULL,
                "Status" INTEGER NOT NULL,
                "Remarks" TEXT NULL,
                "CreatedAtUtc" TEXT NOT NULL,
                "UpdatedAtUtc" TEXT NULL,
                CONSTRAINT "FK_ProcessingOrders_FabricItems_FabricItemId" FOREIGN KEY ("FabricItemId") REFERENCES "FabricItems" ("Id") ON DELETE RESTRICT
            );
            """,
            """CREATE UNIQUE INDEX IF NOT EXISTS "IX_ProcessingOrders_OrderNumber" ON "ProcessingOrders" ("OrderNumber");""",
            """
            CREATE TABLE IF NOT EXISTS "CashBankTransactions" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_CashBankTransactions" PRIMARY KEY AUTOINCREMENT,
                "VoucherNumber" TEXT NOT NULL,
                "TransactionDate" TEXT NOT NULL,
                "TransactionType" INTEGER NOT NULL,
                "AccountId" INTEGER NOT NULL,
                "OffsetAccountId" INTEGER NOT NULL,
                "PartyName" TEXT NOT NULL,
                "PaymentMethod" TEXT NOT NULL,
                "ReferenceNumber" TEXT NULL,
                "Amount" TEXT NOT NULL,
                "Narration" TEXT NOT NULL,
                "CreatedAtUtc" TEXT NOT NULL,
                "UpdatedAtUtc" TEXT NULL,
                CONSTRAINT "FK_CashBankTransactions_Accounts_AccountId" FOREIGN KEY ("AccountId") REFERENCES "Accounts" ("Id") ON DELETE RESTRICT,
                CONSTRAINT "FK_CashBankTransactions_Accounts_OffsetAccountId" FOREIGN KEY ("OffsetAccountId") REFERENCES "Accounts" ("Id") ON DELETE RESTRICT
            );
            """,
            """CREATE UNIQUE INDEX IF NOT EXISTS "IX_CashBankTransactions_VoucherNumber" ON "CashBankTransactions" ("VoucherNumber");""",
            """
            CREATE TABLE IF NOT EXISTS "TaxConfigurations" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_TaxConfigurations" PRIMARY KEY AUTOINCREMENT,
                "Code" TEXT NOT NULL,
                "Name" TEXT NOT NULL,
                "TaxType" TEXT NOT NULL,
                "RatePercent" TEXT NOT NULL,
                "AccountId" INTEGER NULL,
                "EffectiveFrom" TEXT NOT NULL,
                "IsDefault" INTEGER NOT NULL,
                "IsActive" INTEGER NOT NULL,
                "Notes" TEXT NULL,
                "CreatedAtUtc" TEXT NOT NULL,
                "UpdatedAtUtc" TEXT NULL,
                CONSTRAINT "FK_TaxConfigurations_Accounts_AccountId" FOREIGN KEY ("AccountId") REFERENCES "Accounts" ("Id") ON DELETE RESTRICT
            );
            """,
            """CREATE UNIQUE INDEX IF NOT EXISTS "IX_TaxConfigurations_Code" ON "TaxConfigurations" ("Code");""",
            """
            CREATE TABLE IF NOT EXISTS "AuditLogs" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_AuditLogs" PRIMARY KEY AUTOINCREMENT,
                "TimestampUtc" TEXT NOT NULL,
                "Username" TEXT NOT NULL,
                "Action" TEXT NOT NULL,
                "Module" TEXT NOT NULL,
                "Reference" TEXT NOT NULL,
                "Details" TEXT NOT NULL,
                "CreatedAtUtc" TEXT NOT NULL,
                "UpdatedAtUtc" TEXT NULL
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "AppSettings" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_AppSettings" PRIMARY KEY AUTOINCREMENT,
                "Category" TEXT NOT NULL,
                "Key" TEXT NOT NULL,
                "Value" TEXT NOT NULL,
                "Description" TEXT NOT NULL,
                "CreatedAtUtc" TEXT NOT NULL,
                "UpdatedAtUtc" TEXT NULL
            );
            """,
            """CREATE UNIQUE INDEX IF NOT EXISTS "IX_AppSettings_Key" ON "AppSettings" ("Key");""",
            """
            CREATE TABLE IF NOT EXISTS "BackupRecords" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_BackupRecords" PRIMARY KEY AUTOINCREMENT,
                "BackupDateUtc" TEXT NOT NULL,
                "FileName" TEXT NOT NULL,
                "FilePath" TEXT NOT NULL,
                "FileSizeBytes" INTEGER NOT NULL,
                "CreatedBy" TEXT NOT NULL,
                "Notes" TEXT NULL,
                "CreatedAtUtc" TEXT NOT NULL,
                "UpdatedAtUtc" TEXT NULL
            );
            """
        };

        foreach (var sql in statements)
        {
            await db.Database.ExecuteSqlRawAsync(sql);
        }
    }

    private static async Task EnsureLegacyMasterColumnsAsync(BeamDbContext db)
    {
        await EnsureColumnAsync(db, "Customers", "ContactPerson", "TEXT NULL");
        await EnsureColumnAsync(db, "Customers", "Phone", "TEXT NULL");
        await EnsureColumnAsync(db, "Customers", "Address", "TEXT NULL");
        await EnsureColumnAsync(db, "Customers", "City", "TEXT NULL");
        await EnsureColumnAsync(db, "Customers", "Ntn", "TEXT NULL");
        await EnsureColumnAsync(db, "Customers", "Strn", "TEXT NULL");
        await EnsureColumnAsync(db, "Customers", "CreditLimit", "TEXT NOT NULL DEFAULT '0'");
        await EnsureColumnAsync(db, "Customers", "CreditDays", "INTEGER NOT NULL DEFAULT 0");
        await EnsureColumnAsync(db, "Customers", "OpeningBalance", "TEXT NOT NULL DEFAULT '0'");
        await EnsureColumnAsync(db, "Customers", "IsActive", "INTEGER NOT NULL DEFAULT 1");

        await EnsureColumnAsync(db, "Suppliers", "ContactPerson", "TEXT NULL");
        await EnsureColumnAsync(db, "Suppliers", "Phone", "TEXT NULL");
        await EnsureColumnAsync(db, "Suppliers", "Address", "TEXT NULL");
        await EnsureColumnAsync(db, "Suppliers", "Ntn", "TEXT NULL");
        await EnsureColumnAsync(db, "Suppliers", "Strn", "TEXT NULL");
        await EnsureColumnAsync(db, "Suppliers", "OpeningBalance", "TEXT NOT NULL DEFAULT '0'");
        await EnsureColumnAsync(db, "Suppliers", "PaymentTermsDays", "INTEGER NOT NULL DEFAULT 0");
        await EnsureColumnAsync(db, "Suppliers", "IsActive", "INTEGER NOT NULL DEFAULT 1");

        await EnsureColumnAsync(db, "FabricItems", "Quality", "TEXT NULL");
        await EnsureColumnAsync(db, "FabricItems", "Construction", "TEXT NULL");
        await EnsureColumnAsync(db, "FabricItems", "DesignReference", "TEXT NULL");
        await EnsureColumnAsync(db, "FabricItems", "LotNumber", "TEXT NULL");
        await EnsureColumnAsync(db, "FabricItems", "BaseUnit", "TEXT NOT NULL DEFAULT 'Yards'");
        await EnsureColumnAsync(db, "FabricItems", "PurchaseRate", "TEXT NOT NULL DEFAULT '0'");
        await EnsureColumnAsync(db, "FabricItems", "SellingRate", "TEXT NOT NULL DEFAULT '0'");
        await EnsureColumnAsync(db, "FabricItems", "ReorderLevel", "TEXT NOT NULL DEFAULT '0'");
        await EnsureColumnAsync(db, "FabricItems", "IsActive", "INTEGER NOT NULL DEFAULT 1");
    }

    private static async Task EnsureColumnAsync(BeamDbContext db, string tableName, string columnName, string columnDefinition)
    {
        await using var command = db.Database.GetDbConnection().CreateCommand();
        if (command.Connection?.State != System.Data.ConnectionState.Open)
            await command.Connection!.OpenAsync();

        command.CommandText = $"PRAGMA table_info([{tableName}]);";
        await using var reader = await command.ExecuteReaderAsync();
        var exists = false;
        while (await reader.ReadAsync())
        {
            if (string.Equals(reader.GetString(1), columnName, StringComparison.OrdinalIgnoreCase))
            {
                exists = true;
                break;
            }
        }
        await reader.DisposeAsync();

        if (!exists)
        {
            command.CommandText = $"ALTER TABLE [{tableName}] ADD COLUMN [{columnName}] {columnDefinition};";
            await command.ExecuteNonQueryAsync();
        }
    }
}
