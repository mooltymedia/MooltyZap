namespace MooltyZap.Core.Pictures;

public interface IMoviePictures
{
    int Count { get; }

    IReadOnlyCollection<string> Paths { get; }

    string? Find(string movieId);
}
