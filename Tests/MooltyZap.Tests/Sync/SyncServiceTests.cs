using System.Text;
using MooltyZap.Core.Stats;
using MooltyZap.Core.Sync;

namespace MooltyZap.Tests.Sync;

public sealed class SyncServiceTests
{
    private static readonly Dictionary<string, string> KeepApart = [];

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Link_GivesANewDeviceEveryProfileAndScore()
    {
        await using var server = await LocalServer.StartAsync(("PageSize", "20"));
        using var computer = await SyncDevice.CreateAsync(server, 1, "Alex", "Sam");
        using var phone = await SyncDevice.CreateAsync(server, 2);
        await computer.AddProfileAsync("Lou");
        await computer.PlayAsync(34, "Alex");
        await computer.PlayAsync(5, "Lou");

        await phone.LinkAsync(computer);

        Assert.True(computer.Service.IsLinked);
        Assert.True(phone.Service.IsLinked);
        Assert.Equal(39, (await phone.ReadRoundsAsync()).Count);
        await AssertSameAsync(computer, phone);
        Assert.Equal(0, await computer.Store.CountPendingAsync(CancellationToken));
        Assert.Equal(0, await phone.Store.CountPendingAsync(CancellationToken));
        Assert.Single(Directory.GetFiles(phone.Database.BackupsDirectory, $"*{SyncStore.BackupLabel}*"));
        Assert.Single(Directory.GetFiles(computer.Database.BackupsDirectory, $"*{SyncStore.BackupLabel}*"));
    }

    [Fact]
    public async Task BothDevices_FollowGamesProfilesAndDeletions()
    {
        await using var server = await LocalServer.StartAsync();
        using var computer = await SyncDevice.CreateAsync(server, 1, "Alex");
        using var phone = await SyncDevice.CreateAsync(server, 2);
        await phone.LinkAsync(computer);
        var changes = new List<string>();
        computer.Service.RemoteChangesApplied += (_, change) => changes.AddRange(change.ProfileIds);

        await computer.PlayAsync(12, "Alex");
        await phone.PlayAsync(7, "Alex");
        await phone.AddProfileAsync("Lou");
        await phone.PlayAsync(3, "Lou");
        await SyncAllAsync(computer, phone);

        Assert.Equal(22, (await computer.ReadRoundsAsync()).Count);
        await AssertSameAsync(computer, phone);
        Assert.Contains((await phone.GetProfileAsync("Lou")).Id, changes);

        await phone.DeleteAsync("Lou");
        await SyncAllAsync(phone, computer);
        Assert.Equal("Alex", Assert.Single(await computer.Profiles.GetAllAsync(CancellationToken)).Name);
        Assert.Equal(19, (await computer.ReadRoundsAsync()).Count);

        changes.Clear();
        await SyncAllAsync(phone, computer);
        Assert.Empty(changes);
        Assert.Equal(0, await computer.Store.CountPendingAsync(CancellationToken));
        Assert.Equal(0, await phone.Store.CountPendingAsync(CancellationToken));
    }

    [Fact]
    public async Task RenamingOnBothSides_KeepsTheLatest()
    {
        await using var server = await LocalServer.StartAsync();
        using var computer = await SyncDevice.CreateAsync(server, 1, "Alex");
        using var phone = await SyncDevice.CreateAsync(server, 2);
        await phone.LinkAsync(computer);

        phone.Time.Advance(TimeSpan.FromMinutes(5));
        await phone.RenameAsync("Alex", "Alexandra", "blue");
        computer.Time.Advance(TimeSpan.FromMinutes(2));
        await computer.RenameAsync("Alex", "Al");
        await SyncAllAsync(computer, phone);

        Assert.Equal("blue", (await computer.GetProfileAsync("Alexandra")).Color);
        await AssertSameAsync(computer, phone);

        await computer.RenameAsync("Alexandra", "Alix");
        await SyncAllAsync(computer, phone);
        Assert.Equal("Alix", (await phone.GetProfileAsync("Alix")).Name);
        await AssertSameAsync(computer, phone);
    }

