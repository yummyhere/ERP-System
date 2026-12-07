using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using BeamTextileERP.Application.Accounting;
using BeamTextileERP.Domain.Operations;
using BeamTextileERP.Domain.Security;
using BeamTextileERP.Infrastructure.Accounting;
using BeamTextileERP.Infrastructure.Administration;
using BeamTextileERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Wpf;

public partial class ProcessingView : UserControl
{
    private readonly BeamDbContext _db;
    private readonly User _user;

    public ProcessingView(BeamDbContext db, User user)
    {
        InitializeComponent();
        _db = db;
        _user = user;
        StatusFilterBox.ItemsSource = new[] { "All", "Pending", "InProgress", "Completed", "Cancelled" };
        StatusFilterBox.SelectedIndex = 0;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var term = SearchBox.Text.Trim();
        var statusFilter = StatusFilterBox.SelectedItem?.ToString() ?? "All";

        var orders = await _db.ProcessingOrders
            .Include(x => x.FabricItem)
            .OrderByDescending(x => x.OrderDate)
            .ThenByDescending(x => x.Id)
            .ToListAsync();

        var rows = orders
            .Where(o => (term.Length == 0 ||
                         o.OrderNumber.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                         o.ProcessorName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                         o.FabricItem.Name.Contains(term, StringComparison.OrdinalIgnoreCase)) &&
                        (statusFilter == "All" || o.Status.ToString() == statusFilter))
            .Select(o => new OrderRow(
                o,
                o.OrderNumber,
                o.OrderDate,
                o.ProcessorName,
                $"{o.FabricItem.Code} - {o.FabricItem.Name}",
                o.ProcessType,
                o.InputQuantity,
                o.OutputQuantity,
                o.WastageQuantity,
                o.ProcessingRate,
                o.ProcessingCost,
                o.Status.ToString()))
            .ToList();

        OrdersGrid.ItemsSource = rows;
        SummaryText.Text = $"Orders: {rows.Count}  |  Total Cost: PKR {rows.Sum(x => x.ProcessingCost):N2}";
    }

    private async void FilterChanged(object sender, EventArgs e)
    {
        if (IsLoaded) await LoadAsync();
    }

    private async void NewOrder_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ProcessingOrderDialog(_db, _user) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true) await LoadAsync();
    }

    private async void OrdersGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (OrdersGrid.SelectedItem is not OrderRow row) return;
        var dialog = new ProcessingOrderDialog(_db, _user, row.Entity) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true) await LoadAsync();
    }

    private async void Complete_Click(object sender, RoutedEventArgs e)
    {
        if (OrdersGrid.SelectedItem is not OrderRow row) return;
        if (row.Entity.Status == ProcessingStatus.Completed) return;

        row.Entity.Status = ProcessingStatus.Completed;
        row.Entity.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var chargeAcc = await _db.Accounts.FirstOrDefaultAsync(x => x.Code == "5200");
        var payableAcc = await _db.Accounts.FirstOrDefaultAsync(x => x.Code == "2100");
        var jvNo = $"JV-{row.OrderNumber}";
        if (chargeAcc is not null && payableAcc is not null && row.ProcessingCost > 0 &&
            !await _db.JournalVouchers.AnyAsync(x => x.VoucherNumber == jvNo))
        {
            var posting = new JournalPostingService(_db);
            await posting.PostAsync(
                jvNo,
                DateTime.Today,
                $"Processing Charges {row.OrderNumber} - {row.ProcessorName}",
                "Processing",
                row.Entity.Id,
                new[]
                {
                    new JournalLineRequest(chargeAcc.Id, row.ProcessingCost, 0m, $"{row.ProcessType} Charges"),
                    new JournalLineRequest(payableAcc.Id, 0m, row.ProcessingCost, $"Payable to {row.ProcessorName}")
                });
        }

        await ErpAuditLogger.LogAsync(_db, _user.Username, "Update", "Processing", row.OrderNumber, "Completed processing order");
        await LoadAsync();
    }

    private sealed record OrderRow(
        ProcessingOrder Entity,
        string OrderNumber,
        DateTime OrderDate,
        string ProcessorName,
        string FabricName,
        string ProcessType,
        decimal InputQuantity,
        decimal OutputQuantity,
        decimal WastageQuantity,
        decimal ProcessingRate,
        decimal ProcessingCost,
        string Status);
}
