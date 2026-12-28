using System.Globalization;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MooltyZap.Converters;

public sealed class MoodConverter : OneWayConverter
{
    private const string PictureWidth = "64";
    private const int Channels = 4;
    private const int Radius = 5;
    private const int Passes = 3;

    private readonly PictureConverter _pictures = new();

    public override object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (_pictures.Convert(value, targetType, PictureWidth, culture) is not BitmapSource picture)
        {
            return null;
        }

        var source = new FormatConvertedBitmap(picture, PixelFormats.Bgr32, null, 0);
        var (width, height) = (source.PixelWidth, source.PixelHeight);
        var pixels = new byte[width * height * Channels];
        source.CopyPixels(pixels, width * Channels, 0);

        for (var pass = 0; pass < Passes; pass++)
        {
            pixels = Blur(pixels, height, width, width * Channels, Channels);
            pixels = Blur(pixels, width, height, Channels, width * Channels);
        }

        var mood = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgr32, null, pixels, width * Channels);
        mood.Freeze();
        return mood;
    }

    private static byte[] Blur(byte[] pixels, int lineCount, int lineLength, int lineStep, int pixelStep)
    {
        var result = new byte[pixels.Length];
        for (var line = 0; line < lineCount; line++)
        {
            for (var position = 0; position < lineLength; position++)
            {
                for (var channel = 0; channel < Channels; channel++)
                {
                    var sum = 0;
                    for (var offset = -Radius; offset <= Radius; offset++)
                    {
                        var neighbour = Math.Clamp(position + offset, 0, lineLength - 1);
                        sum += pixels[(line * lineStep) + (neighbour * pixelStep) + channel];
                    }

                    result[(line * lineStep) + (position * pixelStep) + channel] = (byte)(sum / ((2 * Radius) + 1));
                }
            }
        }

        return result;
    }
}
