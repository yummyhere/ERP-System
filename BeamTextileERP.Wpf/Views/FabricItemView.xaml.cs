using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using BeamTextileERP.Domain.Masters;
using BeamTextileERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Wpf;

public partial class FabricItemView : UserControl
{
    private readonly BeamDbContext _db;
    public FabricItemView(BeamDbContext db) { InitializeComponent(); _db = db; Loaded += async (_, _) => await LoadAsync(); }
    private async Task LoadAsync() => ItemGrid.ItemsSource = await _db.FabricItems.OrderBy(x => x.Name).ToListAsync();
    private async void Add_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new FabricItemEditDialog(_db);
        if (dialog.ShowDialog() == true) await LoadAsync();
    }
    private async void ItemGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ItemGrid.SelectedItem is FabricItem item)
        {
            var dialog = new FabricItemEditDialog(_db, item);
            if (dialog.ShowDialog() == true) await LoadAsync();
        }
    }
}
