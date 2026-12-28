using System.Globalization;
using MooltyZap.Core.Catalog;
using MooltyZap.Core.Configuration;
using MooltyZap.Core.Data.Migrations;
using MooltyZap.Core.Game;
using MooltyZap.Core.Profiles;
using MooltyZap.Core.Sounds;
using MooltyZap.Core.Stats;
using MooltyZap.Core.Sync;
using MooltyZap.Core.ViewModels;
using MooltyZap.Tests.Data;

namespace MooltyZap.Tests.ViewModels;

[Collection(UpdateViewModelTests.CurrentLanguage)]
public sealed class ViewModelTests : IDisposable
{
    private readonly TemporaryDatabase _database = new();
    private readonly RecordingSounds _sounds = new();
    private readonly MooltyZapSettings _settings = new();
    private readonly GameClock _clock = new();
    private readonly MovieCatalog _catalog = new(
    [
        .. TestMovies.CreateMany(18, 1),
        .. TestMovies.CreateMany(12, 2),
        .. Enumerable.Range(1, 12).Select(index => TestMovies.Create($"c{index}", $"Conte {index}", isForChildren: true)),
    ]);

    private TestPictures _pictures = TestPictures.All;

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task FirstLaunch_AsksForAProfileThenOpensHome()
    {
        var main = await CreateAsync();

        Assert.True(main.IsWelcomeVisible);
        Assert.False(main.Settings.Editor.SaveCommand.CanExecute(null));

        await AddProfileAsync(main, "Alex");

        Assert.False(main.IsWelcomeVisible);
        Assert.Equal("Alex", main.Players.Active!.Name);
        Assert.True(Assert.Single(main.Players.Items).IsActive);
    }

    [Fact]
    public async Task APerfectGame_ShowsEveryCardThenTheSummary()
    {
        var main = await CreateWithProfileAsync();
        var game = main.Game;
        await main.PlayAsync();

        for (var round = 0; round < 10; round++)
        {
            await AnswerAsync(game);
            Assert.True(game.Card!.IsFound);
            Assert.Equal(StepState.Found, game.Steps[round].State);
            game.Next();
        }

        var summary = game.Summary!;
        Assert.False(summary.IsRecord);
        Assert.Equal(10, summary.Lines.Count);
        Assert.Contains(SoundEffect.Streak, _sounds.Played);
        Assert.Equal(9, _sounds.Played.Count(effect => effect == SoundEffect.Next));

        await main.NavigateAsync(AppScreen.Scores);
        Assert.False(main.Scores.IsEmpty);
        Assert.Equal(summary.Score, main.Scores.BestGame);
        Assert.Equal(10, main.Scores.History.Count);
    }

    [Fact]
    public async Task ThreeMistakes_CloseTheRoundWithoutPoints()
    {
        var main = await CreateWithProfileAsync();
        var game = main.Game;
        await main.PlayAsync();

        for (var attempt = 0; attempt < 3; attempt++)
        {
            Assert.Null(game.Card);
            foreach (var word in game.Words)
            {
                game.Toggle(word);
            }

            await game.SubmitAsync();
        }

        Assert.False(game.Card!.IsFound);
        Assert.Equal("0", game.Card.Points);
        Assert.All(game.Attempts, attempt => Assert.False(attempt.IsLeft));
    }

    [Fact]
    public async Task TheClock_ClosesTheRoundAfterThirtySeconds()
    {
        var main = await CreateWithProfileAsync();
        var game = main.Game;
        await main.PlayAsync();

        Assert.Equal("+150", game.GainLabel);
        for (var second = 0; second < 29; second++)
        {
            _clock.Run(1);
            await game.TickAsync();
        }

        Assert.Equal(1, game.SecondsLeft);
        Assert.True(game.IsUrgent);
        Assert.Equal("+100", game.GainLabel);
        Assert.Null(game.Card);

        _clock.Run(1);
        await game.TickAsync();
        await game.TickAsync();

        Assert.False(game.Card!.IsFound);
        Assert.Equal(0, game.SecondsLeft);
        Assert.Equal(10, _sounds.Played.Count(effect => effect == SoundEffect.Clock));
        Assert.Equal(SoundEffect.TimedOut, _sounds.Played[^1]);
    }

    [Fact]
    public async Task TheClock_KeepsRunningWhileTheGameIsAway()
    {
        var main = await CreateWithProfileAsync();
        var game = main.Game;
        await main.PlayAsync();

        _clock.Sleep(12);
        await game.TickAsync();
        Assert.Equal(18, game.SecondsLeft);
        Assert.Null(game.Card);

        _clock.Sleep(300);
        await game.TickAsync();
        Assert.Equal(0, game.SecondsLeft);
        Assert.False(game.Card!.IsFound);
        Assert.Equal("Cote 985", game.RatingLabel);
    }

