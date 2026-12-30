using System.ComponentModel;
using MooltyZap.Core.ViewModels;
using MooltyZap.Mobile.Controls;

namespace MooltyZap.Mobile.Views;

public partial class GameView : ContentView
{
    private const double WideScreen = 9.0 / 16;
    private const double TallestScene = 0.34;
    private const double TallestSceneOnSmallScreen = 0.26;
    private const double SmallestScene = 0.17;
    private const double SmallScreenHeight = 760;
    private const double AnswerHeight = 114;
    private const double SmallAnswerHeight = 64;

    private const double TallestSummary = 0.42;

    private IDispatcherTimer? _timer;
    private GameViewModel? _game;

    public GameView()
    {
        InitializeComponent();
        Root.SizeChanged += OnSizeChanged;
        Cloud.SizeChanged += OnCloudChanged;
        CloudScroll.SizeChanged += OnCloudChanged;
    }

    public void Pause() => _timer?.Stop();

    public async void Resume()
    {
        if (_game is { IsPlaying: true } game)
        {
            _timer?.Start();
            await game.TickAsync();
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
            Resources["WordFontSize"] = isSmall ? 16.0 : 18.0;
            Resources["WordHeight"] = isSmall ? 40.0 : 46.0;
            Resources["WordPadding"] = new Thickness(isSmall ? 11 : 14, 0);
            Table.RowSpacing = isSmall ? 8 : 12;
            AnswerBox.MinimumHeightRequest = isSmall ? SmallAnswerHeight : AnswerHeight;
            PictureFrame.HeightRequest = FindLargestScene(isSmall);
            Dispatcher.Dispatch(ShareHeight);
            SummaryScroll.MaximumHeightRequest = Root.Height * TallestSummary;
            CardFrame.HeightRequest = (Root.Width - 36) * WideScreen;
        }
    }

    private double FindLargestScene(bool isSmall) =>
        Math.Min((Root.Width - 28) * WideScreen, Root.Height * (isSmall ? TallestSceneOnSmallScreen : TallestScene));

    private void OnCloudChanged(object? sender, EventArgs e) => Dispatcher.Dispatch(ShareHeight);

    private void ShareHeight()
    {
        if (Root.Height <= 0 || CloudScroll.Height <= 0)
        {
            return;
        }

        var isSmall = Root.Height < SmallScreenHeight;
        var largestScene = FindLargestScene(isSmall);
        var smallestScene = Math.Min(largestScene, Root.Height * SmallestScene);
        var largestAnswer = isSmall ? SmallAnswerHeight : AnswerHeight;
        var filledAnswer = AnswerBox.Height > AnswerBox.MinimumHeightRequest + 1 ? AnswerBox.Height : SmallAnswerHeight;

        var room = PictureFrame.Height + AnswerBox.Height + CloudScroll.Height - Cloud.DesiredSize.Height;
        var answer = Math.Clamp(room - largestScene, SmallAnswerHeight, largestAnswer);
        AnswerBox.MinimumHeightRequest = answer;
        PictureFrame.HeightRequest = Math.Clamp(room - Math.Max(answer, filledAnswer), smallestScene, largestScene);
    }

    private void OnGameChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(GameViewModel.Picture):
                Dispatcher.Dispatch(ShareHeight);
                break;
            case nameof(GameViewModel.Card) when _game?.Card is not null:
                _ = PopInAsync(CardPopup);
                break;
        }
    }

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
