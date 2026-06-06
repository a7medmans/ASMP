namespace ASMP.Application.Common;

/// <summary>
/// يختار اسم العميل للعرض: العربي أولاً (حتى مع البيانات المعكوسة في displayName/displayNameAr).
/// </summary>
public static class CustomerDisplayName
{
    private static bool HasArabicLetters(string? value) =>
        !string.IsNullOrWhiteSpace(value) && value.Any(ch => ch >= '\u0600' && ch <= '\u06FF');

    public static string Choose(string? displayName, string? displayNameAr)
    {
        if (HasArabicLetters(displayName)) return displayName!;
        if (HasArabicLetters(displayNameAr)) return displayNameAr!;
        return displayName ?? displayNameAr ?? "—";
    }
}
