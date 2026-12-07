using BeamTextileERP.Domain.Common;

namespace BeamTextileERP.Domain.Accounting;

public sealed class JournalVoucher : BaseEntity
{
    public string VoucherNumber { get; set; } = string.Empty;
    public DateTime VoucherDate { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? SourceModule { get; set; }
    public long? SourceRecordId { get; set; }
    public VoucherStatus Status { get; set; } = VoucherStatus.Draft;
    public ICollection<JournalVoucherLine> Lines { get; set; } = new List<JournalVoucherLine>();
}

public sealed class JournalVoucherLine : BaseEntity
{
    public long JournalVoucherId { get; set; }
    public JournalVoucher JournalVoucher { get; set; } = null!;
    public long AccountId { get; set; }
    public Account Account { get; set; } = null!;
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
    public string? Description { get; set; }
}

public enum VoucherStatus
{
    Draft,
    Posted,
    Reversed
}
