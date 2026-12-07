# Beam Textile ERP - Database Schema

## Storage

- Engine: SQLite through Entity Framework Core.
- Default database directory: `%LOCALAPPDATA%\BeamTextileERP`.
- Default file: `BeamTextileERP.db`.
- Decimal fields use SQL decimal precision 18 and scale 4.
- Production database-at-rest encryption and encrypted backups remain pending final security implementation.

## Implemented Tables

### Security

| Table | Purpose |
|---|---|
| Roles | Admin and operational role definitions |
| Users | Login identity, BCrypt password hash, role, active status |

### Masters

| Table | Purpose |
|---|
| Customers | Customer code, tax identity, credit, opening balance |
| Suppliers | Supplier code, tax identity, payment terms, opening balance |
| FabricItems | Fabric code, quality, construction, unit, rates, reorder level |
| Accounts | Four-tier chart-of-account foundation |

### Accounting

| Table | Purpose |
|---|
| JournalVouchers | Numbered, dated, source-linked posted vouchers |
| JournalVoucherLines | Debit/credit lines linked to posting accounts |

## Required Relationships

- User belongs to one Role.
- Customer and Supplier codes are unique.
- Fabric item codes are unique.
- Account codes are unique.
- Account can have a restricted parent account.
- Journal voucher lines belong to one journal voucher.
- Journal voucher lines reference one posting account.
- Every posted journal must satisfy debit total equals credit total.

## Planned Schema

Users and all operational modules will add:

- Roles/permissions, units/unit conversions, warehouses, stock batches/movements
- Sales and purchase headers/items/returns
- Customer/vendor ledgers
- Cash and bank vouchers
- Bank reconciliations
- Processing orders and costs
- Brokers, commissions
- Tax configurations and tax transactions
- Audit logs
- Backup history
- Financial periods
