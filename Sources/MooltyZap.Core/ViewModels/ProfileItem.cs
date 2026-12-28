using CommunityToolkit.Mvvm.ComponentModel;
using MooltyZap.Core.Localization;
using MooltyZap.Core.Profiles;

namespace MooltyZap.Core.ViewModels;

public partial class ProfileItem(Profile profile, bool isActive) : ObservableObject
{
    public Profile Profile { get; } = profile;

    public string Name => Profile.Name;

    public string Color => Profile.Color;

    public string Initial => Name.Length == 0 ? "?" : char.ToUpper(Name[0], TextFormat.Culture).ToString();

    public string Description => Profile.IsChild
        ? Strings.Profile_ChildLabel
        : TextFormat.Region(Profile.Region);

    [ObservableProperty]
    public partial bool IsActive { get; set; } = isActive;
}
