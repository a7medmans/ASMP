using ASMP.Domain.Common;

namespace ASMP.Domain.Products;

public sealed class ProductBarcode : Entity
{
    public long ProductId { get; set; }
    public string Barcode { get; set; } = default!;
    public BarcodeType BarcodeType { get; set; } = BarcodeType.Ean13;
    public bool IsPrimary { get; set; }

    public Product Product { get; set; } = default!;

    public static ProductBarcode Create(long productId, string barcode, BarcodeType type, bool isPrimary) =>
        new()
        {
            ProductId = productId,
            Barcode = barcode.Trim(),
            BarcodeType = type,
            IsPrimary = isPrimary,
        };
}
