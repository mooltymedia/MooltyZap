using MooltyZap.Core.Cloud;

namespace MooltyZap.Tests.Cloud;

internal sealed class MemoryCloudStore : ICloudStore
{
    private SortedDictionary<string, byte[]> _contents = new(StringComparer.Ordinal);

    public event EventHandler? Changed;

    public Exception? Failure { get; set; }

    public bool HasRoom { get; set; } = true;

    public bool IsSupported
    {
        get => Failure is null ? field : throw Failure;
        set;
    } = true;

    public bool IsFull
    {
        get => Failure is null ? field : throw Failure;
        private set;
    }

    public IReadOnlyList<string> Keys => [.. Contents.Keys];

    private SortedDictionary<string, byte[]> Contents => Failure is null ? _contents : throw Failure;

    public byte[]? Read(string key) => Contents.GetValueOrDefault(key);

    public void Write(string key, byte[] content)
    {
        Contents[key] = content;
        IsFull = !HasRoom;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Remove(string key) => Contents.Remove(key);

    public void ForgetRefusal() => IsFull = false;

    public void ChangeAccount()
    {
        _contents = new SortedDictionary<string, byte[]>(StringComparer.Ordinal);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
