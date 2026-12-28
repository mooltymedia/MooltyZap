namespace MooltyZap.Core.Configuration;

public sealed record AppDetails(string Name, string Version, string Author, string Copyright, string Runtime);

public interface IShellLauncher
{
    void Open(string target);
}
