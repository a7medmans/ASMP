namespace ASMP.Domain.Purchases;

public enum PurchaseInvoiceStatus : byte
{
    Draft = 1,
    Posted = 2,
    PartiallyPaid = 3,
    Paid = 4,
    Void = 5,
    Returned = 6,
}

public enum PurchaseOrderStatus : byte
{
    Draft = 1,
    Approved = 2,
    PartiallyReceived = 3,
    FullyReceived = 4,
    Cancelled = 5,
}

public enum GoodsReceiptStatus : byte
{
    Draft = 1,
    Posted = 2,
    Void = 3,
}
