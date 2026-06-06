namespace ASMP.Domain.Products;

public enum ProductType : byte
{
    Part = 1,
    Consumable = 2,
    Service = 3,
}

public enum BarcodeType : byte
{
    Ean13 = 1,
    Code128 = 2,
}
