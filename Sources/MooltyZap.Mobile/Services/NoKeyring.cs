using MooltyZap.Core.Cloud;

namespace MooltyZap.Mobile.Services;

public sealed class NoKeyring : IBackupKeyring
{
    public byte[]? Read(string id) => null;

    public void Write(string id, byte[] key)
    {
    }

    public void Clear()
    {
    }
}
