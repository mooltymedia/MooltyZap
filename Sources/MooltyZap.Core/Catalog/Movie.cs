using MooltyZap.Core.Localization;

namespace MooltyZap.Core.Catalog;

public sealed record Movie
{
    public const string ChildTheme = "child";

    public required string Id { get; init; }

    public required LocalizedText Title { get; init; }

    public required int Year { get; init; }

    public required IReadOnlyList<string> Directors { get; init; }

    public IReadOnlyList<string> Cast { get; init; } = [];

    public required IReadOnlyList<string> Countries { get; init; }

    public required string Region { get; init; }

    public required int Stars { get; init; }

    public required IReadOnlyList<string> Themes { get; init; }

    public bool IsForChildren => Themes.Contains(ChildTheme, StringComparer.Ordinal);

    public int StarsIn(string region)
    {
        var isFromHome = Region == MovieRegions.World
            && region != MovieRegions.World
            && region != MovieRegions.UnitedStates
            && Countries.Any(country => MovieRegions.FromCountry(country) == region);

        return isFromHome ? Math.Max(MovieCatalog.MinStars, Stars - 1) : Stars;
    }
}
