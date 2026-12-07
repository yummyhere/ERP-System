using BeamTextileERP.Domain.Common;

namespace BeamTextileERP.Domain.Accounting;

public sealed class Account : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public AccountType AccountType { get; set; }
    public long? ParentAccountId { get; set; }
    public Account? ParentAccount { get; set; }
    public bool IsPostingAccount { get; set; } = true;
    public bool IsActive { get; set; } = true;
}

public enum AccountType
{
    Assets,
    Liabilities,
    Equity,
    Revenue,
    Expenses
}
