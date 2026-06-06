using ASMP.Domain.Common;

namespace ASMP.Domain.Sales;

public sealed class SalesInvoice : Entity
{
    public long BranchId { get; set; }
    public string InvoiceNumber { get; set; } = default!;
    public InvoiceType InvoiceType { get; set; }
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;
    public long? CustomerId { get; set; }
    public long? VehicleId { get; set; }
    public long? ServiceOrderId { get; set; }
    public DateOnly InvoiceDate { get; set; }
    public DateOnly? DueDate { get; set; }
    public decimal Subtotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal GrandTotal { get; set; }
    public decimal PaidAmount { get; set; }
    public InvoicePaymentStatus PaymentStatus { get; set; } = InvoicePaymentStatus.Unpaid;
    public string? Notes { get; set; }
    public DateTime? PostedAt { get; set; }
    public long? JournalEntryId { get; set; }
    public DateTime CreatedAt { get; set; }
    public long CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public long? UpdatedBy { get; set; }

    public ICollection<SalesInvoiceLine> Lines { get; set; } = [];
}

public sealed class SalesInvoiceLine : Entity
{
    public long InvoiceId { get; set; }
    public int LineNumber { get; set; }
    public long? ProductId { get; set; }
    public string Description { get; set; } = default!;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxRate { get; set; } = 15m;
    public decimal TaxAmount { get; set; }
    public decimal LineTotal { get; set; }
    public decimal? CostAmount { get; set; }
    public long? InventoryLedgerId { get; set; }

    public SalesInvoice Invoice { get; set; } = default!;
}

public sealed class PaymentMethod
{
    public byte Id { get; set; }
    public string Code { get; set; } = default!;
    public string Name { get; set; } = default!;
    public string? NameAr { get; set; }
    public bool IsActive { get; set; } = true;
    public bool RequiresReference { get; set; }
}

public sealed class Payment : Entity
{
    public long BranchId { get; set; }
    public string PaymentNumber { get; set; } = default!;
    public PaymentType PaymentType { get; set; }
    public byte PaymentMethodId { get; set; }
    public DateOnly PaymentDate { get; set; }
    public decimal Amount { get; set; }
    public string? ReferenceNumber { get; set; }
    public long? CustomerId { get; set; }
    public long? SupplierId { get; set; }
    public string? Notes { get; set; }
    public PaymentRecordStatus Status { get; set; } = PaymentRecordStatus.Completed;
    public DateTime CreatedAt { get; set; }
    public long CreatedBy { get; set; }
    public long? JournalEntryId { get; set; }

    public PaymentMethod PaymentMethod { get; set; } = default!;
    public ICollection<PaymentAllocation> Allocations { get; set; } = [];
}

public sealed class PaymentAllocation : Entity
{
    public long PaymentId { get; set; }
    public string DocumentType { get; set; } = "sales_invoice";
    public long DocumentId { get; set; }
    public decimal AllocatedAmount { get; set; }
    public DateTime CreatedAt { get; set; }

    public Payment Payment { get; set; } = default!;
}
