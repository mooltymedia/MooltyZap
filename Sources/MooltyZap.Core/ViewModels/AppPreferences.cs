using CommunityToolkit.Mvvm.ComponentModel;
using MooltyZap.Core.Configuration;
using MooltyZap.Core.Localization;

namespace MooltyZap.Core.ViewModels;

public partial class AppPreferences : ObservableObject
{
    private readonly ISettingsStore _store;
    private readonly bool _isReady;

    public AppPreferences(ISettingsStore store)
    {
        ArgumentNullException.ThrowIfNull(store);

        _store = store;
        Language = TextFormat.Language;
        Sounds = store.Settings.Sounds;
        Animations = store.Settings.Animations;
        CheckForUpdates = store.Settings.CheckForUpdates;
        _isReady = true;
    }

    public IReadOnlyList<AppLanguage> Languages { get; } = AppLanguages.All;

    [ObservableProperty]
    public partial AppLanguage Language { get; set; }

    [ObservableProperty]
    public partial bool Sounds { get; set; }

    [ObservableProperty]
    public partial bool Animations { get; set; }

    [ObservableProperty]
    public partial bool CheckForUpdates { get; set; }

    partial void OnLanguageChanged(AppLanguage value)
    {
        if (!_isReady || value is null)
        {
            return;
        }

        _store.Settings.Language = value.Code;
        TextFormat.Use(value);
        _store.Save();
    }

    partial void OnSoundsChanged(bool value)
    {
        _store.Settings.Sounds = value;
        Save();
    }

    partial void OnAnimationsChanged(bool value)
    {
        _store.Settings.Animations = value;
        Save();
    }

    partial void OnCheckForUpdatesChanged(bool value)
    {
        _store.Settings.CheckForUpdates = value;
        Save();
    }

    private void Save()
    {
        if (_isReady)
        {
            _store.Save();
        }
    }
}
