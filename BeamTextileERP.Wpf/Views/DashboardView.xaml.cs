using System.Linq;
using System.Windows;
using System.Windows.Controls;
using BeamTextileERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Wpf;

public partial class DashboardView : UserControl
{
    private readonly BeamDbContext _db;

    public DashboardView(BeamDbContext db)
    {
        InitializeComponent();
        _db = db;
        Loaded += async (_, _) =>
        {
            try
            {
                await LoadAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Dashboard data could not be loaded.{Environment.NewLine}{Environment.NewLine}{ex.Message}",
                    "BEAM TEXTILE ERP",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        };
    }

    private async Task LoadAsync()
    {
        TransactionsGrid.ItemsSource = await _db.JournalVouchers
            .OrderByDescending(x => x.VoucherDate).Take(100).ToListAsync();
        VoucherValue.Text = (await _db.JournalVouchers.CountAsync()).ToString("N0");

        var customerOpening = (await _db.Customers.Select(x => x.OpeningBalance).ToListAsync()).Sum();
        var customerSalesPending = (await _db.SalesInvoices.Select(x => x.TotalAmount - x.ReceivedAmount).ToListAsync()).Sum();
        var supplierOpening = (await _db.Suppliers.Select(x => x.OpeningBalance).ToListAsync()).Sum();
        var supplierBillsPending = (await _db.PurchaseInvoices.Select(x => x.TotalAmount - x.PaidAmount).ToListAsync()).Sum();

        var items = await _db.FabricItems.ToDictionaryAsync(x => x.Id, x => x.PurchaseRate);
        var movements = (await _db.InventoryMovements.ToListAsync())
            .GroupBy(x => x.FabricItemId)
            .Select(g => new
            {
                ItemId = g.Key,
                NetQty = g.Sum(x => x.QuantityIn - x.QuantityOut)
            })
            .ToList();
        var stockValue = movements.Sum(m => m.NetQty * items.GetValueOrDefault(m.ItemId, 0m));

        ReceivableValue.Text = "PKR " + (customerOpening + customerSalesPending).ToString("N2");
        PayableValue.Text = "PKR " + (supplierOpening + supplierBillsPending).ToString("N2");
        InventoryValue.Text = "PKR " + stockValue.ToString("N2");
    }
}
