using MooltyZap.Core.Game;

namespace MooltyZap.Tests.Game;

public sealed class DecoyPickerTests
{
    [Fact]
    public void Pick_NeverReturnsTheMovieNorAnotherWithTheSameTitle()
    {
        var movie = TestMovies.Create("a", "La vie est belle", year: 1997);
        var twin = TestMovies.Create("b", "La Vie est belle", year: 1997);
        var other = TestMovies.Create("c", "Rio", year: 1950);

        var decoys = DecoyPicker.Pick(movie, [movie, twin, other], 2, TestMovies.French, new Random(1));

        Assert.Equal(["c"], decoys.Select(decoy => decoy.Id));
    }

    [Fact]
    public void Pick_StaysWithinTheWordLimit()
    {
        var movie = TestMovies.Create("a", string.Join(' ', Enumerable.Repeat("mot", 14)));
        var pool = Enumerable.Range(1, 40)
            .Select(index => TestMovies.Create($"p{index}", string.Join(' ', Enumerable.Repeat($"x{index}", (index % 9) + 1))))
            .ToList();

        for (var seed = 0; seed < 100; seed++)
        {
            var decoys = DecoyPicker.Pick(movie, pool, 3, TestMovies.French, new Random(seed));

            Assert.Equal(3, decoys.Distinct().Count());
            Assert.True(14 + decoys.Sum(decoy => decoy.Title.In("fr").Split(' ').Length) <= DecoyPicker.MaxWords);
        }
    }

    [Fact]
    public void Similarity_PrefersTheSamePeriodAndTheSameDirector()
    {
        var movie = TestMovies.Create("a", "Un", year: 1960, director: "Hitchcock");
        var close = TestMovies.Create("b", "Deux", year: 1963, director: "Hitchcock");
        var far = TestMovies.Create("c", "Trois", year: 2010);

        Assert.True(DecoyPicker.Similarity(movie, close) > DecoyPicker.Similarity(movie, far));
    }
}
