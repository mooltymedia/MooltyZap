using System.Buffers.Binary;

namespace MooltyZap.Core.Sounds;

public static class WaveFile
{
    public const int HeaderSize = 44;

    public static byte[] Create(float[] samples, float gain = 1)
    {
        ArgumentNullException.ThrowIfNull(samples);

        const int frameSize = SoundSynthesizer.ChannelCount * sizeof(short);
        var dataSize = samples.Length * sizeof(short);
        var wave = new byte[HeaderSize + dataSize];
        var span = wave.AsSpan();
        "RIFF"u8.CopyTo(span);
        BinaryPrimitives.WriteInt32LittleEndian(span[4..], wave.Length - 8);
        "WAVEfmt "u8.CopyTo(span[8..]);
        BinaryPrimitives.WriteInt32LittleEndian(span[16..], 16);
        BinaryPrimitives.WriteInt16LittleEndian(span[20..], 1);
        BinaryPrimitives.WriteInt16LittleEndian(span[22..], SoundSynthesizer.ChannelCount);
        BinaryPrimitives.WriteInt32LittleEndian(span[24..], SoundSynthesizer.SampleRate);
        BinaryPrimitives.WriteInt32LittleEndian(span[28..], SoundSynthesizer.SampleRate * frameSize);
        BinaryPrimitives.WriteInt16LittleEndian(span[32..], frameSize);
        BinaryPrimitives.WriteInt16LittleEndian(span[34..], 8 * sizeof(short));
        "data"u8.CopyTo(span[36..]);
        BinaryPrimitives.WriteInt32LittleEndian(span[40..], dataSize);
        for (var index = 0; index < samples.Length; index++)
        {
            BinaryPrimitives.WriteInt16LittleEndian(
                span[(HeaderSize + (index * sizeof(short)))..],
                (short)(Math.Clamp(samples[index] * gain, -1, 1) * short.MaxValue));
        }

        return wave;
    }
}
