namespace MooltyZap.Core.Sounds;

public static class SoundSynthesizer
{
    public const int SampleRate = 44100;
    public const int ChannelCount = 2;

    private static readonly (int Low, int High)[] WordNotes =
    [
        (50, 66), (57, 69), (54, 62), (57, 66),
        (47, 66), (54, 62), (50, 59), (54, 66),
        (55, 67), (50, 62), (47, 59), (55, 62),
        (52, 64), (57, 61), (52, 69), (57, 64),
    ];

    private static readonly int[] Roots = [38, 36];
    private static readonly int[] ClockMotif = [0, 7, 8, 7];
    private static readonly int[] RiseNotes = [24, 28, 31, 36];

    private static readonly (int[] Notes, int Melody) Sixth = ([-4, 8, 20, 24, 27], 32);
    private static readonly (int[] Notes, int Melody) Seventh = ([-2, 10, 17, 22, 26], 34);
    private static readonly (int[] Notes, int Melody) Triumph = ([0, 12, 19, 24, 28], 36);

    public static int GetVariantCount(SoundEffect effect) => effect switch
    {
        SoundEffect.Word => WordNotes.Length,
        SoundEffect.Clock => ClockMotif.Length,
        SoundEffect.Found or SoundEffect.Streak or SoundEffect.Finish => Roots.Length,
        _ => 1,
    };

    public static float[] Create(SoundEffect effect, int variant = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(variant);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(variant, GetVariantCount(effect));

        return effect switch
        {
            SoundEffect.Word => CreateWord(variant),
            SoundEffect.Found => CreateFound(Roots[variant]),
            SoundEffect.Streak => CreateStreak(Roots[variant]),
            SoundEffect.Mistake => CreateMistake(),
            SoundEffect.Clock => CreateClock(variant),
            SoundEffect.TimedOut => CreateTimedOut(),
            SoundEffect.Skip => CreateSkip(),
            SoundEffect.Finish => CreateFinish(Roots[variant]),
            _ => throw new ArgumentOutOfRangeException(nameof(effect), effect, null),
        };
    }

    private static double Note(int number) => 440 * Math.Pow(2, (number - 69) / 12.0);

    private static float[] CreateWord(int variant)
    {
        var (low, high) = WordNotes[variant];
        var canvas = new SoundCanvas(1100);
        canvas.Piano(Note(low), 0, 0.22, 0.5);
        canvas.Piano(Note(high), 60, 0.26, 0.45);
        return canvas.Finish(0.13, 0.3, 850);
    }

    private static float[] CreateSkip()
    {
        var canvas = new SoundCanvas(480);
        canvas.Whoosh(0, 320, 900, 350, 0.6, -0.4, 0.4);
        return canvas.Finish(0.11, 0.25, 1400);
    }

    private static float[] CreateMistake()
    {
        var canvas = new SoundCanvas(900);
        canvas.Piano(Note(57), 0, 0.35, 0.4);
        canvas.Piano(Note(50), 110, 0.4, 0.5);
        return canvas.Finish(0.18, 0.3, 1400);
    }

    private static float[] CreateClock(int variant)
    {
        var canvas = new SoundCanvas(900);
        canvas.Heartbeat(0, 0.4);
        canvas.Piano(Note(62 + ClockMotif[variant]), 0, 0.2, 0.4);
        return canvas.Finish(0.14, 0.25, 1100);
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

    private static float[] CreateFound(int root)
    {
        const int arrival = 270;
        var canvas = new SoundCanvas(2200);
        AddRise(canvas, root, 65);
        canvas.Piano(Note(root + 12), arrival, 0.5, 1.2);
        canvas.Ensemble(Instrument.Strings, [Note(root + 12), Note(root + 24), Note(root + 31), Note(root + 28)], arrival, 1100, 0.34, 90, 800);
        return canvas.Finish(0.26, 0.4, 2200, true);
    }

    private static float[] CreateStreak(int root)
    {
        const int arrival = 300;
        var canvas = new SoundCanvas(3000);
        AddRise(canvas, root, 75);
        canvas.Piano(Note(root), arrival, 0.6, 1.8);
        canvas.Ensemble(Instrument.Brass, [Note(root + 12), Note(root + 19), Note(root + 24), Note(root + 28)], arrival, 1500, 0.34, 70, 1000);
        canvas.Ensemble(Instrument.Strings, [Note(root + 12), Note(root + 24), Note(root + 31), Note(root + 28)], arrival, 1700, 0.42, 110, 1100);
        canvas.Ensemble(Instrument.Choir, [Note(root + 24), Note(root + 28), Note(root + 31)], arrival, 1700, 0.24, 140, 1100);
        canvas.Timpani(Note(root), arrival, 0.5);
        canvas.Cymbal(arrival, 1800, 0.06, false);
        return canvas.Finish(0.34, 0.45, 2400, true);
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

    private static void AddRise(SoundCanvas canvas, int root, int step)
    {
        foreach (var (index, note) in RiseNotes.Index())
        {
            canvas.Piano(Note(root + note), index * step, 0.35 + (0.08 * index), 1.2);
        }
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
