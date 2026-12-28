namespace MooltyZap.Core.Localization;

public sealed class LocalizedText : Dictionary<string, string>
{
    public LocalizedText()
        : base(StringComparer.OrdinalIgnoreCase)
    {
    }

    public string In(string? language)
    {
        if (language is not null && TryGetValue(language.Trim(), out var text) && !string.IsNullOrWhiteSpace(text))
        {
            return text;
        }

        return TryGetValue(AppLanguages.English, out var fallback) ? fallback : Values.FirstOrDefault() ?? string.Empty;
    }
}
