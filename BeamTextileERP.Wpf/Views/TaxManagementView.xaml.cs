using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using BeamTextileERP.Domain.Administration;
using BeamTextileERP.Domain.Security;
using BeamTextileERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Wpf;

public partial class TaxManagementView : UserControl
{
    private readonly BeamDbContext _db;
    private readonly User _user;

    public TaxManagementView(BeamDbContext db, User user)
    {
        InitializeComponent();
        _db = db;
        _user = user;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var term = SearchBox.Text.Trim();
        var taxes = await _db.TaxConfigurations
            .Include(x => x.Account)
            .OrderBy(x => x.Code)
            .ToListAsync();

        var rows = taxes
            .Where(t => term.Length == 0 ||
                        t.Code.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                        t.Name.Contains(term, StringComparison.OrdinalIgnoreCase))
            .Select(t => new TaxRow(
                t,
                t.Code,
                t.Name,
                t.TaxType,
                t.RatePercent,
                t.Account is null ? "-" : $"{t.Account.Code} - {t.Account.Name}",
                t.EffectiveFrom,
                t.IsDefault,
                t.IsActive,
                t.Notes ?? "-"))
            .ToList();

        TaxGrid.ItemsSource = rows;
        SummaryText.Text = $"{rows.Count} tax rule(s) configured";
    }

    private async void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (IsLoaded) await LoadAsync();
    }

    private async void Add_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new TaxConfigDialog(_db, _user) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true) await LoadAsync();
    }

    private async void TaxGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (TaxGrid.SelectedItem is not TaxRow row) return;
        var dialog = new TaxConfigDialog(_db, _user, row.Entity) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true) await LoadAsync();
    }

    private sealed record TaxRow(
        TaxConfiguration Entity,
        string Code,
        string Name,
        string TaxType,
        decimal RatePercent,
        string AccountName,
        DateTime EffectiveFrom,
        bool IsDefault,
        bool IsActive,
        string Notes);
}
