using System.Security.Claims;
using BeamTextileERP.Domain.Administration;
using BeamTextileERP.Infrastructure.Administration;
using BeamTextileERP.Infrastructure.Persistence;
using ErpAuthenticationService = BeamTextileERP.Infrastructure.Security.AuthenticationService;
using IErpAuthenticationService = BeamTextileERP.Application.Security.IAuthenticationService;
using BeamTextileERP.Web.Components;
using BeamTextileERP.Web.Services;
using BeamTextileERP.Shared.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Npgsql;

AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents(options =>
    {
        options.DisconnectedCircuitRetentionPeriod = TimeSpan.FromMinutes(10);
        options.DetailedErrors = true;
    });

builder.Services.AddSignalR(options =>
{
    options.ClientTimeoutInterval = TimeSpan.FromSeconds(60);
    options.KeepAliveInterval = TimeSpan.FromSeconds(15);
});

builder.Services.AddAuthorization();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "BeamTextileERP.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.Cookie.IsEssential = true;
        options.LoginPath = "/login";
        options.LogoutPath = "/auth/logout";
        options.AccessDeniedPath = "/login";
        options.SlidingExpiration = true;
        options.ExpireTimeSpan = TimeSpan.FromHours(12);
    });

var rawPostgres =
    builder.Configuration["DATABASE_URL"]
    ?? builder.Configuration["POSTGRES_URL"]
    ?? builder.Configuration["POSTGRES_PRISMA_URL"]
    ?? builder.Configuration.GetConnectionString("DefaultConnection");

var usePostgres = !string.IsNullOrWhiteSpace(rawPostgres);

var dataDirectory = Path.Combine(
    builder.Configuration["BeamTextileERP:DataDirectory"]
    ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
    "BeamTextileERP");
Directory.CreateDirectory(dataDirectory);

var databasePath = Path.Combine(dataDirectory, "BeamTextileERP.db");
var sqliteConnectionString = $"Data Source={databasePath}";

builder.Services.AddSingleton(new WebDatabaseOptions(databasePath, usePostgres));

if (usePostgres)
{
    var npgsqlConnectionString = BuildNpgsqlConnectionString(rawPostgres!);
    builder.Services.AddDbContext<BeamDbContext>(options =>
        options.UseNpgsql(npgsqlConnectionString, npgsql =>
        {
            npgsql.EnableRetryOnFailure(
                maxRetryCount: 4,
                maxRetryDelay: TimeSpan.FromSeconds(5),
                errorCodesToAdd: null);
            npgsql.CommandTimeout(30);
        }),
        contextLifetime: ServiceLifetime.Transient,
        optionsLifetime: ServiceLifetime.Singleton);
    builder.Services.AddDataProtection()
        .SetApplicationName("BeamTextileERP")
        .PersistKeysToDbContext<BeamDbContext>();
}
else
{
    var dpSecret = builder.Configuration["DATA_PROTECTION_SECRET"] ?? "BeamTextileERP-Stateless-Demo-Key-2026";
    builder.Services.AddDbContext<BeamDbContext>(
        options => options.UseSqlite(sqliteConnectionString),
        contextLifetime: ServiceLifetime.Transient,
        optionsLifetime: ServiceLifetime.Singleton);
    builder.Services.AddDataProtection()
        .SetApplicationName("BeamTextileERP")
        .AddKeyManagementOptions(options =>
        {
            options.XmlRepository = new DeterministicKeyRepository(dpSecret);
            options.AutoGenerateKeys = false;
        });
}

builder.Services.AddScoped<IErpAuthenticationService, ErpAuthenticationService>();
builder.Services.AddScoped<IErpExportLauncher, WebExportLauncher>();
builder.Services.AddScoped<IErpSessionService, WebSessionService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<BeamDbContext>();
    await DatabaseInitializer.InitializeAsync(db);
}

var forwardedHeadersOptions = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
};
forwardedHeadersOptions.KnownNetworks.Clear();
forwardedHeadersOptions.KnownProxies.Clear();
app.UseForwardedHeaders(forwardedHeadersOptions);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapPost("/auth/login", async (
    HttpContext httpContext,
    IErpAuthenticationService authenticationService,
    CancellationToken cancellationToken) =>
{
    var form = await httpContext.Request.ReadFormAsync(cancellationToken);
    var username = form["username"].ToString();
    var password = form["password"].ToString();
    var user = await authenticationService.AuthenticateAsync(username, password, cancellationToken);

    if (user is null)
    {
        return Results.Redirect("/login?error=invalid");
    }

    var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new(ClaimTypes.Name, user.DisplayName),
        new("username", user.Username),
        new(ClaimTypes.Role, user.Role?.Name ?? "")
    };

    var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
    await httpContext.SignInAsync(
        CookieAuthenticationDefaults.AuthenticationScheme,
        principal,
        new AuthenticationProperties
        {
            IsPersistent = true,
            AllowRefresh = true,
            ExpiresUtc = DateTimeOffset.UtcNow.AddHours(12)
        });
    return Results.Redirect("/");
});

app.MapGet("/auth/logout", async (HttpContext httpContext) =>
{
    await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/login");
});

app.MapGet("/api/exports/general-ledger.xlsx", async (BeamDbContext db) =>
{
    var (headers, rows) = await WebReportBuilder.BuildGeneralLedgerAsync(db);
    var bytes = WebExportHelper.BuildExcel("General Ledger", headers, rows);
    return Results.File(
        bytes,
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        $"GeneralLedger_{DateTime.UtcNow:yyyyMMdd}.xlsx");
}).RequireAuthorization();

