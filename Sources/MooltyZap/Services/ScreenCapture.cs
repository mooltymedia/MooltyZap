using System.IO;
using Microsoft.Extensions.DependencyInjection;
using MooltyZap.Core.Catalog;
using MooltyZap.Core.Profiles;
using MooltyZap.Core.ViewModels;

namespace MooltyZap.Services;

internal static class ScreenCapture
{
    public static Task RunAsync(MainWindow window, IServiceProvider services, string directory)
    {
        Directory.CreateDirectory(directory);
        return ScreenTour.RunAsync(
            services.GetRequiredService<MainViewModel>(),
            services.GetRequiredService<MovieCatalog>(),
            services.GetRequiredService<IProfileRepository>(),
            name => window.SaveCaptureAsync(Path.Combine(directory, $"{name}.png")));
    }
}
