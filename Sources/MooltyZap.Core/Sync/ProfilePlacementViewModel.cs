using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using MooltyZap.Core.Localization;

namespace MooltyZap.Core.Sync;

public sealed partial class PlacementOption(string label, string? sharedProfileId) : ObservableObject
{
    public string Label { get; } = label;

    public string? SharedProfileId { get; } = sharedProfileId;

    [ObservableProperty]
    public partial bool IsSelected { get; set; }
}

public sealed partial class ProfilePlacementViewModel : ObservableObject
{
    public ProfilePlacementViewModel(LocalProfile profile, IReadOnlyList<SharedProfile> sharedProfiles, PropertyChangedEventHandler onChanged)
    {
        ArgumentNullException.ThrowIfNull(profile);

        ProfileId = profile.Id;
        Title = $"{profile.Name}  ·  {TextFormat.Movies(profile.MovieCount)}";
        Options =
        [
            .. sharedProfiles.Select(shared => new PlacementOption(
                TextFormat.Fill(Strings.Devices_AddToProfile, shared.Name, TextFormat.Movies(shared.MovieCount)), shared.Id)),
            new PlacementOption(Strings.Devices_KeepApart, null),
        ];
        foreach (var option in Options)
        {
            option.PropertyChanged += OnOptionChanged;
        }

        PropertyChanged += onChanged;
    }

    public string ProfileId { get; }

    public string Title { get; }

    public IReadOnlyList<PlacementOption> Options { get; }

    [ObservableProperty]
    public partial PlacementOption? Selected { get; set; }

    partial void OnSelectedChanged(PlacementOption? value)
    {
        foreach (var option in Options)
        {
            option.IsSelected = ReferenceEquals(option, value);
        }
    }

    private void OnOptionChanged(object? sender, PropertyChangedEventArgs change)
    {
        if (sender is PlacementOption { IsSelected: true } option)
        {
            Selected = option;
        }
    }
}
