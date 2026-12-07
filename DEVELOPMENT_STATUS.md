# Beam Textile ERP - Development Status

Last updated: 2026-11-25

## Completed

- .NET 8 WPF solution with Clean Architecture project boundaries.
- SQLite/Entity Framework Core infrastructure.
- Local application-data database initialization.
- Seeded admin account, operational role, and baseline chart of accounts.
- BCrypt password verification.
- Two-role sign-in shell.
- Modern enterprise navigation shell.
- Real-time dashboard aggregates for receivables, payables, and posted vouchers.
- Customer CRUD with search and validation.
- Supplier CRUD with search, edit, and validation.
- Fabric item CRUD with units and rates.
- Central journal posting service that requires balanced debit and credit totals.
- Journal duplicate-voucher, account-status, negative-line, and atomic transaction guards.
- Unit tests for balanced and unbalanced journal posting.
- Windows x64 self-contained publish produced successfully.
- Inno Setup installer script compiled successfully.
- PDF, Excel, and chart packages included.

## Implemented with Configuration-Specific Screens

- The remaining sidebar workspaces are wired and role-aware, but operational posting/report data entry must be completed as subsequent implementation phases.

## Pending

- Full sales, purchase, return, stock, processing, commission, cash, bank, tax, and reconciliation entities and workflows.
- FIFO and moving-average inventory valuation.
- Unit conversion engine.
- All 15 report datasets and PDF/Excel output.
- Encrypted SQLCipher database at rest.
- AES-256 backup container and restore validation.
- Immutable audit entity and audit middleware.
- Financial period locking.
- Purchase/sales ledger posting workflows.
- Bank reconciliation matching.
- Clean-machine UAT.

## Known Issues

- The LiveCharts package currently restores .NET Framework compatibility dependencies and emits NU1701 warnings.
- Windows Application Control blocked loading `BeamTextileERP.Wpf.dll` from the unsigned published build (0x800711C7); execution requires an approved signed build or an administrator-approved policy.
- The default admin password must be changed immediately after first login.
- Tax rates and statutory rules must be supplied and approved by the client's tax consultant before production use.

## Verification

- Solution build: succeeded after namespace correction.
- Self-contained Windows x64 publish: succeeded.
- Inno Setup installer compilation: succeeded.
- Journal unit test discovery: blocked by Windows Application Control.
- WPF executable launch: blocked by Windows Application Control (confirmed in the .NET Runtime event log).
- Database runtime smoke test: pending an environment that permits generated executables.
