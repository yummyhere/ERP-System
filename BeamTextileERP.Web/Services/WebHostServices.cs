using BeamTextileERP.Shared.Services;
using Microsoft.AspNetCore.Components;

namespace BeamTextileERP.Web.Services;

public sealed class WebExportLauncher(NavigationManager navigation) : IErpExportLauncher
{
    public Task DownloadGeneralLedgerExcelAsync()
    {
        navigation.NavigateTo("/api/exports/general-ledger.xlsx", forceLoad: true);
        return Task.CompletedTask;
    }

    public Task DownloadTrialBalanceExcelAsync()
    {
        navigation.NavigateTo("/api/exports/trial-balance.xlsx", forceLoad: true);
        return Task.CompletedTask;
    }

    public Task DownloadReportExcelAsync(string reportType)
    {
        navigation.NavigateTo($"/api/exports/reports.xlsx?type={Uri.EscapeDataString(reportType)}", forceLoad: true);
        return Task.CompletedTask;
    }

    public Task DownloadReportPdfAsync(string reportType)
    {
        navigation.NavigateTo($"/api/exports/reports.pdf?type={Uri.EscapeDataString(reportType)}", forceLoad: true);
        return Task.CompletedTask;
    }

    public Task DownloadSalesInvoicePdfAsync(long invoiceId)
    {
        navigation.NavigateTo($"/api/exports/sales-invoice/{invoiceId}.pdf", forceLoad: true);
        return Task.CompletedTask;
    }

    public Task DownloadPurchaseInvoicePdfAsync(long invoiceId)
    {
        navigation.NavigateTo($"/api/exports/purchase-invoice/{invoiceId}.pdf", forceLoad: true);
        return Task.CompletedTask;
    }

    public Task DownloadBackupAsync()
    {
        navigation.NavigateTo("/api/backup/download", forceLoad: true);
        return Task.CompletedTask;
    }
}

public sealed class WebSessionService(NavigationManager navigation) : IErpSessionService
{
    public bool UsesHttpFormLogin => true;

    public Task<bool> SignInAsync(string username, string password) =>
        Task.FromResult(false); // Handled via POST /auth/login

    public Task SignOutAsync()
    {
        navigation.NavigateTo("/auth/logout", forceLoad: true);
        return Task.CompletedTask;
    }
}
