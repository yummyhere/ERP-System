using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using BeamTextileERP.Domain.Masters;
using BeamTextileERP.Domain.Operations;
using BeamTextileERP.Domain.Security;
using BeamTextileERP.Infrastructure.Administration;
using BeamTextileERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Wpf;

public partial class StockAdjustmentDialog : Window
{
    private readonly BeamDbContext _db;
    private readonly User _user;

    public StockAdjustmentDialog(BeamDbContext db, User user)
    {
        InitializeComponent();
        _db = db;
        _user = user;
        DatePicker.SelectedDate = DateTime.Today;
        TypeBox.ItemsSource = new[]
        {
            InventoryMovementType.Opening,
            InventoryMovementType.AdjustmentIn,
            InventoryMovementType.AdjustmentOut
        };
        TypeBox.SelectedIndex = 0;
        Loaded += async (_, _) => await InitAsync();
    }

    private async Task InitAsync()
    {
        var count = await _db.InventoryMovements.CountAsync() + 1;
        RefBox.Text = $"STK-{DateTime.Today:yyyyMM}-{count:D4}";

        var items = await _db.FabricItems.Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync();
        ItemBox.ItemsSource = items;
        ItemBox.DisplayMemberPath = nameof(FabricItem.Name);
        if (items.Count > 0) ItemBox.SelectedIndex = 0;
    }

    private void ItemBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ItemBox.SelectedItem is FabricItem item)
            CostBox.Text = item.PurchaseRate.ToString(CultureInfo.InvariantCulture);
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = string.Empty;
        if (ItemBox.SelectedItem is not FabricItem item)
        {
            ErrorText.Text = "Please add and select a Fabric Item first.";
            return;
        }
        if (!decimal.TryParse(QtyBox.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var qty) || qty <= 0 ||
            !decimal.TryParse(CostBox.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var cost) || cost < 0)
        {
            ErrorText.Text = "Quantity must be positive and Unit Cost must be non-negative.";
            return;
        }

        try
        {
            var type = (InventoryMovementType)(TypeBox.SelectedItem ?? InventoryMovementType.Opening);
            var isOut = type == InventoryMovementType.AdjustmentOut;
            var movement = new InventoryMovement
            {
                MovementDate = DatePicker.SelectedDate ?? DateTime.Today,
                FabricItemId = item.Id,
                MovementType = type,
                ReferenceNumber = string.IsNullOrWhiteSpace(RefBox.Text) ? $"STK-{DateTime.Now:yyyyMMddHHmm}" : RefBox.Text.Trim(),
                Warehouse = string.IsNullOrWhiteSpace(WarehouseBox.Text) ? "Main Warehouse" : WarehouseBox.Text.Trim(),
                QuantityIn = isOut ? 0m : qty,
                QuantityOut = isOut ? qty : 0m,
                UnitCost = cost,
                TotalCost = qty * cost,
                Remarks = string.IsNullOrWhiteSpace(RemarksBox.Text) ? null : RemarksBox.Text.Trim()
            };

            _db.InventoryMovements.Add(movement);
            await _db.SaveChangesAsync();
            await ErpAuditLogger.LogAsync(
                _db,
                _user.Username,
                "Create",
                "Inventory",
                movement.ReferenceNumber,
                $"{type} of {qty:N2} {item.BaseUnit} for {item.Code} - {item.Name}");

            DialogResult = true;
        }
        catch (Exception ex)
        {
            ErrorText.Text = ex.Message;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
