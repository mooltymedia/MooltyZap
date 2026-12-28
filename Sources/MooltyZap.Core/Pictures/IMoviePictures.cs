namespace MooltyZap.Core.Pictures;

public interface IMoviePictures
{
    int Count { get; }

    string? Find(string movieId);
}
