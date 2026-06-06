namespace ASMP.Application.Modules.Workshop.Dtos;

public sealed record WorkshopDashboardDto(
    int ActiveVisits,
    int OpenServiceOrders,
    int InProgressOrders,
    int AwaitingParts,
    int CompletedToday,
    IReadOnlyList<BayStatusDto> Bays,
    IReadOnlyList<StatusCountDto> OrdersByStatus,
    IReadOnlyList<RecentServiceOrderDto> RecentOrders);

public sealed record BayStatusDto(int BayId, string Name, byte BayNumber, bool IsOccupied, string? CurrentOrderNumber);
public sealed record StatusCountDto(byte Status, int Count);
public sealed record RecentServiceOrderDto(long Id, Guid PublicId, string OrderNumber, string Status, string? VehiclePlate, string? TechnicianName, decimal GrandTotal);

public sealed record TechnicianLookupDto(long Id, string DisplayName, string Username);

public sealed record VisitListItemDto(
    long Id, Guid PublicId, string VisitNumber, long CustomerId, string CustomerName,
    long VehicleId, string VehiclePlate, byte Status, DateTime CheckInAt, int? MileageIn, int ServiceOrderCount);

public sealed record VisitDetailDto(
    long Id, Guid PublicId, string VisitNumber, long BranchId, long CustomerId, string CustomerName,
    long VehicleId, string VehiclePlate, string? VehicleMakeModel, byte Status,
    DateTime CheckInAt, DateTime? CheckOutAt, int? MileageIn, byte? FuelLevel, string? CustomerComplaint,
    long? AssignedAdvisorId, IReadOnlyList<ServiceOrderSummaryDto> ServiceOrders);

public sealed record ServiceOrderSummaryDto(
    long Id, Guid PublicId, string OrderNumber, byte Status, byte Priority, decimal GrandTotal, string? TechnicianName);

public sealed record ServiceOrderListItemDto(
    long Id, Guid PublicId, string OrderNumber, string VisitNumber, byte Status, byte Priority,
    string CustomerName, string VehiclePlate, string? TechnicianName, string? BayName,
    decimal GrandTotal, DateTime? PromisedAt, DateTime CreatedAt);

public sealed record ServiceOrderDetailDto(
    long Id, Guid PublicId, string OrderNumber, long BranchId, long VisitId, string VisitNumber,
    long CustomerId, string CustomerName, long VehicleId, string VehiclePlate,
    byte Status, byte Priority, int? BayId, string? BayName, long? AssignedTechnicianId, string? TechnicianName,
    DateTime? PromisedAt, DateTime? StartedAt, DateTime? CompletedAt,
    decimal LaborTotal, decimal PartsTotal, decimal DiscountAmount, decimal TaxAmount, decimal GrandTotal,
    long? SalesInvoiceId, string? Notes,
    IReadOnlyList<ServiceOrderLineDto> Lines,
    IReadOnlyList<StatusHistoryDto> StatusHistory,
    IReadOnlyList<LaborEntryDto> LaborEntries);

public sealed record ServiceOrderLineDto(
    long Id, byte LineType, long? ProductId, string? ProductName, string? ServiceCode, string Description,
    decimal Quantity, decimal UnitPrice, decimal DiscountAmount, decimal TaxRate, decimal TaxAmount, decimal LineTotal,
    long? TechnicianId, byte Status, int SortOrder, long? InventoryLedgerId);

public sealed record StatusHistoryDto(long Id, byte? FromStatus, byte ToStatus, DateTime ChangedAt, string? Notes);
public sealed record LaborEntryDto(long Id, long TechnicianId, string TechnicianName, DateTime StartedAt, DateTime? EndedAt, decimal? HourlyRate, decimal? Hours, decimal? Cost);

public sealed record VehicleServiceHistoryDto(
    long VehicleId, string PlateNumber, IReadOnlyList<VehicleHistoryVisitDto> Visits);

public sealed record VehicleHistoryVisitDto(
    long VisitId, string VisitNumber, DateTime CheckInAt, int? MileageIn,
    IReadOnlyList<VehicleHistoryOrderDto> Orders);

public sealed record VehicleHistoryOrderDto(
    long OrderId, string OrderNumber, byte Status, decimal GrandTotal, DateTime CreatedAt, long? InvoiceId);

public sealed record WorkshopBayDto(int Id, byte BayNumber, string Name, byte BayType, bool IsActive, bool IsOccupied);
public sealed record WorkshopServiceDto(int Id, string Code, string Name, string? NameAr, decimal DefaultHours, decimal DefaultPrice, decimal TaxRate, bool IsActive);

public sealed record InspectionTemplateDto(int Id, string Name, IReadOnlyList<InspectionTemplateItemDto> Items);
public sealed record InspectionTemplateItemDto(int Id, string Category, string ItemName, int SortOrder);

public sealed record InspectionDto(long Id, long VisitId, int TemplateId, DateTime InspectedAt, string? OverallNotes, IReadOnlyList<InspectionResultDto> Results);
public sealed record InspectionResultDto(int TemplateItemId, byte ResultStatus, string? Notes);

// Requests
public sealed record CheckInVisitRequest(
    long CustomerId, long VehicleId, int? MileageIn, byte? FuelLevel, string? CustomerComplaint, long? AssignedAdvisorId);

public sealed record CreateServiceOrderRequest(
    long VisitId, byte Priority = 2, int? BayId = null, long? AssignedTechnicianId = null,
    DateTime? PromisedAt = null, string? Notes = null);

public sealed record UpdateServiceOrderRequest(
    byte? Priority, int? BayId, long? AssignedTechnicianId, DateTime? PromisedAt, string? Notes, decimal? DiscountAmount);

public sealed record UpdateServiceOrderStatusRequest(byte Status, string? Notes);

public sealed record AddServiceOrderLineRequest(
    byte LineType, long? ProductId, int? CatalogServiceId, string? ServiceCode, string Description,
    decimal Quantity, decimal UnitPrice, decimal DiscountAmount = 0, decimal? TaxRate = null,
    long? TechnicianId = null);

public sealed record UpdateServiceOrderLineRequest(
    string? Description, decimal? Quantity, decimal? UnitPrice, decimal? DiscountAmount, decimal? TaxRate,
    long? TechnicianId, byte? Status);

public sealed record StartLaborRequest(long TechnicianId, long? ServiceOrderLineId = null, decimal? HourlyRate = null, string? Notes = null);
public sealed record StopLaborRequest(long TimesheetId);

public sealed record SaveInspectionRequest(int TemplateId, long? ServiceOrderId, string? OverallNotes, IReadOnlyList<InspectionResultInput> Results);
public sealed record InspectionResultInput(int TemplateItemId, byte ResultStatus, string? Notes);

public sealed record UpsertWorkshopServiceRequest(
    string Code, string Name, string? NameAr, decimal DefaultHours, decimal DefaultPrice, decimal TaxRate, bool IsActive);

public sealed record CheckOutVisitRequest();
