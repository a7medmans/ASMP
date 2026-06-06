namespace ASMP.Application.Common;

/// <summary>
/// يختار اسم المنتج للعرض: العربي أولاً (حتى مع البيانات القديمة المعكوسة في name/nameAr).
/// </summary>
public static class ProductDisplayName
{
    private static bool HasArabicLetters(string? value) =>
        !string.IsNullOrWhiteSpace(value) && value.Any(ch => ch >= '\u0600' && ch <= '\u06FF');

    public static string Choose(string? name, string? nameAr)
    {
        if (HasArabicLetters(nameAr)) return nameAr!;
        if (HasArabicLetters(name)) return name!;
        return nameAr ?? name ?? "—";
    }
}
