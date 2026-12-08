# Beam Textile ERP - Browser Deployment

The ERP is now a Blazor Server application in `BeamTextileERP.Web`.

## Local run

```powershell
dotnet run --project .\BeamTextileERP.Web\BeamTextileERP.Web.csproj --urls http://localhost:5085
```

Open `http://localhost:5085` and sign in with:

- Username: `admin`
- Password: `Admin@123`

## Recommended hosting

Use Azure App Service, Azure Container Apps, Render, or Railway. These platforms support a continuously running ASP.NET Core/Blazor Server process and SignalR.

Vercel is not suitable for the current architecture because Vercel primarily hosts static sites, frontend frameworks, and serverless functions. Blazor Server requires a persistent .NET process and WebSocket/SignalR connections.

## Docker deployment

Build:

```powershell
docker build -t beam-textile-erp .
```

Run:

```powershell
docker run --rm -p 8080:8080 -v "$PWD/Data:/app/Data" beam-textile-erp
```

Open `http://localhost:8080`.

## Production database

The demo currently uses SQLite for convenience. SQLite is suitable for a single-instance demo. Before production, deploy PostgreSQL or SQL Server and replace `UseSqlite` in `BeamTextileERP.Web/Program.cs` with the matching EF Core provider.

Because SQLite files are local to a container, mount persistent storage or use an external database for a durable deployment.
