using System.Globalization;
using System.Windows;
using BeamTextileERP.Application.Accounting;
using BeamTextileERP.Domain.Operations;
using BeamTextileERP.Domain.Security;
using BeamTextileERP.Infrastructure.Accounting;
using BeamTextileERP.Infrastructure.Administration;
using BeamTextileERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Wpf;

public partial class CashBankDialog : Window
{
    private readonly BeamDbContext _db;
    private readonly User _user;

    public CashBankDialog(BeamDbContext db, User user)
    {
        InitializeComponent();
        _db = db;
        _user = user;
        DatePicker.SelectedDate = DateTime.Today;
        TypeBox.ItemsSource = Enum.GetValues<CashBankTransactionType>();
        TypeBox.SelectedIndex = 0;
        MethodBox.ItemsSource = new[] { "Cash", "Cheque", "Bank Transfer", "Online / IBFT" };
        MethodBox.SelectedIndex = 0;
        Loaded += async (_, _) => await InitAsync();
    }

    private async Task InitAsync()
    {
        var count = await _db.CashBankTransactions.CountAsync() + 1;
        VoucherNoBox.Text = $"CB-{DateTime.Today:yyyyMM}-{count:D4}";

        var postingAccounts = await _db.Accounts
            .Where(x => x.IsActive && x.IsPostingAccount)
            .OrderBy(x => x.Code)
            .ToListAsync();

        var cashBankAccounts = postingAccounts
            .Where(x => x.Code.StartsWith("11") || x.Code.StartsWith("12"))
            .Select(x => new AccountOption(x.Id, $"{x.Code} - {x.Name}"))
            .ToList();
        if (cashBankAccounts.Count == 0)
            cashBankAccounts = postingAccounts.Select(x => new AccountOption(x.Id, $"{x.Code} - {x.Name}")).ToList();

        var allOptions = postingAccounts.Select(x => new AccountOption(x.Id, $"{x.Code} - {x.Name}")).ToList();

        AccountBox.ItemsSource = cashBankAccounts;
        AccountBox.DisplayMemberPath = nameof(AccountOption.Label);
        if (cashBankAccounts.Count > 0) AccountBox.SelectedIndex = 0;

        OffsetAccountBox.ItemsSource = allOptions;
        OffsetAccountBox.DisplayMemberPath = nameof(AccountOption.Label);
        var defaultOffset = allOptions.FindIndex(x => x.Label.StartsWith("1300"));
        OffsetAccountBox.SelectedIndex = defaultOffset >= 0 ? defaultOffset : (allOptions.Count > 0 ? 0 : -1);
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = string.Empty;
        if (AccountBox.SelectedItem is not AccountOption cashBankAcc ||
            OffsetAccountBox.SelectedItem is not AccountOption offsetAcc ||
            string.IsNullOrWhiteSpace(VoucherNoBox.Text) ||
            string.IsNullOrWhiteSpace(PartyBox.Text))
        {
            ErrorText.Text = "Voucher #, Cash/Bank Account, Offset Account, and Party Name are required.";
            return;
        }
        if (!decimal.TryParse(AmountBox.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount) || amount <= 0)
        {
            ErrorText.Text = "Amount must be greater than zero.";
            return;
        }

        try
        {
            var voucherNo = VoucherNoBox.Text.Trim();
            if (await _db.CashBankTransactions.AnyAsync(x => x.VoucherNumber == voucherNo))
                throw new InvalidOperationException("Voucher number already exists.");

            var type = (CashBankTransactionType)(TypeBox.SelectedItem ?? CashBankTransactionType.CashReceipt);
            var date = DatePicker.SelectedDate ?? DateTime.Today;
            var narration = string.IsNullOrWhiteSpace(NarrationBox.Text)
                ? $"{type} - {PartyBox.Text.Trim()}"
                : NarrationBox.Text.Trim();

            var txn = new CashBankTransaction
            {
                VoucherNumber = voucherNo,
                TransactionDate = date,
                TransactionType = type,
                AccountId = cashBankAcc.Id,
                OffsetAccountId = offsetAcc.Id,
                PartyName = PartyBox.Text.Trim(),
                PaymentMethod = MethodBox.SelectedItem?.ToString() ?? "Cash",
                ReferenceNumber = string.IsNullOrWhiteSpace(RefBox.Text) ? null : RefBox.Text.Trim(),
                Amount = amount,
                Narration = narration
            };

            _db.CashBankTransactions.Add(txn);
            await _db.SaveChangesAsync();

            var isReceipt = type is CashBankTransactionType.CashReceipt or CashBankTransactionType.BankReceipt;
            var lines = isReceipt
                ? new[]
                {
                    new JournalLineRequest(cashBankAcc.Id, amount, 0m, narration),
                    new JournalLineRequest(offsetAcc.Id, 0m, amount, narration)
                }
                : new[]
                {
                    new JournalLineRequest(offsetAcc.Id, amount, 0m, narration),
                    new JournalLineRequest(cashBankAcc.Id, 0m, amount, narration)
                };

            var posting = new JournalPostingService(_db);
            await posting.PostAsync(voucherNo, date, narration, "Cash & Bank", txn.Id, lines);

            await ErpAuditLogger.LogAsync(_db, _user.Username, "Post", "Cash & Bank", voucherNo, $"{type} of PKR {amount:N2} ({txn.PartyName})");
            DialogResult = true;
        }
        catch (Exception ex)
        {
            ErrorText.Text = ex.Message;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private sealed record AccountOption(long Id, string Label);
}
