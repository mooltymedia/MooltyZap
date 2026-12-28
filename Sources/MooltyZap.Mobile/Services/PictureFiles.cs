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

    public static ImageSource? LoadMood(string path)
    {
#if ANDROID || IOS
        try
        {
            using var stream = Open(path);
            using var picture = PlatformImage.FromStream(stream);
            using var mood = picture.Downsize(MoodSize);
            using var copy = new MemoryStream();
            mood.Save(copy);
            var bytes = copy.ToArray();
            return ImageSource.FromStream(() => new MemoryStream(bytes));
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
            return null;
        }
#else
        Debug.WriteLine(path);
        return null;
#endif
    }

#if ANDROID
    private static Stream Open(string path) => Android.App.Application.Context.Assets!.Open(path);
#else
    private static FileStream Open(string path) => File.OpenRead(path);
#endif
}
