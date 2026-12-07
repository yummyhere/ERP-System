using System.Windows;
using BeamTextileERP.Domain.Accounting;
using BeamTextileERP.Domain.Security;
using BeamTextileERP.Infrastructure.Administration;
using BeamTextileERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Wpf;

public partial class AccountEditDialog : Window
{
    private readonly BeamDbContext _db;
    private readonly User _user;
    private readonly Account? _existing;

    public AccountEditDialog(BeamDbContext db, User user, Account? existing = null)
    {
        InitializeComponent();
        _db = db;
        _user = user;
        _existing = existing;
        TypeBox.ItemsSource = Enum.GetValues<AccountType>();
        TypeBox.SelectedIndex = 0;
        Loaded += async (_, _) => await InitAsync();
    }

    private async Task InitAsync()
    {
        var parents = await _db.Accounts
            .Where(x => _existing == null || x.Id != _existing.Id)
            .OrderBy(x => x.Code)
            .ToListAsync();

        var items = new List<ParentOption> { new(null, "(None)") };
        items.AddRange(parents.Select(p => new ParentOption(p.Id, $"{p.Code} - {p.Name}")));
        ParentBox.ItemsSource = items;
        ParentBox.DisplayMemberPath = nameof(ParentOption.Label);
        ParentBox.SelectedValuePath = nameof(ParentOption.Id);
        ParentBox.SelectedIndex = 0;

        if (_existing is not null)
        {
            CodeBox.Text = _existing.Code;
            NameBox.Text = _existing.Name;
            TypeBox.SelectedItem = _existing.AccountType;
            ParentBox.SelectedValue = _existing.ParentAccountId;
            PostingBox.IsChecked = _existing.IsPostingAccount;
            ActiveBox.IsChecked = _existing.IsActive;
        }
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = string.Empty;
        if (string.IsNullOrWhiteSpace(CodeBox.Text) || string.IsNullOrWhiteSpace(NameBox.Text))
        {
            ErrorText.Text = "Account code and name are required.";
            return;
        }

        try
        {
            var code = CodeBox.Text.Trim();
            var account = _existing ?? new Account();
            if (_existing is null && await _db.Accounts.AnyAsync(x => x.Code == code))
                throw new InvalidOperationException("Account code already exists.");

            account.Code = code;
            account.Name = NameBox.Text.Trim();
            account.AccountType = (AccountType)(TypeBox.SelectedItem ?? AccountType.Assets);
            account.ParentAccountId = (long?)ParentBox.SelectedValue;
            account.IsPostingAccount = PostingBox.IsChecked == true;
            account.IsActive = ActiveBox.IsChecked == true;
            account.UpdatedAtUtc = DateTime.UtcNow;

            if (_existing is null)
                _db.Accounts.Add(account);

            await _db.SaveChangesAsync();
            await ErpAuditLogger.LogAsync(
                _db,
                _user.Username,
                _existing is null ? "Create" : "Update",
                "Chart of Accounts",
                account.Code,
                $"{(_existing is null ? "Created" : "Updated")} account {account.Code} - {account.Name}");

            DialogResult = true;
        }
        catch (Exception ex)
        {
            ErrorText.Text = ex.Message;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private sealed record ParentOption(long? Id, string Label);
}
