using MooltyZap.Core.Game;

namespace MooltyZap.Tests;

internal static class Answers
{
    public static List<int> Select(WordCloud cloud)
    {
        var selection = new List<int>();
        foreach (var word in cloud.Answer)
        {
            selection.Add(Enumerable.Range(0, cloud.Words.Count).First(index => cloud.Words[index] == word && !selection.Contains(index)));
        }

        return selection;
    }
}
