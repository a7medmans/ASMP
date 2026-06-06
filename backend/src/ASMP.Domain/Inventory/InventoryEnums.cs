namespace ASMP.Domain.Inventory;

public enum InventoryTransactionType : byte
{
    PurchaseReceipt = 1,
    SaleIssue = 2,
    ServiceConsumption = 3,
    AdjustmentIn = 4,
    AdjustmentOut = 5,
    TransferOut = 6,
    TransferIn = 7,
    ReturnToSupplier = 8,
    CustomerReturn = 9,
}

public enum AdjustmentReason : byte
{
    PhysicalCount = 1,
    Damage = 2,
    Expired = 3,
    Other = 4,
}

public enum AdjustmentStatus : byte
{
    Draft = 1,
    Posted = 2,
}
