namespace MooltyZap.Core.Sounds;

public interface ISoundPlayer
{
    void Play(SoundEffect effect);

    void StopAll();
}
