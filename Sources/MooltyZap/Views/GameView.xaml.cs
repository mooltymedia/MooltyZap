using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using MooltyZap.Core.ViewModels;
using MooltyZap.Services;

namespace MooltyZap.Views;

public partial class GameView : UserControl
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private GameViewModel? _viewModel;

    public GameView()
    {
        InitializeComponent();
        _timer.Tick += OnTick;
        DataContextChanged += OnDataContextChanged;
        IsVisibleChanged += OnVisibleChanged;
        Unloaded += (_, _) => Detach();
    }

    public async Task HandleKeyAsync(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        if (_viewModel is not { } game)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.Enter when e.IsRepeat:
                e.Handled = true;
                break;
            case Key.Enter when game.Card is not null:
                e.Handled = true;
                game.Next();
                break;
            case Key.Enter when game.Summary is not null:
                e.Handled = true;
                await game.ReplayAsync();
                break;
            case Key.Enter when game.IsPlaying:
                e.Handled = true;
                await game.ConfirmAsync();
                break;
            case Key.Back when game.IsPlaying:
                e.Handled = true;
                game.Erase();
                break;
        }
    }

    public void HandleText(TextCompositionEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        if (_viewModel is { IsPlaying: true } game && !string.IsNullOrWhiteSpace(e.Text))
        {
            game.Type(e.Text);
        }
    }

    private static FrameworkElement? FindContainer(ItemsControl items, int wordIndex)
    {
        var word = items.Items.Cast<CloudWord>().FirstOrDefault(item => item.Index == wordIndex);
        return word is null ? null : items.ItemContainerGenerator.ContainerFromItem(word) as FrameworkElement;
    }

    private async void OnTick(object? sender, EventArgs e)
    {
        if (_viewModel is { IsPlaying: true } game)
        {
            await game.TickAsync();
        }
        else
        {
            _timer.Stop();
        }
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        Detach();
        if (e.NewValue is GameViewModel game)
        {
            _viewModel = game;
            game.MomentReached += OnMomentReached;
            game.PropertyChanged += OnGameChanged;
        }
    }

    private void Detach()
    {
        _timer.Stop();
        if (_viewModel is not null)
        {
            _viewModel.MomentReached -= OnMomentReached;
            _viewModel.PropertyChanged -= OnGameChanged;
            _viewModel = null;
        }
    }

    private void OnVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true)
        {
            Dispatcher.InvokeAsync(Focus, DispatcherPriority.Input);
        }
        else
        {
            _timer.Stop();
        }
    }

    private void OnGameChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(GameViewModel.IsUrgent))
        {
            var pulse = _viewModel is { IsUrgent: true } && Motion.IsActive ? CreatePulse() : null;
            ClockScale.BeginAnimation(ScaleTransform.ScaleXProperty, pulse);
            ClockScale.BeginAnimation(ScaleTransform.ScaleYProperty, pulse);
        }
    }

    private void OnMomentReached(object? sender, GameMomentEventArgs e)
    {
        switch (e.Moment)
        {
            case GameMoment.Started:
                StartRound();
                break;
            case GameMoment.Picked:
                FlyToAnswer(e.WordIndex);
                break;
            case GameMoment.Found:
                Strike();
                break;
            case GameMoment.Missed:
                Shake();
                break;
        }
    }

    private void StartRound()
    {
        _timer.Stop();
        _timer.Start();
        FlyLayer.Children.Clear();
        Focus();
        Motion.Enter(CloudItems, 18, 0.4);
    }

    private void FlyToAnswer(int wordIndex)
    {
        if (!Motion.IsActive || !IsVisible)
        {
            return;
        }

        UpdateLayout();
        if (FindContainer(CloudItems, wordIndex) is not { } source || FindContainer(AnswerItems, wordIndex) is not { } target)
        {
            return;
        }

        var start = source.TranslatePoint(default, FlyLayer);
        var end = target.TranslatePoint(default, FlyLayer);
        var duration = TimeSpan.FromMilliseconds(260);
        var shift = new TranslateTransform(start.X, start.Y);
        var turn = new RotateTransform();
        var flying = new Border
        {
            Width = target.ActualWidth,
            Height = target.ActualHeight,
            CornerRadius = new CornerRadius(13),
            Background = (Brush)FindResource("Steel"),
            RenderTransformOrigin = new Point(0.5, 0.5),
            RenderTransform = new TransformGroup { Children = { turn, shift } },
            Child = new TextBlock
            {
                Text = _viewModel?.Words[wordIndex].Text,
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Foreground = (Brush)FindResource("Ink"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            },
        };
        FlyLayer.Children.Add(flying);
        target.Opacity = 0;

        var across = new DoubleAnimation(end.X, duration) { EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } };
        across.Completed += (_, _) =>
        {
            FlyLayer.Children.Remove(flying);
            target.Opacity = 1;
        };
        var up = new DoubleAnimationUsingKeyFrames { Duration = duration };
        up.KeyFrames.Add(new EasingDoubleKeyFrame(((start.Y + end.Y) / 2) - 34, KeyTime.FromPercent(0.5), new SineEase { EasingMode = EasingMode.EaseOut }));
        up.KeyFrames.Add(new EasingDoubleKeyFrame(end.Y, KeyTime.FromPercent(1), new SineEase { EasingMode = EasingMode.EaseIn }));

        turn.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(-7, duration / 2) { AutoReverse = true });
        shift.BeginAnimation(TranslateTransform.YProperty, up);
        shift.BeginAnimation(TranslateTransform.XProperty, across);
    }

    private void Strike()
    {
        if (!Motion.IsActive)
        {
            return;
        }

        var flash = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromSeconds(0.8), FillBehavior = FillBehavior.Stop };
        flash.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromPercent(0.12)));
        flash.KeyFrames.Add(new LinearDoubleKeyFrame(0.45, KeyTime.FromPercent(0.24)));
        flash.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromPercent(0.36)));
        flash.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromPercent(1)));
        Flash.BeginAnimation(OpacityProperty, flash);

        var fall = TimeSpan.FromSeconds(0.4);
        var bounce = new BackEase { Amplitude = 0.6, EasingMode = EasingMode.EaseOut };
        BoltShift.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-260, 0, fall) { EasingFunction = bounce });
        BoltScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.6, 1, fall) { EasingFunction = bounce });
        BoltScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.6, 1, fall) { EasingFunction = bounce });
    }

    private void Shake()
    {
        if (!Motion.IsActive)
        {
            return;
        }

        var shift = new TranslateTransform();
        Scene.RenderTransform = shift;
        var shake = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromSeconds(0.45), FillBehavior = FillBehavior.Stop };
        foreach (var (position, offset) in new[] { (0.2, -13.0), (0.4, 13.0), (0.6, -13.0), (0.8, 13.0), (1.0, 0.0) })
        {
            shake.KeyFrames.Add(new LinearDoubleKeyFrame(offset, KeyTime.FromPercent(position)));
        }

        shift.BeginAnimation(TranslateTransform.XProperty, shake);
    }

    private static DoubleAnimationUsingKeyFrames CreatePulse()
    {
        var pulse = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromSeconds(1), RepeatBehavior = RepeatBehavior.Forever };
        pulse.KeyFrames.Add(new EasingDoubleKeyFrame(1.2, KeyTime.FromPercent(0.3), new SineEase()));
        pulse.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromPercent(1), new SineEase()));
        return pulse;
    }
}
