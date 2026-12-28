using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MooltyZap.Core.Game;
using MooltyZap.Core.Localization;
using MooltyZap.Core.Pictures;
using MooltyZap.Core.Profiles;
using MooltyZap.Core.Sounds;
using MooltyZap.Core.Stats;

namespace MooltyZap.Core.ViewModels;

public partial class GameViewModel(
    IGameService service,
    IStatsService stats,
    IMoviePictures pictures,
    ISoundPlayer sounds,
    TimeProvider timeProvider) : ObservableObject
{
    public const int UrgentSeconds = 10;

    private const int HotStreak = 3;

    private static readonly TimeSpan EarlyTick = TimeSpan.FromMilliseconds(200);

    private readonly List<int> _selection = [];
    private StartedGame? _game;
    private Profile? _profile;
    private ProfileStats? _statsBefore;
    private PlayerRating? _rating;
    private int _ratingBefore;
    private bool _isRoundOpen;
    private DateTimeOffset _openedAt;
    private long _openedTimestamp;

    public event EventHandler<GameMomentEventArgs>? MomentReached;

    public TimeSpan FoundDelay { get; set; } = TimeSpan.FromMilliseconds(900);

    public TimeSpan FailedDelay { get; set; } = TimeSpan.FromMilliseconds(550);

    public ObservableCollection<CloudWord> Words { get; } = [];

    public ObservableCollection<CloudWord> Answer { get; } = [];

    public ObservableCollection<StepItem> Steps { get; } = [];

    public ObservableCollection<AttemptItem> Attempts { get; } = [];

    [ObservableProperty]
    public partial string? Picture { get; private set; }

    [ObservableProperty]
    public partial string Stars { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string Level { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsChild { get; private set; }

    [ObservableProperty]
    public partial string Score { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string AttemptsLabel { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string StreakLabel { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsStreakHot { get; private set; }

    [ObservableProperty]
    public partial string GainLabel { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string RatingLabel { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string RiskLabel { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string Hint { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial int SecondsLeft { get; private set; }

    [ObservableProperty]
    public partial double TimeFraction { get; private set; } = 1;

    [ObservableProperty]
    public partial bool IsUrgent { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    [NotifyCanExecuteChangedFor(nameof(SubmitCommand))]
    [NotifyCanExecuteChangedFor(nameof(ClearCommand))]
    public partial int SelectionCount { get; private set; }

    [ObservableProperty]
    public partial bool IsAnswerRight { get; private set; }

    [ObservableProperty]
    public partial RoundCard? Card { get; private set; }

    [ObservableProperty]
    public partial GameSummary? Summary { get; private set; }

    public bool HasSelection => SelectionCount > 0;

    public bool IsPlaying => _isRoundOpen;

    public string TypedText { get; private set; } = string.Empty;

    private GameSession Session => _game?.Session ?? throw new InvalidOperationException("No game is running.");

    public Task SkipForgottenRoundAsync(CancellationToken cancellationToken = default) => service.SkipForgottenRoundAsync(cancellationToken);

    public async Task StartAsync(Profile profile, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profile);

        await QuitAsync(cancellationToken);
        _profile = profile;
        _statsBefore = await stats.GetAsync(profile, cancellationToken);
        _rating = _statsBefore.Rating;
        _ratingBefore = _rating?.Value ?? 0;
        _game = await service.StartAsync(profile, TextFormat.Language, cancellationToken);
        IsChild = profile.IsChild;

        Steps.Clear();
        for (var index = 0; index < Session.MovieCount; index++)
        {
            Steps.Add(new StepItem());
        }

        OpenRound();
    }

    public async Task QuitAsync(CancellationToken cancellationToken = default)
    {
        var abandoned = _isRoundOpen && _rating?.Counts(Session.Current.Movie.Id) == true ? _game : null;
        _isRoundOpen = false;
        _game = null;
        Card = null;
        Summary = null;

        if (abandoned is not null)
        {
            abandoned.Session.Current.Skip();
            await service.CompleteRoundAsync(abandoned, cancellationToken);
        }
    }

    public async Task TickAsync()
    {
        if (!_isRoundOpen || Session.Rules.TimeLimit is null)
        {
            return;
        }

        var before = SecondsLeft;
        ReadClock();
        if (SecondsLeft <= 0)
        {
            await TimeOutAsync();
        }
        else if (IsUrgent && SecondsLeft < before)
        {
            sounds.Play(SoundEffect.Clock);
        }
    }

    [RelayCommand]
    public void Toggle(CloudWord? word)
    {
        if (word is null || !_isRoundOpen)
        {
            return;
        }

        var isPicking = !_selection.Remove(word.Index);
        if (isPicking)
        {
            _selection.Add(word.Index);
        }

        sounds.Play(SoundEffect.Word);
        SetTypedText(string.Empty);
        ShowSelection();
        if (isPicking)
        {
            MomentReached?.Invoke(this, new GameMomentEventArgs(GameMoment.Picked, word.Index));
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    public async Task SubmitAsync()
    {
        if (!_isRoundOpen || _selection.Count == 0)
        {
            return;
        }

        if (Session.Rules.TimeLimit is not null)
        {
            ReadClock();
            if (SecondsLeft <= 0)
            {
                await TimeOutAsync();
                return;
            }
        }

        var round = Session.Current;
        if (round.TryAnswer(_selection, SecondsLeft))
        {
            IsAnswerRight = true;
            ShowRightOrder(round);
            sounds.Play(Session.Streak + 1 >= HotStreak ? SoundEffect.Streak : SoundEffect.Found);
            MomentReached?.Invoke(this, new GameMomentEventArgs(GameMoment.Found));
            var verdict = round.Result!.Attempts switch
            {
                1 => Strings.Verdict_First,
                2 => Strings.Verdict_Second,
                _ => Strings.Verdict_Last,
            };
            await CloseRoundAsync(verdict, FoundDelay);
            return;
        }

        sounds.Play(SoundEffect.Mistake);
        MomentReached?.Invoke(this, new GameMomentEventArgs(GameMoment.Missed));
        ShowAttempts();
        if (round.Result is not null)
        {
            await CloseRoundAsync(Strings.Verdict_Failed, FailedDelay);
            return;
        }

        _selection.Clear();
        ShowSelection();
    }

    [RelayCommand]
    public async Task SkipAsync()
    {
        if (!_isRoundOpen)
        {
            return;
        }

        Session.Current.Skip();
        sounds.Play(SoundEffect.Skip);
        await CloseRoundAsync(Strings.Verdict_Skipped, TimeSpan.Zero);
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    public void Clear()
    {
        if (_isRoundOpen)
        {
            _selection.Clear();
            ShowSelection();
        }
    }

    [RelayCommand]
    public void Next()
    {
        if (Card is null || _game is null)
        {
            return;
        }

        Card = null;
        if (Session.MoveNext())
        {
            sounds.Play(SoundEffect.Next);
            OpenRound();
            return;
        }

        ShowSummary();
    }

    [RelayCommand]
    public async Task ReplayAsync()
    {
        if (_profile is not null)
        {
            await StartAsync(_profile);
        }
    }

    public void Type(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (!_isRoundOpen || text.Length == 0 || !text.All(IsTypable))
        {
            return;
        }

        var longer = TypedText + text;
        SetTypedText(FindFreeWords(longer).Any() ? longer : FindFreeWords(text).Any() ? text : string.Empty);
    }

    public void Erase()
    {
        if (!_isRoundOpen)
        {
            return;
        }

        if (TypedText.Length > 0)
        {
            SetTypedText(TypedText[..^1]);
        }
        else if (_selection.Count > 0)
        {
            _selection.RemoveAt(_selection.Count - 1);
            ShowSelection();
        }
    }

    public async Task ConfirmAsync()
    {
        if (TypedText.Length > 0)
        {
            Toggle(FindFreeWords(TypedText).FirstOrDefault());
        }
        else
        {
            await SubmitAsync();
        }
    }

    private static bool IsTypable(char character) =>
        char.IsLetterOrDigit(character) || character is '\'' or '&' or '$' or '.' or ',';

    private static string Simplify(string text)
    {
        var letters = text.Normalize(NormalizationForm.FormD)
            .Where(character => CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark);
        return new string([.. letters]).ToUpperInvariant();
    }

    private IEnumerable<CloudWord> FindFreeWords(string start)
    {
        var simple = Simplify(start);
        return Words
            .Where(word => !word.IsPicked && Simplify(word.Text).StartsWith(simple, StringComparison.Ordinal))
            .OrderBy(word => word.Text.Length);
    }

    private void SetTypedText(string text)
    {
        TypedText = text;
        var targets = text.Length == 0 ? [] : FindFreeWords(text).ToHashSet();
        foreach (var word in Words)
        {
            word.IsTargeted = targets.Contains(word);
        }

        Hint = text.Length == 0 ? Strings.Game_Keyboard : $"{text.ToUpper(TextFormat.Culture)}...";
    }

    private void OpenRound()
    {
        var round = Session.Current;

        Words.Clear();
        foreach (var (index, text) in round.Cloud.Words.Index())
        {
            Words.Add(new CloudWord(index, text));
        }

        Attempts.Clear();
        for (var index = 0; index < Session.Rules.AttemptCount; index++)
        {
            Attempts.Add(new AttemptItem());
        }

        _selection.Clear();
        IsAnswerRight = false;
        Picture = pictures.Find(round.Movie.Id);
        Stars = new string('★', round.Stars);
        Level = TextFormat.Level(round.Stars);
        Steps[round.Position - 1].State = StepState.Current;
        SecondsLeft = (int)(Session.Rules.TimeLimit?.TotalSeconds ?? 0);
        _openedAt = timeProvider.GetUtcNow();
        _openedTimestamp = timeProvider.GetTimestamp();
        _isRoundOpen = true;
        if (_rating?.Counts(round.Movie.Id) == true)
        {
            service.RememberRound(_game!);
        }

        ShowRating(round);
        ShowTime();
        ShowScore();
        ShowAttempts();
        ShowSelection();
        SetTypedText(string.Empty);
        MomentReached?.Invoke(this, new GameMomentEventArgs(GameMoment.Started));
    }

    private void ReadClock()
    {
        var awake = timeProvider.GetElapsedTime(_openedTimestamp);
        var total = timeProvider.GetUtcNow() - _openedAt;
        var elapsed = (total > awake ? total : awake) + EarlyTick;
        var limit = Session.Rules.TimeLimit!.Value.TotalSeconds;
        SecondsLeft = (int)Math.Clamp(limit - Math.Floor(elapsed.TotalSeconds), 0, SecondsLeft);
        ShowTime();
        ShowGain();
    }

    private async Task TimeOutAsync()
    {
        Session.Current.TimeOut();
        sounds.Play(SoundEffect.TimedOut);
        await CloseRoundAsync(Strings.Verdict_TimedOut, TimeSpan.Zero);
    }

    private async Task CloseRoundAsync(string verdict, TimeSpan delay)
    {
        var game = _game!;
        _isRoundOpen = false;
        IsUrgent = false;

        var result = await service.CompleteRoundAsync(game);
        if (delay > TimeSpan.Zero)
        {
            await Task.Delay(delay);
        }

        if (!ReferenceEquals(game, _game))
        {
            return;
        }

        var isFound = result.Outcome == RoundOutcome.Found;
        Steps[result.Position - 1].State = isFound ? StepState.Found : StepState.Missed;
        ShowScore();

        var movie = result.Movie;
        var ratingChange = _rating?.Add(movie.Id, result.Stars, result.Outcome, result.Attempts);
        RatingLabel = _rating is null ? string.Empty : TextFormat.Rating(_rating.Value);
        Card = new RoundCard(
            verdict,
            movie.Title.In(TextFormat.Language.Code),
            movie.Year.ToString(CultureInfo.InvariantCulture),
            TextFormat.Fill(Strings.Card_Director, string.Join(", ", movie.Directors)),
            movie.Cast.Count == 0 ? string.Empty : TextFormat.Fill(Strings.Card_Cast, string.Join(", ", movie.Cast)),
            pictures.Find(movie.Id),
            TextFormat.Gain(result.Points),
            isFound ? TextFormat.Breakdown(result.Gain, result.Attempts) : string.Empty,
            DescribeRating(ratingChange),
            isFound,
            game.Session.IsOver ? Strings.Card_Summary : Strings.Card_Next);
    }

    private void ShowSummary()
    {
        var results = Session.Results;
        var found = results.Count(result => result.Outcome == RoundOutcome.Found);
        var score = Session.Score;
        sounds.Play(SoundEffect.Finish);

        Summary = new GameSummary(
            TextFormat.Fill(TextFormat.IsSingular(found) ? Strings.Summary_Found_One : Strings.Summary_Found_Other, found, results.Count),
            TextFormat.Fill("{0:N0}", score),
            TextFormat.IsSingular(score) ? Strings.Summary_Points_One : Strings.Summary_Points_Other,
            _statsBefore is { FinishedGames: > 0 } before && score > before.BestGame,
            _rating is null ? string.Empty : $"{TextFormat.Rating(_rating.Value)}  ({TextFormat.Gain(_rating.Value - _ratingBefore)})",
            [
                .. results.Select(result => new SummaryLine(
                    result.Movie.Title.In(TextFormat.Language.Code),
                    TextFormat.Gain(result.Points),
                    result.Outcome == RoundOutcome.Found)),
            ]);
    }

    private string DescribeRating(int? change)
    {
        if (_rating is null)
        {
            return string.Empty;
        }

        return change is { } value ? $"{TextFormat.RatingChange(value)}  ·  {TextFormat.Fill("{0:N0}", _rating.Value)}" : Strings.Rating_Seen;
    }

    private void ShowRating(GameRound round)
    {
        RatingLabel = _rating is null ? string.Empty : TextFormat.Rating(_rating.Value);
        RiskLabel = _rating?.Counts(round.Movie.Id) == true
            ? TextFormat.RatingChange(_rating.ChangeFor(round.Stars, RoundOutcome.Skipped, 0))
            : string.Empty;
    }

    private void ShowTime()
    {
        var limit = Session.Rules.TimeLimit?.TotalSeconds ?? 0;
        TimeFraction = limit <= 0 ? 1 : Math.Clamp(SecondsLeft / limit, 0, 1);
        IsUrgent = limit > 0 && SecondsLeft is > 0 and <= UrgentSeconds;
    }

    private void ShowScore()
    {
        Score = TextFormat.Points(Session.Score);
        StreakLabel = Session.Streak == 0 ? string.Empty : TextFormat.Fill(Strings.Game_Streak, Session.Streak, TextFormat.Multiplier(GameRules.StreakPercent(Session.Streak)));
        IsStreakHot = Session.Streak >= HotStreak;
    }

    private void ShowAttempts()
    {
        var left = Session.Current.AttemptsLeft;
        for (var index = 0; index < Attempts.Count; index++)
        {
            Attempts[index].IsLeft = index < left;
        }

        AttemptsLabel = TextFormat.Attempts(left);
        ShowGain();
    }

    private void ShowGain() => GainLabel = TextFormat.Gain(Session.Current.PossibleGain(SecondsLeft).Total);

    private void ShowSelection()
    {
        foreach (var word in Words)
        {
            word.IsPicked = _selection.Contains(word.Index);
        }

        var picked = _selection.Order().Select(index => Words[index]).ToList();
        foreach (var word in Answer.Except(picked).ToList())
        {
            Answer.Remove(word);
        }

        foreach (var (position, word) in picked.Index())
        {
            if (position >= Answer.Count || !ReferenceEquals(Answer[position], word))
            {
                Answer.Insert(position, word);
            }
        }

        SelectionCount = _selection.Count;
    }

    private void ShowRightOrder(GameRound round)
    {
        Answer.Clear();
        foreach (var (index, text) in round.Cloud.Answer.Index())
        {
            Answer.Add(new CloudWord(index, text));
        }
    }
}
