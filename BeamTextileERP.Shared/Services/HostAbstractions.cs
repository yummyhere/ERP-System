namespace BeamTextileERP.Shared.Services;

public sealed record WebDatabaseOptions(string DatabasePath, bool IsPostgres);

public interface IErpExportLauncher
{
    Task DownloadGeneralLedgerExcelAsync();
    Task DownloadTrialBalanceExcelAsync();
    Task DownloadReportExcelAsync(string reportType);
    Task DownloadReportPdfAsync(string reportType);
    Task DownloadSalesInvoicePdfAsync(long invoiceId);
    Task DownloadPurchaseInvoicePdfAsync(long invoiceId);
    Task DownloadBackupAsync();
}

public interface IErpSessionService
{
    bool UsesHttpFormLogin { get; }
    Task<bool> SignInAsync(string username, string password);
    Task SignOutAsync();
}
