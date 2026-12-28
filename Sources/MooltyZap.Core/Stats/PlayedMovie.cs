using MooltyZap.Core.Game;

namespace MooltyZap.Core.Stats;

public sealed record PlayedMovie(string MovieId, RoundOutcome Outcome, int Stars, int Points, DateTimeOffset PlayedAt);
