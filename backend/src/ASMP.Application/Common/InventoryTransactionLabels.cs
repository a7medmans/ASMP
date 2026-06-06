using ASMP.Domain.Inventory;

namespace ASMP.Application.Common;

/** تسميات عربية لأنواع حركة المخزون والمراجع — للتقارير والتصدير */
public static class InventoryTransactionLabels
{
    public static string MovementLabel(InventoryTransactionType type) => type switch
    {
        InventoryTransactionType.PurchaseReceipt => "استلام شراء",
        InventoryTransactionType.SaleIssue => "صرف مبيعات",
        InventoryTransactionType.ServiceConsumption => "استهلاك مركز الخدمة",
        InventoryTransactionType.AdjustmentIn => "تسوية زيادة",
        InventoryTransactionType.AdjustmentOut => "تسوية نقص",
        InventoryTransactionType.TransferOut => "تحويل صادر",
        InventoryTransactionType.TransferIn => "تحويل وارد",
        InventoryTransactionType.ReturnToSupplier => "مرتجع مورد",
        InventoryTransactionType.CustomerReturn => "مرتجع عميل",
        _ => "حركة مخزون",
    };

    public static string MovementLabel(byte typeId) =>
        Enum.IsDefined(typeof(InventoryTransactionType), typeId)
            ? MovementLabel((InventoryTransactionType)typeId)
            : "حركة مخزون";

    public static string StockStatusLabel(decimal onHand, decimal minLevel) =>
        onHand <= 0 ? "نفد المخزون"
        : minLevel > 0 && onHand < minLevel ? "منخفض المخزون"
        : "طبيعي";

    public static string ReferenceLabel(string? referenceType, long referenceId)
    {
        var type = referenceType?.ToLowerInvariant() ?? "";
        if (type.Contains("purchase", StringComparison.Ordinal) || type.Contains("invoice", StringComparison.Ordinal))
            return $"فاتورة شراء رقم {referenceId}";
        if (type.Contains("sale", StringComparison.Ordinal) || type.Contains("pos", StringComparison.Ordinal))
            return $"مبيعات رقم {referenceId}";
        if (type.Contains("adjust", StringComparison.Ordinal))
            return $"تسوية رقم {referenceId}";
        if (type.Contains("transfer", StringComparison.Ordinal))
            return $"تحويل رقم {referenceId}";
        if (type.Contains("return", StringComparison.Ordinal))
            return $"مرتجع رقم {referenceId}";
        if (type.Contains("grn", StringComparison.Ordinal) || type.Contains("receipt", StringComparison.Ordinal))
            return $"استلام رقم {referenceId}";
        return referenceId > 0 ? $"مرجع رقم {referenceId}" : "—";
    }
}
