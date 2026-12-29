using System.Globalization;
using MooltyZap.Core.Catalog;
using MooltyZap.Core.Localization;

namespace MooltyZap.Core.Game;

public sealed class WordCloud
{
    private const int MixCount = 12;

    private readonly IReadOnlyList<IReadOnlyList<string>> _sufficient;
    private readonly Func<string, bool> _isMinor;

    public WordCloud(
        IReadOnlyList<string> answer,
        IReadOnlyList<string> words,
        IReadOnlyList<IReadOnlyList<string>>? sufficient = null,
        Func<string, bool>? isMinor = null)
    {
        Answer = answer;
        Words = words;
        _sufficient = sufficient ?? [answer];
        _isMinor = isMinor is null || answer.All(isMinor) ? _ => false : isMinor;
    }

    public IReadOnlyList<string> Answer { get; }

    public IReadOnlyList<string> Words { get; }

    public bool IsAnswer(IEnumerable<int> selection)
    {
        ArgumentNullException.ThrowIfNull(selection);

        var chosen = selection.Distinct().Select(index => Words[index]).ToArray();
        return TitleWords.Contains(Answer.Where(word => !_isMinor(word)), chosen.Where(word => !_isMinor(word)))
            && _sufficient.Any(words => TitleWords.Contains(chosen, words));
    }

    public IReadOnlyList<string> Compose(IEnumerable<int> selection)
    {
        ArgumentNullException.ThrowIfNull(selection);

        return [.. selection.Distinct().Order().Select(index => Words[index])];
    }

    public static WordCloud Mix(
        IReadOnlyList<string> answer,
        IReadOnlyList<IReadOnlyList<string>> others,
        Random random,
        IReadOnlyList<IReadOnlyList<string>>? sufficient = null,
        Func<string, bool>? isMinor = null)
    {
        ArgumentNullException.ThrowIfNull(answer);
        ArgumentNullException.ThrowIfNull(others);
        ArgumentNullException.ThrowIfNull(random);

        IReadOnlyList<IReadOnlyList<string>> titles = [answer, .. others];
        var words = Enumerable.Range(0, MixCount).Select(_ => Merge(titles, random)).MinBy(mix => mix.Count)!;
        return new WordCloud(answer, words, sufficient, isMinor);
    }

    public static WordCloud For(Movie movie, IReadOnlyList<Movie> others, AppLanguage language, Random random)
    {
        ArgumentNullException.ThrowIfNull(movie);
        ArgumentNullException.ThrowIfNull(others);
        ArgumentNullException.ThrowIfNull(language);

        var culture = CultureInfo.GetCultureInfo(language.CultureName);
        var title = movie.Title.In(language.Code);
        List<IReadOnlyList<string>> sufficient =
            [.. movie.ShortTitlesIn(language.Code).Prepend(title).Select(text => TitleWords.Main(Split(text), culture))];
        if (TitleWords.Subtitle(title, culture) is { } subtitle)
        {
            sufficient.Add(subtitle);
        }

        return Mix(Split(title), [.. others.Select(other => Split(other.Title.In(language.Code)))], random, sufficient, word => TitleWords.IsMinor(word, culture));

        IReadOnlyList<string> Split(string text) => TitleWords.Split(text, culture);
    }

    private static List<string> Merge(IReadOnlyList<IReadOnlyList<string>> titles, Random random)
    {
        var positions = new int[titles.Count];
        var words = new List<string>();

        while (titles.Select((title, index) => title.Count - positions[index]).Sum() is > 0 and var left)
        {
            var draw = random.Next(left);
            var chosen = 0;
            while (draw >= titles[chosen].Count - positions[chosen])
            {
                draw -= titles[chosen].Count - positions[chosen];
                chosen++;
            }

            var word = titles[chosen][positions[chosen]];
            words.Add(word);
            for (var index = 0; index < titles.Count; index++)
            {
                if (positions[index] < titles[index].Count && titles[index][positions[index]] == word)
                {
                    positions[index]++;
                }
            }
        }

        return words;
    }
}
