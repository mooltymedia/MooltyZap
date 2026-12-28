using MooltyZap.Core.Pictures;

namespace MooltyZap.Tests.Pictures;

public sealed class PictureNamesTests
{
    [Fact]
    public void Find_ReturnsThePathOfTheMovie()
    {
        var pictures = new PictureNames(["Images/Q1.jpg", "Images/Q2.jpg", "Images/q1.png"]);

        Assert.Equal(2, pictures.Count);
        Assert.Equal("Images/Q1.jpg", pictures.Find("Q1"));
        Assert.Null(pictures.Find("Q3"));
    }

    [Fact]
    public void WithoutPictures_FindsNothing()
    {
        var pictures = new PictureNames([]);

        Assert.Equal(0, pictures.Count);
        Assert.Null(pictures.Find("Q1"));
    }
}
