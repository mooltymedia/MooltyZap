using System.Collections.Concurrent;
using System.Diagnostics;
using MooltyZap.Core.Configuration;
using MooltyZap.Core.Sounds;

namespace MooltyZap.Mobile.Services;

public sealed class MobileSoundPlayer : ISoundPlayer
{
#if WINDOWS
    private const float Gain = 1;
#else
    private const float Gain = 2;
#endif

    private readonly ISettingsStore _store;
    private readonly SoundConductor _conductor;
    private readonly ConcurrentDictionary<(SoundEffect Effect, int Variant), Lazy<byte[]>> _clips = new();
    private readonly ConcurrentDictionary<SoundVoice, SoundEffect> _playing = new();
    private int _stopVersion;

    public MobileSoundPlayer(ISettingsStore store, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(store);

        _store = store;
        _conductor = new SoundConductor(timeProvider);
        if (store.Settings.Sounds)
        {
            _ = Task.Run(Prepare);
        }
    }

    public void Play(SoundEffect effect)
    {
        if (!_store.Settings.Sounds)
        {
            return;
        }

        var cue = _conductor.Next(effect);
        FadeOut(cue.Silences);
        var version = Volatile.Read(ref _stopVersion);
        _ = Task.Run(() => StartAsync(cue, version));
    }

    public void StopAll()
    {
        Interlocked.Increment(ref _stopVersion);
        FadeOut(_ => true);
    }

    private void Prepare()
    {
        foreach (var (effect, variant) in SoundConductor.AllClips)
        {
            GetClip(effect, variant);
        }
    }

    private void FadeOut(Func<SoundEffect, bool> matches)
    {
        foreach (var (voice, effect) in _playing)
        {
            if (matches(effect))
            {
                voice.FadeOut();
            }
        }
    }

    private byte[] GetClip(SoundEffect effect, int variant) =>
        _clips.GetOrAdd((effect, variant), key => new Lazy<byte[]>(() => WaveFile.Create(SoundSynthesizer.Create(key.Effect, key.Variant), Gain))).Value;

    private async Task StartAsync(SoundCue cue, int version)
    {
        try
        {
            var wave = GetClip(cue.Effect, cue.Variant);
            using var voice = new SoundVoice(wave, cue.Volume);
            _playing[voice] = cue.Effect;
            try
            {
                if (version == Volatile.Read(ref _stopVersion))
                {
                    await voice.PlayAsync();
                }
            }
            finally
            {
                _playing.TryRemove(voice, out _);
            }
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
        }
    }
}
