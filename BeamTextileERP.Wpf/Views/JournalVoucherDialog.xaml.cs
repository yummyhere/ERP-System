using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using BeamTextileERP.Application.Accounting;
using BeamTextileERP.Domain.Security;
using BeamTextileERP.Infrastructure.Accounting;
using BeamTextileERP.Infrastructure.Administration;
using BeamTextileERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Wpf;

public partial class JournalVoucherDialog : Window
{
    private readonly BeamDbContext _db;
    private readonly User _user;
    private readonly ObservableCollection<EntryLine> _lines = new();

    public JournalVoucherDialog(BeamDbContext db, User user)
    {
        InitializeComponent();
        _db = db;
        _user = user;
        DatePicker.SelectedDate = DateTime.Today;
        LinesGrid.ItemsSource = _lines;
        Loaded += async (_, _) => await InitAsync();
    }

    private async Task InitAsync()
    {
        var count = await _db.JournalVouchers.CountAsync() + 1;
        VoucherNoBox.Text = $"JV-{DateTime.Today:yyyyMM}-{count:D4}";

        var accounts = await _db.Accounts
            .Where(x => x.IsActive && x.IsPostingAccount)
            .OrderBy(x => x.Code)
            .ToListAsync();
        AccountBox.ItemsSource = accounts.Select(a => new AccountOption(a.Id, $"{a.Code} - {a.Name}")).ToList();
        AccountBox.DisplayMemberPath = nameof(AccountOption.Label);
        if (AccountBox.Items.Count > 0) AccountBox.SelectedIndex = 0;

        UpdateSummary();
    }

    private void AddLine_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = string.Empty;
        if (AccountBox.SelectedItem is not AccountOption account)
        {
            ErrorText.Text = "Select an account.";
            return;
        }
        if (!decimal.TryParse(DebitBox.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var debit) ||
            !decimal.TryParse(CreditBox.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var credit) ||
            debit < 0 || credit < 0)
        {
            ErrorText.Text = "Debit and credit must be non-negative numbers.";
            return;
        }
        if ((debit == 0 && credit == 0) || (debit > 0 && credit > 0))
        {
            ErrorText.Text = "Enter either a Debit OR a Credit amount for each line.";
            return;
        }

        _lines.Add(new EntryLine(account.Id, account.Label, LineDescBox.Text.Trim(), debit, credit));
        LineDescBox.Text = string.Empty;
        DebitBox.Text = "0";
        CreditBox.Text = "0";
        UpdateSummary();
    }

    private void RemoveLine_Click(object sender, RoutedEventArgs e)
    {
        if (LinesGrid.SelectedItem is EntryLine line)
        {
            _lines.Remove(line);
            UpdateSummary();
        }
    }

    private void UpdateSummary()
    {
        var dr = _lines.Sum(x => x.Debit);
        var cr = _lines.Sum(x => x.Credit);
        var diff = dr - cr;
        BalanceSummaryText.Text = $"Total Debit: PKR {dr:N2}  |  Total Credit: PKR {cr:N2}  |  Difference: PKR {diff:N2}";
    }

    private async void Post_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = string.Empty;
        if (string.IsNullOrWhiteSpace(VoucherNoBox.Text) || string.IsNullOrWhiteSpace(DescriptionBox.Text))
        {
            ErrorText.Text = "Voucher number and description are required.";
            return;
        }

        try
        {
            var service = new JournalPostingService(_db);
            var requests = _lines.Select(l => new JournalLineRequest(l.AccountId, l.Debit, l.Credit, l.Description)).ToList();
            await service.PostAsync(
                VoucherNoBox.Text.Trim(),
                DatePicker.SelectedDate ?? DateTime.Today,
                DescriptionBox.Text.Trim(),
                "Journal Voucher",
                null,
                requests);

            await ErpAuditLogger.LogAsync(
                _db,
                _user.Username,
                "Post",
                "Journal Vouchers",
                VoucherNoBox.Text.Trim(),
                $"Posted journal voucher {VoucherNoBox.Text.Trim()} ({requests.Count} lines, PKR {_lines.Sum(x => x.Debit):N2})");

            DialogResult = true;
        }
        catch (Exception ex)
        {
            ErrorText.Text = ex.Message;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private sealed record AccountOption(long Id, string Label);
    private sealed record EntryLine(long AccountId, string AccountDisplay, string Description, decimal Debit, decimal Credit);
}