    [Fact]
    public async Task TurningTheDeviceClockBack_GivesNoTime()
    {
        var main = await CreateWithProfileAsync();
        var game = main.Game;
        await main.PlayAsync();

        _clock.Run(5);
        await game.TickAsync();
        _clock.Sleep(-3600);
        _clock.Run(5);
        await game.TickAsync();

        Assert.Equal(20, game.SecondsLeft);
    }

    [Fact]
    public async Task AnAnswerAfterTheEnd_IsRefused()
    {
        var main = await CreateWithProfileAsync();
        await main.PlayAsync();

        _clock.Sleep(60);
        await AnswerAsync(main.Game);

        Assert.False(main.Game.Card!.IsFound);
        Assert.DoesNotContain(SoundEffect.Found, _sounds.Played);
    }

    [Fact]
    public async Task AChild_KeepsPlayingAfterAPause()
    {
        var main = await CreateWithProfileAsync(isChild: true);
        await main.PlayAsync();

        _clock.Sleep(3600);
        await main.Game.TickAsync();
        await AnswerAsync(main.Game);

        Assert.True(main.Game.Card!.IsFound);
    }

    [Fact]
    public async Task AChild_HasNoClockAndAFixedGain()
    {
        var main = await CreateWithProfileAsync(isChild: true);
        var game = main.Game;
        await main.PlayAsync();

        for (var second = 0; second < 60; second++)
        {
            _clock.Run(1);
            await game.TickAsync();
        }

        Assert.Null(game.Card);
        Assert.True(game.IsChild);
        Assert.Equal("+100", game.GainLabel);
    }

    [Fact]
    public async Task TheKeyboard_PicksErasesAndSubmits()
    {
        var main = await CreateWithProfileAsync();
        var game = main.Game;
        await main.PlayAsync();

        game.Type("f");
        Assert.All(game.Words.Where(word => word.IsTargeted), word => Assert.StartsWith("F", word.Text, StringComparison.Ordinal));
        await game.ConfirmAsync();
        Assert.Equal("FILM", Assert.Single(game.Answer).Text);

        game.Type("#");
        Assert.Empty(game.TypedText);
        game.Type("fi");
        game.Erase();
        Assert.Equal("f", game.TypedText);
        game.Erase();
        game.Erase();
        Assert.Empty(game.Answer);
        Assert.False(game.SubmitCommand.CanExecute(null));
    }

    [Fact]
    public async Task TheAnswer_StaysInTheOrderOfTheCloud()
    {
        var main = await CreateWithProfileAsync();
        var game = main.Game;
        await main.PlayAsync();

        game.Toggle(game.Words[3]);
        game.Toggle(game.Words[0]);
        game.Toggle(game.Words[2]);
        Assert.Equal([0, 2, 3], game.Answer.Select(word => word.Index));

        game.Toggle(game.Answer[1]);
        Assert.Equal([0, 3], game.Answer.Select(word => word.Index));
    }

    [Fact]
    public async Task LeavingDuringTheDelay_DoesNotShowTheCard()
    {
        var main = await CreateWithProfileAsync();
        main.Game.FoundDelay = TimeSpan.FromMilliseconds(80);
        await main.PlayAsync();

        var answer = AnswerAsync(main.Game);
        await main.NavigateAsync(AppScreen.Home);
        await answer;

        Assert.Null(main.Game.Card);
        Assert.Equal(AppScreen.Home, main.Screen);
    }

    [Fact]
    public async Task OnlyMoviesWithAPicture_ArePlayed()
    {
        _pictures = new TestPictures(id => id.StartsWith('c'));
        var main = await CreateWithProfileAsync();
        await main.PlayAsync();

        for (var round = 0; round < 10; round++)
        {
            Assert.StartsWith("c", main.Game.Picture, StringComparison.Ordinal);
            await main.Game.SkipAsync();
            main.Game.Next();
        }
    }

    [Fact]
    public async Task TheRating_ShowsTheRiskAndFollowsTheGame()
    {
        var main = await CreateWithProfileAsync();
        var game = main.Game;
        await main.PlayAsync();

        Assert.Equal("Cote -15", game.RiskLabel);
        await game.SkipAsync();
        Assert.StartsWith("Cote -15", game.Card!.Rating, StringComparison.Ordinal);
        Assert.Equal("Cote 985", game.RatingLabel);

        await main.NavigateAsync(AppScreen.Scores);
        Assert.Equal("985", main.Scores.Rating);
        Assert.Contains("20", main.Scores.RatingName, StringComparison.Ordinal);
    }

