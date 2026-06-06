using ASMP.Domain.Common;
using ASMP.Domain.Customers;
using ASMP.Domain.Products;
using ASMP.Domain.Vehicles;

namespace ASMP.Domain.Workshop;

public sealed class WorkshopBay
{
    public int Id { get; set; }
    public long BranchId { get; set; }
    public byte BayNumber { get; set; }
    public string Name { get; set; } = default!;
    public BayType BayType { get; set; } = BayType.General;
    public bool IsActive { get; set; } = true;
    public byte SortOrder { get; set; }
}

public sealed class WorkshopServiceCatalog
{
    public int Id { get; set; }
    public long? BranchId { get; set; }
    public string Code { get; set; } = default!;
    public string Name { get; set; } = default!;
    public string? NameAr { get; set; }
    public decimal DefaultHours { get; set; } = 1;
    public decimal DefaultPrice { get; set; }
    public decimal TaxRate { get; set; } = 15m;
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
}

public sealed class Visit : Entity
{
    public long BranchId { get; set; }
    public long CustomerId { get; set; }
    public long VehicleId { get; set; }
    public string VisitNumber { get; set; } = default!;
    public DateTime CheckInAt { get; set; }
    public DateTime? CheckOutAt { get; set; }
    public int? MileageIn { get; set; }
    public byte? FuelLevel { get; set; }
    public string? CustomerComplaint { get; set; }
    public VisitStatus Status { get; set; } = VisitStatus.CheckedIn;
    public long? AssignedAdvisorId { get; set; }
    public DateTime CreatedAt { get; set; }
    public long CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public long? UpdatedBy { get; set; }

    public Customer Customer { get; set; } = default!;
    public Vehicle Vehicle { get; set; } = default!;
    public ICollection<ServiceOrder> ServiceOrders { get; set; } = [];
}

public sealed class ServiceOrder : Entity
{
    public long BranchId { get; set; }
    public long VisitId { get; set; }
    public string OrderNumber { get; set; } = default!;
    public ServiceOrderStatus Status { get; set; } = ServiceOrderStatus.Draft;
    public ServiceOrderPriority Priority { get; set; } = ServiceOrderPriority.Normal;
    public int? BayId { get; set; }
    public long? AssignedTechnicianId { get; set; }
    public DateTime? PromisedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public decimal LaborTotal { get; set; }
    public decimal PartsTotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal GrandTotal { get; set; }
    public DateTime? CustomerApprovedAt { get; set; }
    public string? CustomerApprovalToken { get; set; }
    public long? SalesInvoiceId { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public long CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public long? UpdatedBy { get; set; }

    public Visit Visit { get; set; } = default!;
    public WorkshopBay? Bay { get; set; }
    public ICollection<ServiceOrderLine> Lines { get; set; } = [];
    public ICollection<ServiceOrderStatusHistory> StatusHistory { get; set; } = [];
    public ICollection<LaborTimesheet> LaborEntries { get; set; } = [];
}

public sealed class ServiceOrderLine : Entity
{
    public long ServiceOrderId { get; set; }
    public ServiceOrderLineType LineType { get; set; }
    public long? ProductId { get; set; }
    public string? ServiceCode { get; set; }
    public string Description { get; set; } = default!;
    public decimal Quantity { get; set; } = 1;
    public decimal UnitPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxRate { get; set; } = 15m;
    public decimal TaxAmount { get; set; }
    public decimal LineTotal { get; set; }
    public long? TechnicianId { get; set; }
    public ServiceOrderLineStatus Status { get; set; } = ServiceOrderLineStatus.Pending;
    public int SortOrder { get; set; }
    public long? InventoryLedgerId { get; set; }

    public ServiceOrder ServiceOrder { get; set; } = default!;
    public Product? Product { get; set; }
}

public sealed class ServiceOrderStatusHistory : Entity
{
    public long ServiceOrderId { get; set; }
    public ServiceOrderStatus? FromStatus { get; set; }
    public ServiceOrderStatus ToStatus { get; set; }
    public DateTime ChangedAt { get; set; }
    public long ChangedBy { get; set; }
    public string? Notes { get; set; }

    public ServiceOrder ServiceOrder { get; set; } = default!;
}

public sealed class LaborTimesheet : Entity
{
    public long ServiceOrderId { get; set; }
    public long? ServiceOrderLineId { get; set; }
    public long TechnicianId { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public decimal? HourlyRate { get; set; }
    public string? Notes { get; set; }

    public ServiceOrder ServiceOrder { get; set; } = default!;
}

public sealed class InspectionTemplate
{
    public int Id { get; set; }
    public long? BranchId { get; set; }
    public string Name { get; set; } = default!;
    public string? NameAr { get; set; }
    public byte? VehicleCategory { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }

    public ICollection<InspectionTemplateItem> Items { get; set; } = [];
}

public sealed class InspectionTemplateItem
{
    public int Id { get; set; }
    public int TemplateId { get; set; }
    public string Category { get; set; } = default!;
    public string ItemName { get; set; } = default!;
    public string? ItemNameAr { get; set; }
    public int SortOrder { get; set; }

    public InspectionTemplate Template { get; set; } = default!;
}

public sealed class Inspection : Entity
{
    public long VisitId { get; set; }
    public long? ServiceOrderId { get; set; }
    public int TemplateId { get; set; }
    public long InspectedBy { get; set; }
    public DateTime InspectedAt { get; set; }
    public string? OverallNotes { get; set; }

    public Visit Visit { get; set; } = default!;
    public InspectionTemplate Template { get; set; } = default!;
    public ICollection<InspectionResult> Results { get; set; } = [];
}

public sealed class InspectionResult : Entity
{
    public long InspectionId { get; set; }
    public int TemplateItemId { get; set; }
    public InspectionResultStatus ResultStatus { get; set; }
    public string? Notes { get; set; }
    public string? PhotoUrl { get; set; }

    public Inspection Inspection { get; set; } = default!;
    public InspectionTemplateItem TemplateItem { get; set; } = default!;
}
