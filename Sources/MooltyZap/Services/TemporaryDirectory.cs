using System.IO;

namespace MooltyZap.Services;

internal sealed class TemporaryDirectory : IDisposable
{
    public string Path { get; } = Directory.CreateDirectory(System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonDocuments), $"MooltyZap-{Guid.NewGuid():N}"[..18])).FullName;

    public void Dispose()
    {
        try
        {
            Directory.Delete(Path, recursive: true);
        }
        catch (IOException)
        {
        }
    }
}
