namespace MooltyZap.Core.Pictures;

public sealed class PictureNames : IMoviePictures
{
    private readonly Dictionary<string, string> _pictures = new(StringComparer.OrdinalIgnoreCase);

    public PictureNames(IEnumerable<string> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);

        foreach (var path in paths)
        {
            _pictures.TryAdd(Path.GetFileNameWithoutExtension(path), path);
        }
    }

    public int Count => _pictures.Count;

    public IReadOnlyCollection<string> Paths => _pictures.Values;

    public string? Find(string movieId) => _pictures.GetValueOrDefault(movieId);
}
