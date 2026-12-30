using MooltyZap.Core.Catalog;
using MooltyZap.Core.Game;
using MooltyZap.Core.Localization;
using MooltyZap.Core.Profiles;

namespace MooltyZap.Core.ViewModels;

public static class ScreenTour
{
    private static readonly string[] MissedMovies = ["Q152350"];

    public static async Task RunAsync(MainViewModel main, MovieCatalog catalog, IProfileRepository profiles, Func<string, Task> showAsync)
    {
        ArgumentNullException.ThrowIfNull(main);
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(profiles);
        ArgumentNullException.ThrowIfNull(showAsync);

        var language = TextFormat.Language;
        var game = main.Game;
        game.FoundDelay = TimeSpan.Zero;
        game.FailedDelay = TimeSpan.Zero;

        await showAsync("01 Bienvenue");
        var region = MovieRegions.FromLanguage(language.Code);
        var alex = await profiles.AddAsync(new ProfileDraft("Alex", "red", region));
        await profiles.AddAsync(new ProfileDraft("Lou", "blue", region));
        await main.Players.ReloadAsync();
        await showAsync("02 Accueil");

        await UseRegionAsync(MovieRegions.French);
        await main.PlayAsync();
        var hasShownRound = false;
        var hasShownMiss = false;
        var hasShownCard = false;
        while (game.Summary is null)
        {
            var movie = FindMovie();
            if (MissedMovies.Contains(movie.Id))
            {
                await game.SkipAsync();
                if (!hasShownMiss)
                {
                    await showAsync("05 Film raté");
                    hasShownMiss = true;
                }
            }
            else
            {
                var answer = FindAnswer(movie);
                if (!hasShownRound && answer.Count > 2 && game.Steps[2].State != StepState.Waiting)
                {
                    game.Toggle(game.Words[answer[0]]);
                    game.Toggle(game.Words[answer[1]]);
                    for (var second = 0; second < 11; second++)
                    {
                        await game.TickAsync();
                    }

                    await showAsync("03 Jeu");
                    game.Clear();
                    hasShownRound = true;
                }

                foreach (var index in answer)
                {
                    game.Toggle(game.Words[index]);
                }

                await game.SubmitAsync();
                if (!hasShownCard)
                {
                    await showAsync("04 Film trouvé");
                    hasShownCard = true;
                }
            }

            game.Next();
        }

        await showAsync("06 Bilan");
        await UseRegionAsync(region);
        await main.NavigateAsync(AppScreen.Scores);
        await showAsync("07 Scores");
        await main.NavigateAsync(AppScreen.Settings);
        await showAsync("08 Réglages");
        main.Settings.Edit(main.Players.Items[0]);
        await showAsync("09 Profil");
        main.Settings.Close();
        main.OpenAbout();
        await showAsync("10 À propos");
        main.CloseAbout();
        if (main.Devices.IsAvailable)
        {
            var inviting = main.Devices.OpenAsync();
            while (main.Devices.Code.Length == 0 && !main.Devices.CanRetryInvite)
            {
                await Task.Delay(50);
            }

            await showAsync("11 Relier un appareil");
            main.Devices.Close();
            await inviting;
        }

        Movie FindMovie() => catalog.Find(Path.GetFileNameWithoutExtension(game.Picture!))!;

        List<int> FindAnswer(Movie movie)
        {
            var selection = new List<int>();
            foreach (var word in TitleWords.Split(movie.Title.In(language.Code), TextFormat.Culture))
            {
                selection.Add(game.Words.First(item => item.Text == word && !selection.Contains(item.Index)).Index);
            }

            return selection;
        }

        async Task UseRegionAsync(string code)
        {
            await profiles.UpdateAsync(alex.Id, new ProfileDraft("Alex", "red", code));
            await main.Players.ReloadAsync();
        }
    }
}
