using System.Globalization;
using MooltyZap.Core.Catalog;
using MooltyZap.Core.Localization;

namespace MooltyZap.Core.Game;

public static class DecoyPicker
{
    private const int CandidateCount = 14;
    private const int ThemeWeight = 12;
    private const int DirectorWeight = 14;
    private const int RegionWeight = 6;
    private const int CountryWeight = 4;
    private const int MaxYearDistance = 30;

    public static IReadOnlyList<Movie> Pick(
        Movie movie,
        IReadOnlyList<Movie> pool,
        CloudSize size,
        AppLanguage language,
        Random random)
    {
        ArgumentNullException.ThrowIfNull(movie);
        ArgumentNullException.ThrowIfNull(pool);
        ArgumentNullException.ThrowIfNull(size);
        ArgumentNullException.ThrowIfNull(language);
        ArgumentNullException.ThrowIfNull(random);

        var culture = CultureInfo.GetCultureInfo(language.CultureName);
        var answer = Split(movie);
        IReadOnlyList<IReadOnlyList<string>> accepted =
            [.. movie.ShortTitlesIn(language.Code).Select(title => TitleWords.Split(title, culture)).Prepend(answer).Select(words => TitleWords.Main(words, culture))];
        var budget = size.MaxWordsFor(answer.Count) - answer.Count;
        var missing = size.MinWords - answer.Count;

        var candidates = pool
            .Where(other => other.Id != movie.Id && !movie.IsFromTheSameSagaAs(other))
            .Select(other => (Movie: other, Words: Split(other)))
            .Where(other => !accepted.Any(words => TitleWords.AreSame(TitleWords.Main(other.Words, culture), words)))
            .OrderByDescending(other => Similarity(movie, other.Movie))
            .ThenBy(other => other.Movie.Id, StringComparer.Ordinal)
            .ToList();

        var decoys = new List<Movie>();
        while (decoys.Count < size.MinDecoys || (missing > 0 && decoys.Count < CloudSize.MaxDecoys))
        {
            var remaining = Math.Max(size.MinDecoys - decoys.Count, 1);
            var fitting = candidates.Where(other => other.Words.Count <= budget - (remaining - 1)).ToList();
            var shortest = (int)Math.Ceiling((double)missing / (CloudSize.MaxDecoys - decoys.Count));
            var preferred = decoys.Count == 0
                ? fitting.Where(other => Math.Abs(other.Words.Count - answer.Count) <= 1)
                : fitting.Where(other => other.Words.Count >= shortest);
            var closest = preferred.Take(CandidateCount).ToArray();
            if (closest.Length == 0)
            {
                closest = [.. fitting.Take(CandidateCount)];
            }

            if (closest.Length == 0)
            {
                break;
            }

            var decoy = closest[random.Next(closest.Length)];
            decoys.Add(decoy.Movie);
            candidates.Remove(decoy);
            budget -= decoy.Words.Count;
            missing -= decoy.Words.Count;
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
