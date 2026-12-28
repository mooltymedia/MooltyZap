namespace MooltyZap.Core.Configuration;

public sealed record AppDetails(string Name, string Version, string Copyright);

public interface IShellLauncher
{
    void Open(string target);
}
