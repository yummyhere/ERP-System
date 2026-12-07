using BeamTextileERP.Domain.Common;
using BeamTextileERP.Domain.Masters;

namespace BeamTextileERP.Domain.Operations;

public sealed class InventoryMovement : BaseEntity
{
    public DateTime MovementDate { get; set; } = DateTime.Today;
    public long FabricItemId { get; set; }
    public FabricItem FabricItem { get; set; } = null!;
    public InventoryMovementType MovementType { get; set; }
    public string ReferenceNumber { get; set; } = string.Empty;
    public string Warehouse { get; set; } = "Main Warehouse";
    public decimal QuantityIn { get; set; }
    public decimal QuantityOut { get; set; }
    public decimal UnitCost { get; set; }
    public decimal TotalCost { get; set; }
    public string? Remarks { get; set; }
}

public enum InventoryMovementType
{
    Opening,
    PurchaseIn,
    SaleOut,
    AdjustmentIn,
    AdjustmentOut,
    ProcessingIn,
    ProcessingOut
}
