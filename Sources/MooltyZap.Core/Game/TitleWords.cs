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
