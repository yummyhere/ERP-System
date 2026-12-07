using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using BeamTextileERP.Domain.Security;
using BeamTextileERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Wpf;

public partial class UserManagementView : UserControl
{
    private readonly BeamDbContext _db;
    private readonly User _currentUser;

    public UserManagementView(BeamDbContext db, User currentUser)
    {
        InitializeComponent();
        _db = db;
        _currentUser = currentUser;
        AddUserButton.IsEnabled = string.Equals(_currentUser.Role.Name, "ADMIN", StringComparison.OrdinalIgnoreCase);
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var term = SearchBox.Text.Trim();
        var users = await _db.Users
            .Include(x => x.Role)
            .OrderBy(x => x.Username)
            .ToListAsync();

        var rows = users
            .Where(u => term.Length == 0 ||
                        u.Username.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                        u.DisplayName.Contains(term, StringComparison.OrdinalIgnoreCase))
            .Select(u => new UserRow(
                u,
                u.Username,
                u.DisplayName,
                u.Role.Name,
                u.Role.Description,
                u.IsActive,
                u.CreatedAtUtc))
            .ToList();

        UsersGrid.ItemsSource = rows;
        SummaryText.Text = AddUserButton.IsEnabled
            ? $"{rows.Count} user(s)  |  Double-click a user to edit or reset password"
            : $"{rows.Count} user(s)  |  Admin role required to modify users";
    }

    private async void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (IsLoaded) await LoadAsync();
    }

    private async void Add_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new UserEditDialog(_db, _currentUser) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true) await LoadAsync();
    }

    private async void UsersGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (!AddUserButton.IsEnabled) return;
        if (UsersGrid.SelectedItem is not UserRow row) return;
        var dialog = new UserEditDialog(_db, _currentUser, row.Entity) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true) await LoadAsync();
    }

    private sealed record UserRow(
        User Entity,
        string Username,
        string DisplayName,
        string RoleName,
        string RoleDescription,
        bool IsActive,
        DateTime CreatedAtUtc);
}
