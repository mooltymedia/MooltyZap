using System.Globalization;
using MooltyZap.Core.Catalog;
using MooltyZap.Core.Localization;

namespace MooltyZap.Core.Game;

public sealed class WordCloud
{
    public WordCloud(IReadOnlyList<string> answer, IReadOnlyList<string> words)
    {
        Answer = answer;
        Words = words;
    }

    public IReadOnlyList<string> Answer { get; }

    public IReadOnlyList<string> Words { get; }

    public bool IsAnswer(IEnumerable<int> selection)
    {
        ArgumentNullException.ThrowIfNull(selection);

        return TitleWords.AreSame(selection.Distinct().Select(index => Words[index]), Answer);
    }

    public IReadOnlyList<string> Compose(IEnumerable<int> selection)
    {
        ArgumentNullException.ThrowIfNull(selection);

        return [.. selection.Distinct().Order().Select(index => Words[index])];
    }

    public static WordCloud Mix(IReadOnlyList<string> answer, IReadOnlyList<IReadOnlyList<string>> others, Random random)
    {
        ArgumentNullException.ThrowIfNull(answer);
        ArgumentNullException.ThrowIfNull(others);
        ArgumentNullException.ThrowIfNull(random);

        IReadOnlyList<IReadOnlyList<string>> titles = [answer, .. others];
        var order = titles.SelectMany((title, index) => title.Select(_ => index)).ToArray();
        random.Shuffle(order);

        var positions = new int[titles.Count];
        return new WordCloud(answer, [.. order.Select(title => titles[title][positions[title]++])]);
    }

    public static WordCloud For(Movie movie, IReadOnlyList<Movie> others, AppLanguage language, Random random)
    {
        ArgumentNullException.ThrowIfNull(movie);
        ArgumentNullException.ThrowIfNull(others);
        ArgumentNullException.ThrowIfNull(language);

        var culture = CultureInfo.GetCultureInfo(language.CultureName);
        return Mix(Split(movie), [.. others.Select(Split)], random);

        IReadOnlyList<string> Split(Movie item) => TitleWords.Split(item.Title.In(language.Code), culture);
    }
}
