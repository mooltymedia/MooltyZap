using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MooltyZap.Core.Catalog;
using MooltyZap.Core.Localization;
using MooltyZap.Core.Profiles;

namespace MooltyZap.Core.ViewModels;

public sealed record RegionChoice(string Code, string Name);

public partial class ProfileEditorViewModel(IProfileRepository repository) : ObservableObject
{
    private string? _profileId;

    public event EventHandler? Saved;

    public int MaxNameLength { get; } = ProfileRepository.MaxNameLength;

    public IReadOnlyList<string> Colors { get; } = ProfileColors.All;

    [ObservableProperty]
    public partial IReadOnlyList<RegionChoice> Regions { get; private set; } = [];

    [ObservableProperty]
    public partial string Title { get; private set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial string Name { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Color { get; set; } = ProfileColors.All[0];

    [ObservableProperty]
    public partial RegionChoice? Region { get; set; }

    [ObservableProperty]
    public partial bool IsChild { get; set; }

    [ObservableProperty]
    public partial bool CanDelete { get; private set; }

    [ObservableProperty]
    public partial bool IsConfirmingDelete { get; private set; }

    private bool CanSave => !string.IsNullOrWhiteSpace(Name);

    public void PrepareNew(IEnumerable<string> usedColors, RegionInfo? country)
    {
        ArgumentNullException.ThrowIfNull(usedColors);

        _profileId = null;
        Title = Strings.Profile_New;
        Name = string.Empty;
        Color = ProfileColors.FirstFree(usedColors);
        IsChild = false;
        LoadRegions(MovieRegions.FromCountry(country?.TwoLetterISORegionName));
        CanDelete = false;
        IsConfirmingDelete = false;
    }

    public void PrepareEdit(Profile profile, bool canDelete)
    {
        ArgumentNullException.ThrowIfNull(profile);

        _profileId = profile.Id;
        Title = Strings.Profile_Edit;
        Name = profile.Name;
        Color = profile.Color;
        IsChild = profile.IsChild;
        LoadRegions(profile.Region);
        CanDelete = canDelete;
        IsConfirmingDelete = false;
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        var draft = new ProfileDraft(Name, Color, IsChild, Region?.Code ?? MovieRegions.World);
        if (_profileId is null)
        {
            await repository.AddAsync(draft);
        }
        else
        {
            await repository.UpdateAsync(_profileId, draft);
        }

        Saved?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void PickColor(string color) => Color = color;

    [RelayCommand]
    private void AskDelete() => IsConfirmingDelete = true;

    [RelayCommand]
    private void KeepProfile() => IsConfirmingDelete = false;

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (_profileId is null || !CanDelete || !IsConfirmingDelete)
        {
            return;
        }

        await repository.RemoveAsync(_profileId);
        Saved?.Invoke(this, EventArgs.Empty);
    }

    private void LoadRegions(string code)
    {
        Regions = [.. MovieRegions.Choices.Select(region => new RegionChoice(region, TextFormat.Region(region)))];
        Region = Regions.First(region => region.Code == code);
    }
}
