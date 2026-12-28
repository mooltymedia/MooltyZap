using System.Globalization;

namespace MooltyZap.Mobile.Converters;

public static class HexColors
{
    private static readonly Dictionary<string, Color> Cache = new(StringComparer.OrdinalIgnoreCase);

    public static Color ToColor(string? hex)
    {
        if (string.IsNullOrWhiteSpace(hex))
        {
            return Colors.Transparent;
        }

        if (!Cache.TryGetValue(hex, out var color))
        {
            color = Color.TryParse(hex, out var parsed) ? parsed : Colors.Transparent;
            Cache[hex] = color;
        }

        return color;
    }

    public static LinearGradientBrush ToGradient(string? from, string? to) => new(
        [new GradientStop(ToColor(from), 0), new GradientStop(ToColor(to), 1)],
        new Point(0, 0),
        new Point(1, 1));
}
