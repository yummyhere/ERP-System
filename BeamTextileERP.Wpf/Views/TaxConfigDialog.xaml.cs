using System.Globalization;
using System.Windows;
using BeamTextileERP.Domain.Administration;
using BeamTextileERP.Domain.Security;
using BeamTextileERP.Infrastructure.Administration;
using BeamTextileERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Wpf;

public partial class TaxConfigDialog : Window
{
    private readonly BeamDbContext _db;
    private readonly User _user;
    private readonly TaxConfiguration? _existing;

    public TaxConfigDialog(BeamDbContext db, User user, TaxConfiguration? existing = null)
    {
        InitializeComponent();
        _db = db;
        _user = user;
        _existing = existing;
        TypeBox.ItemsSource = new[] { "Sales Tax", "Withholding Tax", "Income Tax", "Exempt" };
        TypeBox.SelectedIndex = 0;
        EffectiveDatePicker.SelectedDate = DateTime.Today;
        Loaded += async (_, _) => await InitAsync();
    }

    private async Task InitAsync()
    {
        var accounts = await _db.Accounts.Where(x => x.IsPostingAccount).OrderBy(x => x.Code).ToListAsync();
        var options = new List<AccountOption> { new(null, "(None)") };
        options.AddRange(accounts.Select(a => new AccountOption(a.Id, $"{a.Code} - {a.Name}")));
        AccountBox.ItemsSource = options;
        AccountBox.DisplayMemberPath = nameof(AccountOption.Label);
        AccountBox.SelectedValuePath = nameof(AccountOption.Id);
        AccountBox.SelectedIndex = 0;

        if (_existing is not null)
        {
            CodeBox.Text = _existing.Code;
            NameBox.Text = _existing.Name;
            TypeBox.SelectedItem = _existing.TaxType;
            RateBox.Text = _existing.RatePercent.ToString(CultureInfo.InvariantCulture);
            EffectiveDatePicker.SelectedDate = _existing.EffectiveFrom;
            AccountBox.SelectedValue = _existing.AccountId;
            DefaultBox.IsChecked = _existing.IsDefault;
            ActiveBox.IsChecked = _existing.IsActive;
            NotesBox.Text = _existing.Notes;
        }
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = string.Empty;
        if (string.IsNullOrWhiteSpace(CodeBox.Text) || string.IsNullOrWhiteSpace(NameBox.Text))
        {
            ErrorText.Text = "Tax code and name are required.";
            return;
        }
        if (!decimal.TryParse(RateBox.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var rate) || rate < 0 || rate > 100)
        {
            ErrorText.Text = "Rate must be between 0 and 100.";
            return;
        }

        try
        {
            var code = CodeBox.Text.Trim();
            if (_existing is null && await _db.TaxConfigurations.AnyAsync(x => x.Code == code))
                throw new InvalidOperationException("Tax code already exists.");

            var isDefault = DefaultBox.IsChecked == true;
            if (isDefault)
            {
                var others = await _db.TaxConfigurations.Where(x => x.IsDefault).ToListAsync();
                foreach (var o in others) o.IsDefault = false;
            }

            var tax = _existing ?? new TaxConfiguration();
            tax.Code = code;
            tax.Name = NameBox.Text.Trim();
            tax.TaxType = TypeBox.SelectedItem?.ToString() ?? "Sales Tax";
            tax.RatePercent = rate;
            tax.EffectiveFrom = EffectiveDatePicker.SelectedDate ?? DateTime.Today;
            tax.AccountId = (long?)AccountBox.SelectedValue;
            tax.IsDefault = isDefault;
            tax.IsActive = ActiveBox.IsChecked == true;
            tax.Notes = string.IsNullOrWhiteSpace(NotesBox.Text) ? null : NotesBox.Text.Trim();
            tax.UpdatedAtUtc = DateTime.UtcNow;

            if (_existing is null)
                _db.TaxConfigurations.Add(tax);

            await _db.SaveChangesAsync();
            await ErpAuditLogger.LogAsync(_db, _user.Username, _existing is null ? "Create" : "Update", "Tax Management", tax.Code,
                $"{(_existing is null ? "Created" : "Updated")} tax rule {tax.Code} ({tax.RatePercent:N2}%)");

            DialogResult = true;
        }
        catch (Exception ex)
        {
            ErrorText.Text = ex.Message;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private sealed record AccountOption(long? Id, string Label);
}
