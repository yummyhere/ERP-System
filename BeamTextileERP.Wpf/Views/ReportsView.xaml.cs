using System.Data;
using System.Windows;
using System.Windows.Controls;
using BeamTextileERP.Domain.Accounting;
using BeamTextileERP.Infrastructure.Persistence;
using BeamTextileERP.Wpf.Helpers;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Wpf;

public partial class ReportsView : UserControl
{
    private readonly BeamDbContext _db;
    private DataTable _table = new();

    public ReportsView(BeamDbContext db)
    {
        InitializeComponent();
        _db = db;
        ReportTypeBox.ItemsSource = new[]
        {
            "Sales Summary",
            "Purchase Summary",
            "Customer Receivables Aging",
            "Supplier Payables Summary",
            "Inventory Valuation",
            "Profit & Loss Statement",
            "Processing Cost Summary"
        };
        ReportTypeBox.SelectedIndex = 0;
        FromDatePicker.SelectedDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        ToDatePicker.SelectedDate = DateTime.Today;
        Loaded += async (_, _) => await GenerateAsync();
    }

    private async Task GenerateAsync()
    {
        var reportName = ReportTypeBox.SelectedItem?.ToString() ?? "Sales Summary";
        var from = (FromDatePicker.SelectedDate ?? DateTime.MinValue).Date;
        var to = (ToDatePicker.SelectedDate ?? DateTime.MaxValue).Date.AddDays(1).AddTicks(-1);

        var dt = new DataTable();
        string summary;

        switch (reportName)
        {
            case "Sales Summary":
            {
                dt.Columns.Add("Invoice #");
                dt.Columns.Add("Date");
                dt.Columns.Add("Customer");
                dt.Columns.Add("Subtotal");
                dt.Columns.Add("Tax");
                dt.Columns.Add("Total");
                dt.Columns.Add("Status");

                var rows = await _db.SalesInvoices.Include(x => x.Customer)
                    .Where(x => x.InvoiceDate >= from && x.InvoiceDate <= to)
                    .OrderByDescending(x => x.InvoiceDate)
                    .ToListAsync();
                foreach (var r in rows)
                    dt.Rows.Add(r.InvoiceNumber, r.InvoiceDate.ToString("dd-MMM-yyyy"), r.Customer.Name,
                        r.Subtotal.ToString("N2"), r.TaxAmount.ToString("N2"), r.TotalAmount.ToString("N2"), r.Status.ToString());
                summary = $"Invoices: {rows.Count}  |  Total Sales: PKR {rows.Sum(x => x.TotalAmount):N2}";
                break;
            }
            case "Purchase Summary":
            {
                dt.Columns.Add("Invoice #");
                dt.Columns.Add("Date");
                dt.Columns.Add("Supplier");
                dt.Columns.Add("Subtotal");
                dt.Columns.Add("Tax");
                dt.Columns.Add("Total");
                dt.Columns.Add("Status");

                var rows = await _db.PurchaseInvoices.Include(x => x.Supplier)
                    .Where(x => x.InvoiceDate >= from && x.InvoiceDate <= to)
                    .OrderByDescending(x => x.InvoiceDate)
                    .ToListAsync();
                foreach (var r in rows)
                    dt.Rows.Add(r.InvoiceNumber, r.InvoiceDate.ToString("dd-MMM-yyyy"), r.Supplier.Name,
                        r.Subtotal.ToString("N2"), r.TaxAmount.ToString("N2"), r.TotalAmount.ToString("N2"), r.Status.ToString());
                summary = $"Bills: {rows.Count}  |  Total Purchases: PKR {rows.Sum(x => x.TotalAmount):N2}";
                break;
            }
            case "Customer Receivables Aging":
            {
                dt.Columns.Add("Code");
                dt.Columns.Add("Customer Name");
                dt.Columns.Add("City");
                dt.Columns.Add("Opening Balance");
                dt.Columns.Add("Invoiced");
                dt.Columns.Add("Outstanding");
                dt.Columns.Add("Credit Limit");

                var customers = await _db.Customers.OrderBy(x => x.Name).ToListAsync();
                var sales = await _db.SalesInvoices.ToListAsync();
                var salesByCustomer = sales
                    .GroupBy(x => x.CustomerId)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Sum(x => x.TotalAmount - x.ReceivedAmount));
                decimal grandTotal = 0m;
                foreach (var c in customers)
                {
                    salesByCustomer.TryGetValue(c.Id, out var inv);
                    var outstanding = c.OpeningBalance + inv;
                    grandTotal += outstanding;
                    dt.Rows.Add(c.Code, c.Name, c.City ?? "-", c.OpeningBalance.ToString("N2"),
                        inv.ToString("N2"), outstanding.ToString("N2"), c.CreditLimit.ToString("N2"));
                }
                summary = $"Customers: {customers.Count}  |  Total Receivables: PKR {grandTotal:N2}";
                break;
            }
            case "Supplier Payables Summary":
            {
                dt.Columns.Add("Code");
                dt.Columns.Add("Supplier Name");
                dt.Columns.Add("Payment Terms (Days)");
                dt.Columns.Add("Opening Balance");
                dt.Columns.Add("Billed");
                dt.Columns.Add("Payable");

                var suppliers = await _db.Suppliers.OrderBy(x => x.Name).ToListAsync();
                var bills = await _db.PurchaseInvoices.ToListAsync();
                var billsBySupplier = bills
                    .GroupBy(x => x.SupplierId)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Sum(x => x.TotalAmount - x.PaidAmount));
                decimal grandTotal = 0m;
                foreach (var s in suppliers)
                {
                    billsBySupplier.TryGetValue(s.Id, out var billed);
                    var payable = s.OpeningBalance + billed;
                    grandTotal += payable;
                    dt.Rows.Add(s.Code, s.Name, s.PaymentTermsDays.ToString(),
                        s.OpeningBalance.ToString("N2"), billed.ToString("N2"), payable.ToString("N2"));
                }
                summary = $"Suppliers: {suppliers.Count}  |  Total Payables: PKR {grandTotal:N2}";
                break;
            }
            case "Inventory Valuation":
            {
                dt.Columns.Add("Code");
                dt.Columns.Add("Fabric Name");
                dt.Columns.Add("Unit");
                dt.Columns.Add("Qty In");
                dt.Columns.Add("Qty Out");
                dt.Columns.Add("On Hand");
                dt.Columns.Add("Unit Rate");
                dt.Columns.Add("Valuation");

                var items = await _db.FabricItems.OrderBy(x => x.Name).ToListAsync();
                var inventoryMovements = await _db.InventoryMovements.ToListAsync();
                var movements = inventoryMovements
                    .GroupBy(x => x.FabricItemId)
                    .ToDictionary(
                        g => g.Key,
                        g => new
                        {
                            In = g.Sum(x => x.QuantityIn),
                            Out = g.Sum(x => x.QuantityOut)
                        });
                decimal totalVal = 0m;
                foreach (var item in items)
                {
                    movements.TryGetValue(item.Id, out var m);
                    var qIn = m?.In ?? 0m;
                    var qOut = m?.Out ?? 0m;
                    var onHand = qIn - qOut;
                    var val = onHand * item.PurchaseRate;
                    totalVal += val;
                    dt.Rows.Add(item.Code, item.Name, item.BaseUnit, qIn.ToString("N2"), qOut.ToString("N2"),
                        onHand.ToString("N2"), item.PurchaseRate.ToString("N2"), val.ToString("N2"));
                }
                summary = $"Items: {items.Count}  |  Total Stock Valuation: PKR {totalVal:N2}";
                break;
            }
            case "Profit & Loss Statement":
            {
                dt.Columns.Add("Category");
                dt.Columns.Add("Account Code");
                dt.Columns.Add("Account Name");
                dt.Columns.Add("Amount (PKR)");

                var lines = await _db.JournalVoucherLines
                    .Include(x => x.Account)
                    .Include(x => x.JournalVoucher)
                    .Where(x => x.JournalVoucher.Status == VoucherStatus.Posted &&
                                x.JournalVoucher.VoucherDate >= from &&
                                x.JournalVoucher.VoucherDate <= to &&
                                (x.Account.AccountType == AccountType.Revenue || x.Account.AccountType == AccountType.Expenses))
                    .ToListAsync();

                var grouped = lines.GroupBy(x => x.Account)
                    .Select(g => new
                    {
                        Account = g.Key,
                        Amount = g.Key.AccountType == AccountType.Revenue
                            ? g.Sum(l => l.Credit - l.Debit)
                            : g.Sum(l => l.Debit - l.Credit)
                    })
                    .OrderBy(x => x.Account.AccountType)
                    .ThenBy(x => x.Account.Code)
                    .ToList();

                foreach (var row in grouped)
                    dt.Rows.Add(row.Account.AccountType.ToString(), row.Account.Code, row.Account.Name, row.Amount.ToString("N2"));

                var revenue = grouped.Where(x => x.Account.AccountType == AccountType.Revenue).Sum(x => x.Amount);
                var expense = grouped.Where(x => x.Account.AccountType == AccountType.Expenses).Sum(x => x.Amount);
                summary = $"Revenue: PKR {revenue:N2}  |  Expenses: PKR {expense:N2}  |  Net Profit: PKR {revenue - expense:N2}";
                break;
            }
            default: // Processing Cost Summary
            {
                dt.Columns.Add("Order #");
                dt.Columns.Add("Date");
                dt.Columns.Add("Processor");
                dt.Columns.Add("Fabric");
                dt.Columns.Add("Process");
                dt.Columns.Add("Input Qty");
                dt.Columns.Add("Output Qty");
                dt.Columns.Add("Cost");
                dt.Columns.Add("Status");

                var orders = await _db.ProcessingOrders.Include(x => x.FabricItem)
                    .Where(x => x.OrderDate >= from && x.OrderDate <= to)
                    .OrderByDescending(x => x.OrderDate)
                    .ToListAsync();
                foreach (var o in orders)
                    dt.Rows.Add(o.OrderNumber, o.OrderDate.ToString("dd-MMM-yyyy"), o.ProcessorName, o.FabricItem.Name,
                        o.ProcessType, o.InputQuantity.ToString("N2"), o.OutputQuantity.ToString("N2"),
                        o.ProcessingCost.ToString("N2"), o.Status.ToString());
                summary = $"Orders: {orders.Count}  |  Total Processing Cost: PKR {orders.Sum(x => x.ProcessingCost):N2}";
                break;
            }
        }

        _table = dt;
        ReportGrid.ItemsSource = _table.DefaultView;
        ReportTitleText.Text = reportName;
        ReportSummaryText.Text = summary;
    }

    private async void ReportTypeBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (IsLoaded) await GenerateAsync();
    }

    private async void Generate_Click(object sender, RoutedEventArgs e) => await GenerateAsync();

    private (IReadOnlyList<string> Headers, IReadOnlyList<IReadOnlyList<string>> Rows) GetExportData()
    {
        var headers = _table.Columns.Cast<DataColumn>().Select(c => c.ColumnName).ToList();
        var rows = _table.Rows.Cast<DataRow>()
            .Select(r => (IReadOnlyList<string>)r.ItemArray.Select(v => v?.ToString() ?? string.Empty).ToList())
            .ToList();
        return (headers, rows);
    }

    private void ExportExcel_Click(object sender, RoutedEventArgs e)
    {
        var title = ReportTitleText.Text;
        var path = ExportHelper.PromptSavePath($"{title.Replace(' ', '_')}_{DateTime.Today:yyyyMMdd}.xlsx", "Excel Workbook (*.xlsx)|*.xlsx");
        if (path is null) return;
        var (headers, rows) = GetExportData();
        ExportHelper.ExportToExcel(path, title, headers, rows);
        MessageBox.Show("Report exported to Excel.", "BEAM TEXTILE ERP", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void ExportPdf_Click(object sender, RoutedEventArgs e)
    {
        var title = ReportTitleText.Text;
        var path = ExportHelper.PromptSavePath($"{title.Replace(' ', '_')}_{DateTime.Today:yyyyMMdd}.pdf", "PDF Document (*.pdf)|*.pdf");
        if (path is null) return;
        var (headers, rows) = GetExportData();
        ExportHelper.ExportToPdf(path, title, ReportSummaryText.Text, headers, rows);
        MessageBox.Show("Report exported to PDF.", "BEAM TEXTILE ERP", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
