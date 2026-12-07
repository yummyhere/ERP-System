using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using BeamTextileERP.Application.Accounting;
using BeamTextileERP.Domain.Masters;
using BeamTextileERP.Domain.Operations;
using BeamTextileERP.Domain.Security;
using BeamTextileERP.Infrastructure.Accounting;
using BeamTextileERP.Infrastructure.Administration;
using BeamTextileERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Wpf;

public partial class SalesInvoiceDialog : Window
{
    private readonly BeamDbContext _db;
    private readonly User _user;
    private readonly ObservableCollection<LineVm> _lines = new();

    public SalesInvoiceDialog(BeamDbContext db, User user)
    {
        InitializeComponent();
        _db = db;
        _user = user;
        InvoiceDatePicker.SelectedDate = DateTime.Today;
        DueDatePicker.SelectedDate = DateTime.Today.AddDays(30);
        LinesGrid.ItemsSource = _lines;
        Loaded += async (_, _) => await InitAsync();
    }

    private async Task InitAsync()
    {
        var count = await _db.SalesInvoices.CountAsync() + 1;
        var prefix = (await _db.AppSettings.FirstOrDefaultAsync(x => x.Key == "SalesInvoicePrefix"))?.Value ?? "SI-";
        InvoiceNoBox.Text = $"{prefix}{DateTime.Today:yyyyMM}-{count:D4}";

        var defaultTax = await _db.TaxConfigurations.FirstOrDefaultAsync(x => x.IsActive && x.IsDefault);
        if (defaultTax is not null)
            TaxRateBox.Text = defaultTax.RatePercent.ToString(CultureInfo.InvariantCulture);

        var customers = await _db.Customers.Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync();
        CustomerBox.ItemsSource = customers;
        CustomerBox.DisplayMemberPath = nameof(Customer.Name);
        if (customers.Count > 0) CustomerBox.SelectedIndex = 0;

        var items = await _db.FabricItems.Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync();
        FabricBox.ItemsSource = items;
        FabricBox.DisplayMemberPath = nameof(FabricItem.Name);
        if (items.Count > 0)
        {
            FabricBox.SelectedIndex = 0;
            FabricHint.Text = "Select an active fabric item";
            FabricHint.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(107, 114, 128));
            AddLineButton.IsEnabled = true;
        }
        else
        {
            FabricHint.Text = "No active Fabric Items. Add one under Masters > Fabric Items first.";
            FabricHint.Foreground = System.Windows.Media.Brushes.IndianRed;
            AddLineButton.IsEnabled = false;
        }

