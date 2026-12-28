namespace MooltyZap.Core.Catalog;

public static class MovieRegions
{
    public const string World = "WORLD";
    public const string France = "FR";
    public const string UnitedKingdom = "GB";
    public const string UnitedStates = "US";
    public const string Germany = "DE";
    public const string Italy = "IT";
    public const string Spanish = "ES";
    public const string Brazil = "BR";

    private static readonly Dictionary<string, string> RegionsByCountry = CreateRegionsByCountry();

    public static IReadOnlyList<string> Choices { get; } =
        [World, France, UnitedKingdom, UnitedStates, Germany, Italy, Spanish, Brazil];

    public static string FromCountry(string? country) =>
        country is not null && RegionsByCountry.TryGetValue(country.Trim(), out var region) ? region : World;

    public static bool IsKnown(string? region) => region is not null && Choices.Contains(region, StringComparer.Ordinal);

    private static Dictionary<string, string> CreateRegionsByCountry()
    {
        var regions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        Add(France, "FR", "BE", "LU", "MC", "RE", "GP", "MQ", "GF", "YT", "PF", "NC");
        Add(UnitedKingdom, "GB", "IE", "AU", "NZ", "IM", "JE", "GG");
        Add(UnitedStates, "US", "CA", "PR");
        Add(Germany, "DE", "AT", "CH", "LI");
        Add(Italy, "IT", "SM", "VA");
        Add(Spanish, "ES", "MX", "AR", "CO", "CL", "PE", "VE", "EC", "UY", "PY", "BO", "CR", "PA", "GT", "HN", "SV", "NI", "DO", "CU");
        Add(Brazil, "BR");

        return regions;

        void Add(string region, params string[] countries)
        {
            foreach (var country in countries)
            {
                regions.Add(country, region);
            }
        }
    }
}
