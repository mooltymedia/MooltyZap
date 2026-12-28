using System.ComponentModel;
using MooltyZap.Core.Localization;
using MooltyZap.Core.ViewModels;
using MooltyZap.Mobile.Controls;

namespace MooltyZap.Mobile.Views;

public partial class GameView : ContentView
{
    private const double WideScreen = 9.0 / 16;
    private const double TallestScene = 0.34;
    private const double TallestSceneOnSmallScreen = 0.26;
    private const double SmallScreenHeight = 720;

    private const double TallestSummary = 0.42;

    private IDispatcherTimer? _timer;
    private GameViewModel? _game;

    public GameView()
    {
        InitializeComponent();
        Root.SizeChanged += OnSizeChanged;
    }

    public void Pause() => _timer?.Stop();

    public void Resume()
    {
        if (_game is { IsPlaying: true })
        {
            _timer?.Start();
        }
    }

    public void Detach()
    {
        _timer?.Stop();
        if (_game is not null)
        {
            _game.MomentReached -= OnMomentReached;
            _game.PropertyChanged -= OnGameChanged;
            _game = null;
        }
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        if (BindingContext is not GameViewModel game || ReferenceEquals(game, _game))
        {
            return;
        }

        Detach();
        _game = game;
        game.MomentReached += OnMomentReached;
        game.PropertyChanged += OnGameChanged;
    }

    private static async Task PopInAsync(VisualElement popup)
    {
        if (!Motion.IsEnabled)
        {
            return;
        }

        popup.Scale = 0.9;
        popup.Opacity = 0;
        await Task.WhenAll(popup.ScaleToAsync(1, 260, Easing.SpringOut), popup.FadeToAsync(1, 140));
    }

    private void OnSizeChanged(object? sender, EventArgs e)
    {
        if (Root.Width > 0 && Root.Height > 0)
        {
            var isSmall = Root.Height < SmallScreenHeight;
            PictureFrame.HeightRequest = Math.Min((Root.Width - 28) * WideScreen, Root.Height * (isSmall ? TallestSceneOnSmallScreen : TallestScene));
            AnswerBox.MinimumHeightRequest = isSmall ? 64 : 114;
            Table.RowSpacing = isSmall ? 8 : 12;
            SummaryScroll.MaximumHeightRequest = Root.Height * TallestSummary;
            CardFrame.HeightRequest = (Root.Width - 36) * WideScreen;
        }
    }

    private void OnGameChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(GameViewModel.PenaltyLabel):
                ShowSkip();
                break;
            case nameof(GameViewModel.GainLabel):
                SubmitButton.Text = $"{Strings.Game_Submit}  {_game?.GainLabel}";
                break;
            case nameof(GameViewModel.Card) when _game?.Card is not null:
                _ = PopInAsync(CardPopup);
                break;
        }
    }

    private void ShowSkip() => SkipButton.Text = $"{Strings.Game_Skip}  {_game?.PenaltyLabel}".TrimEnd();

    private async void OnTick(object? sender, EventArgs e)
    {
        if (_game is not { IsPlaying: true } game)
        {
            _timer?.Stop();
            return;
        }

        await game.TickAsync();
        if (game.IsUrgent && Motion.IsEnabled)
        {
            await Clock.ScaleToAsync(1.18, 160, Easing.SinOut);
            await Clock.ScaleToAsync(1, 320, Easing.SinInOut);
        }
    }

    private void OnMomentReached(object? sender, GameMomentEventArgs e)
    {
        switch (e.Moment)
        {
            case GameMoment.Started:
                StartRound();
                break;
            case GameMoment.Found:
                _ = StrikeAsync();
                break;
            case GameMoment.Missed:
                _ = ShakeAsync();
                break;
        }
    }

    private void StartRound()
    {
        if (_timer is null)
        {
            _timer = Dispatcher.CreateTimer();
            _timer.Interval = TimeSpan.FromSeconds(1);
            _timer.Tick += OnTick;
        }

        _timer.Stop();
        _timer.Start();
        ShowSkip();
        if (Motion.IsEnabled)
        {
            Cloud.TranslationY = 18;
            Cloud.Opacity = 0;
            _ = Cloud.TranslateToAsync(0, 0, 360, Easing.CubicOut);
            _ = Cloud.FadeToAsync(1, 300);
        }
        else
        {
            Cloud.TranslationY = 0;
            Cloud.Opacity = 1;
        }
    }

    private async Task StrikeAsync()
    {
        if (!Motion.IsEnabled)
        {
            return;
        }

        Bolt.TranslationY = -260;
        Bolt.Scale = 0.6;
        _ = Bolt.TranslateToAsync(0, 0, 360, Easing.SpringOut);
        _ = Bolt.ScaleToAsync(1, 360, Easing.SpringOut);
        await Flash.FadeToAsync(1, 100);
        await Flash.FadeToAsync(0.45, 100);
        await Flash.FadeToAsync(1, 100);
        await Flash.FadeToAsync(0, 480);
    }

    private async Task ShakeAsync()
    {
        if (!Motion.IsEnabled)
        {
            return;
        }

        foreach (var offset in new[] { -12, 12, -12, 12, 0 })
        {
            await Scene.TranslateToAsync(offset, 0, 80);
        }
    }

    private void OnWordClicked(object? sender, EventArgs e)
    {
        if (sender is BindableObject { BindingContext: CloudWord word } && _game is { IsPlaying: true } game)
        {
            game.Toggle(game.Words.FirstOrDefault(item => item.Index == word.Index));
        }
    }

    private void OnQuitClicked(object? sender, EventArgs e) => this.FindMain()?.NavigateCommand.Execute(AppScreen.Home);
}
