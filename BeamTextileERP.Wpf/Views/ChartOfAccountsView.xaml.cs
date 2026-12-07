using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using BeamTextileERP.Domain.Accounting;
using BeamTextileERP.Domain.Security;
using BeamTextileERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Wpf;

public partial class ChartOfAccountsView : UserControl
{
    private readonly BeamDbContext _db;
    private readonly User _user;

    public ChartOfAccountsView(BeamDbContext db, User user)
    {
        InitializeComponent();
        _db = db;
        _user = user;
        TypeFilterBox.ItemsSource = new[] { "All", "Assets", "Liabilities", "Equity", "Revenue", "Expenses" };
        TypeFilterBox.SelectedIndex = 0;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var term = SearchBox.Text.Trim();
        var selectedType = TypeFilterBox.SelectedItem?.ToString() ?? "All";

        var accounts = await _db.Accounts
            .Include(x => x.ParentAccount)
            .OrderBy(x => x.Code)
            .ToListAsync();

        var postedLines = await _db.JournalVoucherLines
            .Where(x => x.JournalVoucher.Status == VoucherStatus.Posted)
            .ToListAsync();
        var lineTotals = postedLines
            .GroupBy(x => x.AccountId)
            .ToDictionary(
                g => g.Key,
                g => new
                {
                    Debit = g.Sum(x => x.Debit),
                    Credit = g.Sum(x => x.Credit)
                });

        var rows = accounts
            .Where(a => (term.Length == 0 ||
                         a.Code.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                         a.Name.Contains(term, StringComparison.OrdinalIgnoreCase)) &&
                        (selectedType == "All" || a.AccountType.ToString() == selectedType))
            .Select(a =>
            {
                var hasTotals = lineTotals.TryGetValue(a.Id, out var t);
                var dr = hasTotals ? t!.Debit : 0m;
                var cr = hasTotals ? t!.Credit : 0m;
                return new AccountRow(
                    a,
                    a.Code,
                    a.Name,
                    a.AccountType.ToString(),
                    a.ParentAccount is null ? "-" : $"{a.ParentAccount.Code} - {a.ParentAccount.Name}",
                    a.IsPostingAccount,
                    a.IsActive,
                    dr,
                    cr,
                    dr - cr);
            })
            .ToList();

        AccountsGrid.ItemsSource = rows;
        SummaryText.Text = $"{rows.Count} accounts ({rows.Count(x => x.IsPostingAccount)} posting)";
    }

    private async void FilterChanged(object sender, EventArgs e)
    {
        if (IsLoaded) await LoadAsync();
    }

    private async void Add_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new AccountEditDialog(_db, _user) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true) await LoadAsync();
    }

    private async void AccountsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (AccountsGrid.SelectedItem is not AccountRow row) return;
        var dialog = new AccountEditDialog(_db, _user, row.Entity) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true) await LoadAsync();
    }

    private sealed record AccountRow(
        Account Entity,
        string Code,
        string Name,
        string AccountType,
        string ParentName,
        bool IsPostingAccount,
        bool IsActive,
        decimal TotalDebit,
        decimal TotalCredit,
        decimal NetBalance);
}
