using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using BeamTextileERP.Domain.Masters;
using BeamTextileERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Wpf;

public partial class SupplierView : UserControl
{
    private readonly BeamDbContext _db;
    public SupplierView(BeamDbContext db) { InitializeComponent(); _db = db; Loaded += async (_, _) => await LoadAsync(); }
    private async Task LoadAsync() => SupplierGrid.ItemsSource = await _db.Suppliers.OrderBy(x => x.Name).ToListAsync();
    private async void Add_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SupplierEditDialog(_db);
        if (dialog.ShowDialog() == true) await LoadAsync();
    }
    private async void SupplierGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (SupplierGrid.SelectedItem is Supplier supplier)
        {
            var dialog = new SupplierEditDialog(_db, supplier);
            if (dialog.ShowDialog() == true) await LoadAsync();
        }
    }
}
