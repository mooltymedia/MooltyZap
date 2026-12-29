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
    public void Mix_SharesTheWordsThatSeveralTitlesHaveAtTheSamePlace()
    {
        IReadOnlyList<string> answer = ["LE", "PARFUM", "DE", "ROSE"];
        IReadOnlyList<IReadOnlyList<string>> others = [["LE", "SALAIRE", "DE", "LA", "PEUR"], ["LE", "KID"], ["LES", "TEMPS", "DE", "VIVRE"]];

        for (var seed = 0; seed < 200; seed++)
        {
            var cloud = WordCloud.Mix(answer, others, new Random(seed));

            Assert.All(cloud.Words.Zip(cloud.Words.Skip(1)), pair => Assert.NotEqual(pair.First, pair.Second));
            Assert.All(others.Prepend(answer), title => Assert.True(IsInOrder(title, cloud.Words)));
            Assert.InRange(cloud.Words.Count, 10, 13);
            Assert.True(cloud.IsAnswer(Answers.Select(cloud)));
        }
    }

    [Fact]
    public void Mix_KeepsAWordThatIsTwiceInTheSameTitle()
    {
        var cloud = WordCloud.Mix(["BANG", "BANG"], [["BANG"]], new Random(1));

        Assert.Equal(["BANG", "BANG"], cloud.Words);
    }

    [Fact]
    public void For_NeverPutsTheSameWordTwiceInARowUnlessATitleDoes()
    {
        var pool = MovieCatalog.Embedded.For(MovieRegions.French);
        var random = new Random(12);

        Assert.All([TestMovies.French, AppLanguages.FromCode("it")], language => Assert.All(pool, movie =>
        {
            var decoys = DecoyPicker.Pick(movie, pool, GameRules.CloudSizeFor(2), language, random);
            var culture = System.Globalization.CultureInfo.GetCultureInfo(language.CultureName);
            var doubles = decoys.Prepend(movie).Select(item => TitleWords.Split(item.Title.In(language.Code), culture)).SelectMany(FindDoubles).ToHashSet();

            Assert.Subset(doubles, FindDoubles(WordCloud.For(movie, decoys, language, random).Words).ToHashSet());
        }));
    }

    private static IEnumerable<string> FindDoubles(IReadOnlyList<string> words) =>
        words.Zip(words.Skip(1)).Where(pair => pair.First == pair.Second).Select(pair => pair.First);

    private static bool IsInOrder(IReadOnlyList<string> title, IReadOnlyList<string> words)
    {
        var found = 0;
        foreach (var word in words)
        {
            if (found < title.Count && title[found] == word)
            {
                found++;
            }
        }

        return found == title.Count;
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
