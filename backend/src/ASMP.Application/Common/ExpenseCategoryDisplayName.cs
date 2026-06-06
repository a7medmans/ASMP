namespace ASMP.Application.Common;

/// <summary>اسم تصنيف المصروف للعرض — العربي أولاً.</summary>
public static class ExpenseCategoryDisplayName
{
    public static string Choose(string name, string? nameAr) => AccountDisplay.Name(name, nameAr);
}
