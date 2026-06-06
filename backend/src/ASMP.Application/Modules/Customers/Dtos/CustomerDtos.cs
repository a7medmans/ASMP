using ASMP.Domain.Customers;

namespace ASMP.Application.Modules.Customers.Dtos;

public sealed record CustomerListItemDto(
    long Id,
    Guid PublicId,
    CustomerType Type,
    string DisplayName,
    string? DisplayNameAr,
    string? Email,
    string? Phone,
    decimal Balance,
    decimal CreditLimit,
    DateTime CreatedAt);

public sealed record CustomerDetailDto(
    long Id,
    Guid PublicId,
    CustomerType Type,
    string DisplayName,
    string? DisplayNameAr,
    string? Email,
    string? Phone,
    string? TaxNumber,
    string? Notes,
    decimal CreditLimit,
    decimal Balance,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed record CreateCustomerRequest(
    CustomerType Type,
    string DisplayName,
    string? DisplayNameAr,
    string? Email,
    string? Phone,
    string? TaxNumber,
    string? Notes,
    decimal CreditLimit = 0);

public sealed record UpdateCustomerRequest(
    string DisplayName,
    string? DisplayNameAr,
    string? Email,
    string? Phone,
    string? TaxNumber,
    string? Notes,
    decimal CreditLimit);

public sealed record CustomerStatsDto(
    int TotalCustomers,
    int IndividualCount,
    int CompanyCount,
    decimal TotalBalance);

public sealed record CustomerLookupItemDto(
    long Id,
    Guid PublicId,
    string DisplayName,
    string? Phone,
    CustomerType Type);

public sealed record CustomerNoteDto(
    long Id,
    long CustomerId,
    string Content,
    bool IsPinned,
    DateTime CreatedAt,
    long? CreatedBy,
    DateTime? UpdatedAt);

public sealed record CustomerActivityDto(
    long Id,
    CustomerActivityType Type,
    string Description,
    long? UserId,
    string? UserName,
    DateTime CreatedAt);

public sealed record CustomerReceivablesSummaryDto(
    decimal GlBalance,
    decimal AvailableCredit,
    decimal OpenInvoicesBalance,
    int OpenInvoiceCount,
    decimal OverdueBalance,
    int OverdueInvoiceCount,
    DateTime? LastTransactionAt);

public enum CustomerWorkEventCategory : byte
{
    Workshop = 1,
    Sales = 2,
    Payment = 3,
    Settlement = 4,
}

public enum CustomerWorkEventType : byte
{
    Visit = 1,
    ServiceOrder = 2,
    SalesInvoice = 3,
    Payment = 4,
    SalesReturn = 5,
    BnplSettlement = 6,
}

public sealed record CustomerWorkTimelineItemDto(
    string EventKey,
    CustomerWorkEventType EventType,
    CustomerWorkEventCategory Category,
    string Title,
    string? Subtitle,
    string? ReferenceNumber,
    decimal? Amount,
    DateTime OccurredAt,
    long? EntityId,
    string? EntityType,
    string? VehiclePlate,
    long? VehicleId = null);

public sealed record CustomerProfileDto(
    CustomerDetailDto Customer,
    IReadOnlyList<CustomerNoteDto> Notes,
    IReadOnlyList<CustomerActivityDto> RecentActivity,
    int TotalNotes,
    int TotalActivities,
    int TotalInvoices,
    int TotalWorkEvents,
    CustomerReceivablesSummaryDto Receivables);

public sealed record CreateCustomerNoteRequest(string Content, bool IsPinned = false);

public sealed record UpdateCustomerNoteRequest(string Content, bool IsPinned = false);
