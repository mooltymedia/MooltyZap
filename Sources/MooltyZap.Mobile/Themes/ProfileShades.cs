using MooltyZap.Mobile.Converters;

namespace MooltyZap.Mobile.Themes;

public static class ProfileShades
{
    private static readonly Dictionary<string, (string Dark, string Light)> Shades = new(StringComparer.Ordinal)
    {
        ["red"] = ("#B00000", "#FF6A55"),
        ["blue"] = ("#1D7FD8", "#6FD3FF"),
        ["gold"] = ("#C98A00", "#FFD666"),
        ["green"] = ("#1F8F4D", "#6BE59A"),
        ["violet"] = ("#6A35C9", "#B493FF"),
        ["orange"] = ("#D2571A", "#FFA766"),
        ["pink"] = ("#C22672", "#FF8DBB"),
        ["teal"] = ("#0E8585", "#5FDDD5"),
    };

    public static Brush Find(string? color)
    {
        var (dark, light) = Shades.GetValueOrDefault(color ?? string.Empty, Shades["red"]);
        return HexColors.ToGradient(dark, light);
    }
}
