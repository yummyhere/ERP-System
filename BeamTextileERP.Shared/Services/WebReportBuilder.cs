using BeamTextileERP.Domain.Accounting;
using BeamTextileERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Shared.Services;

public sealed record WebReportData(
    string ReportType,
    string SummaryText,
    IReadOnlyList<string> Headers,
    IReadOnlyList<IReadOnlyList<string>> Rows);

public static class WebReportBuilder
{
    public static readonly string[] ReportTypes =
    [
        "Sales Summary",
        "Purchase Summary",
        "Customer Receivables Aging",
        "Supplier Payables Summary",
        "Inventory Valuation",
        "Processing Cost Summary"
    ];

    public static async Task<WebReportData> BuildAsync(BeamDbContext db, string reportType)
    {
        switch (reportType)
        {
            case "Purchase Summary":
            {
                var headers = new[] { "Invoice #", "Date", "Supplier", "Subtotal", "Tax", "Total", "Status" };
                var list = await db.PurchaseInvoices.Include(x => x.Supplier).AsNoTracking()
                    .OrderByDescending(x => x.InvoiceDate).ToListAsync();
                var rows = list.Select(r => (IReadOnlyList<string>)
                [
                    r.InvoiceNumber,
                    r.InvoiceDate.ToString("dd-MMM-yyyy"),
                    r.Supplier.Name,
                    r.Subtotal.ToString("F2"),
                    r.TaxAmount.ToString("F2"),
                    r.TotalAmount.ToString("F2"),
                    r.Status.ToString()
                ]).ToList();
                return new WebReportData(reportType, $"Bills: {list.Count}  |  Total Purchases: PKR {list.Sum(x => x.TotalAmount):N2}", headers, rows);
            }
            case "Customer Receivables Aging":
            {
                var headers = new[] { "Code", "Customer Name", "City", "Opening Balance", "Invoiced", "Outstanding", "Credit Limit" };
                var customers = await db.Customers.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
                var sales = await db.SalesInvoices.AsNoTracking().ToListAsync();
                var byCustomer = sales.GroupBy(x => x.CustomerId)
                    .ToDictionary(g => g.Key, g => g.Sum(x => x.TotalAmount - x.ReceivedAmount));
                decimal grand = 0m;
                var rows = new List<IReadOnlyList<string>>();
                foreach (var c in customers)
                {
                    byCustomer.TryGetValue(c.Id, out var inv);
                    var outstanding = c.OpeningBalance + inv;
                    grand += outstanding;
                    rows.Add([c.Code, c.Name, c.City ?? "-", c.OpeningBalance.ToString("F2"), inv.ToString("F2"), outstanding.ToString("F2"), c.CreditLimit.ToString("F2")]);
                }
                return new WebReportData(reportType, $"Customers: {customers.Count}  |  Total Receivables: PKR {grand:N2}", headers, rows);
            }
            case "Supplier Payables Summary":
            {
                var headers = new[] { "Code", "Supplier Name", "Terms (Days)", "Opening Balance", "Billed", "Payable" };
                var suppliers = await db.Suppliers.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
                var bills = await db.PurchaseInvoices.AsNoTracking().ToListAsync();
                var bySupplier = bills.GroupBy(x => x.SupplierId)
                    .ToDictionary(g => g.Key, g => g.Sum(x => x.TotalAmount - x.PaidAmount));
                decimal grand = 0m;
                var rows = new List<IReadOnlyList<string>>();
                foreach (var s in suppliers)
                {
                    bySupplier.TryGetValue(s.Id, out var billed);
                    var payable = s.OpeningBalance + billed;
                    grand += payable;
                    rows.Add([s.Code, s.Name, s.PaymentTermsDays.ToString(), s.OpeningBalance.ToString("F2"), billed.ToString("F2"), payable.ToString("F2")]);
                }
                return new WebReportData(reportType, $"Suppliers: {suppliers.Count}  |  Total Payables: PKR {grand:N2}", headers, rows);
            }
            case "Inventory Valuation":
            {
                var headers = new[] { "Code", "Fabric Name", "Unit", "Qty In", "Qty Out", "On Hand", "Unit Rate", "Valuation" };
                var items = await db.FabricItems.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
                var movements = await db.InventoryMovements.AsNoTracking().ToListAsync();
                var grouped = movements.GroupBy(x => x.FabricItemId)
                    .ToDictionary(g => g.Key, g => new { In = g.Sum(x => x.QuantityIn), Out = g.Sum(x => x.QuantityOut) });
                decimal totalVal = 0m;
                var rows = new List<IReadOnlyList<string>>();
                foreach (var f in items)
                {
                    grouped.TryGetValue(f.Id, out var m);
                    var qIn = m?.In ?? 0m;
                    var qOut = m?.Out ?? 0m;
                    var onHand = qIn - qOut;
                    var val = onHand * f.PurchaseRate;
                    totalVal += val;
                    rows.Add([f.Code, f.Name, f.BaseUnit, qIn.ToString("F2"), qOut.ToString("F2"), onHand.ToString("F2"), f.PurchaseRate.ToString("F2"), val.ToString("F2")]);
                }
                return new WebReportData(reportType, $"Items: {items.Count}  |  Total Valuation: PKR {totalVal:N2}", headers, rows);
            }
            case "Processing Cost Summary":
            {
                var headers = new[] { "Order #", "Date", "Processor", "Fabric", "Process", "Input Qty", "Output Qty", "Cost", "Status" };
                var orders = await db.ProcessingOrders.Include(x => x.FabricItem).AsNoTracking()
                    .OrderByDescending(x => x.OrderDate).ToListAsync();
                var rows = orders.Select(o => (IReadOnlyList<string>)
                [
                    o.OrderNumber,
                    o.OrderDate.ToString("dd-MMM-yyyy"),
                    o.ProcessorName,
                    o.FabricItem.Name,
                    o.ProcessType,
                    o.InputQuantity.ToString("F2"),
                    o.OutputQuantity.ToString("F2"),
                    o.ProcessingCost.ToString("F2"),
                    o.Status.ToString()
                ]).ToList();
                return new WebReportData(reportType, $"Orders: {orders.Count}  |  Total Processing Cost: PKR {orders.Sum(x => x.ProcessingCost):N2}", headers, rows);
            }
            default:
            {
                var headers = new[] { "Invoice #", "Date", "Customer", "Subtotal", "Tax", "Total", "Status" };
                var list = await db.SalesInvoices.Include(x => x.Customer).AsNoTracking()
                    .OrderByDescending(x => x.InvoiceDate).ToListAsync();
                var rows = list.Select(r => (IReadOnlyList<string>)
                [
                    r.InvoiceNumber,
                    r.InvoiceDate.ToString("dd-MMM-yyyy"),
                    r.Customer.Name,
                    r.Subtotal.ToString("F2"),
                    r.TaxAmount.ToString("F2"),
                    r.TotalAmount.ToString("F2"),
                    r.Status.ToString()
                ]).ToList();
                return new WebReportData("Sales Summary", $"Invoices: {list.Count}  |  Total Sales: PKR {list.Sum(x => x.TotalAmount):N2}", headers, rows);
            }
        }
    }

