using BeamTextileERP.Application.Security;
using BeamTextileERP.Infrastructure.Persistence;
using BeamTextileERP.Infrastructure.Security;
using BeamTextileERP.Maui.Services;
using BeamTextileERP.Shared.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BeamTextileERP.Maui;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                // System fonts are used by BlazorWebView CSS
            });

        builder.Services.AddMauiBlazorWebView();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        var dataDirectory = Path.Combine(FileSystem.AppDataDirectory, "BeamTextileERP");
        Directory.CreateDirectory(dataDirectory);
        var databasePath = Path.Combine(dataDirectory, "BeamTextileERP.db");
        var connectionString = $"Data Source={databasePath}";

        builder.Services.AddSingleton(new WebDatabaseOptions(databasePath, IsPostgres: false));
        builder.Services.AddDbContext<BeamDbContext>(options => options.UseSqlite(connectionString));

        builder.Services.AddAuthorizationCore();
        builder.Services.AddSingleton<MauiAuthenticationStateProvider>();
        builder.Services.AddSingleton<AuthenticationStateProvider>(sp => sp.GetRequiredService<MauiAuthenticationStateProvider>());

        builder.Services.AddScoped<IAuthenticationService, AuthenticationService>();
        builder.Services.AddScoped<IErpSessionService, MauiSessionService>();
        builder.Services.AddScoped<IErpExportLauncher, MauiExportLauncher>();

        var app = builder.Build();

        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BeamDbContext>();
            DatabaseInitializer.InitializeAsync(db).GetAwaiter().GetResult();
        }

        return app;
    }
}
