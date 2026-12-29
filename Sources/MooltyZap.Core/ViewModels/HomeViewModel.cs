using CommunityToolkit.Mvvm.ComponentModel;
using MooltyZap.Core.Game;
using MooltyZap.Core.Localization;
using MooltyZap.Core.Pictures;
using MooltyZap.Core.Stats;

namespace MooltyZap.Core.ViewModels;

public partial class HomeViewModel(PlayersViewModel players, IMoviePictures pictures, IStatsService stats) : ObservableObject
{
    private const int BackdropSize = 24;

    public PlayersViewModel Players { get; } = players;

    public bool HasPictures { get; } = pictures.Count > 0;

    public IReadOnlyList<string> Backdrop { get; } = [.. pictures.Paths.OrderBy(_ => Random.Shared.Next()).Take(BackdropSize)];

    [ObservableProperty]
    public partial string Summary { get; private set; } = string.Empty;

    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        if (Players.Active is not { } profile)
        {
            Summary = string.Empty;
            return;
        }

        var result = await stats.GetAsync(profile, cancellationToken);
        Summary = result.PlayedMovies == 0
            ? string.Empty
            : $"{Strings.Scores_Best} : {TextFormat.Points(result.BestGame)}   ·   "
                + TextFormat.PlayerLevel(PlayerLevel.From(result.Rating.Value).Rank);
    }
}
