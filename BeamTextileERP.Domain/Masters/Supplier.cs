using BeamTextileERP.Domain.Common;

namespace BeamTextileERP.Domain.Masters;

public sealed class Supplier : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? ContactPerson { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? Ntn { get; set; }
    public string? Strn { get; set; }
    public decimal OpeningBalance { get; set; }
    public int PaymentTermsDays { get; set; }
    public bool IsActive { get; set; } = true;
}
