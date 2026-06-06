using System.Text;
using ASMP.Application.Modules.Inventory.Dtos;
using ASMP.Domain.Inventory;
using ASMP.Domain.Products;

namespace ASMP.Application.Modules.Inventory;

internal static class InventoryCsvExport
{
    private static string Esc(string? value) =>
        string.IsNullOrEmpty(value) ? "" : $"\"{value.Replace("\"", "\"\"")}\"";

    public static byte[] BuildStockCsv(IReadOnlyList<StockListItemDto> items)
    {
        var sb = new StringBuilder();
        sb.AppendLine("\uFEFFSKU,المنتج,الباركود,العلامة,الفئة,النوع,الكمية,المتاح,متوسط التكلفة,قيمة المخزون,حد أدنى,منخفض,نفد");
        foreach (var x in items)
        {
            sb.AppendLine(string.Join(",",
                Esc(x.Sku),
                Esc(x.Name),
                Esc(x.Barcode),
                Esc(x.Brand),
                Esc(x.CategoryName),
                ProductTypeLabel(x.ProductType),
                x.QuantityOnHand,
                x.AvailableQuantity,
                x.WeightedAvgCost,
                x.StockValue,
                x.MinStockLevel,
                x.IsBelowMin ? "نعم" : "لا",
                x.QuantityOnHand == 0 ? "نعم" : "لا"));
        }
        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    public static byte[] BuildLedgerCsv(IReadOnlyList<LedgerListItemDto> items)
    {
        var sb = new StringBuilder();
        sb.AppendLine("\uFEFFالتاريخ,المنتج,SKU,نوع الحركة,نوع المرجع,رقم المرجع,الكمية,تكلفة الوحدة,متوسط التكلفة بعد,الرصيد بعد,ملاحظات");
        foreach (var x in items)
        {
            sb.AppendLine(string.Join(",",
                x.OccurredAt.ToString("yyyy-MM-dd HH:mm"),
                Esc(x.ProductName),
                Esc(x.Sku),
                TransactionTypeLabel(x.TransactionType),
                Esc(x.ReferenceType),
                x.ReferenceId,
                x.QuantityDelta,
                x.UnitCost,
                x.WacAfter,
                x.QuantityAfter,
                Esc(x.Notes)));
        }
        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private static string ProductTypeLabel(ProductType type) => type switch
    {
        ProductType.Part => "قطعة غيار",
        ProductType.Consumable => "مستهلكات",
        ProductType.Service => "خدمة",
        _ => type.ToString(),
    };

    private static string TransactionTypeLabel(InventoryTransactionType type) => type switch
    {
        InventoryTransactionType.PurchaseReceipt => "استلام شراء",
        InventoryTransactionType.SaleIssue => "صرف مبيعات",
        InventoryTransactionType.ServiceConsumption => "استهلاك مركز الخدمة",
        InventoryTransactionType.AdjustmentIn => "تسوية +",
        InventoryTransactionType.AdjustmentOut => "تسوية -",
        InventoryTransactionType.TransferOut => "تحويل صادر",
        InventoryTransactionType.TransferIn => "تحويل وارد",
        InventoryTransactionType.ReturnToSupplier => "مرتجع مورد",
        InventoryTransactionType.CustomerReturn => "مرتجع عميل",
        _ => type.ToString(),
    };
}
