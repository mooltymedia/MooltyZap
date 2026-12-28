using MooltyZap.Core.Configuration;

namespace MooltyZap.Mobile.Services;

public sealed class MobileShellLauncher : IShellLauncher
{
    public void Open(string target)
    {
        if (Uri.TryCreate(target, UriKind.Absolute, out var address) && address.Scheme == Uri.UriSchemeHttps)
        {
            _ = Launcher.Default.OpenAsync(address);
        }
    }
}
