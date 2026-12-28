using MooltyZap.Core.Pictures;

namespace MooltyZap.Tests;

internal sealed class TestPictures(Func<string, bool> exists) : IMoviePictures
{
    public static TestPictures All { get; } = new(_ => true);

    public int Count => 1;

    public string? Find(string movieId) => exists(movieId) ? $"{movieId}.jpg" : null;
}
