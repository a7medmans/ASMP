namespace ASMP.Application.Modules.Sales.Dtos;

public enum PosSaleMode : byte
{
    Quick = 1,
    Workshop = 2,
}

public sealed record PaymentMethodDto(
    byte Id,
    string Code,
    string Name,
    string? NameAr,
    bool RequiresReference,
    byte SettlementKind);

public sealed record PosCustomerCreditDto(
    long CustomerId,
    decimal CreditLimit,
    decimal GlBalance,
    decimal AvailableCredit);

public sealed record PosLineRequest(
    long? ProductId,
    string Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal DiscountAmount = 0,
    decimal? TaxRate = null);

public sealed record PosPaymentInput(
    byte PaymentMethodId,
    decimal Amount,
    string? ReferenceNumber = null);

public sealed record PosCheckoutRequest(
    long? CustomerId,
    long? VehicleId,
    decimal HeaderDiscount,
    string? Notes,
    IReadOnlyList<PosLineRequest> Lines,
    IReadOnlyList<PosPaymentInput> Payments,
    long? HoldId = null,
    PosSaleMode SaleMode = PosSaleMode.Quick);

public sealed record PosHoldRequest(
    long? CustomerId,
    long? VehicleId,
    decimal HeaderDiscount,
    string? Notes,
    string? Label,
    IReadOnlyList<PosLineRequest> Lines,
    long? HoldId = null);

public sealed record PosCheckoutResultDto(
    long InvoiceId,
    Guid PublicId,
    string InvoiceNumber,
    decimal GrandTotal,
    decimal PaidAmount,
    decimal BalanceDue,
    byte PaymentStatus,
    long? ServiceOrderId = null,
    long? VisitId = null);

public sealed record PosHoldListItemDto(
    long Id,
    string InvoiceNumber,
    string? Label,
    decimal GrandTotal,
    int LineCount,
    DateTime CreatedAt,
    string? CustomerName);

public sealed record PosHoldDetailDto(
    long Id,
    string InvoiceNumber,
    long? CustomerId,
    long? VehicleId,
    decimal HeaderDiscount,
    string? Notes,
    string? Label,
    IReadOnlyList<PosHoldLineDto> Lines);

public sealed record PosHoldLineDto(
    long? ProductId,
    string Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal DiscountAmount,
    decimal TaxRate);

public sealed record PosSuggestionDto(long ProductId, string Name, decimal SellPrice, decimal TaxRate);

public sealed record PosReceiptDto(
    string InvoiceNumber,
    DateOnly InvoiceDate,
    string BranchName,
    string? CustomerName,
    string? VehiclePlate,
    IReadOnlyList<PosReceiptLineDto> Lines,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal GrandTotal,
    decimal PaidAmount,
    IReadOnlyList<PosReceiptPaymentDto> Payments);

public sealed record PosReceiptLineDto(
    string Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal LineTotal);

public sealed record PosReceiptPaymentDto(string MethodName, decimal Amount, string? ReferenceNumber);
