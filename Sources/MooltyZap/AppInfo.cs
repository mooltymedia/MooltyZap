using System.Reflection;
using System.Runtime.InteropServices;
using MooltyZap.Services;

namespace MooltyZap;

public static class AppInfo
{
    public const string Name = "MooltyZap";

    public const string Author = "Mathieu Colin";

    public static bool HasOwnUpdates { get; } = StorePackage.DataDirectory is null;

    public static string Runtime { get; } = $"{RuntimeInformation.FrameworkDescription} · {RuntimeInformation.OSDescription}";

    public static string Copyright { get; } =
        typeof(AppInfo).Assembly.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright ?? string.Empty;

    public static string Version { get; } =
        typeof(AppInfo).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0]
        ?? "0.0.0";

    public static string Title { get; } = $"{Name} {Version}";
}
