using System.Text;
using MooltyZap.Core.Sounds;

namespace MooltyZap.Tests.Sounds;

public sealed class SoundSynthesizerTests
{
    public static TheoryData<SoundEffect, int> Clips
    {
        get
        {
            var data = new TheoryData<SoundEffect, int>();
            foreach (var (effect, variant) in SoundConductor.AllClips)
            {
                data.Add(effect, variant);
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Clips))]
    public void Create_IsAudibleNeverSaturatedAndEndsInSilence(SoundEffect effect, int variant)
    {
        var samples = SoundSynthesizer.Create(effect, variant);

        Assert.Equal(0, samples.Length % SoundSynthesizer.ChannelCount);
        Assert.True(samples.All(float.IsFinite));
        Assert.InRange(samples.Max(Math.Abs), 0.1f, 0.5f);
        Assert.InRange(Math.Abs(samples[^1]), 0f, 0.001f);
        Assert.InRange(samples.Length / (double)(SoundSynthesizer.SampleRate * SoundSynthesizer.ChannelCount), 0.3, 5);
    }

    [Fact]
    public void Create_GivesEachWordItsOwnSound()
    {
        var clips = Enumerable.Range(0, SoundSynthesizer.GetVariantCount(SoundEffect.Word))
            .Select(variant => SoundSynthesizer.Create(SoundEffect.Word, variant))
            .ToList();

        Assert.True(clips.Count > 1);
        Assert.All(clips.Skip(1), clip => Assert.False(clip.AsSpan().SequenceEqual(clips[0])));
    }

    [Fact]
    public void WaveFile_WritesAStereo16BitFileWithoutOverflow()
    {
        var wave = WaveFile.Create([0.25f, -0.25f, 0.9f, -0.9f], 2);

        Assert.Equal("RIFF", Encoding.ASCII.GetString(wave, 0, 4));
        Assert.Equal(wave.Length - 8, BitConverter.ToInt32(wave, 4));
        Assert.Equal(2, BitConverter.ToInt16(wave, 22));
        Assert.Equal(SoundSynthesizer.SampleRate, BitConverter.ToInt32(wave, 24));
        Assert.Equal(8, BitConverter.ToInt32(wave, 40));
        Assert.Equal([16383, -16383, 32767, -32767], Enumerable.Range(0, 4).Select(index => (int)BitConverter.ToInt16(wave, WaveFile.HeaderSize + (index * 2))));
    }
}
