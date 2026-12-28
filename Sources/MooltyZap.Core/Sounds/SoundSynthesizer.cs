namespace MooltyZap.Core.Sounds;

public static class SoundSynthesizer
{
    public const int SampleRate = 44100;

    private const double Peak = 0.4;
    private const double C5 = 523.25;
    private const double E5 = 659.25;
    private const double G5 = 783.99;
    private const double C6 = 1046.50;
    private const double E6 = 1318.51;
    private const double G6 = 1567.98;

    private enum Timbre
    {
        Bell,
        Buzz,
        Click,
    }

    public static byte[] CreateWave(SoundEffect effect) => ToWave(CreateSamples(effect));

    public static double[] CreateSamples(SoundEffect effect)
    {
        var (notes, tail, loudness) = effect switch
        {
            SoundEffect.Word => (Notes(Timbre.Click, (E5, 0)), 0.12, 0.5),
            SoundEffect.Found => (Notes(Timbre.Bell, (C5, 0), (E5, 0.07), (G5, 0.14), (C6, 0.21)), 0.8, 1),
            SoundEffect.Streak => (Notes(Timbre.Bell, (G5, 0), (C6, 0.06), (E6, 0.12), (G6, 0.18), (E6, 0.27), (G6, 0.34)), 0.9, 1),
            SoundEffect.Mistake => (Notes(Timbre.Buzz, (170, 0), (120, 0.13)), 0.35, 0.8),
            SoundEffect.Clock => (Notes(Timbre.Click, (C6, 0)), 0.08, 0.35),
            SoundEffect.Skip => (Notes(Timbre.Click, (330, 0), (262, 0.08)), 0.2, 0.6),
            SoundEffect.Finish => (Notes(Timbre.Bell, (C5, 0), (E5, 0.12), (G5, 0.24), (C6, 0.4), (E6, 0.4), (G6, 0.4)), 1.2, 1),
            _ => throw new ArgumentOutOfRangeException(nameof(effect), effect, null),
        };

        var samples = new double[(int)((notes.Max(note => note.Start) + tail) * SampleRate)];
        foreach (var note in notes)
        {
            Add(samples, note);
        }

        Normalize(samples, Peak * loudness);
        return samples;
    }

    private static Note[] Notes(Timbre timbre, params (double Frequency, double Start)[] notes) =>
        [.. notes.Select(note => new Note(note.Frequency, note.Start, timbre))];

    private static void Add(double[] samples, Note note)
    {
        var first = (int)(note.Start * SampleRate);
        for (var index = first; index < samples.Length; index++)
        {
            var time = (double)(index - first) / SampleRate;
            samples[index] += Math.Min(1, time / 0.003) * Wave(note, time);
        }
    }

    private static double Wave(Note note, double time)
    {
        var phase = 2 * Math.PI * note.Frequency * time;
        return note.Timbre switch
        {
            Timbre.Buzz => (Math.Sin(phase) + (Math.Sin(3 * phase) / 3) + (Math.Sin(5 * phase) / 5)) * Math.Exp(-time * 11),
            Timbre.Click => Math.Sin(phase) * Math.Exp(-time * 42),
            _ => (Math.Sin(phase) * Math.Exp(-time * 6)) + (Math.Sin(4 * phase) * Math.Exp(-time * 20) * 0.3),
        };
    }

    private static void Normalize(double[] samples, double peak)
    {
        var loudest = samples.Max(Math.Abs);
        var fadeStart = samples.Length - (SampleRate / 50);
        for (var index = 0; index < samples.Length; index++)
        {
            var fade = index < fadeStart ? 1 : (double)(samples.Length - 1 - index) / (samples.Length - fadeStart);
            samples[index] = samples[index] / loudest * peak * fade;
        }
    }

    private static byte[] ToWave(double[] samples)
    {
        const int bytesPerSample = 2;
        var dataLength = samples.Length * bytesPerSample;

        using var stream = new MemoryStream(44 + dataLength);
        using var writer = new BinaryWriter(stream);

        writer.Write("RIFF"u8);
        writer.Write(36 + dataLength);
        writer.Write("WAVE"u8);
        writer.Write("fmt "u8);
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(SampleRate);
        writer.Write(SampleRate * bytesPerSample);
        writer.Write((short)bytesPerSample);
        writer.Write((short)16);
        writer.Write("data"u8);
        writer.Write(dataLength);

        foreach (var sample in samples)
        {
            writer.Write((short)Math.Round(Math.Clamp(sample, -1, 1) * short.MaxValue));
        }

        writer.Flush();
        return stream.ToArray();
    }

    private readonly record struct Note(double Frequency, double Start, Timbre Timbre);
}
