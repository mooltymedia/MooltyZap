namespace MooltyZap.Core.Game;

public sealed record GameRules(
    int MovieCount,
    int AttemptCount,
    TimeSpan? TimeLimit,
    int Penalty,
    int MaxDecoys)
{
    public const int BeginnerGameCount = 3;

    public static GameRules Standard { get; } = new(10, 3, TimeSpan.FromSeconds(30), 1, 3);

    public static GameRules Child { get; } = new(10, 3, null, 0, 1);

    public static GameRules For(bool isChild) => isChild ? Child : Standard;

    public int DecoyCount(int stars) => Math.Min(stars, MaxDecoys);

    public int Gain(int stars, int attemptsLeft, int streak) =>
        (stars * attemptsLeft) + (attemptsLeft == AttemptCount ? streak : 0);

    public static IReadOnlyList<int> StarPlan(int finishedGames) =>
        finishedGames < BeginnerGameCount
            ? [1, 1, 1, 1, 1, 1, 2, 2, 2, 2]
            : [1, 1, 1, 1, 1, 2, 2, 2, 3, 3];
}
