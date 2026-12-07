using System.Globalization;
using System.Windows;
using BeamTextileERP.Domain.Masters;
using BeamTextileERP.Domain.Operations;
using BeamTextileERP.Domain.Security;
using BeamTextileERP.Infrastructure.Administration;
using BeamTextileERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Wpf;

public partial class ProcessingOrderDialog : Window
{
    private readonly BeamDbContext _db;
    private readonly User _user;
    private readonly ProcessingOrder? _existing;

    public ProcessingOrderDialog(BeamDbContext db, User user, ProcessingOrder? existing = null)
    {
        InitializeComponent();
        _db = db;
        _user = user;
        _existing = existing;
        DatePicker.SelectedDate = DateTime.Today;
        ProcessTypeBox.ItemsSource = new[] { "Dyeing", "Bleaching", "Printing", "Finishing", "Weaving", "Sizing" };
        ProcessTypeBox.SelectedIndex = 0;
        StatusBox.ItemsSource = Enum.GetValues<ProcessingStatus>();
        StatusBox.SelectedIndex = 0;
        Loaded += async (_, _) => await InitAsync();
    }

    private async Task InitAsync()
    {
        var items = await _db.FabricItems.Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync();
        FabricBox.ItemsSource = items;
        FabricBox.DisplayMemberPath = nameof(FabricItem.Name);
        FabricBox.SelectedValuePath = nameof(FabricItem.Id);
        if (items.Count > 0) FabricBox.SelectedIndex = 0;

        if (_existing is null)
        {
            var count = await _db.ProcessingOrders.CountAsync() + 1;
            OrderNoBox.Text = $"PO-{DateTime.Today:yyyyMM}-{count:D4}";
        }
        else
        {
            OrderNoBox.Text = _existing.OrderNumber;
            DatePicker.SelectedDate = _existing.OrderDate;
            ProcessorBox.Text = _existing.ProcessorName;
            ProcessTypeBox.SelectedItem = _existing.ProcessType;
            FabricBox.SelectedValue = _existing.FabricItemId;
            StatusBox.SelectedItem = _existing.Status;
            InputQtyBox.Text = _existing.InputQuantity.ToString(CultureInfo.InvariantCulture);
            OutputQtyBox.Text = _existing.OutputQuantity.ToString(CultureInfo.InvariantCulture);
            RateBox.Text = _existing.ProcessingRate.ToString(CultureInfo.InvariantCulture);
            RemarksBox.Text = _existing.Remarks;
        }
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = string.Empty;
        if (string.IsNullOrWhiteSpace(OrderNoBox.Text) || string.IsNullOrWhiteSpace(ProcessorBox.Text) || FabricBox.SelectedValue is not long fabricId)
        {
            ErrorText.Text = "Order #, Mill/Processor, and Fabric Item are required.";
            return;
        }
        if (!decimal.TryParse(InputQtyBox.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var inputQty) || inputQty < 0 ||
            !decimal.TryParse(OutputQtyBox.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var outputQty) || outputQty < 0 ||
            !decimal.TryParse(RateBox.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var rate) || rate < 0)
        {
            ErrorText.Text = "Quantities and processing rate must be non-negative numbers.";
            return;
        }

        try
        {
            var orderNo = OrderNoBox.Text.Trim();
            if (_existing is null && await _db.ProcessingOrders.AnyAsync(x => x.OrderNumber == orderNo))
                throw new InvalidOperationException("Processing order number already exists.");

            var order = _existing ?? new ProcessingOrder();
            order.OrderNumber = orderNo;
            order.OrderDate = DatePicker.SelectedDate ?? DateTime.Today;
            order.ProcessorName = ProcessorBox.Text.Trim();
            order.ProcessType = ProcessTypeBox.SelectedItem?.ToString() ?? "Dyeing";
            order.FabricItemId = fabricId;
            order.Status = (ProcessingStatus)(StatusBox.SelectedItem ?? ProcessingStatus.Pending);
            order.InputQuantity = inputQty;
            order.OutputQuantity = outputQty;
            order.WastageQuantity = Math.Max(0m, inputQty - outputQty);
            order.ProcessingRate = rate;
            order.ProcessingCost = inputQty * rate;
            order.Remarks = string.IsNullOrWhiteSpace(RemarksBox.Text) ? null : RemarksBox.Text.Trim();
            order.UpdatedAtUtc = DateTime.UtcNow;

            if (_existing is null)
                _db.ProcessingOrders.Add(order);

            await _db.SaveChangesAsync();
            await ErpAuditLogger.LogAsync(_db, _user.Username, _existing is null ? "Create" : "Update", "Processing", order.OrderNumber,
                $"{order.ProcessType} order {order.OrderNumber} ({order.ProcessorName})");

            DialogResult = true;
        }
        catch (Exception ex)
        {
            ErrorText.Text = ex.Message;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
