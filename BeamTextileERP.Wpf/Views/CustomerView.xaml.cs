using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using BeamTextileERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Wpf;

public partial class CustomerView : UserControl
{
    private readonly BeamDbContext _db;

    public CustomerView(BeamDbContext db)
    {
        InitializeComponent();
        _db = db;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var term = SearchBox.Text.Trim();
        CustomerGrid.ItemsSource = await _db.Customers
            .Where(x => term.Length == 0 || x.Code.Contains(term) || x.Name.Contains(term))
            .OrderBy(x => x.Name).ToListAsync();
    }

    private async void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (IsLoaded) await LoadAsync();
    }

    private async void Add_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new CustomerEditDialog(_db);
        if (dialog.ShowDialog() == true) await LoadAsync();
    }

    private async void CustomerGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (CustomerGrid.SelectedItem is null) return;
        var dialog = new CustomerEditDialog(_db, (Domain.Masters.Customer)CustomerGrid.SelectedItem);
        if (dialog.ShowDialog() == true) await LoadAsync();
    }
}
