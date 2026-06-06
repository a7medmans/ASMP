namespace ASMP.Domain.Products;

public sealed class Category
{
    public int Id { get; set; }
    public int? ParentId { get; set; }
    public string Code { get; set; } = default!;
    public string Name { get; set; } = default!;
    public string? NameAr { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }

    public Category? Parent { get; set; }
    public ICollection<Category> Children { get; set; } = [];

    public static Category Create(string code, string name, string? nameAr, int? parentId, int sortOrder = 0) =>
        new()
        {
            Code = code.Trim(),
            Name = name.Trim(),
            NameAr = nameAr?.Trim(),
            ParentId = parentId,
            SortOrder = sortOrder,
            IsActive = true,
        };
}
