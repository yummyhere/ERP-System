using System.Windows;
using BeamTextileERP.Domain.Security;
using BeamTextileERP.Infrastructure.Administration;
using BeamTextileERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Wpf;

public partial class UserEditDialog : Window
{
    private readonly BeamDbContext _db;
    private readonly User _actor;
    private readonly User? _existing;

    public UserEditDialog(BeamDbContext db, User actor, User? existing = null)
    {
        InitializeComponent();
        _db = db;
        _actor = actor;
        _existing = existing;
        if (_existing is not null)
            PasswordLabel.Text = "New Password (leave blank to keep existing)";
        Loaded += async (_, _) => await InitAsync();
    }

    private async Task InitAsync()
    {
        var roles = await _db.Roles.OrderBy(x => x.Name).ToListAsync();
        RoleBox.ItemsSource = roles;
        RoleBox.DisplayMemberPath = nameof(Role.Name);
        RoleBox.SelectedValuePath = nameof(Role.Id);
        if (roles.Count > 0) RoleBox.SelectedIndex = 0;

        if (_existing is not null)
        {
            UsernameBox.Text = _existing.Username;
            UsernameBox.IsEnabled = false;
            DisplayNameBox.Text = _existing.DisplayName;
            RoleBox.SelectedValue = _existing.RoleId;
            ActiveBox.IsChecked = _existing.IsActive;
        }
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = string.Empty;
        if (string.IsNullOrWhiteSpace(UsernameBox.Text) || string.IsNullOrWhiteSpace(DisplayNameBox.Text) || RoleBox.SelectedValue is not long roleId)
        {
            ErrorText.Text = "Username, Display Name, and Role are required.";
            return;
        }
        if (_existing is null && string.IsNullOrWhiteSpace(PasswordBox.Password))
        {
            ErrorText.Text = "Password is required for a new user.";
            return;
        }

        try
        {
            var username = UsernameBox.Text.Trim();
            if (_existing is null && await _db.Users.AnyAsync(x => x.Username == username))
                throw new InvalidOperationException("Username already exists.");

            var user = _existing ?? new User { Username = username };
            user.DisplayName = DisplayNameBox.Text.Trim();
            user.RoleId = roleId;
            user.IsActive = ActiveBox.IsChecked == true;
            user.UpdatedAtUtc = DateTime.UtcNow;

            if (!string.IsNullOrWhiteSpace(PasswordBox.Password))
                user.PasswordHash = BCrypt.Net.BCrypt.EnhancedHashPassword(PasswordBox.Password, workFactor: 12);

            if (_existing is null)
                _db.Users.Add(user);

            await _db.SaveChangesAsync();
            await ErpAuditLogger.LogAsync(_db, _actor.Username, _existing is null ? "Create" : "Update", "User Management", user.Username,
                $"{(_existing is null ? "Created" : "Updated")} user {user.Username} ({user.DisplayName})");

            DialogResult = true;
        }
        catch (Exception ex)
        {
            ErrorText.Text = ex.Message;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
