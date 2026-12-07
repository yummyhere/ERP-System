using System.Windows;
using System.Windows.Controls;
using BeamTextileERP.Domain.Security;
using BeamTextileERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Wpf;

public partial class InventoryView : UserControl
{
    private readonly BeamDbContext _db;
    private readonly User _user;

    public InventoryView(BeamDbContext db, User user)
    {
        InitializeComponent();
        _db = db;
        _user = user;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var term = SearchBox.Text.Trim();
        var items = await _db.FabricItems.OrderBy(x => x.Name).ToListAsync();
        var movements = await _db.InventoryMovements
            .Include(x => x.FabricItem)
            .OrderByDescending(x => x.MovementDate)
            .ThenByDescending(x => x.Id)
            .ToListAsync();

        var totals = movements
            .GroupBy(x => x.FabricItemId)
            .ToDictionary(
                g => g.Key,
                g => (In: g.Sum(x => x.QuantityIn), Out: g.Sum(x => x.QuantityOut)));

        var summaryRows = items
            .Where(i => term.Length == 0 ||
                        i.Code.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                        i.Name.Contains(term, StringComparison.OrdinalIgnoreCase))
            .Select(i =>
            {
                totals.TryGetValue(i.Id, out var t);
                var onHand = t.In - t.Out;
                var value = onHand * i.PurchaseRate;
                var status = onHand <= 0 ? "Out of Stock" : onHand <= i.ReorderLevel ? "Low Stock" : "In Stock";
                return new StockSummaryRow(
                    i.Code,
                    i.Name,
                    i.Quality ?? "-",
                    i.BaseUnit,
                    t.In,
                    t.Out,
                    onHand,
                    i.ReorderLevel,
                    i.PurchaseRate,
                    value,
                    status);
            })
            .ToList();

        var movementRows = movements
            .Where(m => term.Length == 0 ||
                        m.FabricItem.Code.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                        m.FabricItem.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                        m.ReferenceNumber.Contains(term, StringComparison.OrdinalIgnoreCase))
            .Select(m => new MovementRow(
                m.MovementDate,
                m.MovementType.ToString(),
                m.ReferenceNumber,
                $"{m.FabricItem.Code} - {m.FabricItem.Name}",
                m.Warehouse,
                m.QuantityIn,
                m.QuantityOut,
                m.UnitCost,
                m.TotalCost,
                m.Remarks ?? "-"))
            .ToList();

        StockSummaryGrid.ItemsSource = summaryRows;
        MovementsGrid.ItemsSource = movementRows;
        SummaryText.Text = $"Items: {summaryRows.Count}  |  Total Stock Value: PKR {summaryRows.Sum(x => x.StockValue):N2}";
    }

    private async void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (IsLoaded) await LoadAsync();
    }

    private async void Adjust_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new StockAdjustmentDialog(_db, _user) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true) await LoadAsync();
    }

    private sealed record StockSummaryRow(
        string Code,
        string Name,
        string Quality,
        string BaseUnit,
        decimal TotalIn,
        decimal TotalOut,
        decimal OnHand,
        decimal ReorderLevel,
        decimal UnitRate,
        decimal StockValue,
        string StockStatus);

    private sealed record MovementRow(
        DateTime MovementDate,
        string MovementType,
        string ReferenceNumber,
        string FabricName,
        string Warehouse,
        decimal QuantityIn,
        decimal QuantityOut,
        decimal UnitCost,
        decimal TotalCost,
        string Remarks);
}
