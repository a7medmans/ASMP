namespace ASMP.Application.Common;

public static class AccountDisplay
{
    public static string Name(string name, string? nameAr) =>
        !string.IsNullOrWhiteSpace(nameAr) ? nameAr.Trim() : name;

    public static string? LineDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description)) return description;
        var idx = description.IndexOf(" — ", StringComparison.Ordinal);
        return idx > 0 ? description[..idx].Trim() : description;
    }
}
