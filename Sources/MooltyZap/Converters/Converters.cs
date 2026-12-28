using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MooltyZap.Converters;

public abstract class OneWayConverter : IValueConverter
{
    public abstract object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}

public sealed class VisibleWhenConverter : OneWayConverter
{
    public bool IsInverted { get; set; }

    public override object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var isVisible = parameter is not null
            ? string.Equals(value?.ToString(), parameter.ToString(), StringComparison.Ordinal)
            : value switch
            {
                bool flag => flag,
                string text => text.Length > 0,
                int count => count > 0,
                _ => value is not null,
            };

        return isVisible != IsInverted ? Visibility.Visible : Visibility.Collapsed;
    }
}

public sealed class PictureConverter : OneWayConverter
{
    public override object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string path || !File.Exists(path))
        {
            return null;
        }

        try
        {
            var picture = new BitmapImage();
            picture.BeginInit();
            picture.UriSource = new Uri(path);
            picture.CacheOption = BitmapCacheOption.OnLoad;
            if (parameter is string width)
            {
                picture.DecodePixelWidth = int.Parse(width, CultureInfo.InvariantCulture);
            }

            picture.EndInit();
            picture.Freeze();
            return picture;
        }
        catch (Exception exception) when (exception is NotSupportedException or IOException)
        {
            return null;
        }
    }
}

public sealed class ProfileBrushConverter : OneWayConverter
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

    public override object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var (dark, light) = Shades.GetValueOrDefault(value as string ?? string.Empty, Shades["red"]);
        var brush = new LinearGradientBrush(
            (Color)ColorConverter.ConvertFromString(dark),
            (Color)ColorConverter.ConvertFromString(light),
            45);
        brush.Freeze();
        return brush;
    }
}

public sealed class SameValueConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object? parameter, CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(values);
        return values.Length == 2 && Equals(values[0], values[1]);
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
