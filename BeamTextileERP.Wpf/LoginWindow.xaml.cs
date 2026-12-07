using System.Windows;
using BeamTextileERP.Domain.Security;
using BeamTextileERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Wpf;

public partial class LoginWindow : Window
{
    private readonly BeamDbContext _db;

    public LoginWindow(BeamDbContext db)
    {
        InitializeComponent();
        _db = db;
    }

    private async void SignInButton_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = string.Empty;
        SignInButton.IsEnabled = false;

        try
        {
            var username = UsernameBox.Text.Trim();
            var user = await _db.Users.Include(x => x.Role)
                .SingleOrDefaultAsync(x => x.Username == username);

            if (user is null || !user.IsActive ||
                !BCrypt.Net.BCrypt.EnhancedVerify(PasswordBox.Password, user.PasswordHash))
            {
                ErrorText.Text = "Invalid username or password.";
                return;
            }

            var mainWindow = new MainWindow(_db, user);
            System.Windows.Application.Current.MainWindow = mainWindow;
            mainWindow.Show();
            Close();
        }
        catch (Exception ex)
        {
            ErrorText.Text = ex.Message;
        }
        finally
        {
            SignInButton.IsEnabled = true;
        }
    }
}
