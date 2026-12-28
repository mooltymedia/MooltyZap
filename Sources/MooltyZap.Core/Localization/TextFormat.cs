using System.Globalization;
using MooltyZap.Core.Catalog;
using MooltyZap.Core.Game;

namespace MooltyZap.Core.Localization;

public static class TextFormat
{
    static TextFormat() => Use(AppLanguages.All[0]);

    public static AppLanguage Language { get; private set; } = AppLanguages.All[0];

    public static CultureInfo Culture { get; private set; } = CultureInfo.InvariantCulture;

    public static void Use(AppLanguage language)
    {
        ArgumentNullException.ThrowIfNull(language);

        Language = language;
        Culture = CultureInfo.GetCultureInfo(language.CultureName);
        Strings.Culture = Culture;
    }

    public static string Fill(string template, params object?[] values) => string.Format(Culture, template, values);

    public static string Count(int count, string singular, string plural) => Fill(IsSingular(count) ? singular : plural, count);

    public static string Points(int points) => Count(points, Strings.Count_Points_One, Strings.Count_Points_Other);

    public static string Movies(int count) => Count(count, Strings.Count_Movies_One, Strings.Count_Movies_Other);

    public static string Attempts(int count) => Count(count, Strings.Count_Attempts_One, Strings.Count_Attempts_Other);

    public static string Gain(int points) => points > 0 ? Fill("+{0:N0}", points) : Fill("{0:N0}", points);

    public static string Rating(int value) => $"{Strings.Rating_Name} {Fill("{0:N0}", value)}";

    public static string RatingChange(int change) => $"{Strings.Rating_Name} {Gain(change)}";

    public static string Multiplier(int percent) => Fill("×{0:0.#}", percent / 100.0);

    public static string Breakdown(RoundGain gain, int attempts)
    {
        ArgumentNullException.ThrowIfNull(gain);

        List<string> parts = [Fill(Strings.Gain_Movie, gain.Base)];
        if (gain.Speed > 0)
        {
            parts.Add(Fill(Strings.Gain_Speed, gain.Speed));
        }

        if (gain.AttemptPercent < 100)
        {
            parts.Add(Fill(Strings.Gain_Attempt, attempts, Multiplier(gain.AttemptPercent)));
        }

        if (gain.StreakPercent > 100)
        {
            parts.Add(Fill(Strings.Gain_Streak, Multiplier(gain.StreakPercent)));
        }

        return string.Join("  ·  ", parts);
    }

    public static string Level(int stars) => stars switch
    {
        1 => Strings.Game_Level_1,
        2 => Strings.Game_Level_2,
        _ => Strings.Game_Level_3,
    };

    public static string Region(string region) => region switch
    {
        MovieRegions.France => Strings.Region_FR,
        MovieRegions.UnitedKingdom => Strings.Region_GB,
        MovieRegions.UnitedStates => Strings.Region_US,
        MovieRegions.Germany => Strings.Region_DE,
        MovieRegions.Italy => Strings.Region_IT,
        MovieRegions.Spanish => Strings.Region_ES,
        MovieRegions.Brazil => Strings.Region_BR,
        _ => Strings.Region_WORLD,
    };

    public static bool IsSingular(int count) =>
        Math.Abs(count) == 1 || (count == 0 && (Language.Code is AppLanguages.French or AppLanguages.Portuguese));
}
