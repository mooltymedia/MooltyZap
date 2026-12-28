using MooltyZap.Core.Catalog;

namespace MooltyZap.Core.Game;

public static class MoviePicker
{
    public static IReadOnlyList<Movie> Pick(
        IReadOnlyList<Movie> pool,
        string region,
        IReadOnlyList<int> starPlan,
        IReadOnlyDictionary<string, DateTimeOffset> lastPlayed,
        Random random)
    {
        ArgumentNullException.ThrowIfNull(pool);
        ArgumentNullException.ThrowIfNull(starPlan);
        ArgumentNullException.ThrowIfNull(lastPlayed);
        ArgumentNullException.ThrowIfNull(random);

        var shuffled = pool.ToArray();
        random.Shuffle(shuffled);
        var available = shuffled.OrderBy(LastPlayed).ToList();
        var picked = new List<Movie>();

        foreach (var stars in starPlan)
        {
            var movie = available
                .OrderBy(candidate => lastPlayed.ContainsKey(candidate.Id) ? 1 : 0)
                .ThenBy(candidate => Math.Abs(candidate.StarsIn(region) - stars))
                .ThenBy(LastPlayed)
                .FirstOrDefault();

            if (movie is null)
            {
                break;
            }

            picked.Add(movie);
            available.Remove(movie);
        }

        return [.. picked.OrderBy(movie => movie.StarsIn(region))];

        DateTimeOffset LastPlayed(Movie movie) => lastPlayed.GetValueOrDefault(movie.Id, DateTimeOffset.MinValue);
    }
}
