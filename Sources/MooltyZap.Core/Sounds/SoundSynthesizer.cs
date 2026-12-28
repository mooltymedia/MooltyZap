namespace MooltyZap.Core.Sounds;

public static class SoundSynthesizer
{
    public const int SampleRate = 44100;
    public const int ChannelCount = 2;

    private const double Bright = 14000;

    private static readonly int[] WordNotes = [76, 79, 74, 72, 81];

    private static readonly int[] Roots = [38, 36];
    private static readonly (int[] Notes, int Melody) Sixth = ([-4, 8, 20, 24, 27], 32);
    private static readonly (int[] Notes, int Melody) Seventh = ([-2, 10, 17, 22, 26], 34);
    private static readonly (int[] Notes, int Melody) Triumph = ([0, 12, 19, 24, 28], 36);

    public static int GetVariantCount(SoundEffect effect) => effect switch
    {
        SoundEffect.Word => WordNotes.Length,
        SoundEffect.Finish => Roots.Length,
        _ => 1,
    };

    public static float[] Create(SoundEffect effect, int variant = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(variant);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(variant, GetVariantCount(effect));

        return effect switch
        {
            SoundEffect.Word => CreateWord(variant),
            SoundEffect.Found => CreateFound(),
            SoundEffect.Streak => CreateStreak(),
            SoundEffect.Mistake => CreateMistake(),
            SoundEffect.Clock => CreateClock(),
            SoundEffect.TimedOut => CreateTimedOut(),
            SoundEffect.Skip => CreateSkip(),
            SoundEffect.Next => CreateNext(),
            SoundEffect.Finish => CreateFinish(Roots[variant]),
            _ => throw new ArgumentOutOfRangeException(nameof(effect), effect, null),
        };
    }

    private static double Note(int number) => 440 * Math.Pow(2, (number - 69) / 12.0);

    private static float[] CreateWord(int variant)
    {
        var canvas = new SoundCanvas(340);
        canvas.Click(Note(WordNotes[variant]), 0);
        return canvas.Finish(0.2, 0, Bright);
    }

    private static float[] CreateSkip()
    {
        var canvas = new SoundCanvas(420);
        canvas.Click(330, 0);
        canvas.Click(262, 80);
        return canvas.Finish(0.22, 0, Bright);
    }

    private static float[] CreateNext()
    {
        var canvas = new SoundCanvas(420);
        canvas.Click(330, 0);
        canvas.Click(440, 80);
        return canvas.Finish(0.22, 0, Bright);
    }

    private static float[] CreateMistake()
    {
        var canvas = new SoundCanvas(700);
        canvas.Buzz(170, 0);
        canvas.Buzz(120, 130);
        return canvas.Finish(0.3, 0, Bright);
    }

    private static float[] CreateClock()
    {
        var canvas = new SoundCanvas(340);
        canvas.Click(Note(84), 0);
        return canvas.Finish(0.14, 0, Bright);
    }

    private static float[] CreateTimedOut()
    {
        var canvas = new SoundCanvas(1800);
        canvas.Piano(Note(62), 0, 0.35, 0.5);
        canvas.Piano(Note(57), 150, 0.35, 0.6);
        canvas.Piano(Note(50), 320, 0.45, 1);
        canvas.Timpani(Note(38), 320, 0.4);
        return canvas.Finish(0.22, 0.35, 1400);
    }

    private static float[] CreateFound()
    {
        var canvas = new SoundCanvas(1300);
        AddBells(canvas, [72, 76, 79, 84], 70);
        return canvas.Finish(0.38, 0.12, Bright);
    }

    private static float[] CreateStreak()
    {
        const int duration = 2800;
        const int arrival = 340;
        const int root = 36;
        var bells = new SoundCanvas(duration);
        AddBells(bells, [79, 84, 88, 91], 60);
        bells.Bell(Note(88), 270);
        bells.Bell(Note(91), arrival);

        var orchestra = new SoundCanvas(duration);
        orchestra.Piano(Note(root), arrival, 0.6, 1.8);
        orchestra.Ensemble(Instrument.Brass, [Note(root + 12), Note(root + 19), Note(root + 24), Note(root + 28)], arrival, 1400, 0.3, 70, 1000);
        orchestra.Ensemble(Instrument.Strings, [Note(root + 12), Note(root + 24), Note(root + 31), Note(root + 28)], arrival, 1600, 0.42, 110, 1100);
        orchestra.Timpani(Note(root), arrival, 0.5);

        var samples = orchestra.Finish(0.24, 0.4, 2400, true);
        foreach (var (index, sample) in bells.Finish(0.24, 0.15, Bright).Index())
        {
            samples[index] += sample;
        }

        return samples;
    }

    private static void AddBells(SoundCanvas canvas, int[] notes, int step)
    {
        foreach (var (index, note) in notes.Index())
        {
            canvas.Bell(Note(note), index * step);
        }
    }

    private static float[] CreateFinish(int root)
    {
        const int beat = 560;
        const int arrival = beat * 2;
        var canvas = new SoundCanvas(4800);
        AddChord(canvas, root, Sixth, 0, beat + 180, 0.6);
        AddChord(canvas, root, Seventh, beat, beat + 180, 0.7);
        canvas.TimpaniRoll(Note(root), beat, beat - 40, 0.22);
        canvas.Cymbal(beat, beat - 40, 0.05, true);
        AddChord(canvas, root, Triumph, arrival, 2300, 0.9);
        canvas.Boom(arrival, 0.3);
        canvas.Cymbal(arrival, 2200, 0.07, false);
        return canvas.Finish(0.38, 0.45, 2400, true);
    }

    private static void AddChord(SoundCanvas canvas, int root, (int[] Notes, int Melody) chord, int start, int duration, double power)
    {
        var release = duration * 55 / 100;
        double[] notes = [.. chord.Notes.Select(note => Note(root + note))];
        canvas.Piano(notes[0], start, 0.7 * power, 2);
        canvas.Piano(notes[1], start, 0.6 * power, 1.8);
        canvas.Ensemble(Instrument.Brass, notes, start, duration, 0.42 * power, 60, release);
        canvas.Ensemble(Instrument.Strings, notes[1..], start, duration, 0.36 * power, 80, release);
        canvas.Ensemble(Instrument.Strings, [Note(root + chord.Melody - 12), Note(root + chord.Melody)], start, duration, 0.34 * power, 70, release, players: 7);
        canvas.Ensemble(Instrument.Choir, notes[2..], start, duration, 0.3 * power, 110, release);
        canvas.Timpani(Note(root + (chord.Notes[0] < 0 ? chord.Notes[0] + 12 : chord.Notes[0])), start, 0.65 * power);
    }
}
