using Microsoft.Maui.Controls.Shapes;

namespace MooltyZap.Mobile.Themes;

public static class Palette
{
    public const string Card = nameof(Card);
    public const string Line = nameof(Line);
    public const string Overlay = nameof(Overlay);
    public const string SwitchOff = nameof(SwitchOff);
    public const string Chip = nameof(Chip);

    public static Color Accent { get; } = Color.FromArgb("#E00A0A");

    public static Color Coral { get; } = Color.FromArgb("#FF6A55");

    public static RoundRectangle Rounded(double radius) => new() { CornerRadius = new CornerRadius(radius) };
}
