using MooltyZap.Core.Localization;
using MooltyZap.Core.ViewModels;
using MooltyZap.Mobile.Controls;
using MooltyZap.Mobile.Themes;

namespace MooltyZap.Mobile.Views;

public partial class SettingsView : ContentView
{
    private const int LanguageColumns = 2;

    private SettingsViewModel? _settings;

    public SettingsView()
    {
        InitializeComponent();
    }

    public void ShowDevices(Core.Sync.DeviceLinkViewModel devices) => DevicesPanel.BindingContext = devices;

    public void ShowBackup(Core.Cloud.CloudBackupViewModel backup) => BackupPanel.BindingContext = backup;

    public void Detach() => _settings = null;

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        if (BindingContext is SettingsViewModel settings && !ReferenceEquals(settings, _settings))
        {
            _settings = settings;
            ShowLanguages(settings.Preferences);
        }
    }

    private void ShowLanguages(AppPreferences preferences)
    {
        LanguageChips.Clear();
        LanguageChips.RowDefinitions.Clear();
        foreach (var (index, language) in preferences.Languages.Index())
        {
            if (index % LanguageColumns == 0)
            {
                LanguageChips.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            }

            LanguageChips.Add(CreateChip(language, language == preferences.Language), index % LanguageColumns, index / LanguageColumns);
        }
    }

    private Border CreateChip(AppLanguage language, bool isCurrent)
    {
        var name = new Label { Text = language.Name, FontSize = 15, FontAttributes = FontAttributes.Bold, VerticalOptions = LayoutOptions.Center };
        var content = new Grid
        {
            ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)],
            ColumnSpacing = 10,
            Children = { new FlagView(language.Code), name },
        };
        Grid.SetColumn(name, 1);
        var chip = new Border
        {
            StrokeThickness = 0,
            StrokeShape = Palette.Rounded(16),
            Padding = new Thickness(12, 0),
            HeightRequest = 48,
            Content = content,
        };

        if (isCurrent)
        {
            chip.BackgroundColor = Palette.Accent;
        }
        else
        {
            chip.SetDynamicResource(BackgroundColorProperty, Palette.Chip);
        }

        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) =>
        {
            if (_settings is not null)
            {
                _settings.Preferences.Language = language;
            }
        };
        chip.GestureRecognizers.Add(tap);
        return chip;
    }

    private void OnBackClicked(object? sender, EventArgs e)
    {
        if (this.FindMain() is { } main)
        {
            main.NavigateCommand.Execute(AppScreen.Home);
        }
    }

    private void OnAboutClicked(object? sender, EventArgs e) => this.FindMain()?.OpenAbout();

    private void OnProfileTapped(object? sender, TappedEventArgs e)
    {
        if (sender is BindableObject { BindingContext: ProfileItem item })
        {
            _settings?.Edit(item);
        }
    }
}
