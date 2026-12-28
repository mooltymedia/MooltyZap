using MooltyZap.Core.Cloud;

namespace MooltyZap.Tests.Cloud;

internal sealed class MemoryKeyring : IBackupKeyring
{
    public Dictionary<string, byte[]> Keys { get; } = [];

    public bool Fails { get; set; }

    public bool Forgets { get; set; }

    public byte[]? Read(string id) => Fails ? throw new InvalidOperationException("trousseau") : Keys.GetValueOrDefault(id);

    public void Write(string id, byte[] key)
    {
        if (Fails)
        {
            throw new InvalidOperationException("trousseau");
        }

        if (!Forgets)
        {
            Keys.Add(id, key);
        }
    }

    public void Clear()
    {
        if (Fails)
        {
            throw new InvalidOperationException("trousseau");
        }

        Keys.Clear();
    }
}
