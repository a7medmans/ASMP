namespace ASMP.Application.Modules.Purchases;

internal static class SupplierDisplay
{
    public static string Name(string name, string? nameAr) =>
        !string.IsNullOrWhiteSpace(nameAr) ? nameAr : name;

    public static bool TryNormalizeNames(string? name, string? nameAr, out string normalizedName, out string? normalizedNameAr)
    {
        normalizedName = name?.Trim() ?? "";
        normalizedNameAr = nameAr?.Trim();
        if (string.IsNullOrWhiteSpace(normalizedName) && string.IsNullOrWhiteSpace(normalizedNameAr))
            return false;

        if (string.IsNullOrWhiteSpace(normalizedNameAr))
            normalizedNameAr = normalizedName;
        if (string.IsNullOrWhiteSpace(normalizedName))
            normalizedName = normalizedNameAr!;

        return true;
    }
}
