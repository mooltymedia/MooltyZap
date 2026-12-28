namespace MooltyZap.Core.Game;

public sealed record RoundGain(int Base, int Speed, int AttemptPercent, int StreakPercent)
{
    private const int Step = 5;

    public static RoundGain None { get; } = new(0, 0, 0, 0);

    public int Total => (int)Math.Round((Base + Speed) * AttemptPercent * StreakPercent / 10_000.0 / Step, MidpointRounding.AwayFromZero) * Step;
}