        UpdateTotals();
    }

    private void FabricBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (FabricBox.SelectedItem is FabricItem item)
            PriceBox.Text = item.SellingRate.ToString(CultureInfo.InvariantCulture);
    }

    private void TaxRateBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (IsLoaded) UpdateTotals();
    }

    private void AddLine_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = string.Empty;
        if (FabricBox.SelectedItem is not FabricItem item)
        {
            ErrorText.Text = "Please add and select a Fabric Item first.";
            return;
        }
        if (!decimal.TryParse(QtyBox.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var qty) || qty <= 0 ||
            !decimal.TryParse(PriceBox.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var price) || price < 0)
        {
            ErrorText.Text = "Enter valid Quantity (> 0) and Unit Price (>= 0).";
            return;
        }

        _lines.Add(new LineVm(item.Id, item.Code, item.Name, item.PurchaseRate, qty, price, qty * price));
        QtyBox.Text = "1";
        UpdateTotals();
    }

    private void RemoveLine_Click(object sender, RoutedEventArgs e)
    {
        if (LinesGrid.SelectedItem is LineVm line)
        {
            _lines.Remove(line);
            UpdateTotals();
        }
    }

    private (decimal Subtotal, decimal TaxRate, decimal TaxAmount, decimal Total) CalculateTotals()
    {
        var subtotal = _lines.Sum(x => x.LineTotal);
        decimal.TryParse(TaxRateBox.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var rate);
        if (rate < 0) rate = 0;
        var tax = Math.Round(subtotal * rate / 100m, 2);
        return (subtotal, rate, tax, subtotal + tax);
    }

    private void UpdateTotals()
    {
        var (sub, _, tax, total) = CalculateTotals();
        TotalsText.Text = $"Subtotal: PKR {sub:N2}  |  Tax: PKR {tax:N2}  |  Total: PKR {total:N2}";
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = string.Empty;
        if (CustomerBox.SelectedItem is not Customer customer)
        {
            ErrorText.Text = "Please add and select a Customer first.";
            return;
        }
        if (string.IsNullOrWhiteSpace(InvoiceNoBox.Text) || _lines.Count == 0)
        {
            ErrorText.Text = "Invoice number and at least one line item are required.";
            return;
        }

        try
        {
            var invNo = InvoiceNoBox.Text.Trim();
            if (await _db.SalesInvoices.AnyAsync(x => x.InvoiceNumber == invNo))
                throw new InvalidOperationException("Sales invoice number already exists.");

            var (subtotal, rate, tax, total) = CalculateTotals();
            var invoiceDate = InvoiceDatePicker.SelectedDate ?? DateTime.Today;

            var invoice = new SalesInvoice
            {
                InvoiceNumber = invNo,
                InvoiceDate = invoiceDate,
                DueDate = DueDatePicker.SelectedDate ?? invoiceDate.AddDays(customer.CreditDays),
                CustomerId = customer.Id,
                Subtotal = subtotal,
                TaxRate = rate,
                TaxAmount = tax,
                TotalAmount = total,
                Status = DocumentStatus.Posted
            };

            foreach (var line in _lines)
            {
                invoice.Lines.Add(new SalesInvoiceLine
                {
                    FabricItemId = line.ItemId,
                    Quantity = line.Quantity,
                    UnitPrice = line.UnitPrice,
                    LineTotal = line.LineTotal
                });

                _db.InventoryMovements.Add(new InventoryMovement
                {
                    MovementDate = invoiceDate,
                    FabricItemId = line.ItemId,
                    MovementType = InventoryMovementType.SaleOut,
                    ReferenceNumber = invNo,
                    Warehouse = "Main Warehouse",
                    QuantityIn = 0m,
                    QuantityOut = line.Quantity,
                    UnitCost = line.PurchaseRate,
                    TotalCost = line.Quantity * line.PurchaseRate,
                    Remarks = $"Sold to {customer.Name}"
                });
            }

            _db.SalesInvoices.Add(invoice);
            await _db.SaveChangesAsync();

            var arAccount = await _db.Accounts.FirstOrDefaultAsync(x => x.Code == "1300");
            var salesAccount = await _db.Accounts.FirstOrDefaultAsync(x => x.Code == "4000");
            var taxAccount = await _db.Accounts.FirstOrDefaultAsync(x => x.Code == "2200");

            if (arAccount is not null && salesAccount is not null && total > 0)
            {
                var jLines = new List<JournalLineRequest>
                {
                    new(arAccount.Id, total, 0m, $"Receivable - {customer.Name}"),
                    new(salesAccount.Id, 0m, subtotal, $"Sales - {invNo}")
                };
                if (tax > 0 && taxAccount is not null)
                    jLines.Add(new(taxAccount.Id, 0m, tax, $"Output Sales Tax - {invNo}"));

                var posting = new JournalPostingService(_db);
                await posting.PostAsync($"JV-{invNo}", invoiceDate, $"Sales Invoice {invNo} - {customer.Name}", "Sales Invoice", invoice.Id, jLines);
            }

            await ErpAuditLogger.LogAsync(_db, _user.Username, "Post", "Sales Invoice", invNo, $"Posted sales invoice {invNo} for {customer.Name} (PKR {total:N2})");
            DialogResult = true;
        }
        catch (Exception ex)
        {
            ErrorText.Text = ex.Message;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private sealed record LineVm(long ItemId, string ItemCode, string ItemName, decimal PurchaseRate, decimal Quantity, decimal UnitPrice, decimal LineTotal);
}
