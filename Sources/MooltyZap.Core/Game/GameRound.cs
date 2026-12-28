using MooltyZap.Core.Catalog;

namespace MooltyZap.Core.Game;

public sealed class GameRound
{
    private readonly GameRules _rules;
    private readonly int _streak;
    private readonly int _score;

    internal GameRound(Movie movie, int position, int stars, WordCloud cloud, GameRules rules, int streak, int score)
    {
        Movie = movie;
        Position = position;
        Stars = stars;
        Cloud = cloud;
        AttemptsLeft = rules.AttemptCount;
        _rules = rules;
        _streak = streak;
        _score = score;
    }

    public Movie Movie { get; }

    public int Position { get; }

    public int Stars { get; }

    public WordCloud Cloud { get; }

    public int AttemptsLeft { get; private set; }

    public RoundResult? Result { get; private set; }

    public int PossibleGain => _rules.Gain(Stars, AttemptsLeft, _streak);

    public bool TryAnswer(IReadOnlyCollection<int> selection)
    {
        ArgumentNullException.ThrowIfNull(selection);
        EnsureIsOpen();

        if (selection.Count == 0)
        {
            return false;
        }

        if (Cloud.IsAnswer(selection))
        {
            Finish(RoundOutcome.Found, _rules.AttemptCount - AttemptsLeft + 1, PossibleGain);
            return true;
        }

        AttemptsLeft--;
        if (AttemptsLeft == 0)
        {
            Finish(RoundOutcome.Failed, _rules.AttemptCount, 0);
        }

        return false;
    }

    public void Skip() => GiveUp(RoundOutcome.Skipped);

    public void TimeOut() => GiveUp(RoundOutcome.TimedOut);

    private void GiveUp(RoundOutcome outcome)
    {
        EnsureIsOpen();
        Finish(outcome, _rules.AttemptCount - AttemptsLeft, -Math.Min(_rules.Penalty, _score));
    }

    private void Finish(RoundOutcome outcome, int attempts, int points) =>
        Result = new RoundResult(Movie, Position, Stars, outcome, attempts, points);

    private void EnsureIsOpen()
    {
        if (Result is not null)
        {
            throw new InvalidOperationException("This round is already over.");
        }
    }
}
