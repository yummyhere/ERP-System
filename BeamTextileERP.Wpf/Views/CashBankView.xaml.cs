using System.Windows;
using System.Windows.Controls;
using BeamTextileERP.Domain.Accounting;
using BeamTextileERP.Domain.Operations;
using BeamTextileERP.Domain.Security;
using BeamTextileERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Wpf;

public partial class CashBankView : UserControl
{
    private readonly BeamDbContext _db;
    private readonly User _user;

    public CashBankView(BeamDbContext db, User user)
    {
        InitializeComponent();
        _db = db;
        _user = user;
        TypeFilterBox.ItemsSource = new[] { "All", "CashReceipt", "CashPayment", "BankReceipt", "BankPayment" };
        TypeFilterBox.SelectedIndex = 0;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var term = SearchBox.Text.Trim();
        var typeFilter = TypeFilterBox.SelectedItem?.ToString() ?? "All";

        var txns = await _db.CashBankTransactions
            .Include(x => x.Account)
            .Include(x => x.OffsetAccount)
            .OrderByDescending(x => x.TransactionDate)
            .ThenByDescending(x => x.Id)
            .ToListAsync();

        var filtered = txns
            .Where(t => (term.Length == 0 ||
                         t.VoucherNumber.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                         t.PartyName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                         t.Narration.Contains(term, StringComparison.OrdinalIgnoreCase)) &&
                        (typeFilter == "All" || t.TransactionType.ToString() == typeFilter))
            .Select(t => new TxnRow(
                t.VoucherNumber,
                t.TransactionDate,
                t.TransactionType.ToString(),
                $"{t.Account.Code} - {t.Account.Name}",
                $"{t.OffsetAccount.Code} - {t.OffsetAccount.Name}",
                t.PartyName,
                t.PaymentMethod,
                t.ReferenceNumber ?? "-",
                t.Amount,
                t.Narration))
            .ToList();

        TransactionsGrid.ItemsSource = filtered;

        var cashLines = await _db.JournalVoucherLines
            .Where(l => l.JournalVoucher.Status == VoucherStatus.Posted && l.Account.Code == "1100")
            .ToListAsync();
        var bankLines = await _db.JournalVoucherLines
            .Where(l => l.JournalVoucher.Status == VoucherStatus.Posted && l.Account.Code == "1200")
            .ToListAsync();

        CashBalanceText.Text = $"PKR {cashLines.Sum(l => l.Debit - l.Credit):N2}";
        BankBalanceText.Text = $"PKR {bankLines.Sum(l => l.Debit - l.Credit):N2}";

        var receipts = txns
            .Where(x => x.TransactionType is CashBankTransactionType.CashReceipt or CashBankTransactionType.BankReceipt)
            .Sum(x => x.Amount);
        var payments = txns
            .Where(x => x.TransactionType is CashBankTransactionType.CashPayment or CashBankTransactionType.BankPayment)
            .Sum(x => x.Amount);

        ReceiptsText.Text = $"PKR {receipts:N2}";
        PaymentsText.Text = $"PKR {payments:N2}";
    }

    private async void FilterChanged(object sender, EventArgs e)
    {
        if (IsLoaded) await LoadAsync();
    }

    private async void NewEntry_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new CashBankDialog(_db, _user) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true) await LoadAsync();
    }

    private sealed record TxnRow(
        string VoucherNumber,
        DateTime TransactionDate,
        string TransactionType,
        string AccountName,
        string OffsetAccountName,
        string PartyName,
        string PaymentMethod,
        string ReferenceNumber,
        decimal Amount,
        string Narration);
}
