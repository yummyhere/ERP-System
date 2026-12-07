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

public partial class PurchaseInvoiceDialog : Window
{
    private readonly BeamDbContext _db;
    private readonly User _user;
    private readonly ObservableCollection<LineVm> _lines = new();

    public PurchaseInvoiceDialog(BeamDbContext db, User user)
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
        var count = await _db.PurchaseInvoices.CountAsync() + 1;
        var prefix = (await _db.AppSettings.FirstOrDefaultAsync(x => x.Key == "PurchaseInvoicePrefix"))?.Value ?? "PI-";
        InvoiceNoBox.Text = $"{prefix}{DateTime.Today:yyyyMM}-{count:D4}";

        var defaultTax = await _db.TaxConfigurations.FirstOrDefaultAsync(x => x.IsActive && x.IsDefault);
        if (defaultTax is not null)
            TaxRateBox.Text = defaultTax.RatePercent.ToString(CultureInfo.InvariantCulture);

        var suppliers = await _db.Suppliers.Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync();
        SupplierBox.ItemsSource = suppliers;
        SupplierBox.DisplayMemberPath = nameof(Supplier.Name);
        if (suppliers.Count > 0) SupplierBox.SelectedIndex = 0;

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
            CostBox.Text = item.PurchaseRate.ToString(CultureInfo.InvariantCulture);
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
            !decimal.TryParse(CostBox.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var cost) || cost < 0)
        {
            ErrorText.Text = "Enter valid Quantity (> 0) and Unit Cost (>= 0).";
            return;
        }

        _lines.Add(new LineVm(item.Id, item.Code, item.Name, qty, cost, qty * cost));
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
        if (SupplierBox.SelectedItem is not Supplier supplier)
        {
            ErrorText.Text = "Please add and select a Supplier first.";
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
            if (await _db.PurchaseInvoices.AnyAsync(x => x.InvoiceNumber == invNo))
                throw new InvalidOperationException("Purchase invoice number already exists.");

            var (subtotal, rate, tax, total) = CalculateTotals();
            var invoiceDate = InvoiceDatePicker.SelectedDate ?? DateTime.Today;

            var invoice = new PurchaseInvoice
            {
                InvoiceNumber = invNo,
                InvoiceDate = invoiceDate,
                DueDate = DueDatePicker.SelectedDate ?? invoiceDate.AddDays(supplier.PaymentTermsDays),
                SupplierId = supplier.Id,
                Subtotal = subtotal,
                TaxRate = rate,
                TaxAmount = tax,
                TotalAmount = total,
                Status = DocumentStatus.Posted
            };

            foreach (var line in _lines)
            {
                invoice.Lines.Add(new PurchaseInvoiceLine
                {
                    FabricItemId = line.ItemId,
                    Quantity = line.Quantity,
                    UnitCost = line.UnitCost,
                    LineTotal = line.LineTotal
                });

                _db.InventoryMovements.Add(new InventoryMovement
                {
                    MovementDate = invoiceDate,
                    FabricItemId = line.ItemId,
                    MovementType = InventoryMovementType.PurchaseIn,
                    ReferenceNumber = invNo,
                    Warehouse = "Main Warehouse",
                    QuantityIn = line.Quantity,
                    QuantityOut = 0m,
                    UnitCost = line.UnitCost,
                    TotalCost = line.LineTotal,
                    Remarks = $"Purchased from {supplier.Name}"
                });
            }

            _db.PurchaseInvoices.Add(invoice);
            await _db.SaveChangesAsync();

            var inventoryAccount = await _db.Accounts.FirstOrDefaultAsync(x => x.Code == "1400");
            var payableAccount = await _db.Accounts.FirstOrDefaultAsync(x => x.Code == "2100");
            var inputTaxAccount = await _db.Accounts.FirstOrDefaultAsync(x => x.Code == "2300");

            if (inventoryAccount is not null && payableAccount is not null && total > 0)
            {
                var jLines = new List<JournalLineRequest>
                {
                    new(inventoryAccount.Id, subtotal, 0m, $"Fabric Purchase - {invNo}"),
                    new(payableAccount.Id, 0m, total, $"Payable - {supplier.Name}")
                };
                if (tax > 0 && inputTaxAccount is not null)
                    jLines.Add(new(inputTaxAccount.Id, tax, 0m, $"Input Sales Tax - {invNo}"));

                var posting = new JournalPostingService(_db);
                await posting.PostAsync($"JV-{invNo}", invoiceDate, $"Purchase Invoice {invNo} - {supplier.Name}", "Purchase Invoice", invoice.Id, jLines);
            }

            await ErpAuditLogger.LogAsync(_db, _user.Username, "Post", "Purchase Invoice", invNo, $"Posted purchase invoice {invNo} from {supplier.Name} (PKR {total:N2})");
            DialogResult = true;
        }
        catch (Exception ex)
        {
            ErrorText.Text = ex.Message;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private sealed record LineVm(long ItemId, string ItemCode, string ItemName, decimal Quantity, decimal UnitCost, decimal LineTotal);
}
