using System.Reflection;
using System.Runtime.InteropServices;

namespace MooltyZap.Mobile;

public static class MobileApp
{
    public const string Name = "MooltyZap";

    public const string Author = "Mathieu Colin";

    public static string Runtime { get; } = $"{RuntimeInformation.FrameworkDescription} · {RuntimeInformation.OSDescription}";

    public static string Copyright { get; } =
        typeof(MobileApp).Assembly.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright ?? $"© {Author}";

    public static string? SyncServer { get; } =
        typeof(MobileApp).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(metadata => metadata.Key == "MooltyZapSyncServer")?.Value;

    public static string Version { get; } =
        typeof(MobileApp).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0]
        ?? "0.0.0";
}
