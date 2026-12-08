using System.Security.Claims;
using BeamTextileERP.Infrastructure.Persistence;
using ErpAuthenticationService = BeamTextileERP.Infrastructure.Security.AuthenticationService;
using IErpAuthenticationService = BeamTextileERP.Application.Security.IAuthenticationService;
using BeamTextileERP.Web.Components;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddAuthorization();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.LogoutPath = "/auth/logout";
        options.AccessDeniedPath = "/login";
        options.SlidingExpiration = true;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    });

var dataDirectory = Path.Combine(
    builder.Configuration["BeamTextileERP:DataDirectory"]
    ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
    "BeamTextileERP");
Directory.CreateDirectory(dataDirectory);

var databasePath = Path.Combine(dataDirectory, "BeamTextileERP.db");
var connectionString = $"Data Source={databasePath}";

builder.Services.AddDbContext<BeamDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddScoped<IErpAuthenticationService, ErpAuthenticationService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<BeamDbContext>();
    await DatabaseInitializer.InitializeAsync(db);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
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
    await httpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
    return Results.Redirect("/");
});

app.MapGet("/auth/logout", async (HttpContext httpContext) =>
{
    await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/login");
});

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