    [Fact]
    public async Task LeavingDuringARound_CountsAsASkip()
    {
        var main = await CreateWithProfileAsync();
        await main.PlayAsync();

        await main.NavigateAsync(AppScreen.Scores);

        Assert.Equal("985", main.Scores.Rating);
        Assert.Single(main.Scores.History);
    }

    [Fact]
    public async Task ClosingTheAppDuringARound_CountsAsASkipAtTheNextLaunch()
    {
        var main = await CreateWithProfileAsync();
        await main.PlayAsync();

        var restarted = await CreateAsync();
        await restarted.NavigateAsync(AppScreen.Scores);
        Assert.Equal("985", restarted.Scores.Rating);
        Assert.Single(restarted.Scores.History);
        Assert.Null(_settings.OpenRound);

        restarted = await CreateAsync();
        await restarted.NavigateAsync(AppScreen.Scores);
        Assert.Equal("985", restarted.Scores.Rating);
        Assert.Single(restarted.Scores.History);
    }

    [Fact]
    public async Task ClosingTheAppBetweenTwoRounds_CostsNothingMore()
    {
        var main = await CreateWithProfileAsync();
        await main.PlayAsync();
        await main.Game.SkipAsync();
        Assert.Null(_settings.OpenRound);

        var restarted = await CreateAsync();
        await restarted.NavigateAsync(AppScreen.Scores);
        Assert.Equal("985", restarted.Scores.Rating);
        Assert.Single(restarted.Scores.History);
    }

    [Fact]
    public async Task ARoundOfADeletedProfile_IsForgotten()
    {
        var main = await CreateWithProfileAsync();
        await main.PlayAsync();
        await _database.ExecuteAsync("DELETE FROM profiles");

        await CreateAsync();

        Assert.Null(_settings.OpenRound);
    }

    [Fact]
    public async Task ClosingTheApp_CostsNothingToAChild()
    {
        var main = await CreateWithProfileAsync(isChild: true);
        await main.PlayAsync();

        Assert.Null(_settings.OpenRound);
    }

    [Fact]
    public async Task ProfileCard_ChoosesTheProfileThenOpensTheSettings()
    {
        var main = await CreateWithProfileAsync();
        main.Settings.AddCommand.Execute(null);
        await AddProfileAsync(main, "Sam");
        var other = main.Players.Items.Single(item => !item.IsActive);

        await main.OpenProfileAsync(other);
        Assert.Equal(AppScreen.Home, main.Screen);
        Assert.True(other.IsActive);

        await main.OpenProfileAsync(other);
        Assert.Equal(AppScreen.Settings, main.Screen);
    }

    [Fact]
    public async Task AChild_HasNoRating()
    {
        var main = await CreateWithProfileAsync(isChild: true);
        await main.PlayAsync();

        Assert.Empty(main.Game.RatingLabel);
        Assert.Empty(main.Game.RiskLabel);
        await main.NavigateAsync(AppScreen.Scores);
        Assert.True(main.Scores.IsEmpty);
        Assert.Empty(main.Scores.Rating);
    }

    [Fact]
    public async Task DeletingAProfile_NeedsAConfirmation()
    {
        var main = await CreateWithProfileAsync();
        main.Settings.Add();
        await AddProfileAsync(main, "Lou");
        Assert.False(main.Settings.IsEditing);
        Assert.Equal(2, main.Players.Items.Count);
        Assert.NotEqual(main.Players.Items[0].Color, main.Players.Items[1].Color);

        main.Settings.Edit(main.Players.Items[0]);
        await main.Settings.Editor.DeleteCommand.ExecuteAsync(null);
        Assert.Equal(2, main.Players.Items.Count);

        main.Settings.Editor.AskDeleteCommand.Execute(null);
        await main.Settings.Editor.DeleteCommand.ExecuteAsync(null);
        Assert.Equal("Lou", main.Players.Active!.Name);
    }

    private async Task AnswerAsync(GameViewModel game)
    {
        var title = _catalog.Find(Path.GetFileNameWithoutExtension(game.Picture!))!.Title.In("fr");
        var cloud = new WordCloud(TitleWords.Split(title, CultureInfo.InvariantCulture), [.. game.Words.Select(word => word.Text)]);
        foreach (var index in Answers.Select(cloud))
        {
            game.Toggle(game.Words[index]);
        }

        await game.SubmitAsync();
    }

