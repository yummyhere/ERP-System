using BeamTextileERP.Domain.Common;
using BeamTextileERP.Domain.Masters;

namespace BeamTextileERP.Domain.Operations;

public sealed class PurchaseInvoice : BaseEntity
{
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime InvoiceDate { get; set; } = DateTime.Today;
    public DateTime DueDate { get; set; } = DateTime.Today.AddDays(30);
    public long SupplierId { get; set; }
    public Supplier Supplier { get; set; } = null!;
    public decimal Subtotal { get; set; }
    public decimal TaxRate { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public DocumentStatus Status { get; set; } = DocumentStatus.Posted;
    public string? Notes { get; set; }
    public ICollection<PurchaseInvoiceLine> Lines { get; set; } = new List<PurchaseInvoiceLine>();
}

public sealed class PurchaseInvoiceLine : BaseEntity
{
    public long PurchaseInvoiceId { get; set; }
    public PurchaseInvoice PurchaseInvoice { get; set; } = null!;
    public long FabricItemId { get; set; }
    public FabricItem FabricItem { get; set; } = null!;
    public decimal Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public decimal LineTotal { get; set; }
    public string? Description { get; set; }
}
