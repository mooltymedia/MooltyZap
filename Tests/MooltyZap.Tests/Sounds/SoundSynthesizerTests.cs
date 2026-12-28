using System.Text;
using MooltyZap.Core.Sounds;

namespace MooltyZap.Tests.Sounds;

public sealed class SoundSynthesizerTests
{
    public static TheoryData<SoundEffect> Effects => [.. Enum.GetValues<SoundEffect>()];

    [Theory]
    [MemberData(nameof(Effects))]
    public void CreateWave_WritesAMono16BitWaveFile(SoundEffect effect)
    {
        var wave = SoundSynthesizer.CreateWave(effect);

        Assert.Equal("RIFF", Encoding.ASCII.GetString(wave, 0, 4));
        Assert.Equal(wave.Length - 8, BitConverter.ToInt32(wave, 4));
        Assert.Equal(1, BitConverter.ToInt16(wave, 22));
        Assert.Equal(SoundSynthesizer.SampleRate, BitConverter.ToInt32(wave, 24));
        Assert.Equal(wave.Length - 44, BitConverter.ToInt32(wave, 40));
    }

    [Theory]
    [MemberData(nameof(Effects))]
    public void CreateSamples_IsAudibleShortAndNeverSaturated(SoundEffect effect)
    {
        var samples = SoundSynthesizer.CreateSamples(effect);

        Assert.InRange(samples.Max(Math.Abs), 0.1, 0.5);
        Assert.InRange((double)samples.Length / SoundSynthesizer.SampleRate, 0.05, 2);
        Assert.InRange(Math.Abs(samples[^1]), 0, 0.01);
    }
}
