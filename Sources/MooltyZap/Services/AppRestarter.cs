using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using MooltyZap.Core.Updates;

namespace MooltyZap.Services;

public sealed class AppRestarter : IAppRestarter
{
    private ProcessStartInfo? _next;

    public void CloseAndStart(ProcessStartInfo program)
    {
        _next = program;
        Application.Current.Shutdown();
    }

    public void StartNextIfRequested()
    {
        if (_next is null)
        {
            return;
        }

        try
        {
            Process.Start(_next)?.Dispose();
        }
        catch (Win32Exception)
        {
            Process.Start(new ProcessStartInfo(Environment.ProcessPath!, Environment.GetCommandLineArgs().Skip(1)))?.Dispose();
        }
    }
}
