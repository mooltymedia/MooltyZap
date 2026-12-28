using System.Globalization;
using MooltyZap.Core.Catalog;
using MooltyZap.Core.Localization;

namespace MooltyZap.Core.Game;

public static class DecoyPicker
{
    public const int MaxWords = 22;

    private const int CandidateCount = 14;
    private const int ThemeWeight = 12;
    private const int DirectorWeight = 14;
    private const int RegionWeight = 6;
    private const int CountryWeight = 4;
    private const int MaxYearDistance = 30;

    public static IReadOnlyList<Movie> Pick(
        Movie movie,
        IReadOnlyList<Movie> pool,
        int count,
        AppLanguage language,
        Random random)
    {
        ArgumentNullException.ThrowIfNull(movie);
        ArgumentNullException.ThrowIfNull(pool);
        ArgumentNullException.ThrowIfNull(language);
        ArgumentNullException.ThrowIfNull(random);

        var culture = CultureInfo.GetCultureInfo(language.CultureName);
        var answer = Split(movie);
        var budget = MaxWords - answer.Count;

        var candidates = pool
            .Where(other => other.Id != movie.Id && !movie.IsFromTheSameSagaAs(other))
            .Select(other => (Movie: other, Words: Split(other)))
            .Where(other => !TitleWords.AreSame(other.Words, answer))
            .OrderByDescending(other => Similarity(movie, other.Movie))
            .ThenBy(other => other.Movie.Id, StringComparer.Ordinal)
            .ToList();

        var decoys = new List<Movie>();
        while (decoys.Count < count)
        {
            var remaining = count - decoys.Count;
            var closest = candidates
                .Where(other => other.Words.Count <= Math.Max(budget - (remaining - 1), 1))
                .Take(CandidateCount)
                .ToArray();

            if (closest.Length == 0)
            {
                break;
            }

            var decoy = closest[random.Next(closest.Length)];
            decoys.Add(decoy.Movie);
            candidates.Remove(decoy);
            budget -= decoy.Words.Count;
        }

        return decoys;

        IReadOnlyList<string> Split(Movie item) => TitleWords.Split(item.Title.In(language.Code), culture);
    }

    internal static int Similarity(Movie movie, Movie other) =>
        (ThemeWeight * movie.Themes.Intersect(other.Themes, StringComparer.Ordinal).Count())
        + (movie.Directors.Intersect(other.Directors, StringComparer.Ordinal).Any() ? DirectorWeight : 0)
        + (movie.Region == other.Region ? RegionWeight : 0)
        + (movie.Countries.Intersect(other.Countries, StringComparer.Ordinal).Any() ? CountryWeight : 0)
        + Math.Max(0, MaxYearDistance - Math.Abs(movie.Year - other.Year));
}
