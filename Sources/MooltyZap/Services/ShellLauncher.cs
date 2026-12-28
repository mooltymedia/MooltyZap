using System.Diagnostics;
using MooltyZap.Core.Configuration;

namespace MooltyZap.Services;

public sealed class ShellLauncher : IShellLauncher
{
    public void Open(string target) =>
        Process.Start(new ProcessStartInfo(target) { UseShellExecute = true })?.Dispose();
}
