using MooltyZap.Core.Sounds;

namespace MooltyZap.Tests.Sounds;

public sealed class SoundConductorTests
{
    private readonly MutableTimeProvider _time = new(new DateTimeOffset(2026, 12, 28, 20, 0, 0, TimeSpan.Zero));

    [Fact]
    public void Words_ChangeNoteAndGetQuieterUntilAPause()
    {
        var conductor = new SoundConductor(_time);
        var cues = Enumerable.Range(0, 20).Select(_ => conductor.Next(SoundEffect.Word)).ToList();

        Assert.Equal(1, cues[0].Volume);
        Assert.NotEqual(cues[0].Variant, cues[1].Variant);
        Assert.True(cues[1].Volume < cues[0].Volume);
        Assert.Equal(0.4f, cues[^1].Volume);

        _time.Advance(TimeSpan.FromSeconds(30));
        Assert.Equal(1, conductor.Next(SoundEffect.Word).Volume);
    }

    [Theory]
    [InlineData(SoundEffect.Word, SoundEffect.Word, true)]
    [InlineData(SoundEffect.Word, SoundEffect.Found, false)]
    [InlineData(SoundEffect.Clock, SoundEffect.Word, false)]
    [InlineData(SoundEffect.Found, SoundEffect.Clock, true)]
    [InlineData(SoundEffect.Finish, SoundEffect.Streak, true)]
    public void Cues_SilenceOnlyWhatTheyReplace(SoundEffect effect, SoundEffect playing, bool isSilenced) =>
        Assert.Equal(isSilenced, new SoundCue(effect, 0, 1).Silences(playing));
}
