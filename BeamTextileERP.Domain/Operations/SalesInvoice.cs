using BeamTextileERP.Domain.Common;
using BeamTextileERP.Domain.Masters;

namespace BeamTextileERP.Domain.Operations;

public sealed class SalesInvoice : BaseEntity
{
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime InvoiceDate { get; set; } = DateTime.Today;
    public DateTime DueDate { get; set; } = DateTime.Today.AddDays(30);
    public long CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public decimal Subtotal { get; set; }
    public decimal TaxRate { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal ReceivedAmount { get; set; }
    public DocumentStatus Status { get; set; } = DocumentStatus.Posted;
    public string? Notes { get; set; }
    public ICollection<SalesInvoiceLine> Lines { get; set; } = new List<SalesInvoiceLine>();
}

public sealed class SalesInvoiceLine : BaseEntity
{
    public long SalesInvoiceId { get; set; }
    public SalesInvoice SalesInvoice { get; set; } = null!;
    public long FabricItemId { get; set; }
    public FabricItem FabricItem { get; set; } = null!;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
    public string? Description { get; set; }
}

public enum DocumentStatus
{
    Draft,
    Posted,
    Paid,
    Cancelled
}
