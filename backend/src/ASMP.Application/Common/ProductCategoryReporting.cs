namespace ASMP.Application.Common;

/// <summary>
/// معيار موحّد لفئات المنتجات في التقارير — نفس مصدر المخزون (<c>/products/categories</c>).
/// </summary>
public static class ProductCategoryReporting
{
    public const string UncategorizedCode = "UNCATEGORIZED";

    public const string UncategorizedNameAr = "غير مصنف";

    public const string UncategorizedNameEn = "Uncategorized";

    /// <summary>يُعرض في التقارير عند غياب فئة المنتج أو غياب المنتج على السطر.</summary>
    public static string ResolveDisplayName(int? categoryId, string? categoryNameAr, string? categoryName) =>
        categoryId is null or 0
            ? UncategorizedNameAr
            : !string.IsNullOrWhiteSpace(categoryNameAr)
                ? categoryNameAr
                : categoryName ?? UncategorizedNameAr;

    public static bool IsUncategorized(int? categoryId, long? productId) =>
        !productId.HasValue || !categoryId.HasValue || categoryId == 0;
}
