namespace MooltyZap.Core.Profiles;

public static class ProfileColors
{
    public static IReadOnlyList<string> All { get; } = ["red", "blue", "gold", "green", "violet", "orange", "pink", "teal"];

    public static bool IsKnown(string? color) => color is not null && All.Contains(color, StringComparer.Ordinal);

    public static string FirstFree(IEnumerable<string> used) => All.Except(used, StringComparer.Ordinal).FirstOrDefault() ?? All[0];
}