app.MapGet("/api/exports/trial-balance.xlsx", async (BeamDbContext db) =>
{
    var (headers, rows) = await WebReportBuilder.BuildTrialBalanceAsync(db);
    var bytes = WebExportHelper.BuildExcel("Trial Balance", headers, rows);
    return Results.File(
        bytes,
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        $"TrialBalance_{DateTime.UtcNow:yyyyMMdd}.xlsx");
}).RequireAuthorization();

app.MapGet("/api/exports/reports.xlsx", async (BeamDbContext db, string? type) =>
{
    var report = await WebReportBuilder.BuildAsync(db, type ?? "Sales Summary");
    var bytes = WebExportHelper.BuildExcel(report.ReportType, report.Headers, report.Rows);
    var safeFile = report.ReportType.Replace(" ", "").Replace("&", "And");
    return Results.File(
        bytes,
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        $"{safeFile}_{DateTime.UtcNow:yyyyMMdd}.xlsx");
}).RequireAuthorization();

app.MapGet("/api/exports/reports.pdf", async (BeamDbContext db, string? type) =>
{
    var report = await WebReportBuilder.BuildAsync(db, type ?? "Sales Summary");
    var bytes = WebExportHelper.BuildTablePdf(report.ReportType, report.SummaryText, report.Headers, report.Rows);
    var safeFile = report.ReportType.Replace(" ", "").Replace("&", "And");
    return Results.File(
        bytes,
        "application/pdf",
        $"{safeFile}_{DateTime.UtcNow:yyyyMMdd}.pdf");
}).RequireAuthorization();

app.MapGet("/api/exports/sales-invoice/{id:long}.pdf", async (BeamDbContext db, long id) =>
{
    var invoice = await db.SalesInvoices
        .Include(x => x.Customer)
        .Include(x => x.Lines).ThenInclude(l => l.FabricItem)
        .AsNoTracking()
        .FirstOrDefaultAsync(x => x.Id == id);
    if (invoice is null) return Results.NotFound();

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
    return Results.File(bytes, "application/pdf", $"SalesInvoice_{invoice.InvoiceNumber}.pdf");
}).RequireAuthorization();

app.MapGet("/api/exports/purchase-invoice/{id:long}.pdf", async (BeamDbContext db, long id) =>
{
    var invoice = await db.PurchaseInvoices
        .Include(x => x.Supplier)
        .Include(x => x.Lines).ThenInclude(l => l.FabricItem)
        .AsNoTracking()
        .FirstOrDefaultAsync(x => x.Id == id);
    if (invoice is null) return Results.NotFound();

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
    return Results.File(bytes, "application/pdf", $"PurchaseInvoice_{invoice.InvoiceNumber}.pdf");
}).RequireAuthorization();

app.MapGet("/api/backup/download", async (HttpContext httpContext, BeamDbContext db, WebDatabaseOptions dbOptions) =>
{
    if (dbOptions.IsPostgres)
        return Results.BadRequest("SQLite file backup is only available in local SQLite mode.");

    if (!File.Exists(dbOptions.DatabasePath))
        return Results.NotFound("Active database file not found.");

    var fileName = $"BeamTextileERP_{DateTime.UtcNow:yyyyMMdd_HHmmss}.db";
    var tempBackupPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}_{fileName}");

    try
    {
        using (var sourceConn = new SqliteConnection($"Data Source={dbOptions.DatabasePath}"))
        using (var destConn = new SqliteConnection($"Data Source={tempBackupPath}"))
        {
            await sourceConn.OpenAsync();
            await destConn.OpenAsync();
            sourceConn.BackupDatabase(destConn);
        }

        var bytes = await File.ReadAllBytesAsync(tempBackupPath);
        var username = httpContext.User.FindFirst("username")?.Value ?? httpContext.User.Identity?.Name ?? "admin";
        db.BackupRecords.Add(new BackupRecord
        {
            BackupDateUtc = DateTime.UtcNow,
            FileName = fileName,
            FilePath = tempBackupPath,
            FileSizeBytes = bytes.Length,
            CreatedBy = username,
            Notes = "Browser SQLite backup download"
        });
        await db.SaveChangesAsync();
        await ErpAuditLogger.LogAsync(db, username, "Backup", "Backup & Restore", fileName, $"Downloaded database backup ({bytes.Length / 1024.0:N1} KB)");

        return Results.File(bytes, "application/octet-stream", fileName);
    }
    finally
    {
        if (File.Exists(tempBackupPath))
            File.Delete(tempBackupPath);
    }
}).RequireAuthorization();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(typeof(BeamTextileERP.Shared.Components.Layout.MainLayout).Assembly);

app.Run();

static string BuildNpgsqlConnectionString(string raw)
{
    NpgsqlConnectionStringBuilder csb;
    if (!raw.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
        !raw.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
    {
        csb = new NpgsqlConnectionStringBuilder(raw);
    }
    else
    {
        var uri = new Uri(raw);
        var userInfo = uri.UserInfo.Split(':', 2);
        var username = Uri.UnescapeDataString(userInfo[0]);
        var password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty;
        var database = uri.AbsolutePath.TrimStart('/');

        csb = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Username = username,
            Password = password,
            Database = database,
            SslMode = SslMode.Require,
        };
    }

    csb.KeepAlive = 30;
    csb.ConnectionIdleLifetime = 60;
    csb.ConnectionPruningInterval = 10;
    csb.Timeout = 30;
    csb.CommandTimeout = 30;
    return csb.ConnectionString;
}
