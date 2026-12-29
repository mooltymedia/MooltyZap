using System.Diagnostics;
using MooltyZap.Mobile.Services;

namespace MooltyZap.Mobile.Controls;

public sealed class FilmStrips : ContentView
{
    public static readonly BindableProperty PicturesProperty = BindableProperty.Create(
        nameof(Pictures), typeof(IReadOnlyList<string>), typeof(FilmStrips), propertyChanged: OnPicturesChanged);

    private const int StripCount = 8;
    private const int PicturesPerStrip = 4;
    private const double StageWidth = 480;
    private const double StageHeight = 900;
    private const double PictureWidth = 200;
    private const double PictureHeight = 112;
    private const double PictureGap = 10;
    private const double StripHeight = 144;
    private const double StripGap = 10;
    private const double Angle = -8;
    private const double Period = PicturesPerStrip * (PictureWidth + PictureGap);
    private const double SlowSeconds = 75;
    private const double FastSeconds = 55;

    private static readonly TimeSpan FrameTime = TimeSpan.FromMilliseconds(33);

    private readonly List<View> _strips = [];
    private readonly AbsoluteLayout _stage = new() { SafeAreaEdges = SafeAreaEdges.None, WidthRequest = StageWidth, HeightRequest = StageHeight, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
    private readonly IDispatcherTimer _timer;
    private readonly Stopwatch _clock = new();
    private bool _isShown;

    public FilmStrips()
    {
        IsClippedToBounds = true;
        Content = _stage;
        _timer = Application.Current!.Dispatcher.CreateTimer();
        _timer.Interval = FrameTime;
        _timer.Tick += (_, _) => Place();
        SizeChanged += (_, _) => _stage.Scale = Math.Max(1, Math.Max(Width / StageWidth, Height / StageHeight));
        Motion.Changed += OnMotionChanged;
    }

    public IReadOnlyList<string>? Pictures
    {
        get => (IReadOnlyList<string>?)GetValue(PicturesProperty);
        set => SetValue(PicturesProperty, value);
    }

    public void Play()
    {
        _isShown = true;
        Update();
    }

    public void Pause()
    {
        _isShown = false;
        Update();
    }

    public void Detach()
    {
        Motion.Changed -= OnMotionChanged;
        Pause();
    }

    private void OnMotionChanged(object? sender, EventArgs e) => Update();

    private static async void OnPicturesChanged(BindableObject bindable, object oldValue, object newValue) =>
        await ((FilmStrips)bindable).ShowAsync((IReadOnlyList<string>?)newValue ?? []);

    private async Task ShowAsync(IReadOnlyList<string> paths)
    {
        var pictures = await Task.Run(() => paths.Select(PictureFiles.LoadSmall).OfType<Func<ImageSource>>().ToList());

        _strips.Clear();
        _stage.Children.Clear();
        if (pictures.Count == 0)
        {
            return;
        }

        var top = (StageHeight - (StripCount * (StripHeight + StripGap))) / 2;
        for (var index = 0; index < StripCount; index++)
        {
            var strip = CreateStrip(Enumerable.Range(0, PicturesPerStrip).Select(place => pictures[((index * 3) + place) % pictures.Count]).ToList());
            var holder = new AbsoluteLayout { SafeAreaEdges = SafeAreaEdges.None, Rotation = Angle, AnchorX = 0.5, AnchorY = 0.5 - ((index - ((StripCount - 1) / 2.0)) * (StripHeight + StripGap) / StripHeight) };
            AbsoluteLayout.SetLayoutBounds(strip, new Rect(0, 0, 2 * Period, StripHeight));
            holder.Children.Add(strip);
            AbsoluteLayout.SetLayoutBounds(holder, new Rect(-110, top + (index * (StripHeight + StripGap)), StageWidth + 220, StripHeight));
            _stage.Children.Add(holder);
            _strips.Add(strip);
        }

        Place();
        Update();
    }

    private void Update()
    {
        if (_isShown && Motion.IsEnabled && _strips.Count > 0)
        {
            _clock.Start();
            _timer.Start();
        }
        else
        {
            _clock.Stop();
            _timer.Stop();
        }
    }

    private void Place()
    {
        var seconds = _clock.Elapsed.TotalSeconds;
        for (var index = 0; index < _strips.Count; index++)
        {
            var isReversed = index % 2 == 1;
            var part = seconds / (isReversed ? SlowSeconds : FastSeconds) % 1;
            _strips[index].TranslationX = Period * (isReversed ? part - 1 : -part);
        }
    }

    private static Grid CreateStrip(IReadOnlyList<Func<ImageSource>> pictures)
    {
        var strip = new Grid { SafeAreaEdges = SafeAreaEdges.None, BackgroundColor = Colors.Black };
        strip.Add(CreateEdge(LayoutOptions.Start));
        strip.Add(CreateEdge(LayoutOptions.End));
        var row = new HorizontalStackLayout { SafeAreaEdges = SafeAreaEdges.None, Spacing = PictureGap, VerticalOptions = LayoutOptions.Center };
        foreach (var picture in pictures.Concat(pictures))
        {
            row.Add(new Image { Source = picture(), WidthRequest = PictureWidth, HeightRequest = PictureHeight, Aspect = Aspect.AspectFill });
        }

        strip.Add(row);
        return strip;
    }

    private static Microsoft.Maui.Controls.Shapes.Line CreateEdge(LayoutOptions side) => new()
    {
        X1 = 0,
        Y1 = 3.5,
        X2 = 2 * Period,
        Y2 = 3.5,
        HeightRequest = 7,
        Margin = new Thickness(0, 4),
        VerticalOptions = side,
        Stroke = Color.FromArgb("#40FFFFFF"),
        StrokeThickness = 7,
        StrokeDashArray = [1.5, 1.5],
    };
}
