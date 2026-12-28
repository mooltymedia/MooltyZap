using MooltyZap.Core.Localization;
using MooltyZap.Core.Profiles;

namespace MooltyZap.Core.Game;

public interface IGameService
{
    Task<StartedGame> StartAsync(Profile profile, AppLanguage language, CancellationToken cancellationToken = default);

    void RememberRound(StartedGame game);

    Task<RoundResult> CompleteRoundAsync(StartedGame game, CancellationToken cancellationToken = default);

    Task SkipForgottenRoundAsync(CancellationToken cancellationToken = default);
}
