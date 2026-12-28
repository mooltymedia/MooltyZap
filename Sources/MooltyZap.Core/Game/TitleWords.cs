using System.Globalization;
using System.Text;

namespace MooltyZap.Core.Game;

public static class TitleWords
{
    private const int MaxElisionLength = 2;

    private static readonly HashSet<string> LongElisions = new(StringComparer.Ordinal)
    {
        "ALL", "DALL", "DELL", "NELL", "SULL", "UN", "QU", "JUSQU", "LORSQU", "PUISQU", "AUJOURD", "QUELL", "QUEST",
    };

    private static readonly Dictionary<string, HashSet<string>> SmallWords = new(StringComparer.Ordinal)
    {
        ["fr"] = ["LE", "LA", "LES", "L'", "UN", "UNE", "DES", "DU", "DE", "D'", "ET", "À", "AU", "AUX", "&"],
        ["en"] = ["THE", "A", "AN", "OF", "AND", "&"],
        ["es"] = ["EL", "LA", "LOS", "LAS", "UN", "UNA", "DE", "DEL", "AL", "Y", "E", "&"],
        ["pt"] = ["O", "A", "OS", "AS", "UM", "UMA", "DE", "DO", "DA", "DOS", "DAS", "E", "&"],
        ["de"] = ["DER", "DIE", "DAS", "DEM", "DEN", "DES", "EIN", "EINE", "UND", "&"],
        ["it"] = ["IL", "LO", "LA", "I", "GLI", "LE", "L'", "UN", "UN'", "UNA", "DI", "DEL", "DELLO", "DELLA", "DEI", "DEGLI", "DELLE", "DELL'", "E", "ED", "&"],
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

        if (!SmallWords.TryGetValue(culture.TwoLetterISOLanguageName, out var small))
        {
            return words;
        }

        string[] main = [.. words.Where(word => !small.Contains(word))];
        return main.Length > 0 ? main : words;
    }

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
