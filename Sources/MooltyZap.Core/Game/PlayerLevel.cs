namespace MooltyZap.Core.Game;

public sealed record PlayerLevel(int Rank, int? Missing, double Progress)
{
    public const int Count = 5;

    private const int BarStart = 900;

    private static readonly int[] Thresholds = [1050, 1200, 1400, 1600];

    public static PlayerLevel From(int rating)
    {
        var passed = Thresholds.Count(threshold => rating >= threshold);
        if (passed == Thresholds.Length)
        {
            return new PlayerLevel(Count, null, 1);
        }

        var floor = passed == 0 ? BarStart : Thresholds[passed - 1];
        var next = Thresholds[passed];
        return new PlayerLevel(passed + 1, next - rating, Math.Clamp((rating - floor) / (double)(next - floor), 0, 1));
    }
}
