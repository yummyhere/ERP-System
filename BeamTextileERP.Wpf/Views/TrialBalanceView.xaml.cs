using System.Windows;
using System.Windows.Controls;
using BeamTextileERP.Domain.Accounting;
using BeamTextileERP.Infrastructure.Persistence;
using BeamTextileERP.Wpf.Helpers;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Wpf;

public partial class TrialBalanceView : UserControl
{
    private readonly BeamDbContext _db;
    private List<TrialRow> _rows = new();

    public TrialBalanceView(BeamDbContext db)
    {
        InitializeComponent();
        _db = db;
        AsOfDatePicker.SelectedDate = DateTime.Today;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var asOf = (AsOfDatePicker.SelectedDate ?? DateTime.Today).Date.AddDays(1).AddTicks(-1);
        var includeZero = IncludeZeroBox.IsChecked == true;

        var accounts = await _db.Accounts.OrderBy(x => x.Code).ToListAsync();
        var postedLines = await _db.JournalVoucherLines
            .Include(x => x.JournalVoucher)
            .Where(x => x.JournalVoucher.Status == VoucherStatus.Posted && x.JournalVoucher.VoucherDate <= asOf)
            .ToListAsync();
        var sums = postedLines
            .GroupBy(x => x.AccountId)
            .ToDictionary(
                g => g.Key,
                g => new
                {
                    Debit = g.Sum(x => x.Debit),
                    Credit = g.Sum(x => x.Credit)
                });

        _rows = accounts
            .Select(a =>
            {
                sums.TryGetValue(a.Id, out var s);
                var dr = s?.Debit ?? 0m;
                var cr = s?.Credit ?? 0m;
                var net = dr - cr;
                return new TrialRow(
                    a.Code,
                    a.Name,
                    a.AccountType.ToString(),
                    dr,
                    cr,
                    net > 0 ? net : 0m,
                    net < 0 ? -net : 0m);
            })
            .Where(r => includeZero || r.PeriodDebit != 0 || r.PeriodCredit != 0)
            .ToList();

        TrialGrid.ItemsSource = _rows;

        var totalClosingDr = _rows.Sum(x => x.ClosingDebit);
        var totalClosingCr = _rows.Sum(x => x.ClosingCredit);
        var totalPeriodDr = _rows.Sum(x => x.PeriodDebit);
        var totalPeriodCr = _rows.Sum(x => x.PeriodCredit);

        TotalsText.Text = $"Period Debits: PKR {totalPeriodDr:N2}  |  Period Credits: PKR {totalPeriodCr:N2}  |  Closing Debits: PKR {totalClosingDr:N2}  |  Closing Credits: PKR {totalClosingCr:N2}";
        BalanceStatusText.Text = totalClosingDr == totalClosingCr
            ? "Trial Balance Balanced"
            : $"Out of Balance by PKR {Math.Abs(totalClosingDr - totalClosingCr):N2}";
    }

    private async void FilterChanged(object sender, EventArgs e)
    {
        if (IsLoaded) await LoadAsync();
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e) => await LoadAsync();

    private void ExportExcel_Click(object sender, RoutedEventArgs e)
    {
        var path = ExportHelper.PromptSavePath($"TrialBalance_{DateTime.Today:yyyyMMdd}.xlsx", "Excel Workbook (*.xlsx)|*.xlsx");
        if (path is null) return;

        var headers = new[] { "Code", "Account Name", "Account Type", "Period Debit", "Period Credit", "Closing Debit", "Closing Credit" };
        var rows = _rows.Select(r => (IReadOnlyList<string>)new[]
        {
            r.Code, r.Name, r.AccountType,
            r.PeriodDebit.ToString("F2"), r.PeriodCredit.ToString("F2"),
            r.ClosingDebit.ToString("F2"), r.ClosingCredit.ToString("F2")
        }).ToList();

        ExportHelper.ExportToExcel(path, "Trial Balance", headers, rows);
        MessageBox.Show("Trial Balance exported successfully.", "BEAM TEXTILE ERP", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private sealed record TrialRow(
        string Code,
        string Name,
        string AccountType,
        decimal PeriodDebit,
        decimal PeriodCredit,
        decimal ClosingDebit,
        decimal ClosingCredit);
}
