namespace MooltyZap.Core.Sounds;

public sealed record SoundCue(SoundEffect Effect, int Variant, float Volume)
{
    public bool Silences(SoundEffect playing) => Effect switch
    {
        SoundEffect.Word => playing == SoundEffect.Word,
        SoundEffect.Clock => false,
        _ => true,
    };
}
