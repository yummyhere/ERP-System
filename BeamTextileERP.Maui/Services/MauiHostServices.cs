using System.Security.Claims;
using BeamTextileERP.Application.Security;
using BeamTextileERP.Domain.Administration;
using BeamTextileERP.Domain.Security;
using BeamTextileERP.Infrastructure.Administration;
using BeamTextileERP.Infrastructure.Persistence;
using BeamTextileERP.Shared.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Maui.Services;

public sealed class MauiAuthenticationStateProvider : AuthenticationStateProvider
{
    private ClaimsPrincipal _currentUser = new(new ClaimsIdentity());

    public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
        Task.FromResult(new AuthenticationState(_currentUser));

    public void SetUser(User? user)
    {
        if (user is null)
        {
            _currentUser = new ClaimsPrincipal(new ClaimsIdentity());
        }
        else
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Name, user.DisplayName),
                new("username", user.Username),
                new(ClaimTypes.Role, user.Role?.Name ?? "")
            };
            _currentUser = new ClaimsPrincipal(new ClaimsIdentity(claims, "MauiLocal"));
        }

        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }
}

public sealed class MauiSessionService(
    IAuthenticationService authenticationService,
    MauiAuthenticationStateProvider authStateProvider,
    NavigationManager navigation) : IErpSessionService
{
    public bool UsesHttpFormLogin => false;

    public async Task<bool> SignInAsync(string username, string password)
    {
        var user = await authenticationService.AuthenticateAsync(username, password);
        if (user is null)
        {
            return false;
        }

        authStateProvider.SetUser(user);
        return true;
    }

    public Task SignOutAsync()
    {
        authStateProvider.SetUser(null);
        navigation.NavigateTo("/login");
        return Task.CompletedTask;
    }
}

