# Beam Textile ERP - Technical Architecture

## Solution Structure

- `BeamTextileERP.Domain`: Entities and domain types.
- `BeamTextileERP.Application`: Use-case contracts and application DTOs.
- `BeamTextileERP.Infrastructure`: EF Core persistence, authentication, accounting posting, seed logic.
- `BeamTextileERP.Wpf`: WPF presentation, navigation, login, and master data screens.
- `BeamTextileERP.Tests`: Automated accounting tests.

## Technology

- C# / .NET 8
- WPF
- SQLite / Entity Framework Core
- BCrypt password hashing
- Decimal-safe EF Core columns
- QuestPDF
- ClosedXML
- LiveCharts2

## Architecture Rules

- Presentation depends on Application and Infrastructure composition.
- Application depends on Domain contracts only.
- Infrastructure implements application contracts and owns persistence.
- Domain contains entities and invariants.
- Journal posting is a service and uses a database transaction.
- UI visibility is not the sole authorization boundary.

## Accounting Posting Guardrails

1. A voucher requires at least one line.
2. Debit and credit totals must match exactly.
3. Voucher numbers must be unique.
4. Debit and credit fields must be non-negative.
5. A line cannot contain both debit and credit.
6. Accounts must be active posting accounts.
7. Voucher insert and lines commit atomically.
