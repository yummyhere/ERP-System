using BeamTextileERP.Domain.Accounting;
using BeamTextileERP.Domain.Common;

namespace BeamTextileERP.Domain.Operations;

public sealed class CashBankTransaction : BaseEntity
{
    public string VoucherNumber { get; set; } = string.Empty;
    public DateTime TransactionDate { get; set; } = DateTime.Today;
    public CashBankTransactionType TransactionType { get; set; }
    public long AccountId { get; set; }
    public Account Account { get; set; } = null!;
    public long OffsetAccountId { get; set; }
    public Account OffsetAccount { get; set; } = null!;
    public string PartyName { get; set; } = string.Empty;
    public string PaymentMethod { get; set; } = "Cash";
    public string? ReferenceNumber { get; set; }
    public decimal Amount { get; set; }
    public string Narration { get; set; } = string.Empty;
}

public enum CashBankTransactionType
{
    CashReceipt,
    CashPayment,
    BankReceipt,
    BankPayment
}
