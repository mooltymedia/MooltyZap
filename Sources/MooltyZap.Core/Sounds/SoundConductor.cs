namespace MooltyZap.Core.Sounds;

public sealed class SoundConductor(TimeProvider timeProvider)
{
    private const double QuietestWord = 0.4;
    private const double WordFading = 0.9;

    private static readonly TimeSpan WordPause = TimeSpan.FromSeconds(20);

    private int _wordCount;
    private int _wordStreak;
    private long? _lastWordAt;
    private int _clockCount;

    public static IEnumerable<(SoundEffect Effect, int Variant)> AllClips =>
        Enum.GetValues<SoundEffect>()
            .SelectMany(effect => Enumerable.Range(0, SoundSynthesizer.GetVariantCount(effect)).Select(variant => (effect, variant)));

    public SoundCue Next(SoundEffect effect)
    {
        var count = SoundSynthesizer.GetVariantCount(effect);
        return effect switch
        {
            SoundEffect.Word => new SoundCue(effect, _wordCount++ % count, NextWordVolume()),
            SoundEffect.Clock => new SoundCue(effect, _clockCount++ % count, 1),
            _ => new SoundCue(effect, Random.Shared.Next(count), 1),
        };
    }

    private float NextWordVolume()
    {
        var isChained = _lastWordAt is { } last && timeProvider.GetElapsedTime(last) < WordPause;
        _wordStreak = isChained ? _wordStreak + 1 : 0;
        _lastWordAt = timeProvider.GetTimestamp();
        return (float)Math.Max(QuietestWord, Math.Pow(WordFading, _wordStreak));
    }
}
