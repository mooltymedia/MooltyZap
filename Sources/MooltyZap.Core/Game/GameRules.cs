namespace MooltyZap.Core.Game;

public sealed record GameRules(
    int MovieCount,
    int AttemptCount,
    TimeSpan? TimeLimit)
{
    public const int BeginnerGameCount = 3;

    private const int PointsPerStar = 100;
    private const int StreakStepPercent = 10;
    private const int MaxStreakSteps = 10;

    private static readonly int[] AttemptPercents = [30, 60, 100];

    public static GameRules Standard { get; } = new(10, 3, TimeSpan.FromSeconds(30));

    public static GameRules Child { get; } = new(10, 3, null);

    public static GameRules For(bool isChild) => isChild ? Child : Standard;

    public static int StreakPercent(int streak) => 100 + (StreakStepPercent * Math.Clamp(streak, 0, MaxStreakSteps));

    public CloudSize CloudSizeFor(int stars) => TimeLimit is null ? new(2, 7, 11) : new(3, 11 + stars, 15 + stars);

    public RoundGain Gain(int stars, int attemptsLeft, int streak, int secondsLeft)
    {
        var points = PointsPerStar * stars;
        var speed = TimeLimit is { TotalSeconds: var limit }
            ? (int)(points / 2 * Math.Clamp(secondsLeft / limit, 0, 1))
            : 0;

        return new RoundGain(points, speed, AttemptPercents[Math.Clamp(attemptsLeft, 1, AttemptPercents.Length) - 1], StreakPercent(streak));
    }

    public static IReadOnlyList<int> StarPlan(int finishedGames) =>
        finishedGames < BeginnerGameCount
            ? [1, 1, 1, 1, 1, 1, 2, 2, 2, 2]
            : [1, 1, 1, 1, 1, 2, 2, 2, 3, 3];
}
