namespace MooltyZap.Core.Cloud;

public interface IBackupKeyring
{
    byte[]? Read(string id);

    void Write(string id, byte[] key);

    void Clear();
}
