namespace ASMP.Domain.Products;

public sealed class ProductBrand
{
    public int Id { get; set; }
    public string Code { get; set; } = default!;
    public string Name { get; set; } = default!;
    public string? NameAr { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }

    public static ProductBrand Create(string code, string name, string? nameAr = null, int sortOrder = 0) =>
        new()
        {
            Code = code.Trim().ToUpperInvariant(),
            Name = name.Trim(),
            NameAr = nameAr?.Trim(),
            SortOrder = sortOrder,
            IsActive = true,
        };
}
