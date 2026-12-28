namespace MooltyZap.Core.Game;

public sealed record CloudSize(int MinDecoys, int MinWords, int MaxWords)
{
    public const int MaxDecoys = 6;

    private const int MinDecoyWords = 6;

    public int MaxWordsFor(int answerLength) => Math.Max(MaxWords, answerLength + MinDecoyWords);
}
