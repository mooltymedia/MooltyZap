using System.Text.Json;

namespace MooltyZap.Core.Catalog;

public sealed class MovieCatalog
{
    public const int MinStars = 1;
    public const int MaxStars = 3;

    private const string ResourceName = "MooltyZap.Core.Catalog.catalog.json";

    private static readonly Lazy<MovieCatalog> EmbeddedCatalog = new(LoadEmbedded);

    private readonly Dictionary<string, Movie> _movies;

    public MovieCatalog(IReadOnlyList<Movie> movies)
    {
        ArgumentNullException.ThrowIfNull(movies);

        Movies = movies;
        _movies = movies.ToDictionary(movie => movie.Id, StringComparer.Ordinal);
    }

    public static MovieCatalog Embedded => EmbeddedCatalog.Value;

    public IReadOnlyList<Movie> Movies { get; }

    public Movie? Find(string id) => _movies.GetValueOrDefault(id);

    public IReadOnlyList<Movie> For(string region, bool forChildren) =>
    [
        .. Movies.Where(movie =>
            (movie.Region == MovieRegions.World || movie.Region == region) && (!forChildren || movie.IsForChildren)),
    ];

    private static MovieCatalog LoadEmbedded()
    {
        using var stream = typeof(MovieCatalog).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded resource '{ResourceName}' was not found.");

        var movies = JsonSerializer.Deserialize(stream, CatalogJsonContext.Default.ListMovie)
            ?? throw new InvalidOperationException("The embedded movie catalog is empty.");

        return new MovieCatalog(movies);
    }
}
