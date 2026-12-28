using System.IO;
using Microsoft.Extensions.DependencyInjection;
using MooltyZap.Core.Catalog;
using MooltyZap.Core.Game;
using MooltyZap.Core.Localization;
using MooltyZap.Core.Pictures;
using MooltyZap.Core.Profiles;
using MooltyZap.Core.ViewModels;

namespace MooltyZap.Services;

internal static class ScreenCapture
{
    private static readonly string[] MissedMovies = ["Q152350"];

    public static async Task RunAsync(MainWindow window, IServiceProvider services, string directory)
    {
        Directory.CreateDirectory(directory);
        var language = TextFormat.Language;
        var main = services.GetRequiredService<MainViewModel>();
        var catalog = services.GetRequiredService<MovieCatalog>();
        var profiles = services.GetRequiredService<IProfileRepository>();
        var game = main.Game;
        game.FoundDelay = TimeSpan.Zero;
        game.FailedDelay = TimeSpan.Zero;

        await SaveAsync("01 Bienvenue");
        var region = language.Code == AppLanguages.English ? MovieRegions.UnitedStates : MovieRegions.FromCountry(language.CultureName[^2..]);
        await profiles.AddAsync(new ProfileDraft("Alex", "red", false, region));
        await profiles.AddAsync(new ProfileDraft("Lou", "blue", true, region));
        await main.Players.ReloadAsync();
        await SaveAsync("02 Accueil");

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
                    await SaveAsync("05 Film raté");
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

                    await SaveAsync("03 Jeu");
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
                    await SaveAsync("04 Film trouvé");
                    hasShownCard = true;
                }
            }

            game.Next();
        }

        await SaveAsync("06 Bilan");
        await main.NavigateAsync(AppScreen.Scores);
        await SaveAsync("07 Scores");
        await main.NavigateAsync(AppScreen.Settings);
        await SaveAsync("08 Réglages");
        main.Settings.Edit(main.Players.Items[0]);
        await SaveAsync("09 Profil");
        main.Settings.Close();
        main.OpenAbout();
        await SaveAsync("10 À propos");
        main.CloseAbout();
        if (main.Devices.IsAvailable)
        {
            var inviting = main.Devices.OpenAsync();
            while (main.Devices.Code.Length == 0 && !main.Devices.CanRetryInvite)
            {
                await Task.Delay(50);
            }

            await SaveAsync("12 Relier un appareil");
            main.Devices.Close();
            await inviting;
        }

        main.Players.Select(main.Players.Items[1]);
        await main.PlayAsync();
        await SaveAsync("11 Jeu enfant");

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

        Task SaveAsync(string name) => window.SaveCaptureAsync(Path.Combine(directory, $"{name}.png"));
    }
}
