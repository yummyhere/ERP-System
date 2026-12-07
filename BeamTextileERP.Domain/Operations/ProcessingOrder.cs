using BeamTextileERP.Domain.Common;
using BeamTextileERP.Domain.Masters;

namespace BeamTextileERP.Domain.Operations;

public sealed class ProcessingOrder : BaseEntity
{
    public string OrderNumber { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; } = DateTime.Today;
    public string ProcessorName { get; set; } = string.Empty;
    public long FabricItemId { get; set; }
    public FabricItem FabricItem { get; set; } = null!;
    public string ProcessType { get; set; } = "Dyeing";
    public decimal InputQuantity { get; set; }
    public decimal OutputQuantity { get; set; }
    public decimal WastageQuantity { get; set; }
    public decimal ProcessingRate { get; set; }
    public decimal ProcessingCost { get; set; }
    public ProcessingStatus Status { get; set; } = ProcessingStatus.Pending;
    public string? Remarks { get; set; }
}

public enum ProcessingStatus
{
    Pending,
    InProgress,
    Completed,
    Cancelled
}