    public static async Task<(IReadOnlyList<string> Headers, IReadOnlyList<IReadOnlyList<string>> Rows)> BuildGeneralLedgerAsync(BeamDbContext db)
    {
        var headers = new[] { "Date", "Voucher", "Account Code", "Account Name", "Description", "Debit", "Credit" };
        var lines = await db.JournalVoucherLines
            .Include(x => x.Account)
            .Include(x => x.JournalVoucher)
            .AsNoTracking()
            .OrderBy(x => x.JournalVoucher.VoucherDate)
            .ToListAsync();
        var rows = lines.Select(x => (IReadOnlyList<string>)
        [
            x.JournalVoucher.VoucherDate.ToString("dd-MMM-yyyy"),
            x.JournalVoucher.VoucherNumber,
            x.Account.Code,
            x.Account.Name,
            x.Description ?? x.JournalVoucher.Description,
            x.Debit.ToString("F2"),
            x.Credit.ToString("F2")
        ]).ToList();
        return (headers, rows);
    }

    public static async Task<(IReadOnlyList<string> Headers, IReadOnlyList<IReadOnlyList<string>> Rows)> BuildTrialBalanceAsync(BeamDbContext db)
    {
        var headers = new[] { "Code", "Account Name", "Type", "Debit", "Credit", "Balance" };
        var accounts = await db.Accounts.AsNoTracking().OrderBy(x => x.Code).ToListAsync();
        var lines = await db.JournalVoucherLines
            .Include(x => x.JournalVoucher)
            .Where(x => x.JournalVoucher.Status == VoucherStatus.Posted)
            .AsNoTracking()
            .ToListAsync();
        var sums = lines.GroupBy(x => x.AccountId)
            .ToDictionary(g => g.Key, g => new { Debit = g.Sum(x => x.Debit), Credit = g.Sum(x => x.Credit) });

        var rows = accounts.Select(a =>
        {
            sums.TryGetValue(a.Id, out var s);
            var dr = s?.Debit ?? 0m;
            var cr = s?.Credit ?? 0m;
            return (IReadOnlyList<string>)[a.Code, a.Name, a.AccountType.ToString(), dr.ToString("F2"), cr.ToString("F2"), (dr - cr).ToString("F2")];
        }).ToList();
        return (headers, rows);
    }
}
