using System.IO;
using System.Media;
using MooltyZap.Core.Configuration;
using MooltyZap.Core.Sounds;

namespace MooltyZap.Services;

public sealed class WaveSoundPlayer(ISettingsStore store) : ISoundPlayer, IDisposable
{
    private readonly Dictionary<SoundEffect, SoundPlayer> _players = [];

    public void Play(SoundEffect effect)
    {
        if (!store.Settings.Sounds)
        {
            return;
        }

        if (!_players.TryGetValue(effect, out var player))
        {
            player = new SoundPlayer(new MemoryStream(SoundSynthesizer.CreateWave(effect)));
            player.Load();
            _players[effect] = player;
        }

        player.Play();
    }

    public void Dispose()
    {
        foreach (var player in _players.Values)
        {
            player.Stop();
            player.Stream?.Dispose();
            player.Dispose();
        }

        _players.Clear();
    }
}
