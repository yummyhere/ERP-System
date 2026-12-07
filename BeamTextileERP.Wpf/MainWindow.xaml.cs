using System;
using System.Windows;
using System.Windows.Controls;
using BeamTextileERP.Domain.Security;
using BeamTextileERP.Infrastructure.Persistence;

namespace BeamTextileERP.Wpf;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private readonly BeamDbContext _db;
    private readonly User _user;

    public MainWindow(BeamDbContext db, User user)
    {
        InitializeComponent();
        _db = db;
        _user = user;
        UserNameText.Text = $"{user.DisplayName} ({user.Role.Name})";
        PageHost.Content = new DashboardView(db);
        SetActiveNavigation("Dashboard");
    }

    private void Navigation_Click(object sender, RoutedEventArgs e)
    {
        var button = (Button)sender;
        var title = button.Content.ToString() ?? "Workspace";
        SetActiveNavigation(title);
        PageTitle.Text = title;
        PageHost.Content = title switch
        {
            "Dashboard" => new DashboardView(_db),
            "Customers" => new CustomerView(_db),
            "Suppliers" => new SupplierView(_db),
            "Fabric Items" => new FabricItemView(_db),
            "Chart of Accounts" => new ChartOfAccountsView(_db, _user),
            "Sales Invoice" => new SalesInvoiceView(_db, _user),
            "Purchase Invoice" => new PurchaseInvoiceView(_db, _user),
            "Inventory" => new InventoryView(_db, _user),
            "Processing" => new ProcessingView(_db, _user),
            "Cash & Bank" => new CashBankView(_db, _user),
            "Journal Vouchers" => new JournalVoucherView(_db, _user),
            "General Ledger" => new GeneralLedgerView(_db),
            "Trial Balance" => new TrialBalanceView(_db),
            "Reports" => new ReportsView(_db),
            "Tax Management" => new TaxManagementView(_db, _user),
            "User Management" => new UserManagementView(_db, _user),
            "Audit Logs" => new AuditLogsView(_db),
            "Backup & Restore" => new BackupRestoreView(_db, _user),
            "Settings" => new SettingsView(_db, _user),
            _ => new ModuleView(title, _user)
        };
    }

    private void SetActiveNavigation(string title)
    {
        var navigationTitles = new HashSet<string>
        {
            "Dashboard", "Customers", "Suppliers", "Fabric Items", "Chart of Accounts",
            "Sales Invoice", "Purchase Invoice", "Inventory", "Processing", "Cash & Bank",
            "Journal Vouchers", "General Ledger", "Trial Balance", "Reports",
            "Tax Management", "User Management", "Audit Logs", "Backup & Restore", "Settings"
        };

        foreach (var child in FindVisualChildren<Button>(this))
        {
            var buttonTitle = child.Content?.ToString();
            if (!navigationTitles.Contains(buttonTitle ?? string.Empty)) continue;

            if (buttonTitle == title)
            {
                child.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(39, 113, 145));
                child.Foreground = System.Windows.Media.Brushes.White;
                child.FontWeight = FontWeights.SemiBold;
            }
            else
            {
                child.Background = System.Windows.Media.Brushes.Transparent;
                child.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(220, 232, 239));
                child.FontWeight = FontWeights.Normal;
            }
        }
    }

    private static IEnumerable<T> FindVisualChildren<T>(DependencyObject parent) where T : DependencyObject
    {
        for (var i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
            if (child is T target) yield return target;
            foreach (var descendant in FindVisualChildren<T>(child)) yield return descendant;
        }
    }

    private void SignOut_Click(object sender, RoutedEventArgs e)
    {
        var login = new LoginWindow(_db);
        System.Windows.Application.Current.MainWindow = login;
        login.Show();
        Close();
    }
}