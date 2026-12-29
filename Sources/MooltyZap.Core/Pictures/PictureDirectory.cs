namespace MooltyZap.Core.Pictures;

public sealed class PictureDirectory : IMoviePictures
{
    private static readonly string[] Extensions = [".jpg", ".png", ".webp"];

    private readonly Dictionary<string, string> _pictures = new(StringComparer.OrdinalIgnoreCase);

    public PictureDirectory(params IEnumerable<string> directories)
    {
        ArgumentNullException.ThrowIfNull(directories);

        foreach (var file in directories.Where(Directory.Exists).SelectMany(Directory.EnumerateFiles))
        {
            if (Extensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase))
            {
                _pictures.TryAdd(Path.GetFileNameWithoutExtension(file), file);
            }
        }
    }

    public int Count => _pictures.Count;

    public IReadOnlyCollection<string> Paths => _pictures.Values;

    public string? Find(string movieId) => _pictures.GetValueOrDefault(movieId);
}
