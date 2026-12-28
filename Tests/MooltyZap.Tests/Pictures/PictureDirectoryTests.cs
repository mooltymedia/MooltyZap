using MooltyZap.Core.Pictures;

namespace MooltyZap.Tests.Pictures;

public sealed class PictureDirectoryTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("mooltyzap-");

    public void Dispose() => _directory.Delete(recursive: true);

    [Fact]
    public void Find_ReadsOnlyPicturesNamedAfterAMovie()
    {
        var picture = Path.Combine(_directory.FullName, "Q42.jpg");
        File.WriteAllText(picture, string.Empty);
        File.WriteAllText(Path.Combine(_directory.FullName, "Q43.txt"), string.Empty);

        var pictures = new PictureDirectory(Path.Combine(_directory.FullName, "missing"), _directory.FullName);

        Assert.Equal(1, pictures.Count);
        Assert.Equal(picture, pictures.Find("Q42"));
        Assert.Null(pictures.Find("Q43"));
    }

    [Theory]
    [InlineData("Q44.png")]
    [InlineData("Q44.webp")]
    public void Find_ReadsTheOtherFormats(string name)
    {
        var picture = Path.Combine(_directory.FullName, name);
        File.WriteAllText(picture, string.Empty);

        Assert.Equal(picture, new PictureDirectory(_directory.FullName).Find("Q44"));
    }
}
