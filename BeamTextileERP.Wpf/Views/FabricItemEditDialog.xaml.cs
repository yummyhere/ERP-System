using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using BeamTextileERP.Domain.Masters;
using BeamTextileERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Wpf;

public partial class FabricItemEditDialog : Window
{
    private readonly BeamDbContext _db;
    private readonly FabricItem? _existing;
    public FabricItemEditDialog(BeamDbContext db, FabricItem? existing = null)
    {
        InitializeComponent();
        _db = db; _existing = existing;
        if (existing is null) { UnitBox.SelectedIndex = 0; return; }
        CodeBox.Text = existing.Code; NameBox.Text = existing.Name; QualityBox.Text = existing.Quality;
        ConstructionBox.Text = existing.Construction; DesignBox.Text = existing.DesignReference; LotBox.Text = existing.LotNumber;
        UnitBox.Text = existing.BaseUnit; ReorderBox.Text = existing.ReorderLevel.ToString(CultureInfo.InvariantCulture);
        PurchaseBox.Text = existing.PurchaseRate.ToString(CultureInfo.InvariantCulture);
        SellingBox.Text = existing.SellingRate.ToString(CultureInfo.InvariantCulture); ActiveBox.IsChecked = existing.IsActive;
    }
    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(CodeBox.Text) || string.IsNullOrWhiteSpace(NameBox.Text))
        { ErrorText.Text = "Item code and fabric name are required."; return; }
        if (!decimal.TryParse(PurchaseBox.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var purchase) ||
            !decimal.TryParse(SellingBox.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var selling) ||
            !decimal.TryParse(ReorderBox.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var reorder))
        { ErrorText.Text = "Enter valid numeric rates."; return; }
        try
        {
            var item = _existing ?? new FabricItem();
            item.Code = CodeBox.Text.Trim(); item.Name = NameBox.Text.Trim(); item.Quality = QualityBox.Text.Trim();
            item.Construction = ConstructionBox.Text.Trim(); item.DesignReference = DesignBox.Text.Trim(); item.LotNumber = LotBox.Text.Trim();
            item.BaseUnit = ((ComboBoxItem)UnitBox.SelectedItem).Content.ToString()!; item.ReorderLevel = reorder;
            item.PurchaseRate = purchase; item.SellingRate = selling; item.IsActive = ActiveBox.IsChecked == true;
            item.UpdatedAtUtc = DateTime.UtcNow;
            if (_existing is null)
            {
                if (await _db.FabricItems.AnyAsync(x => x.Code == item.Code))
                    throw new InvalidOperationException("Fabric item code already exists.");
                _db.FabricItems.Add(item);
            }
            await _db.SaveChangesAsync();
            DialogResult = true;
        }
        catch (Exception ex) { ErrorText.Text = ex.Message; }
    }
    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
