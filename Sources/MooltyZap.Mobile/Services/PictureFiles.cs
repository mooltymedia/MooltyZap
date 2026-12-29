using System.Diagnostics;
using MooltyZap.Core.Pictures;
#if ANDROID || IOS
using Microsoft.Maui.Graphics.Platform;
#endif

namespace MooltyZap.Mobile.Services;

public static class PictureFiles
{
    private const string Folder = "Images";

#if ANDROID || IOS
    private const float MoodSize = 18;
    private const float SmallSize = 400;
#endif

    public static IMoviePictures Find()
    {
#if ANDROID
        return new PictureNames((Android.App.Application.Context.Assets?.List(Folder) ?? []).Select(name => $"{Folder}/{name}"));
#elif IOS
        return new PictureDirectory(new[] { Path.Combine(Foundation.NSBundle.MainBundle.BundlePath, Folder) });
#else
        return new PictureDirectory(new[] { Path.Combine(AppContext.BaseDirectory, Folder) });
#endif
    }

    public static ImageSource Load(string path) => ImageSource.FromStream(() => Open(path));

    public static Func<ImageSource>? LoadSmall(string path) =>
#if ANDROID || IOS
        Shrink(path, SmallSize, ImageFormat.Jpeg);
#else
        () => Load(path);
#endif

#if ANDROID || IOS
    public static ImageSource? LoadMood(string path) => Shrink(path, MoodSize, ImageFormat.Png)?.Invoke();

    private static Func<ImageSource>? Shrink(string path, float size, ImageFormat format)
    {
        try
        {
            using var stream = Open(path);
            using var picture = PlatformImage.FromStream(stream);
            using var small = picture.Downsize(size);
            using var copy = new MemoryStream();
            small.Save(copy, format);
            var bytes = copy.ToArray();
            return () => ImageSource.FromStream(() => new MemoryStream(bytes));
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
            return null;
        }
    }
#else
    public static ImageSource? LoadMood(string path)
    {
        Debug.WriteLine(path);
        return null;
    }
#endif

#if ANDROID
    private static Stream Open(string path) => Android.App.Application.Context.Assets!.Open(path);
#else
    private static FileStream Open(string path) => File.OpenRead(path);
#endif
}
