using CommunityToolkit.Mvvm.ComponentModel;

namespace MooltyZap.Core.ViewModels;

public enum GameMoment
{
    Started,
    Picked,
    Found,
    Missed,
}

public sealed class GameMomentEventArgs(GameMoment moment, int wordIndex = -1) : EventArgs
{
    public GameMoment Moment { get; } = moment;

    public int WordIndex { get; } = wordIndex;
}

public enum StepState
{
    Waiting,
    Current,
    Found,
    Missed,
}

public partial class StepItem : ObservableObject
{
    [ObservableProperty]
    public partial StepState State { get; set; }
}

public partial class AttemptItem : ObservableObject
{
    [ObservableProperty]
    public partial bool IsLeft { get; set; } = true;
}

public partial class CloudWord(int index, string text) : ObservableObject
{
    public int Index { get; } = index;

    public string Text { get; } = text;

    [ObservableProperty]
    public partial bool IsPicked { get; set; }

    [ObservableProperty]
    public partial bool IsTargeted { get; set; }
}

public sealed record RoundCard(
    string Verdict,
    string Title,
    string Year,
    string Director,
    string Cast,
    string? Picture,
    string Points,
    string Breakdown,
    string Rating,
    bool IsFound,
    string NextLabel);

public sealed record SummaryLine(string Title, string Points, bool IsFound);

public sealed record GameSummary(
    string Found,
    string Score,
    string ScoreLabel,
    bool IsRecord,
    string Rating,
    IReadOnlyList<SummaryLine> Lines);
