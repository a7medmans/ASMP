using System.Text.RegularExpressions;

namespace ASMP.Infrastructure.Notifications;

internal static partial class NotificationTemplateRenderer
{
    public static string Render(string template, IReadOnlyDictionary<string, string>? data)
    {
        if (data is null || data.Count == 0) return template;
        return PlaceholderRegex().Replace(template, m =>
        {
            var key = m.Groups[1].Value;
            return data.TryGetValue(key, out var val) ? val : m.Value;
        });
    }

    [GeneratedRegex(@"\{\{(\w+)\}\}", RegexOptions.Compiled)]
    private static partial Regex PlaceholderRegex();
}