    [Fact]
    public async Task RenamingAtTheSameInstant_EndsTheSameEverywhere()
    {
        await using var server = await LocalServer.StartAsync();
        using var computer = await SyncDevice.CreateAsync(server, 1, "Alex");
        using var phone = await SyncDevice.CreateAsync(server, 2);
        await phone.LinkAsync(computer);
        phone.Time.Set(computer.Time.GetUtcNow());

        await computer.RenameAsync("Alex", "Zoé");
        await phone.RenameAsync("Alex", "Max");
        await SyncAllAsync(computer, phone);

        Assert.Equal("Zoé", (await phone.GetProfileAsync("Zoé")).Name);
        await AssertSameAsync(computer, phone);
    }

    [Fact]
    public async Task Link_MergesAProfileOnlyWhenAsked()
    {
        await using var server = await LocalServer.StartAsync();
        using var computer = await SyncDevice.CreateAsync(server, 1, "Alex");
        using var phone = await SyncDevice.CreateAsync(server, 2, "Alex");
        await computer.PlayAsync(20);
        await phone.PlayAsync(15);
        var oldId = (await phone.GetProfileAsync("Alex")).Id;
        IReadOnlyDictionary<string, string> replaced = KeepApart;
        phone.Service.RemoteChangesApplied += (_, change) => replaced = change.ReplacedProfileIds;

        var group = await phone.RequestLinkAsync(computer);
        Assert.False(phone.Service.IsLinked);
        var local = Assert.Single(group.ProfilesToPlace);
        var shared = Assert.Single(group.AvailableProfiles);
        Assert.Equal((15, 20), (local.MovieCount, shared.MovieCount));

        await phone.Service.JoinAsync(group, new Dictionary<string, string> { [local.Id] = shared.Id }, CancellationToken);
        await SyncAllAsync(phone, computer);

        Assert.Equal(shared.Id, replaced[oldId]);
        Assert.Equal(shared.Id, Assert.Single(await phone.Profiles.GetAllAsync(CancellationToken)).Id);
        Assert.Equal(35, (await computer.ReadRoundsAsync()).Count);
        await AssertSameAsync(computer, phone);
    }

    [Fact]
    public async Task Link_CanKeepAProfileApart()
    {
        await using var server = await LocalServer.StartAsync();
        using var computer = await SyncDevice.CreateAsync(server, 1, "Alex");
        using var phone = await SyncDevice.CreateAsync(server, 2, "Sam");
        await computer.PlayAsync(20);
        await phone.PlayAsync(15);

        await phone.LinkAsync(computer);
        await SyncAllAsync(phone, computer);

        Assert.Equal(["Alex", "Sam"], (await computer.Profiles.GetAllAsync(CancellationToken)).Select(profile => profile.Name).Order());
        await AssertSameAsync(computer, phone);
    }

    [Fact]
    public async Task RecordsOfAnOlderVersion_KeepTheirGamesOutOfTheRating()
    {
        await using var server = await LocalServer.StartAsync();
        using var computer = await SyncDevice.CreateAsync(server, 1, "Alex");
        using var phone = await SyncDevice.CreateAsync(server, 2);
        await phone.LinkAsync(computer);
        var groupId = (await computer.Store.GetStateAsync(CancellationToken)).GroupId!;
        var profile = SyncRecord.FromJson("""{"entity":"profile","id":"p","name":"Lou","color":"blue","isChild":true,"region":"FR","updatedAt":"2026-12-20T10:00:00.000Z"}"""u8)!;
        var childRound = SyncRecord.FromJson("""{"entity":"round","id":"g:1","isChild":true,"profileId":"p","startedAt":"2026-12-20T10:00:00.000Z","movieId":"a","stars":1,"outcome":"Skipped","attempts":0,"points":0,"playedAt":"2026-12-20T10:01:00.000Z"}"""u8)!;
        var round = childRound with { Id = "h:1", IsChild = null, MovieId = "b" };

        await computer.Store.ApplyAsync(groupId, [profile, childRound, round], 0, CancellationToken);

        var figures = await new StatsService(computer.Database.ConnectionFactory).GetAsync(await computer.GetProfileAsync("Lou"), CancellationToken);
        Assert.Equal((2, 1), (figures.PlayedMovies, figures.Rating.RatedMovies));
        Assert.Empty(await computer.Store.ApplyAsync(groupId, [profile, childRound, round], 0, CancellationToken));
        Assert.Equal(0, await computer.Store.CountPendingAsync(CancellationToken));
    }

