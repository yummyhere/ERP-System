# Beam Textile ERP - User Guide

## First Launch

1. Start `BeamTextileERP.Wpf.exe`.
2. Sign in with:
   - Username: `admin`
   - Password: `Admin@123`
3. Change the default password before using the system for business data.

The database is stored in:

`%LOCALAPPDATA%\BeamTextileERP\BeamTextileERP.db`

## Navigation

- Use the left sidebar to open modules.
- Dashboard aggregates are calculated from current database records.
- Customers, Suppliers, and Fabric Items provide working add/edit/search grids.
- Double-click an existing master record to edit it.
- Restricted sidebar workspaces enforce role information in the application shell; posting services enforce accounting rules independently of UI visibility.

## Master Data Entry

### Customer

- Code and name are required.
- Credit limit, credit days, and opening balance must be numeric.
- Customer codes must be unique.

### Supplier

- Code and name are required.
- Payment terms and opening balance must be numeric.
- Supplier codes must be unique.

### Fabric Item

- Code and name are required.
- Purchase rate, selling rate, and reorder level must be numeric.
- Select a supported base unit.

## Security

- Admin and operational roles are separate.
- Passwords use BCrypt password verification.
- The application does not permit an unbalanced journal to be posted.
- Posted journal vouchers are protected by duplicate-voucher validation and atomic database transactions.

## Tax and Accounting Assumptions

No statutory FBR/PRA rate is embedded as a final rule. Tax rates remain configuration data and must be approved by the client's tax consultant before financial use.
