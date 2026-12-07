using System.Windows;
using System.Windows.Controls;
using BeamTextileERP.Domain.Security;
using BeamTextileERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Wpf;

public partial class JournalVoucherView : UserControl
{
    private readonly BeamDbContext _db;
    private readonly User _user;

    public JournalVoucherView(BeamDbContext db, User user)
    {
        InitializeComponent();
        _db = db;
        _user = user;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var term = SearchBox.Text.Trim();
        var vouchers = await _db.JournalVouchers
            .Include(x => x.Lines)
            .ThenInclude(l => l.Account)
            .OrderByDescending(x => x.VoucherDate)
            .ThenByDescending(x => x.Id)
            .ToListAsync();

        var filtered = vouchers
            .Where(v => term.Length == 0 ||
                        v.VoucherNumber.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                        (v.SourceModule?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                        v.Description.Contains(term, StringComparison.OrdinalIgnoreCase))
            .Select(v => new VoucherRow(
                v.Id,
                v.VoucherNumber,
                v.VoucherDate,
                v.SourceModule ?? "Manual",
                v.Description,
                v.Lines.Sum(l => l.Debit),
                v.Lines.Sum(l => l.Credit),
                v.Status.ToString(),
                v.Lines.Select(l => new LineRow(
                    l.Account.Code,
                    l.Account.Name,
                    l.Description ?? "-",
                    l.Debit,
                    l.Credit)).ToList()))
            .ToList();

        VouchersGrid.ItemsSource = filtered;
        if (filtered.Count > 0)
            VouchersGrid.SelectedIndex = 0;
        else
            LinesGrid.ItemsSource = null;

        TotalsText.Text = $"{filtered.Count} vouchers  |  Total Dr: PKR {filtered.Sum(x => x.TotalDebit):N2}  |  Total Cr: PKR {filtered.Sum(x => x.TotalCredit):N2}";
    }

    private void VouchersGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (VouchersGrid.SelectedItem is VoucherRow row)
            LinesGrid.ItemsSource = row.Lines;
        else
            LinesGrid.ItemsSource = null;
    }

    private async void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (IsLoaded) await LoadAsync();
    }

    private async void NewVoucher_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new JournalVoucherDialog(_db, _user) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true) await LoadAsync();
    }

    private sealed record VoucherRow(
        long Id,
        string VoucherNumber,
        DateTime VoucherDate,
        string SourceModule,
        string Description,
        decimal TotalDebit,
        decimal TotalCredit,
        string Status,
        List<LineRow> Lines);

    private sealed record LineRow(
        string AccountCode,
        string AccountName,
        string Description,
        decimal Debit,
        decimal Credit);
}
