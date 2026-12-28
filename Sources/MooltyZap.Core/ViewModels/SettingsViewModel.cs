using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace MooltyZap.Core.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    public SettingsViewModel(PlayersViewModel players, AppPreferences preferences, ProfileEditorViewModel editor)
    {
        ArgumentNullException.ThrowIfNull(editor);

        Players = players;
        Preferences = preferences;
        Editor = editor;
        Editor.Saved += OnProfileSaved;
    }

    public PlayersViewModel Players { get; }

    public AppPreferences Preferences { get; }

    public ProfileEditorViewModel Editor { get; }

    [ObservableProperty]
    public partial bool IsEditing { get; private set; }

    [RelayCommand]
    public void Add()
    {
        Editor.PrepareNew(Players.Items.Select(item => item.Color), RegionInfo.CurrentRegion);
        IsEditing = true;
    }

    [RelayCommand]
    public void Edit(ProfileItem? item)
    {
        if (item is not null)
        {
            Editor.PrepareEdit(item.Profile, canDelete: Players.Items.Count > 1);
            IsEditing = true;
        }
    }

    [RelayCommand]
    public void Close() => IsEditing = false;

    private async void OnProfileSaved(object? sender, EventArgs e)
    {
        await Players.ReloadAsync();
        IsEditing = false;
    }
}
