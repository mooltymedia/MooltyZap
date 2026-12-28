using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MooltyZap.Core.Configuration;
using MooltyZap.Core.Profiles;

namespace MooltyZap.Core.ViewModels;

public partial class PlayersViewModel(IProfileRepository repository, ISettingsStore store) : ObservableObject
{
    public event EventHandler? ActiveChanged;

    public ObservableCollection<ProfileItem> Items { get; } = [];

    [ObservableProperty]
    public partial Profile? Active { get; private set; }

    public async Task ReloadAsync(CancellationToken cancellationToken = default)
    {
        var profiles = await repository.GetAllAsync(cancellationToken);
        Active = profiles.FirstOrDefault(profile => profile.Id == store.Settings.ActiveProfileId) ?? (profiles.Count > 0 ? profiles[0] : null);

        if (!Items.Select(item => (item.Profile, item.IsActive)).SequenceEqual(profiles.Select(profile => (profile, profile.Id == Active?.Id))))
        {
            Items.Clear();
            foreach (var profile in profiles)
            {
                Items.Add(new ProfileItem(profile, profile.Id == Active?.Id));
            }
        }

        ActiveChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Follow(IReadOnlyDictionary<string, string> replacedProfileIds)
    {
        ArgumentNullException.ThrowIfNull(replacedProfileIds);

        if (replacedProfileIds.TryGetValue(store.Settings.ActiveProfileId, out var profileId))
        {
            store.Settings.ActiveProfileId = profileId;
            store.Save();
        }
    }

    [RelayCommand]
    public void Select(ProfileItem? item)
    {
        if (item is null)
        {
            return;
        }

        Active = item.Profile;
        foreach (var other in Items)
        {
            other.IsActive = ReferenceEquals(other, item);
        }

        store.Settings.ActiveProfileId = item.Profile.Id;
        store.Save();
        ActiveChanged?.Invoke(this, EventArgs.Empty);
    }
}
