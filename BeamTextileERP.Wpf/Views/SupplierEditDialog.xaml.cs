using System.Globalization;
using System.Windows;
using BeamTextileERP.Domain.Masters;
using BeamTextileERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Wpf;

public partial class SupplierEditDialog : Window
{
    private readonly BeamDbContext _db;
    private readonly Supplier? _existing;
    public SupplierEditDialog(BeamDbContext db, Supplier? existing = null)
    {
        InitializeComponent();
        _db = db;
        _existing = existing;
        if (existing is null) return;
        CodeBox.Text = existing.Code; NameBox.Text = existing.Name; ContactBox.Text = existing.ContactPerson;
        PhoneBox.Text = existing.Phone; AddressBox.Text = existing.Address; NtnBox.Text = existing.Ntn;
        StrnBox.Text = existing.Strn; TermsBox.Text = existing.PaymentTermsDays.ToString();
        OpeningBox.Text = existing.OpeningBalance.ToString(CultureInfo.InvariantCulture); ActiveBox.IsChecked = existing.IsActive;
    }
    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(CodeBox.Text) || string.IsNullOrWhiteSpace(NameBox.Text))
        { ErrorText.Text = "Supplier code and name are required."; return; }
        if (!int.TryParse(TermsBox.Text, out var terms) ||
            !decimal.TryParse(OpeningBox.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var opening))
        { ErrorText.Text = "Enter valid numeric values."; return; }
        try
        {
            var supplier = _existing ?? new Supplier();
            supplier.Code = CodeBox.Text.Trim(); supplier.Name = NameBox.Text.Trim();
            supplier.ContactPerson = ContactBox.Text.Trim(); supplier.Phone = PhoneBox.Text.Trim();
            supplier.Address = AddressBox.Text.Trim(); supplier.Ntn = NtnBox.Text.Trim(); supplier.Strn = StrnBox.Text.Trim();
            supplier.PaymentTermsDays = terms; supplier.OpeningBalance = opening; supplier.IsActive = ActiveBox.IsChecked == true;
            supplier.UpdatedAtUtc = DateTime.UtcNow;
            if (_existing is null)
            {
                if (await _db.Suppliers.AnyAsync(x => x.Code == supplier.Code))
                    throw new InvalidOperationException("Supplier code already exists.");
                _db.Suppliers.Add(supplier);
            }
            await _db.SaveChangesAsync();
            DialogResult = true;
        }
        catch (Exception ex) { ErrorText.Text = ex.Message; }
    }
    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
