using BeamTextileERP.Domain.Accounting;
using BeamTextileERP.Domain.Common;

namespace BeamTextileERP.Domain.Administration;

public sealed class TaxConfiguration : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string TaxType { get; set; } = "Sales Tax";
    public decimal RatePercent { get; set; }
    public long? AccountId { get; set; }
    public Account? Account { get; set; }
    public DateTime EffectiveFrom { get; set; } = DateTime.Today;
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Notes { get; set; }
}

public sealed class AuditLog : BaseEntity
{
    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
    public string Username { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Module { get; set; } = string.Empty;
    public string Reference { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
}

public sealed class AppSetting : BaseEntity
{
    public string Category { get; set; } = "General";
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public sealed class BackupRecord : BaseEntity
{
    public DateTime BackupDateUtc { get; set; } = DateTime.UtcNow;
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public string? Notes { get; set; }
}
