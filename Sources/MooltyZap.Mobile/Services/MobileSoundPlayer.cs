using System.Collections.Concurrent;
using System.Diagnostics;
using MooltyZap.Core.Configuration;
using MooltyZap.Core.Sounds;

namespace MooltyZap.Mobile.Services;

public sealed class MobileSoundPlayer(ISettingsStore store) : ISoundPlayer
{
    private readonly ConcurrentDictionary<SoundEffect, Lazy<byte[]>> _clips = new();

    public void Play(SoundEffect effect)
    {
        if (!store.Settings.Sounds)
        {
            return;
        }

        _ = Task.Run(() => PlayAsync(effect));
    }

    private async Task PlayAsync(SoundEffect effect)
    {
        try
        {
            var wave = _clips.GetOrAdd(effect, key => new Lazy<byte[]>(() => SoundSynthesizer.CreateWave(key))).Value;
            using var voice = new SoundVoice(wave);
            await voice.PlayAsync();
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
        }
    }
}
