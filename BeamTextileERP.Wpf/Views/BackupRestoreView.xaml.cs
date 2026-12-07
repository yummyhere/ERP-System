using System.IO;
using System.Windows;
using System.Windows.Controls;
using BeamTextileERP.Domain.Administration;
using BeamTextileERP.Domain.Security;
using BeamTextileERP.Infrastructure.Administration;
using BeamTextileERP.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;

namespace BeamTextileERP.Wpf;

public partial class BackupRestoreView : UserControl
{
    private readonly BeamDbContext _db;
    private readonly User _user;

    public BackupRestoreView(BeamDbContext db, User user)
    {
        InitializeComponent();
        _db = db;
        _user = user;
        Loaded += async (_, _) => await LoadAsync();
    }

    private static string GetDatabasePath() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BeamTextileERP", "BeamTextileERP.db");

    private static string GetBackupDirectory() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BeamTextileERP", "Backups");

    private async Task LoadAsync()
    {
        var dbPath = GetDatabasePath();
        var sizeKb = File.Exists(dbPath) ? new FileInfo(dbPath).Length / 1024.0 : 0.0;
        DatabaseInfoText.Text = $"{dbPath}  ({sizeKb:N1} KB)";

        var records = await _db.BackupRecords
            .OrderByDescending(x => x.BackupDateUtc)
            .ToListAsync();

        BackupsGrid.ItemsSource = records.Select(r => new BackupRow(
            r.BackupDateUtc,
            r.FileName,
            r.FileSizeBytes / 1024.0,
            r.CreatedBy,
            r.FilePath,
            r.Notes ?? "-")).ToList();
    }

    private async void Backup_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var backupDir = GetBackupDirectory();
            Directory.CreateDirectory(backupDir);

            var fileName = $"BeamTextileERP_{DateTime.Now:yyyyMMdd_HHmmss}.db";
            var targetPath = Path.Combine(backupDir, fileName);

            var sourcePath = GetDatabasePath();
            if (!File.Exists(sourcePath))
                throw new FileNotFoundException("Active database file not found.", sourcePath);

            using (var sourceConn = new SqliteConnection($"Data Source={sourcePath}"))
            using (var destConn = new SqliteConnection($"Data Source={targetPath}"))
            {
                await sourceConn.OpenAsync();
                await destConn.OpenAsync();
                sourceConn.BackupDatabase(destConn);
            }

            var size = new FileInfo(targetPath).Length;
            _db.BackupRecords.Add(new BackupRecord
            {
                BackupDateUtc = DateTime.UtcNow,
                FileName = fileName,
                FilePath = targetPath,
                FileSizeBytes = size,
                CreatedBy = _user.Username,
                Notes = "Manual SQLite backup"
            });
            await _db.SaveChangesAsync();

            await ErpAuditLogger.LogAsync(_db, _user.Username, "Backup", "Backup & Restore", fileName, $"Created database backup ({size / 1024.0:N1} KB)");
            await LoadAsync();
            MessageBox.Show($"Backup saved to:{Environment.NewLine}{targetPath}", "BEAM TEXTILE ERP", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Backup failed: {ex.Message}", "BEAM TEXTILE ERP", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void Restore_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            InitialDirectory = Directory.Exists(GetBackupDirectory()) ? GetBackupDirectory() : Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            Filter = "SQLite Backup (*.db)|*.db|All Files (*.*)|*.*"
        };
        if (dialog.ShowDialog() != true) return;

        var confirm = MessageBox.Show(
            "Restoring a backup replaces the active database. Continue?",
            "Confirm Restore",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        try
        {
            var targetPath = GetDatabasePath();
            using (var sourceConn = new SqliteConnection($"Data Source={dialog.FileName}"))
            using (var destConn = new SqliteConnection($"Data Source={targetPath}"))
            {
                await sourceConn.OpenAsync();
                await destConn.OpenAsync();
                sourceConn.BackupDatabase(destConn);
            }

            await ErpAuditLogger.LogAsync(_db, _user.Username, "Restore", "Backup & Restore", Path.GetFileName(dialog.FileName),
                $"Restored database from {dialog.FileName}");
            await LoadAsync();
            MessageBox.Show("Database restored successfully. Please restart the application to reload all cached data.",
                "BEAM TEXTILE ERP", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Restore failed: {ex.Message}", "BEAM TEXTILE ERP", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private sealed record BackupRow(
        DateTime BackupDateUtc,
        string FileName,
        double SizeKb,
        string CreatedBy,
        string FilePath,
        string Notes);
}
