using System.Diagnostics;

namespace MooltyZap.Core.Updates;

public interface IAppRestarter
{
    void CloseAndStart(ProcessStartInfo program);
}
