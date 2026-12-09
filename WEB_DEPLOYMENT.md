# Beam Textile ERP - Browser Deployment

The ERP is now a Blazor Server application in `BeamTextileERP.Web`.

## Local run

```powershell
dotnet run --project .\BeamTextileERP.Web\BeamTextileERP.Web.csproj --urls http://localhost:5085
```

Open `http://localhost:5085` and sign in with:

- Username: `admin`
- Password: `Admin@123`

## Vercel deployment

The ERP is deployed to Vercel using its Container Runtime (currently beta). The Dockerfile listens on port 80, as expected by Vercel.

Production demo: https://beam-textile-erp-demo.vercel.app

Deploy updates from the repository root:

```powershell
vercel --prod --yes
```

The download landing page is a separate Vercel project in `download-site`:

```powershell
vercel deploy .\download-site --project beam-textile-erp-download --prod --yes
```

## Docker deployment

Build:

```powershell
docker build -t beam-textile-erp .
```

Run:

```powershell
docker run --rm -p 8080:80 -v "$PWD/Data:/tmp/BeamTextileERP" beam-textile-erp
```

Open `http://localhost:8080`.

## Production database

The demo currently uses SQLite for convenience. On Vercel, container files are temporary and instances may scale down or run separately, so demo changes are not guaranteed to persist. Do not enter real customer or financial data.

Before production, deploy PostgreSQL or SQL Server and replace `UseSqlite` in `BeamTextileERP.Web/Program.cs` with the matching EF Core provider. Vercel Container Runtime is request-driven and subject to Vercel Function limits; a continuously connected production workload should be load-tested before client use.
