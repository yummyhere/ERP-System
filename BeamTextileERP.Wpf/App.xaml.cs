using System.IO;
using System.Windows;
using System.Windows.Threading;
using BeamTextileERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace BeamTextileERP.Wpf;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : System.Windows.Application
{
    private IHost? _host;
    private IServiceScope? _scope;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += OnDispatcherUnhandledException;
        try
        {
            var dataDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "BeamTextileERP");
            Directory.CreateDirectory(dataDirectory);

            var databasePath = Path.Combine(dataDirectory, "BeamTextileERP.db");
            var connectionString = $"Data Source={databasePath}";

            _host = Host.CreateDefaultBuilder()
                .ConfigureServices(services =>
                {
                    services.AddDbContext<BeamDbContext>(options => options.UseSqlite(connectionString));
                })
                .Build();

            await _host.StartAsync();

            _scope = _host.Services.CreateScope();
            var db = _scope.ServiceProvider.GetRequiredService<BeamDbContext>();
            await DatabaseInitializer.InitializeAsync(db);

            var login = new LoginWindow(db);
            MainWindow = login;
            login.Show();
        }
        catch (Exception ex)
        {
            ShowApplicationError("The application could not start.", ex);
            Shutdown(1);
        }
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        _scope?.Dispose();
        if (_host is not null)
        {
            await _host.StopAsync();
            _host.Dispose();
        }
        base.OnExit(e);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        ShowApplicationError("The application encountered an unexpected error.", e.Exception);
        e.Handled = true;
    }

    private static void ShowApplicationError(string message, Exception exception)
    {
        var details = $"{message}{Environment.NewLine}{Environment.NewLine}{exception.Message}";
        try
        {
            var logDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "BeamTextileERP");
            Directory.CreateDirectory(logDirectory);
            File.AppendAllText(
                Path.Combine(logDirectory, "application-errors.log"),
                $"{DateTimeOffset.Now:O} {details}{Environment.NewLine}{exception}{Environment.NewLine}{Environment.NewLine}");
            details += $"{Environment.NewLine}{Environment.NewLine}Details saved to %LOCALAPPDATA%\\BeamTextileERP\\application-errors.log";
        }
        catch (IOException)
        {
            details += $"{Environment.NewLine}{Environment.NewLine}The error log could not be written.";
        }

        MessageBox.Show(details, "BEAM TEXTILE ERP", MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
