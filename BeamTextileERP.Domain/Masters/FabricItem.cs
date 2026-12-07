using BeamTextileERP.Domain.Common;

namespace BeamTextileERP.Domain.Masters;

public sealed class FabricItem : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Quality { get; set; }
    public string? Construction { get; set; }
    public string? DesignReference { get; set; }
    public string? LotNumber { get; set; }
    public string BaseUnit { get; set; } = "Yards";
    public decimal PurchaseRate { get; set; }
    public decimal SellingRate { get; set; }
    public decimal ReorderLevel { get; set; }
    public bool IsActive { get; set; } = true;
}
