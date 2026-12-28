using MooltyZap.Core.Catalog;
using MooltyZap.Core.Game;
using MooltyZap.Core.Localization;

namespace MooltyZap.Tests.Game;

public sealed class WordCloudTests
{
    [Fact]
    public void Mix_KeepsEveryWordAndTheOrderOfEachTitle()
    {
        IReadOnlyList<string> answer = ["LE", "BON", "LA", "BRUTE"];
        IReadOnlyList<IReadOnlyList<string>> others = [["IL", "ÉTAIT", "UNE", "FOIS"], ["RIO", "BRAVO"]];

        for (var seed = 0; seed < 200; seed++)
        {
            var cloud = WordCloud.Mix(answer, others, new Random(seed));

            Assert.Equal(10, cloud.Words.Count);
            Assert.Equal(answer, cloud.Words.Where(answer.Contains));
            Assert.All(others, title => Assert.Equal(title, cloud.Words.Where(title.Contains)));
        }
    }

    [Fact]
    public void IsAnswer_AcceptsEitherOfTwoIdenticalWords()
    {
        var cloud = new WordCloud(["LE", "KID"], ["LE", "CIRQUE", "KID", "LE"]);

        Assert.True(cloud.IsAnswer([0, 2]));
        Assert.True(cloud.IsAnswer([2, 3]));
        Assert.False(cloud.IsAnswer([0, 1]));
        Assert.False(cloud.IsAnswer([0, 2, 3]));
        Assert.False(cloud.IsAnswer([2]));
    }

    [Theory]
    [InlineData("Q165713", "fr", "STAR WARS", true)]
    [InlineData("Q165713", "fr", "STAR WARS ÉPISODE I LA MENACE FANTÔME", true)]
    [InlineData("Q165713", "fr", "STAR WARS MENACE FANTÔME", true)]
    [InlineData("Q165713", "fr", "STAR", false)]
    [InlineData("Q165713", "fr", "MENACE FANTÔME", true)]
    [InlineData("Q165713", "fr", "STAR WARS INTRUS", false)]
    [InlineData("Q165713", "fr", "STAR WARS DU LE", true)]
    [InlineData("Q165713", "fr", "DU LE", false)]
    [InlineData("Q109331", "en", "BACK FUTURE", true)]
    [InlineData("Q221202", "fr", "MAMAN RATÉ AVION", false)]
    [InlineData("Q165713", "de", "STAR WARS", true)]
    [InlineData("Q102438", "fr", "HARRY POTTER", true)]
    [InlineData("Q102438", "it", "HARRY POTTER", true)]
    [InlineData("Q127367", "fr", "SEIGNEUR ANNEAUX", true)]
    [InlineData("Q109331", "en", "BACK TO THE FUTURE", true)]
    [InlineData("Q221202", "fr", "MAMAN J' AI RATÉ L' AVION", true)]
    [InlineData("Q41483", "fr", "BON BRUTE TRUAND", true)]
    [InlineData("Q41483", "fr", "LE BON", false)]
    [InlineData("Q1741232", "en", "MISSION", false)]
    [InlineData("Q25136484", "en", "IT", true)]
    public void IsAnswer_AcceptsAShortTitle(string id, string code, string words, bool expected)
    {
        var movie = MovieCatalog.Embedded.Movies.Single(item => item.Id == id);
        var intruder = TestMovies.Create("intrus", "Le du Intrus");
        var cloud = WordCloud.For(movie, [intruder], AppLanguages.FromCode(code), new Random(1));
        var available = cloud.Words.Index().ToList();
        var selection = words.Split(' ').Select(word =>
        {
            var item = available.First(candidate => candidate.Item == word);
            available.Remove(item);
            return item.Index;
        });

        Assert.Equal(expected, cloud.IsAnswer([.. selection]));
    }

    [Fact]
    public void Compose_FollowsTheCloudWhateverTheTouchOrder()
    {
        var cloud = new WordCloud(["LE", "KID"], ["LE", "CIRQUE", "KID"]);

        Assert.Equal(["LE", "KID"], cloud.Compose([2, 0]));
    }
}
