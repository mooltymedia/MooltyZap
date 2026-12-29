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

    public static string? SyncServer { get; } =
        Environment.GetEnvironmentVariable("MooltyZap__SyncServer")
        ?? typeof(AppInfo).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(metadata => metadata.Key == "MooltyZapSyncServer")?.Value;

    public static string InstanceName { get; } =
        typeof(AppInfo).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .First(metadata => metadata.Key == "MooltyZapInstanceName").Value!;

    public static string UserAgent { get; } = $"{Name}/{Version}";

    public static string Title { get; } = $"{Name} {Version}";
}