    [Theory]
    [InlineData("GB", "US")]
    [InlineData("DE", "WORLD")]
    [InlineData("BR", "WORLD")]
    public async Task AProfileOfAnOlderVersion_TakesOneOfTheThreeMovieChoices(string sent, string expected)
    {
        await using var server = await LocalServer.StartAsync();
        using var computer = await SyncDevice.CreateAsync(server, 1, "Alex");
        using var phone = await SyncDevice.CreateAsync(server, 2);
        await phone.LinkAsync(computer);
        var groupId = (await computer.Store.GetStateAsync(CancellationToken)).GroupId!;
        var profile = SyncRecord.FromJson("""{"entity":"profile","id":"p","name":"Lou","color":"blue","isChild":false,"region":"FR","updatedAt":"2026-12-20T10:00:00.000Z"}"""u8)! with { Region = sent };

        await computer.Store.ApplyAsync(groupId, [profile], 0, CancellationToken);

        Assert.Equal(expected, (await computer.GetProfileAsync("Lou")).Region);
        Assert.Empty(await computer.Store.ApplyAsync(groupId, [profile], 0, CancellationToken));
    }

    [Fact]
    public async Task SentRecords_StayReadableByOlderVersions()
    {
        using var computer = new SyncDevice();
        await computer.AddProfileAsync("Alex");
        await computer.PlayAsync(1);
        await computer.Store.StartAsync(SyncCrypto.NewId(), new byte[SyncCrypto.KeySize], CancellationToken);

        var batch = await computer.Store.ReadOutboxAsync(10, CancellationToken);

        Assert.Equal(2, batch.Records.Count);
        Assert.All(batch.Records, record => Assert.Contains("\"isChild\":false", Encoding.UTF8.GetString(record.ToJson()), StringComparison.Ordinal));
    }

    [Fact]
    public async Task AProfileDeletedElsewhereDuringAGame_DoesNotStopTheGame()
    {
        await using var server = await LocalServer.StartAsync();
        using var computer = await SyncDevice.CreateAsync(server, 1, "Alex");
        using var phone = await SyncDevice.CreateAsync(server, 2);
        await computer.PlayAsync(3);
        await phone.LinkAsync(computer);

        await phone.PlayAsync(4, "Alex");
        await computer.DeleteAsync("Alex");
        await SyncAllAsync(phone, computer);

        Assert.Empty(await phone.ReadEverythingAsync());
        Assert.Empty(await computer.ReadEverythingAsync());
    }

    [Fact]
    public async Task Offline_KeepsPlayingAndSendsLater()
    {
        await using var server = await LocalServer.StartAsync();
        using var computer = await SyncDevice.CreateAsync(server, 1, "Alex");
        using var phone = await SyncDevice.CreateAsync(server, 2);
        await computer.PlayAsync(5);
        await phone.LinkAsync(computer);

        await server.StopAsync();
        await phone.PlayAsync(6);
        await computer.PlayAsync(7);
        var failure = await Assert.ThrowsAsync<SyncServerException>(() => phone.Service.PushAsync(CancellationToken));
        Assert.Equal(SyncFailure.Offline, failure.Failure);
        Assert.Equal(6, await phone.Store.CountPendingAsync(CancellationToken));

        await server.RestartAsync();
        await SyncAllAsync(phone, computer);

        Assert.Equal(18, (await computer.ReadRoundsAsync()).Count);
        await AssertSameAsync(computer, phone);
    }

