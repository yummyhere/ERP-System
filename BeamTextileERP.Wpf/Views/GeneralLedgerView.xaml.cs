using System.Windows;
using System.Windows.Controls;
using BeamTextileERP.Domain.Accounting;
using BeamTextileERP.Infrastructure.Persistence;
using BeamTextileERP.Wpf.Helpers;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Wpf;

public partial class GeneralLedgerView : UserControl
{
    private readonly BeamDbContext _db;
    private List<LedgerRow> _currentRows = new();

    public GeneralLedgerView(BeamDbContext db)
    {
        InitializeComponent();
        _db = db;
        FromDatePicker.SelectedDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        ToDatePicker.SelectedDate = DateTime.Today;
        Loaded += async (_, _) => await InitAsync();
    }

    private async Task InitAsync()
    {
        var accounts = await _db.Accounts
            .Where(x => x.IsPostingAccount)
            .OrderBy(x => x.Code)
            .ToListAsync();

        var options = new List<AccountOption> { new(null, "All Posting Accounts") };
        options.AddRange(accounts.Select(a => new AccountOption(a.Id, $"{a.Code} - {a.Name}")));
        AccountBox.ItemsSource = options;
        AccountBox.DisplayMemberPath = nameof(AccountOption.Label);
        AccountBox.SelectedIndex = 0;

        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var selectedAccount = AccountBox.SelectedItem as AccountOption;
        var from = (FromDatePicker.SelectedDate ?? DateTime.MinValue).Date;
        var to = (ToDatePicker.SelectedDate ?? DateTime.MaxValue).Date.AddDays(1).AddTicks(-1);

        var query = _db.JournalVoucherLines
            .Include(x => x.Account)
            .Include(x => x.JournalVoucher)
            .Where(x => x.JournalVoucher.Status == VoucherStatus.Posted &&
                        x.JournalVoucher.VoucherDate >= from &&
                        x.JournalVoucher.VoucherDate <= to);

        if (selectedAccount?.Id is long accountId)
            query = query.Where(x => x.AccountId == accountId);

        var lines = await query
            .OrderBy(x => x.JournalVoucher.VoucherDate)
            .ThenBy(x => x.Id)
            .ToListAsync();

        decimal running = 0m;
        _currentRows = lines.Select(l =>
        {
            running += l.Debit - l.Credit;
            return new LedgerRow(
                l.JournalVoucher.VoucherDate,
                l.JournalVoucher.VoucherNumber,
                $"{l.Account.Code} - {l.Account.Name}",
                l.JournalVoucher.SourceModule ?? "Manual",
                string.IsNullOrWhiteSpace(l.Description) ? l.JournalVoucher.Description : l.Description!,
                l.Debit,
                l.Credit,
                running);
        }).ToList();

        LedgerGrid.ItemsSource = _currentRows;
        var dr = _currentRows.Sum(x => x.Debit);
        var cr = _currentRows.Sum(x => x.Credit);
        TotalDebitText.Text = $"PKR {dr:N2}";
        TotalCreditText.Text = $"PKR {cr:N2}";
        ClosingBalanceText.Text = $"PKR {dr - cr:N2}";
    }

    private async void FilterChanged(object sender, EventArgs e)
    {
        if (IsLoaded) await LoadAsync();
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e) => await LoadAsync();

    private void ExportExcel_Click(object sender, RoutedEventArgs e)
    {
        var path = ExportHelper.PromptSavePath($"GeneralLedger_{DateTime.Today:yyyyMMdd}.xlsx", "Excel Workbook (*.xlsx)|*.xlsx");
        if (path is null) return;

        var headers = new[] { "Date", "Voucher #", "Account", "Module", "Description", "Debit", "Credit", "Running Balance" };
        var rows = _currentRows.Select(r => (IReadOnlyList<string>)new[]
        {
            r.Date.ToString("dd-MMM-yyyy"),
            r.VoucherNumber,
            r.AccountName,
            r.Module,
            r.Description,
            r.Debit.ToString("F2"),
            r.Credit.ToString("F2"),
            r.RunningBalance.ToString("F2")
        }).ToList();

        ExportHelper.ExportToExcel(path, "General Ledger", headers, rows);
        MessageBox.Show("General Ledger exported successfully.", "BEAM TEXTILE ERP", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private sealed record AccountOption(long? Id, string Label);
    private sealed record LedgerRow(DateTime Date, string VoucherNumber, string AccountName, string Module, string Description, decimal Debit, decimal Credit, decimal RunningBalance);
}
