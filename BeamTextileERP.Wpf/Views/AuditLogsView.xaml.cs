using System.Windows;
using System.Windows.Controls;
using BeamTextileERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Wpf;

public partial class AuditLogsView : UserControl
{
    private readonly BeamDbContext _db;

    public AuditLogsView(BeamDbContext db)
    {
        InitializeComponent();
        _db = db;
        ActionFilterBox.ItemsSource = new[] { "All", "Create", "Update", "Post", "Backup", "Restore", "Config" };
        ActionFilterBox.SelectedIndex = 0;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var term = SearchBox.Text.Trim();
        var actionFilter = ActionFilterBox.SelectedItem?.ToString() ?? "All";

        var logs = await _db.AuditLogs
            .OrderByDescending(x => x.TimestampUtc)
            .Take(500)
            .ToListAsync();

        var filtered = logs
            .Where(l => (term.Length == 0 ||
                         l.Username.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                         l.Module.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                         l.Reference.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                         l.Details.Contains(term, StringComparison.OrdinalIgnoreCase)) &&
                        (actionFilter == "All" || l.Action.Equals(actionFilter, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        AuditGrid.ItemsSource = filtered;
        SummaryText.Text = $"Showing {filtered.Count} audit event(s)";
    }

    private async void FilterChanged(object sender, EventArgs e)
    {
        if (IsLoaded) await LoadAsync();
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e) => await LoadAsync();
}