    [Fact]
    public async Task Run_SyncsInTheBackgroundAndTellsTheStatus()
    {
        await using var server = await LocalServer.StartAsync();
        using var computer = await SyncDevice.CreateAsync(server, 1, "Alex");
        using var phone = await SyncDevice.CreateAsync(server, 2);
        await computer.PlayAsync(5);
        await phone.LinkAsync(computer);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken);
        var loops = Task.WhenAll(computer.Service.RunAsync(stop.Token), phone.Service.RunAsync(stop.Token));

        await phone.PlayAsync(3);
        await WaitAsync(async () => (await computer.ReadRoundsAsync()).Count == 8, computer, phone);
        await WaitAsync(() => Task.FromResult(computer.Service.Status == SyncStatus.UpToDate), computer, phone);

        await server.StopAsync();
        await computer.PlayAsync(2);
        await WaitAsync(() => Task.FromResult(computer.Service.Status == SyncStatus.Waiting), computer, phone);

        await server.RestartAsync();
        await WaitAsync(async () => (await phone.ReadRoundsAsync()).Count == 10, computer, phone);
        await WaitAsync(() => Task.FromResult(computer.Service.Status == SyncStatus.UpToDate), computer, phone);

        await stop.CancelAsync();
        await loops.WaitAsync(TimeSpan.FromSeconds(15), CancellationToken);
    }

    [Fact]
    public async Task Run_WhenTheServerIsFull_SaysSo()
    {
        await using var server = await LocalServer.StartAsync();
        using var computer = await SyncDevice.CreateAsync(server, 1, "Alex");
        using var phone = await SyncDevice.CreateAsync(server, 2);
        await phone.LinkAsync(computer);
        await server.StopAsync();
        await server.RestartAsync(("MaxGroupBytes", "10"));
        await phone.PlayAsync(1);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken);
        var loop = phone.Service.RunAsync(stop.Token);

        await WaitAsync(() => Task.FromResult(phone.Service.Status == SyncStatus.Full), phone);

        Assert.True(await phone.Store.CountPendingAsync(CancellationToken) > 0);
        await stop.CancelAsync();
        await loop.WaitAsync(TimeSpan.FromSeconds(15), CancellationToken);
    }

    [Fact]
    public async Task Repair_RebuildsTheGroupWhenTheServerLostEverything()
    {
        await using var server = await LocalServer.StartAsync();
        using var computer = await SyncDevice.CreateAsync(server, 1, "Alex");
        using var phone = await SyncDevice.CreateAsync(server, 2);
        using var tablet = await SyncDevice.CreateAsync(server, 3);
        await computer.PlayAsync(10);
        await phone.LinkAsync(computer);
        await SyncAllAsync(phone, computer);
        Assert.False(await computer.Service.RepairAsync(CancellationToken));

        await phone.PlayAsync(3);
        await phone.Service.PushAsync(CancellationToken);
        await server.LoseDataAsync();
        await computer.PlayAsync(2);

        Assert.True(await computer.Service.RepairAsync(CancellationToken));
        await computer.SyncAsync();
        Assert.True(await phone.Service.RepairAsync(CancellationToken));
        await SyncAllAsync(phone, computer);

        Assert.Equal(15, (await computer.ReadRoundsAsync()).Count);
        await AssertSameAsync(computer, phone);
        Assert.False(await computer.Service.RepairAsync(CancellationToken));
        Assert.False(await phone.Service.RepairAsync(CancellationToken));

        await tablet.LinkAsync(phone);
        await AssertSameAsync(phone, tablet);
    }

    [Fact]
    public async Task Repair_NoticesAnOldServerBackup()
    {
        await using var server = await LocalServer.StartAsync();
        using var computer = await SyncDevice.CreateAsync(server, 1, "Alex");
        using var phone = await SyncDevice.CreateAsync(server, 2);
        await computer.PlayAsync(4);
        await phone.LinkAsync(computer);
        await SyncAllAsync(phone, computer);
        var backup = await server.SaveDataAsync();

        await phone.PlayAsync(1);
        await phone.SyncAsync();
        await server.RestoreDataAsync(backup);
        await computer.PlayAsync(5);
        await computer.SyncAsync();

        Assert.True(await phone.Service.RepairAsync(CancellationToken));
        await SyncAllAsync(phone, computer);

        Assert.Equal(10, (await computer.ReadRoundsAsync()).Count);
        await AssertSameAsync(computer, phone);
    }

    [Fact]
    public async Task RequestJoin_WithAWrongCodeOrNoServer_ChangesNothing()
    {
        await using var server = await LocalServer.StartAsync();
        using var phone = await SyncDevice.CreateAsync(server, 1, "Alex");
        await phone.PlayAsync(3);
        var before = await phone.ReadEverythingAsync();

        Assert.Equal(JoinOutcome.UnknownCode, (await phone.Service.RequestJoinAsync("AAAA-AAAA", CancellationToken)).Outcome);
        Assert.Equal(JoinOutcome.UnknownCode, (await phone.Service.RequestJoinAsync("pas un code", CancellationToken)).Outcome);
        await server.StopAsync();
        Assert.Equal(JoinOutcome.Offline, (await phone.Service.RequestJoinAsync("AAAA-AAAA", CancellationToken)).Outcome);

        Assert.False(phone.Service.IsLinked);
        Assert.Equal(before, await phone.ReadEverythingAsync());
    }

    [Fact]
    public async Task LeavingThenComingBack_DeletesNothingForTheOthers()
    {
        await using var server = await LocalServer.StartAsync();
        using var computer = await SyncDevice.CreateAsync(server, 1, "Alex", "Sam");
        using var phone = await SyncDevice.CreateAsync(server, 2);
        await computer.PlayAsync(10, "Alex");
        await computer.PlayAsync(6, "Sam");
        await phone.LinkAsync(computer);

        await phone.Service.LeaveAsync(CancellationToken);
        Assert.False(phone.Service.IsLinked);
        await phone.DeleteAsync("Sam");
        await phone.PlayAsync(2, "Alex");
        await computer.SyncAsync();
        Assert.Equal(16, (await computer.ReadRoundsAsync()).Count);

        var group = await phone.RequestLinkAsync(computer);
        Assert.Empty(group.ProfilesToPlace);
        await phone.Service.JoinAsync(group, KeepApart, CancellationToken);
        await SyncAllAsync(phone, computer);

        Assert.Equal(18, (await computer.ReadRoundsAsync()).Count);
        await AssertSameAsync(computer, phone);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ComingBackWithAProfileDeletedMeanwhile_LosesNoScore(bool isMerged)
    {
        await using var server = await LocalServer.StartAsync();
        using var computer = await SyncDevice.CreateAsync(server, 1, "Alex", "Sam");
        using var phone = await SyncDevice.CreateAsync(server, 2);
        await computer.PlayAsync(2, "Alex");
        await computer.PlayAsync(6, "Sam");
        await phone.LinkAsync(computer);
        await phone.Service.LeaveAsync(CancellationToken);
        await computer.DeleteAsync("Sam");
        await computer.AddProfileAsync("Nouveau");
        await computer.PlayAsync(3, "Nouveau");
        await computer.SyncAsync();

        await (isMerged ? phone.LinkAsync(computer, ("Sam", "Nouveau")) : phone.LinkAsync(computer));
        await SyncAllAsync(phone, computer);

        Assert.Equal(11, (await computer.ReadRoundsAsync()).Count);
        Assert.Equal(isMerged ? 2 : 3, (await computer.Profiles.GetAllAsync(CancellationToken)).Count);
        await AssertSameAsync(computer, phone);
    }

    [Fact]
    public async Task Erase_ClosesTheGroupForEveryoneAndKeepsLocalData()
    {
        await using var server = await LocalServer.StartAsync();
        using var computer = await SyncDevice.CreateAsync(server, 1, "Alex");
        using var phone = await SyncDevice.CreateAsync(server, 2);
        await computer.PlayAsync(4);
        await phone.LinkAsync(computer);
        await SyncAllAsync(phone, computer);

        await computer.Service.EraseAsync(CancellationToken);
        Assert.False(await phone.Service.RepairAsync(CancellationToken));

        Assert.False(computer.Service.IsLinked);
        Assert.False(phone.Service.IsLinked);
        Assert.Equal(4, (await computer.ReadRoundsAsync()).Count);
        Assert.Equal(4, (await phone.ReadRoundsAsync()).Count);

        await computer.LinkAsync(phone);
        Assert.Equal(4, (await computer.ReadRoundsAsync()).Count);
    }

    [Fact]
    public async Task ACopyOfTheDatabase_BecomesADeviceOfItsOwn()
    {
        await using var server = await LocalServer.StartAsync();
        using var computer = await SyncDevice.CreateAsync(server, 1, "Alex");
        using var phone = await SyncDevice.CreateAsync(server, 2);
        await phone.LinkAsync(computer);
        var device = (await computer.Store.GetStateAsync(CancellationToken)).DeviceId;

        await computer.Service.InitializeAsync(computer.Database.DatabasePath, CancellationToken);
        Assert.Equal(device, (await computer.Store.GetStateAsync(CancellationToken)).DeviceId);

        await computer.Service.InitializeAsync("ailleurs", CancellationToken);
        Assert.NotEqual(device, (await computer.Store.GetStateAsync(CancellationToken)).DeviceId);
        await phone.PlayAsync(2);
        await SyncAllAsync(phone, computer);
        await AssertSameAsync(computer, phone);
    }

    [Theory]
    [InlineData(11)]
    [InlineData(12)]
    [InlineData(13)]
    [InlineData(14)]
    public async Task ThreeDevicesPlayingAnyhow_EndTheSame(int seed)
    {
        await using var server = await LocalServer.StartAsync(("PageSize", "40"));
        using var first = await SyncDevice.CreateAsync(server, seed, "Alex", "Sam");
        using var second = await SyncDevice.CreateAsync(server, seed + 100, "Alex");
        using var third = await SyncDevice.CreateAsync(server, seed + 200);
        var random = new Random(seed);
        await first.PlayAsync(20, "Alex");
        await second.PlayAsync(8, "Alex");
        await second.LinkAsync(first, ("Alex", "Alex"));
        await third.LinkAsync(second);
        SyncDevice[] devices = [first, second, third];

        for (var step = 0; step < 60; step++)
        {
            var device = devices[random.Next(3)];
            device.Time.Advance(TimeSpan.FromSeconds(random.Next(200)));
            var profiles = await device.Profiles.GetAllAsync(CancellationToken);
            var name = profiles.Count == 0 ? null : profiles[random.Next(profiles.Count)].Name;
            switch (random.Next(8))
            {
                case 0 when name is not null:
                    await device.RenameAsync(name, $"Profil {step}");
                    break;
                case 1 when name is not null && random.Next(4) == 0:
                    await device.DeleteAsync(name);
                    break;
                case 2 when random.Next(2) == 0:
                    await device.AddProfileAsync($"Nouveau {step}");
                    break;
                case 3 or 4 or 5:
                    await device.SyncAsync();
                    break;
                default:
                    if (name is not null)
                    {
                        await device.PlayAsync(random.Next(1, 14), name);
                    }

                    break;
            }
        }

        await SyncAllAsync(first, second, third);

        await AssertSameAsync(first, second);
        await AssertSameAsync(first, third);
    }

    private static async Task AssertSameAsync(SyncDevice first, SyncDevice second) =>
        Assert.Equal(await first.ReadEverythingAsync(), await second.ReadEverythingAsync());

    private static async Task SyncAllAsync(params SyncDevice[] devices)
    {
        for (var round = 0; round < 3; round++)
        {
            foreach (var device in devices)
            {
                await device.SyncEverythingAsync();
            }
        }
    }

    private static async Task WaitAsync(Func<Task<bool>> condition, params SyncDevice[] devices)
    {
        for (var attempt = 0; attempt < 300; attempt++)
        {
            if (await condition())
            {
                return;
            }

            foreach (var device in devices)
            {
                device.Time.Advance(TimeSpan.FromSeconds(1));
            }

            await Task.Delay(50, CancellationToken);
        }

        Assert.Fail("The expected state never came.");
    }
}