    private static async Task AddProfileAsync(MainViewModel main, string name, bool isChild = false)
    {
        main.Settings.Editor.Name = name;
        main.Settings.Editor.IsChild = isChild;
        await main.Settings.Editor.SaveCommand.ExecuteAsync(null);
        await main.RefreshAsync();
    }

    private async Task<MainViewModel> CreateWithProfileAsync(bool isChild = false)
    {
        var main = await CreateAsync();
        await AddProfileAsync(main, "Alex", isChild);
        return main;
    }

    [Fact]
    public async Task ProfilesReceivedFromAnotherDevice_CloseTheWelcomeAndKeepTheChosenOne()
    {
        var main = await CreateAsync();
        var repository = new ProfileRepository(_database.ConnectionFactory, TimeProvider.System);
        await repository.AddAsync(new ProfileDraft("Alex", "red", false, MovieRegions.France), TestContext.Current.CancellationToken);
        var sam = await repository.AddAsync(new ProfileDraft("Sam", "blue", false, MovieRegions.France), TestContext.Current.CancellationToken);
        _settings.ActiveProfileId = "ancien";

        await main.ApplyRemoteChangesAsync(new Dictionary<string, string> { ["ancien"] = sam.Id }, TestContext.Current.CancellationToken);

        Assert.False(main.IsWelcomeVisible);
        Assert.Equal("Sam", main.Players.Active!.Name);
        Assert.Equal(sam.Id, _settings.ActiveProfileId);
    }

    [Fact]
    public async Task ProfilesDeletedOnAnotherDevice_BringTheWelcomeBackAfterTheGame()
    {
        var main = await CreateWithProfileAsync();
        await main.PlayAsync();
        await _database.ExecuteAsync("DELETE FROM profiles");

        await main.ApplyRemoteChangesAsync(new Dictionary<string, string>(), TestContext.Current.CancellationToken);
        Assert.Equal(AppScreen.Game, main.Screen);
        Assert.False(main.IsWelcomeVisible);
        await AnswerAsync(main.Game);

        await main.NavigateAsync(AppScreen.Home);
        Assert.True(main.IsWelcomeVisible);
    }

    private async Task<MainViewModel> CreateAsync()
    {
        await new DatabaseMigrator(_database.ConnectionFactory, _database.BackupsDirectory, TimeProvider.System).MigrateAsync();
        var store = new MemorySettingsStore(_settings);
        var repository = new ProfileRepository(_database.ConnectionFactory, TimeProvider.System);
        var stats = new StatsService(_database.ConnectionFactory);
        var service = new GameService(_database.ConnectionFactory, _catalog, _pictures, store, TimeProvider.System, new Random(5));
        var players = new PlayersViewModel(repository, store);
        var preferences = new AppPreferences(store);
        var game = new GameViewModel(service, stats, _pictures, _sounds, _clock) { FoundDelay = TimeSpan.Zero, FailedDelay = TimeSpan.Zero };
        var main = new MainViewModel(
            players,
            preferences,
            new HomeViewModel(players, _pictures, stats),
            game,
            new ScoresViewModel(players, stats, _catalog, _pictures),
            new SettingsViewModel(players, preferences, new ProfileEditorViewModel(repository)),
            new AboutViewModel(new AppDetails("MooltyZap", "1.0", "MooltyMedia", "©", ".NET"), new MooltyZapPaths(AppContext.BaseDirectory), new NoLauncher()),
            new DeviceLinkViewModel(new SyncService(new SyncStore(_database.ConnectionFactory, TimeProvider.System), null, _database.BackupsDirectory, TimeProvider.System), TimeProvider.System));

        await main.InitializeAsync();
        return main;
    }

    private sealed class RecordingSounds : ISoundPlayer
    {
        public List<SoundEffect> Played { get; } = [];

        public void Play(SoundEffect effect) => Played.Add(effect);

        public void StopAll()
        {
        }
    }

    private sealed class GameClock : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 12, 28, 20, 0, 0, TimeSpan.Zero);
        private long _timestamp;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override DateTimeOffset GetUtcNow() => _now;

        public override long GetTimestamp() => _timestamp;

        public void Run(int seconds)
        {
            Sleep(seconds);
            _timestamp += TimeSpan.FromSeconds(seconds).Ticks;
        }

        public void Sleep(int seconds) => _now += TimeSpan.FromSeconds(seconds);
    }

    private sealed class NoLauncher : IShellLauncher
    {
        public void Open(string target)
        {
        }
    }
}
