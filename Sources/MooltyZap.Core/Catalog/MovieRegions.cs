namespace MooltyZap.Core.Catalog;

public static class MovieRegions
{
    public const string World = "WORLD";
    public const string French = "FR";
    public const string English = "US";
    public const string UnitedKingdom = "GB";

    private static readonly HashSet<string> FrenchCountries =
        new(["FR", "BE", "LU", "MC", "RE", "GP", "MQ", "GF", "YT", "PF", "NC"], StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyList<string> Choices { get; } = [World, French, English];

    public static string FromLanguage(string? language) => language switch
    {
        "fr" => French,
        "en" => English,
        _ => World,
    };

    public static string FromCode(string? code) => code switch
    {
        French => French,
        English or UnitedKingdom => English,
        _ => World,
    };

    public static bool IsFrench(string country) => FrenchCountries.Contains(country);

    public static bool IsKnown(string? region) => region is not null && Choices.Contains(region, StringComparer.Ordinal);
}
