using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace MooltyZap.Core.Game;

public static partial class TitleWords
{
    private const int MaxElisionLength = 2;
    private const int MinSubtitleLength = 2;

    private static readonly HashSet<string> LongElisions = new(StringComparer.Ordinal)
    {
        "ALL", "DALL", "DELL", "NELL", "SULL", "UN", "QU", "JUSQU", "LORSQU", "PUISQU", "AUJOURD", "QUELL", "QUEST",
    };

    private static readonly HashSet<string> SharedSmallWords = ToSet("THE A AN OF AND &");

    private static readonly Dictionary<string, HashSet<string>> SmallWords = new(StringComparer.Ordinal)
    {
        ["fr"] = ToSet("LE LA LES L' UN UNE DES DU DE D' ET À A AU AUX EN DANS SUR POUR PAR VERS CHEZ OU CE CET CETTE CES MON MA MES TON TA TES SON SA SES NOTRE NOS VOTRE VOS LEUR LEURS QUE QU' QUI C' J' M' N' S' T' SE NE Y EST"),
        ["en"] = ToSet("IN ON AT TO FOR FROM BY WITH IS MY YOUR HIS HER ITS OUR THEIR OR AS"),
        ["es"] = ToSet("EL LA LO LOS LAS UN UNA UNOS UNAS DE DEL AL A Y E O U EN CON POR PARA SOBRE MI MIS TU TUS SU SUS QUE SE ES"),
        ["pt"] = ToSet("O A OS AS UM UMA UNS UMAS DE DO DA DOS DAS E EM NO NA NOS NAS AO AOS À ÀS POR PELO PELA PARA COM SEU SUA SEUS SUAS MEU MINHA MEUS MINHAS QUE SE É OU"),
        ["de"] = ToSet("DER DIE DAS DEM DEN DES EIN EINE EINEN EINEM EINER EINES UND ODER IN IM INS AN AM AUF AUS MIT VON VOM ZU ZUM ZUR FÜR BEI NACH ÜBER IST MEIN MEINE MEINER DEIN DEINE SEIN SEINE SEINER"),
        ["it"] = ToSet("IL LO LA I GLI LE L' UN UN' UNA DI DEL DELLO DELLA DEI DEGLI DELLE DELL' D' E ED O A AL ALLO ALLA AI AGLI ALLE ALL' IN NEL NELLO NELLA NEI NEGLI NELLE NELL' DA DAL DALLO DALLA DAI DAGLI DALLE DALL' SU SUL SULLO SULLA SUI SUGLI SULLE SULL' CON PER CHE C' È MIO MIA MIEI MIE TUO TUA TUOI TUE SUO SUA SUOI SUE SI"),
    };

    public static IReadOnlyList<string> Split(string title, CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(culture);

        var words = new List<string>();
        var current = new StringBuilder();
        var text = title.Normalize(NormalizationForm.FormC).ToUpper(culture).Replace('’', '\'');

        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];

            if (IsWordCharacter(text, index))
            {
                current.Append(character);
            }
            else if (character == '\'' && current.Length > 0 && index + 1 < text.Length && char.IsLetterOrDigit(text[index + 1]))
            {
                current.Append(character);
                if (IsElision(current.ToString(0, current.Length - 1), culture))
                {
                    Flush();
                }
            }
            else
            {
                Flush();
            }
        }

        Flush();
        return words;

        void Flush()
        {
            if (current.Length > 0)
            {
                words.Add(current.ToString());
                current.Clear();
            }
        }
    }

    public static bool AreSame(IEnumerable<string> left, IEnumerable<string> right) =>
        left.Order(StringComparer.Ordinal).SequenceEqual(right.Order(StringComparer.Ordinal), StringComparer.Ordinal);

    public static bool Contains(IEnumerable<string> words, IEnumerable<string> expected)
    {
        var remaining = words.ToList();
        return expected.All(remaining.Remove);
    }

    public static IReadOnlyList<string> Main(IReadOnlyList<string> words, CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(words);
        ArgumentNullException.ThrowIfNull(culture);

        string[] main = [.. words.Where(word => !IsMinor(word, culture))];
        return main.Length > 0 ? main : words;
    }

    public static bool IsMinor(string word, CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(word);
        ArgumentNullException.ThrowIfNull(culture);

        return SharedSmallWords.Contains(word)
            || (SmallWords.TryGetValue(culture.TwoLetterISOLanguageName, out var small) && small.Contains(word));
    }

    public static IReadOnlyList<string>? Subtitle(string title, CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(title);

        var parts = Separator().Split(title);
        if (parts.Length == 1)
        {
            return null;
        }

        var words = Main(Split(parts[^1], culture), culture);
        return words.Count >= MinSubtitleLength && !words.Any(word => Number().IsMatch(word)) ? words : null;
    }

    [GeneratedRegex(@"\s?:\s| [-–] ")]
    private static partial Regex Separator();

    [GeneratedRegex(@"^(\d.*|[IVX]+)$")]
    private static partial Regex Number();

    private static HashSet<string> ToSet(string words) => words.Split(' ').ToHashSet(StringComparer.Ordinal);

    private static bool IsWordCharacter(string text, int index)
    {
        var character = text[index];
        if (char.IsLetterOrDigit(character) || character is '½' or '&' or '$')
        {
            return true;
        }

        return character is '.' or ',' && index > 0 && index + 1 < text.Length
            && char.IsDigit(text[index - 1]) && char.IsDigit(text[index + 1]);
    }

    private static bool IsElision(string prefix, CultureInfo culture) =>
        culture.TwoLetterISOLanguageName is "fr" or "it" && (prefix.Length < MaxElisionLength || LongElisions.Contains(prefix));
}
