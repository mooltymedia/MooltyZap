using System.Globalization;
using MooltyZap.Mobile.Services;
using MooltyZap.Mobile.Themes;

namespace MooltyZap.Mobile.Converters;

public abstract class OneWayConverter : IValueConverter
{
    public abstract object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}

public sealed class ExistsConverter : OneWayConverter
{
    private const string Invert = "invert";

    public override object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var exists = value switch
        {
            null => false,
            string text => text.Length > 0,
            bool flag => flag,
            _ => true,
        };

        return Equals(parameter, Invert) ? !exists : exists;
    }
}

public sealed class PictureConverter : OneWayConverter
{
    public override object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string path ? PictureFiles.Load(path) : null;
}

public sealed class MoodConverter : OneWayConverter
{
    public override object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string path ? PictureFiles.LoadMood(path) : null;
}

public sealed class ProfileBrushConverter : OneWayConverter
{
    public override object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        ProfileShades.Find(value as string);
}
