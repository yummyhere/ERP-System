using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using BeamTextileERP.Domain.Operations;
using BeamTextileERP.Domain.Security;
using BeamTextileERP.Infrastructure.Administration;
using BeamTextileERP.Wpf.Helpers;
using BeamTextileERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Wpf;

public partial class PurchaseInvoiceView : UserControl
{
    private readonly BeamDbContext _db;
    private readonly User _user;

    public PurchaseInvoiceView(BeamDbContext db, User user)
    {
        InitializeComponent();
        _db = db;
        _user = user;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var term = SearchBox.Text.Trim();
        var invoices = await _db.PurchaseInvoices
            .Include(x => x.Supplier)
            .Include(x => x.Lines)
            .ThenInclude(l => l.FabricItem)
            .OrderByDescending(x => x.InvoiceDate)
            .ThenByDescending(x => x.Id)
            .ToListAsync();

        var rows = invoices
            .Where(i => term.Length == 0 ||
                        i.InvoiceNumber.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                        i.Supplier.Name.Contains(term, StringComparison.OrdinalIgnoreCase))
            .Select(i => new InvoiceRow(
                i,
                i.InvoiceNumber,
                i.InvoiceDate,
                i.Supplier.Name,
                i.DueDate,
                i.Subtotal,
                i.TaxAmount,
                i.TotalAmount,
                i.PaidAmount,
                i.Status.ToString(),
                i.Lines.Select(l => new LineRow(
                    l.FabricItem.Code,
                    l.FabricItem.Name,
                    l.FabricItem.BaseUnit,
                    l.Quantity,
                    l.UnitCost,
                    l.LineTotal)).ToList()))
            .ToList();

        InvoicesGrid.ItemsSource = rows;
        if (rows.Count > 0)
            InvoicesGrid.SelectedIndex = 0;
        else
            LinesGrid.ItemsSource = null;

        SummaryText.Text = $"Bills: {rows.Count}  |  Total Purchases: PKR {rows.Sum(x => x.TotalAmount):N2}";
    }

    private void InvoicesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (InvoicesGrid.SelectedItem is InvoiceRow row)
            LinesGrid.ItemsSource = row.Lines;
        else
            LinesGrid.ItemsSource = null;
    }

    private async void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (IsLoaded) await LoadAsync();
    }

    private async void NewInvoice_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new PurchaseInvoiceDialog(_db, _user) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true) await LoadAsync();
    }

    private async void PrintPdf_Click(object sender, RoutedEventArgs e)
    {
        if (InvoicesGrid.SelectedItem is not InvoiceRow row)
        {
            MessageBox.Show("Please select an invoice first.", "BEAM TEXTILE ERP", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            var settings = await _db.AppSettings.ToDictionaryAsync(x => x.Key, x => x.Value);
            var companyName = settings.GetValueOrDefault("CompanyName", "BEAM TEXTILE ERP");
            var companyNtn = settings.GetValueOrDefault("CompanyNtn", "-");
            var companyStrn = settings.GetValueOrDefault("CompanyStrn", "-");
            var partyAddress = row.Entity.Supplier.Address?.Trim() ?? string.Empty;

            var path = ExportHelper.PromptSavePath($"PurchaseInvoice_{row.InvoiceNumber}_{row.InvoiceDate:yyyyMMdd}.pdf", "PDF Document (*.pdf)|*.pdf");
            if (path is null) return;

            var pdfLines = row.Lines.Select(line => new InvoicePdfLine(line.ItemCode, line.ItemName, line.Unit, line.Quantity, line.UnitCost, line.LineTotal)).ToList();
            ExportHelper.ExportInvoiceToPdf(path, companyName, companyNtn, companyStrn,
                "PURCHASE INVOICE", row.InvoiceNumber, row.InvoiceDate, row.DueDate,
                "Supplier", row.SupplierName, partyAddress,
                row.Subtotal, row.Entity.TaxRate, row.TaxAmount, row.TotalAmount,
                row.PaidAmount, row.Status, pdfLines);

            Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true });
            MessageBox.Show("Invoice PDF created and opened successfully.", "BEAM TEXTILE ERP", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Could not create invoice PDF:{Environment.NewLine}{ex.Message}", "BEAM TEXTILE ERP", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void MarkPaid_Click(object sender, RoutedEventArgs e)
    {
        if (InvoicesGrid.SelectedItem is not InvoiceRow row) return;
        if (row.Entity.Status == DocumentStatus.Paid) return;

        row.Entity.PaidAmount = row.Entity.TotalAmount;
        row.Entity.Status = DocumentStatus.Paid;
        row.Entity.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        await ErpAuditLogger.LogAsync(_db, _user.Username, "Update", "Purchase Invoice", row.InvoiceNumber, "Marked purchase invoice as Paid");
        await LoadAsync();
    }

    private sealed record InvoiceRow(
        PurchaseInvoice Entity,
        string InvoiceNumber,
        DateTime InvoiceDate,
        string SupplierName,
        DateTime DueDate,
        decimal Subtotal,
        decimal TaxAmount,
        decimal TotalAmount,
        decimal PaidAmount,
        string Status,
        List<LineRow> Lines);

    private sealed record LineRow(string ItemCode, string ItemName, string Unit, decimal Quantity, decimal UnitCost, decimal LineTotal);
}
