using CommunityToolkit.Mvvm.ComponentModel;
using MooltyZap.Core.Catalog;
using MooltyZap.Core.Game;
using MooltyZap.Core.Localization;
using MooltyZap.Core.Pictures;
using MooltyZap.Core.Stats;

namespace MooltyZap.Core.ViewModels;

public sealed record PlayedMovieItem(string Title, string Details, string Points, string? Picture, bool IsFound);

public partial class ScoresViewModel(
    PlayersViewModel players,
    IStatsService stats,
    MovieCatalog catalog,
    IMoviePictures pictures) : ObservableObject
{
    public const int HistoryLength = 60;

    public PlayersViewModel Players { get; } = players;

    [ObservableProperty]
    public partial bool IsEmpty { get; private set; } = true;

    [ObservableProperty]
    public partial string Rating { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string RatingName { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string TotalPoints { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string BestGame { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string Success { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string BestStreak { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string Details { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial IReadOnlyList<PlayedMovieItem> History { get; private set; } = [];

    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        if (Players.Active is not { } profile)
        {
            IsEmpty = true;
            History = [];
            return;
        }

        var result = await stats.GetAsync(profile, cancellationToken);
        var history = await stats.GetHistoryAsync(profile, cancellationToken);

        IsEmpty = result.PlayedMovies == 0;
        Rating = result.Rating is { } rating ? TextFormat.Fill("{0:N0}", rating.Value) : string.Empty;
        RatingName = result.Rating is { IsProvisional: true } provisional
            ? TextFormat.Fill(Strings.Rating_Provisional, provisional.RatedMovies, PlayerRating.RankedMovieCount)
            : Strings.Rating_Name;
        TotalPoints = TextFormat.Fill("{0:N0}", result.TotalPoints);
        BestGame = TextFormat.Fill("{0:N0}", result.BestGame);
        Success = TextFormat.Fill("{0:P0}", result.SuccessPercent / 100.0);
        BestStreak = TextFormat.Fill("{0}", result.BestStreak);
        Details = TextFormat.Fill(
            Strings.Scores_Details,
            result.FinishedGames,
            result.PlayedMovies,
            result.FoundMovies,
            result.FailedMovies,
            result.SkippedMovies);
        History =
        [
            .. history
                .Select(played => (Played: played, Movie: catalog.Find(played.MovieId)))
                .Where(item => item.Movie is not null)
                .Take(HistoryLength)
                .Select(item => CreateItem(item.Played, item.Movie!)),
        ];
    }

    private PlayedMovieItem CreateItem(PlayedMovie played, Movie movie) => new(
        movie.Title.In(TextFormat.Language.Code),
        $"{movie.Year}  ·  {string.Join(", ", movie.Directors)}",
        TextFormat.Gain(played.Points),
        pictures.Find(movie.Id),
        played.Outcome == RoundOutcome.Found);
}
