using MooltyZap.Core.Game;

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

    [Fact]
    public void Compose_FollowsTheCloudWhateverTheTouchOrder()
    {
        var cloud = new WordCloud(["LE", "KID"], ["LE", "CIRQUE", "KID"]);

        Assert.Equal(["LE", "KID"], cloud.Compose([2, 0]));
    }
}
