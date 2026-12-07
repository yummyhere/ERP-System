using System.Globalization;
using System.Windows;
using BeamTextileERP.Domain.Masters;
using BeamTextileERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Wpf;

public partial class CustomerEditDialog : Window
{
    private readonly BeamDbContext _db;
    private readonly Customer? _existing;

    public CustomerEditDialog(BeamDbContext db, Customer? existing = null)
    {
        InitializeComponent();
        _db = db;
        _existing = existing;
        if (existing is not null)
        {
            CodeBox.Text = existing.Code;
            NameBox.Text = existing.Name;
            ContactBox.Text = existing.ContactPerson;
            PhoneBox.Text = existing.Phone;
            AddressBox.Text = existing.Address;
            CityBox.Text = existing.City;
            NtnBox.Text = existing.Ntn;
            StrnBox.Text = existing.Strn;
            CreditLimitBox.Text = existing.CreditLimit.ToString(CultureInfo.InvariantCulture);
            CreditDaysBox.Text = existing.CreditDays.ToString(CultureInfo.InvariantCulture);
            OpeningBalanceBox.Text = existing.OpeningBalance.ToString(CultureInfo.InvariantCulture);
            ActiveBox.IsChecked = existing.IsActive;
        }
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = string.Empty;
        if (string.IsNullOrWhiteSpace(CodeBox.Text) || string.IsNullOrWhiteSpace(NameBox.Text))
        {
            ErrorText.Text = "Customer code and name are required.";
            return;
        }
        if (!decimal.TryParse(CreditLimitBox.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var creditLimit) ||
            !int.TryParse(CreditDaysBox.Text, out var creditDays) ||
            !decimal.TryParse(OpeningBalanceBox.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var openingBalance))
        {
            ErrorText.Text = "Enter valid numeric values.";
            return;
        }

        try
        {
            var customer = _existing ?? new Customer();
            customer.Code = CodeBox.Text.Trim();
            customer.Name = NameBox.Text.Trim();
            customer.ContactPerson = string.IsNullOrWhiteSpace(ContactBox.Text) ? null : ContactBox.Text.Trim();
            customer.Phone = string.IsNullOrWhiteSpace(PhoneBox.Text) ? null : PhoneBox.Text.Trim();
            customer.Address = string.IsNullOrWhiteSpace(AddressBox.Text) ? null : AddressBox.Text.Trim();
            customer.City = string.IsNullOrWhiteSpace(CityBox.Text) ? null : CityBox.Text.Trim();
            customer.Ntn = string.IsNullOrWhiteSpace(NtnBox.Text) ? null : NtnBox.Text.Trim();
            customer.Strn = string.IsNullOrWhiteSpace(StrnBox.Text) ? null : StrnBox.Text.Trim();
            customer.CreditLimit = creditLimit;
            customer.CreditDays = creditDays;
            customer.OpeningBalance = openingBalance;
            customer.IsActive = ActiveBox.IsChecked == true;
            customer.UpdatedAtUtc = DateTime.UtcNow;

            if (_existing is null)
            {
                if (await _db.Customers.AnyAsync(x => x.Code == customer.Code))
                    throw new InvalidOperationException("Customer code already exists.");
                _db.Customers.Add(customer);
            }

            await _db.SaveChangesAsync();
            DialogResult = true;
        }
        catch (Exception ex)
        {
            ErrorText.Text = ex.Message;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
