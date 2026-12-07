using System.Windows;
using System.Windows.Controls;
using BeamTextileERP.Domain.Administration;
using BeamTextileERP.Domain.Security;
using BeamTextileERP.Infrastructure.Administration;
using BeamTextileERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Wpf;

public partial class SettingsView : UserControl
{
    private readonly BeamDbContext _db;
    private readonly User _user;

    public SettingsView(BeamDbContext db, User user)
    {
        InitializeComponent();
        _db = db;
        _user = user;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var settings = await _db.AppSettings
            .OrderBy(x => x.Category)
            .ThenBy(x => x.Key)
            .ToListAsync();

        var map = settings.ToDictionary(x => x.Key, x => x.Value, StringComparer.OrdinalIgnoreCase);

        CompanyNameBox.Text = map.GetValueOrDefault("CompanyName", "Beam Textile Mills");
        NtnBox.Text = map.GetValueOrDefault("CompanyNtn", string.Empty);
        StrnBox.Text = map.GetValueOrDefault("CompanyStrn", string.Empty);
        CurrencyBox.Text = map.GetValueOrDefault("CurrencyCode", "PKR");
        SalesPrefixBox.Text = map.GetValueOrDefault("SalesInvoicePrefix", "SI-");
        PurchasePrefixBox.Text = map.GetValueOrDefault("PurchaseInvoicePrefix", "PI-");
        WarehouseBox.Text = map.GetValueOrDefault("DefaultWarehouse", "Main Warehouse");
        AutoPostBox.IsChecked = bool.TryParse(map.GetValueOrDefault("AutoPostInvoices", "true"), out var autoPost) && autoPost;

        SettingsGrid.ItemsSource = settings.Select(s => new SettingRow(
            s.Category,
            s.Key,
            s.Value,
            s.Description,
            (s.UpdatedAtUtc ?? s.CreatedAtUtc).ToString("dd-MMM-yyyy HH:mm"))).ToList();
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await UpsertAsync("Company", "CompanyName", CompanyNameBox.Text.Trim(), "Legal company name shown on vouchers and reports");
            await UpsertAsync("Company", "CompanyNtn", NtnBox.Text.Trim(), "National Tax Number (NTN)");
            await UpsertAsync("Company", "CompanyStrn", StrnBox.Text.Trim(), "Sales Tax Registration Number (STRN)");
            await UpsertAsync("Company", "CurrencyCode", string.IsNullOrWhiteSpace(CurrencyBox.Text) ? "PKR" : CurrencyBox.Text.Trim(), "Base functional accounting currency");
            await UpsertAsync("Operations", "SalesInvoicePrefix", string.IsNullOrWhiteSpace(SalesPrefixBox.Text) ? "SI-" : SalesPrefixBox.Text.Trim(), "Prefix for generated sales invoice numbers");
            await UpsertAsync("Operations", "PurchaseInvoicePrefix", string.IsNullOrWhiteSpace(PurchasePrefixBox.Text) ? "PI-" : PurchasePrefixBox.Text.Trim(), "Prefix for generated purchase invoice numbers");
            await UpsertAsync("Inventory", "DefaultWarehouse", string.IsNullOrWhiteSpace(WarehouseBox.Text) ? "Main Warehouse" : WarehouseBox.Text.Trim(), "Default warehouse for stock movements");
            await UpsertAsync("Accounting", "AutoPostInvoices", (AutoPostBox.IsChecked == true).ToString().ToLowerInvariant(), "Automatically post balanced journal vouchers on invoice save");

            await _db.SaveChangesAsync();
            await ErpAuditLogger.LogAsync(_db, _user.Username, "Config", "Settings", "SystemSettings", "Updated company and ERP settings");
            await LoadAsync();
            MessageBox.Show("Settings saved successfully.", "BEAM TEXTILE ERP", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Could not save settings: {ex.Message}", "BEAM TEXTILE ERP", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task UpsertAsync(string category, string key, string value, string description)
    {
        var existing = await _db.AppSettings.FirstOrDefaultAsync(x => x.Key == key);
        if (existing is null)
        {
            _db.AppSettings.Add(new AppSetting
            {
                Category = category,
                Key = key,
                Value = value,
                Description = description,
                UpdatedAtUtc = DateTime.UtcNow
            });
        }
        else
        {
            existing.Category = category;
            existing.Value = value;
            existing.Description = description;
            existing.UpdatedAtUtc = DateTime.UtcNow;
        }
    }

    private sealed record SettingRow(string Category, string Key, string Value, string Description, string UpdatedDisplay);
}
