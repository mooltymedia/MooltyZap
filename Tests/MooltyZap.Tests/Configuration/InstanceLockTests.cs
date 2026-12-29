using System.Runtime.Versioning;
using MooltyZap.Core.Configuration;

namespace MooltyZap.Tests.Configuration;

[SupportedOSPlatform("windows")]
public sealed class InstanceLockTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly string _name = $"MooltyZap.Tests.{Guid.NewGuid():N}";

    [Fact]
    public void TryAcquire_AllowsOneInstancePerName()
    {
        using var first = InstanceLock.TryAcquire(_name);
        using var other = InstanceLock.TryAcquire($"{_name}.Development");

        Assert.NotNull(first);
        Assert.NotNull(other);
        Assert.Null(InstanceLock.TryAcquire(_name));
    }

    [Fact]
    public void TryAcquire_AfterTheFirstIsClosed_Succeeds()
    {
        InstanceLock.TryAcquire(_name)!.Dispose();

        using var next = InstanceLock.TryAcquire(_name);

        Assert.NotNull(next);
    }

    [Fact]
    public void Acquire_WhileTheNameIsTaken_GivesUp()
    {
        using var first = InstanceLock.TryAcquire(_name);

        Assert.Null(InstanceLock.Acquire(_name, TimeSpan.FromMilliseconds(300)));
    }

    [Fact]
    public async Task Acquire_WhenTheFirstCloses_TakesItsPlace()
    {
        var first = InstanceLock.TryAcquire(_name)!;
        var next = Task.Run(() => InstanceLock.Acquire(_name, Timeout), TestContext.Current.CancellationToken);
        await Task.Delay(300, TestContext.Current.CancellationToken);
        first.Dispose();

        using var acquired = await next;

        Assert.NotNull(acquired);
    }

    [Fact]
    public void AcquireOrShowExisting_AsksTheOpenInstanceToShow()
    {
        using var first = InstanceLock.TryAcquire(_name)!;
        var showCount = 0;
        first.OnShowRequested(confirm =>
        {
            Interlocked.Increment(ref showCount);
            confirm();
        });

        for (var attempt = 1; attempt <= 2; attempt++)
        {
            var result = InstanceLock.AcquireOrShowExisting(_name, Timeout);

            Assert.Null(result.Lock);
            Assert.True(result.ExistingWasShown);
            Assert.True(showCount >= attempt);
        }
    }

    [Fact]
    public async Task AcquireOrShowExisting_SeveralLaunchesAtOnce_AllGetAnAnswer()
    {
        using var first = InstanceLock.TryAcquire(_name)!;
        var launches = Enumerable.Range(0, 4)
            .Select(_ => Task.Run(() => InstanceLock.AcquireOrShowExisting(_name, Timeout), TestContext.Current.CancellationToken))
            .ToArray();
        await Task.Delay(500, TestContext.Current.CancellationToken);
        first.OnShowRequested(confirm => confirm());

        var results = await Task.WhenAll(launches);

        Assert.All(results, result => Assert.True(result.ExistingWasShown));
    }

    [Fact]
    public async Task AcquireOrShowExisting_WhenTheOpenInstanceIsClosing_TakesItsPlace()
    {
        var first = InstanceLock.TryAcquire(_name)!;
        var next = Task.Run(() => InstanceLock.AcquireOrShowExisting(_name, Timeout), TestContext.Current.CancellationToken);
        await Task.Delay(300, TestContext.Current.CancellationToken);
        first.Dispose();

        var result = await next;

        using (result.Lock)
        {
            Assert.NotNull(result.Lock);
            Assert.False(result.ExistingWasShown);
        }
    }

    [Fact]
    public void AcquireOrShowExisting_WhenTheOpenInstanceDoesNotAnswer_AsksOnceAndGivesUp()
    {
        using var first = InstanceLock.TryAcquire(_name)!;
        var showCount = 0;
        first.OnShowRequested(_ => Interlocked.Increment(ref showCount));

        var result = InstanceLock.AcquireOrShowExisting(_name, TimeSpan.FromSeconds(1));

        Assert.Null(result.Lock);
        Assert.False(result.ExistingWasShown);
        Assert.Equal(1, showCount);
    }
}
