using System.Collections.Concurrent;
using System.Diagnostics;
using MooltyZap.Core.Configuration;
using MooltyZap.Core.Sounds;
using NAudio.Wave;

namespace MooltyZap.Services;

public sealed class WaveSoundPlayer : ISoundPlayer, IDisposable
{
    private const int BufferMilliseconds = 40;
    private const int BufferCount = 3;

    private readonly ISettingsStore _store;
    private readonly SoundConductor _conductor;
    private readonly ConcurrentDictionary<(SoundEffect Effect, int Variant), Lazy<float[]>> _clips = new();
    private readonly ConcurrentDictionary<WaveOut, ClipSampleProvider> _playing = new();
    private int _stopVersion;
    private volatile bool _isDisposed;

    public WaveSoundPlayer(ISettingsStore store, TimeProvider timeProvider)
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
        if (!_store.Settings.Sounds || _isDisposed)
        {
            return;
        }

        var cue = _conductor.Next(effect);
        FadeOut(cue.Silences);
        var version = Volatile.Read(ref _stopVersion);
        _ = Task.Run(() => Start(cue, version));
    }

    public void StopAll()
    {
        Interlocked.Increment(ref _stopVersion);
        FadeOut(_ => true);
    }

    public void Dispose()
    {
        _isDisposed = true;
        foreach (var output in _playing.Keys)
        {
            if (_playing.TryRemove(output, out _))
            {
                output.Dispose();
            }
        }
    }

    private void Prepare() =>
        Parallel.ForEach(
            Partitioner.Create(SoundConductor.AllClips, EnumerablePartitionerOptions.NoBuffering),
            new ParallelOptions { MaxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount / 4, 1, 4) },
            clip => GetClip(clip.Effect, clip.Variant));

    private void FadeOut(Func<SoundEffect, bool> matches)
    {
        foreach (var clip in _playing.Values.Where(clip => matches(clip.Effect)))
        {
            clip.FadeOut();
        }
    }

    private float[] GetClip(SoundEffect effect, int variant) =>
        _clips.GetOrAdd((effect, variant), key => new Lazy<float[]>(() => SoundSynthesizer.Create(key.Effect, key.Variant))).Value;

    private void Start(SoundCue cue, int version)
    {
        WaveOut? output = null;
        try
        {
            var clip = new ClipSampleProvider(GetClip(cue.Effect, cue.Variant), cue);
            output = new WaveOut { BufferMilliseconds = BufferMilliseconds, NumberOfBuffers = BufferCount };
            output.Init(clip);
            output.PlaybackStopped += (sender, args) =>
            {
                if (sender is WaveOut stopped && _playing.TryRemove(stopped, out _))
                {
                    _ = Task.Run(stopped.Dispose);
                }
            };

            if (_isDisposed || version != Volatile.Read(ref _stopVersion))
            {
                output.Dispose();
                return;
            }

            _playing[output] = clip;
            output.Play();
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
            if (output is not null)
            {
                _playing.TryRemove(output, out _);
                output.Dispose();
            }
        }
    }

    private sealed class ClipSampleProvider(float[] samples, SoundCue cue) : ISampleProvider
    {
        private const int FadeSampleCount = SoundSynthesizer.SampleRate * SoundSynthesizer.ChannelCount / 5;

        private int _position;
        private int _fadeRemaining = FadeSampleCount;
        private volatile bool _isFading;

        public SoundEffect Effect => cue.Effect;

        public WaveFormat WaveFormat { get; } =
            WaveFormat.CreateIeeeFloatWaveFormat(SoundSynthesizer.SampleRate, SoundSynthesizer.ChannelCount);

        public void FadeOut() => _isFading = true;

        public int Read(Span<float> buffer)
        {
            var count = Math.Min(buffer.Length, samples.Length - _position);
            for (var index = 0; index < count; index++)
            {
                if (_isFading && --_fadeRemaining <= 0)
                {
                    _position = samples.Length;
                    return index;
                }

                buffer[index] = samples[_position++] * cue.Volume * (_fadeRemaining / (float)FadeSampleCount);
            }

            return count;
        }
    }
}
