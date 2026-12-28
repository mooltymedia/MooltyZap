using System.Globalization;
using MooltyZap.Core.Catalog;
using MooltyZap.Core.Localization;

namespace MooltyZap.Core.Game;

public sealed class WordCloud
{
    private readonly IReadOnlyList<IReadOnlyList<string>> _sufficient;

    public WordCloud(
        IReadOnlyList<string> answer,
        IReadOnlyList<string> words,
        IReadOnlyList<IReadOnlyList<string>>? sufficient = null)
    {
        Answer = answer;
        Words = words;
        _sufficient = sufficient ?? [answer];
    }

    public IReadOnlyList<string> Answer { get; }

    public IReadOnlyList<string> Words { get; }

    public bool IsAnswer(IEnumerable<int> selection)
    {
        ArgumentNullException.ThrowIfNull(selection);

        var chosen = selection.Distinct().Select(index => Words[index]).ToArray();
        return TitleWords.Contains(Answer, chosen) && _sufficient.Any(words => TitleWords.Contains(chosen, words));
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
        IReadOnlyList<IReadOnlyList<string>>? sufficient = null)
    {
        ArgumentNullException.ThrowIfNull(answer);
        ArgumentNullException.ThrowIfNull(others);
        ArgumentNullException.ThrowIfNull(random);

        IReadOnlyList<IReadOnlyList<string>> titles = [answer, .. others];
        var order = titles.SelectMany((title, index) => title.Select(_ => index)).ToArray();
        random.Shuffle(order);

        var positions = new int[titles.Count];
        return new WordCloud(answer, [.. order.Select(title => titles[title][positions[title]++])], sufficient);
    }

    public static WordCloud For(Movie movie, IReadOnlyList<Movie> others, AppLanguage language, Random random)
    {
        ArgumentNullException.ThrowIfNull(movie);
        ArgumentNullException.ThrowIfNull(others);
        ArgumentNullException.ThrowIfNull(language);

        var culture = CultureInfo.GetCultureInfo(language.CultureName);
        var title = movie.Title.In(language.Code);
        IReadOnlyList<IReadOnlyList<string>> sufficient =
            [.. movie.ShortTitlesIn(language.Code).Prepend(title).Select(text => TitleWords.Main(Split(text), culture))];

        return Mix(Split(title), [.. others.Select(other => Split(other.Title.In(language.Code)))], random, sufficient);

        IReadOnlyList<string> Split(string text) => TitleWords.Split(text, culture);
    }
}