public sealed class MauiExportLauncher(
    BeamDbContext db,
    WebDatabaseOptions dbOptions,
    AuthenticationStateProvider authStateProvider) : IErpExportLauncher
{
    public async Task DownloadGeneralLedgerExcelAsync()
    {
        var (headers, rows) = await WebReportBuilder.BuildGeneralLedgerAsync(db);
        var bytes = WebExportHelper.BuildExcel("General Ledger", headers, rows);
        await ShareBytesAsync(bytes, $"GeneralLedger_{DateTime.UtcNow:yyyyMMdd}.xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
    }

    public async Task DownloadTrialBalanceExcelAsync()
    {
        var (headers, rows) = await WebReportBuilder.BuildTrialBalanceAsync(db);
        var bytes = WebExportHelper.BuildExcel("Trial Balance", headers, rows);
        await ShareBytesAsync(bytes, $"TrialBalance_{DateTime.UtcNow:yyyyMMdd}.xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
    }

    public async Task DownloadReportExcelAsync(string reportType)
    {
        var report = await WebReportBuilder.BuildAsync(db, reportType);
        var bytes = WebExportHelper.BuildExcel(report.ReportType, report.Headers, report.Rows);
        var safeFile = report.ReportType.Replace(" ", "").Replace("&", "And");
        await ShareBytesAsync(bytes, $"{safeFile}_{DateTime.UtcNow:yyyyMMdd}.xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
    }

    public async Task DownloadReportPdfAsync(string reportType)
    {
        var report = await WebReportBuilder.BuildAsync(db, reportType);
        var bytes = WebExportHelper.BuildTablePdf(report.ReportType, report.SummaryText, report.Headers, report.Rows);
        var safeFile = report.ReportType.Replace(" ", "").Replace("&", "And");
        await ShareBytesAsync(bytes, $"{safeFile}_{DateTime.UtcNow:yyyyMMdd}.pdf", "application/pdf");
    }

    public async Task DownloadSalesInvoicePdfAsync(long invoiceId)
    {
        var invoice = await db.SalesInvoices
            .Include(x => x.Customer)
            .Include(x => x.Lines).ThenInclude(l => l.FabricItem)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == invoiceId);
        if (invoice is null) return;

        var settings = await db.AppSettings.AsNoTracking().ToDictionaryAsync(x => x.Key, x => x.Value);
        var companyName = settings.GetValueOrDefault("CompanyName", "BEAM TEXTILE ERP");
        var companyNtn = settings.GetValueOrDefault("CompanyNtn", "-");
        var companyStrn = settings.GetValueOrDefault("CompanyStrn", "-");
        var addr = string.Join(", ", new[] { invoice.Customer.Address, invoice.Customer.City }.Where(x => !string.IsNullOrWhiteSpace(x)));
        var lines = invoice.Lines.Select(l => new WebInvoicePdfLine(l.FabricItem.Code, l.FabricItem.Name, l.FabricItem.BaseUnit, l.Quantity, l.UnitPrice, l.LineTotal)).ToList();

        var bytes = WebExportHelper.BuildInvoicePdf(
            companyName, companyNtn, companyStrn,
            "SALES INVOICE", invoice.InvoiceNumber, invoice.InvoiceDate, invoice.DueDate,
            "Bill To", invoice.Customer.Name, addr,
            invoice.Subtotal, invoice.TaxRate, invoice.TaxAmount, invoice.TotalAmount,
            invoice.ReceivedAmount, invoice.Status.ToString(), lines);

        await ShareBytesAsync(bytes, $"SalesInvoice_{invoice.InvoiceNumber}.pdf", "application/pdf");
    }

    public async Task DownloadPurchaseInvoicePdfAsync(long invoiceId)
    {
        var invoice = await db.PurchaseInvoices
            .Include(x => x.Supplier)
            .Include(x => x.Lines).ThenInclude(l => l.FabricItem)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == invoiceId);
        if (invoice is null) return;

        var settings = await db.AppSettings.AsNoTracking().ToDictionaryAsync(x => x.Key, x => x.Value);
        var companyName = settings.GetValueOrDefault("CompanyName", "BEAM TEXTILE ERP");
        var companyNtn = settings.GetValueOrDefault("CompanyNtn", "-");
        var companyStrn = settings.GetValueOrDefault("CompanyStrn", "-");
        var lines = invoice.Lines.Select(l => new WebInvoicePdfLine(l.FabricItem.Code, l.FabricItem.Name, l.FabricItem.BaseUnit, l.Quantity, l.UnitCost, l.LineTotal)).ToList();

        var bytes = WebExportHelper.BuildInvoicePdf(
            companyName, companyNtn, companyStrn,
            "PURCHASE INVOICE", invoice.InvoiceNumber, invoice.InvoiceDate, invoice.DueDate,
            "Supplier", invoice.Supplier.Name, invoice.Supplier.Address ?? string.Empty,
            invoice.Subtotal, invoice.TaxRate, invoice.TaxAmount, invoice.TotalAmount,
            invoice.PaidAmount, invoice.Status.ToString(), lines);

        await ShareBytesAsync(bytes, $"PurchaseInvoice_{invoice.InvoiceNumber}.pdf", "application/pdf");
    }

    public async Task DownloadBackupAsync()
    {
        if (!File.Exists(dbOptions.DatabasePath)) return;

        var fileName = $"BeamTextileERP_{DateTime.UtcNow:yyyyMMdd_HHmmss}.db";
        var tempBackupPath = Path.Combine(FileSystem.CacheDirectory, fileName);

        using (var sourceConn = new SqliteConnection($"Data Source={dbOptions.DatabasePath}"))
        using (var destConn = new SqliteConnection($"Data Source={tempBackupPath}"))
        {
            await sourceConn.OpenAsync();
            await destConn.OpenAsync();
            sourceConn.BackupDatabase(destConn);
        }

        var fileInfo = new FileInfo(tempBackupPath);
        var authState = await authStateProvider.GetAuthenticationStateAsync();
        var username = authState.User.FindFirst("username")?.Value ?? authState.User.Identity?.Name ?? "admin";
        db.BackupRecords.Add(new BackupRecord
        {
            BackupDateUtc = DateTime.UtcNow,
            FileName = fileName,
            FilePath = tempBackupPath,
            FileSizeBytes = fileInfo.Length,
            CreatedBy = username,
            Notes = "MAUI SQLite backup export"
        });
        await db.SaveChangesAsync();
        await ErpAuditLogger.LogAsync(db, username, "Backup", "Backup & Restore", fileName, $"Exported database backup ({fileInfo.Length / 1024.0:N1} KB)");

        await Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = "Export Beam Textile ERP Backup",
            File = new ShareFile(tempBackupPath, "application/octet-stream")
        });
    }

    private static async Task ShareBytesAsync(byte[] bytes, string fileName, string contentType)
    {
        var filePath = Path.Combine(FileSystem.CacheDirectory, fileName);
        await File.WriteAllBytesAsync(filePath, bytes);
        await Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = fileName,
            File = new ShareFile(filePath, contentType)
        });
    }
}
