using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using MooltyZap.Converters;
using MooltyZap.Services;

namespace MooltyZap.Controls;

public sealed class FilmStrips : Viewbox
{
    public static readonly DependencyProperty PicturesProperty = DependencyProperty.Register(
        nameof(Pictures), typeof(IReadOnlyList<string>), typeof(FilmStrips), new PropertyMetadata(null, OnPicturesChanged));

    private const int StripCount = 7;
    private const int PicturesPerStrip = 8;
    private const double StageWidth = 1600;
    private const double StageHeight = 1000;
    private const double PictureWidth = 270;
    private const double PictureHeight = 152;
    private const double PictureGap = 14;
    private const double StripMargin = 20;
    private const double StripGap = 16;
    private const double Angle = -8;
    private const double Period = PicturesPerStrip * (PictureWidth + PictureGap);

    private static readonly DrawingBrush Holes = CreateHoles();

    private readonly StackPanel _strips = new()
    {
        RenderTransform = new RotateTransform(Angle),
        RenderTransformOrigin = new Point(0, 0.5),
    };

    public FilmStrips()
    {
        var stage = new Canvas { Width = StageWidth, Height = StageHeight };
        var height = StripCount * (PictureHeight + (2 * StripMargin) + StripGap);
        _strips.Height = height;
        Canvas.SetLeft(_strips, -160);
        Canvas.SetTop(_strips, ((StageHeight - height) / 2) + 110);
        stage.Children.Add(_strips);
        Child = stage;
        Stretch = Stretch.UniformToFill;
        IsHitTestVisible = false;
        IsVisibleChanged += (_, _) => Move();
    }

    public IReadOnlyList<string>? Pictures
    {
        get => (IReadOnlyList<string>?)GetValue(PicturesProperty);
        set => SetValue(PicturesProperty, value);
    }

    public Task Loading { get; private set; } = Task.CompletedTask;

    private static void OnPicturesChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e) =>
        ((FilmStrips)sender).Loading = ((FilmStrips)sender).ShowAsync((IReadOnlyList<string>?)e.NewValue ?? []);

    private async Task ShowAsync(IReadOnlyList<string> paths)
    {
        var converter = new PictureConverter();
        var pictures = await Task.Run(() => paths
            .Select(path => converter.Convert(path, typeof(ImageSource), PictureWidth.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture))
            .OfType<BitmapImage>()
            .ToList());

        _strips.Children.Clear();
        if (pictures.Count == 0)
        {
            return;
        }

        for (var strip = 0; strip < StripCount; strip++)
        {
            _strips.Children.Add(CreateStrip([.. Enumerable.Range(0, PicturesPerStrip).Select(index => pictures[((strip * 5) + index) % pictures.Count])]));
        }

        Move();
    }

    private void Move()
    {
        var isMoving = IsVisible && Motion.IsActive;
        for (var index = 0; index < _strips.Children.Count; index++)
        {
            var isReversed = index % 2 == 1;
            var shift = (TranslateTransform)((FrameworkElement)_strips.Children[index]).RenderTransform;
            shift.BeginAnimation(TranslateTransform.XProperty, isMoving
                ? new DoubleAnimation(isReversed ? -Period : 0, isReversed ? 0 : -Period, TimeSpan.FromSeconds(isReversed ? 120 : 90)) { RepeatBehavior = RepeatBehavior.Forever }
                : null);
        }
    }

    private static Border CreateStrip(IReadOnlyList<BitmapImage> pictures)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, StripMargin, 0, StripMargin) };
        foreach (var picture in pictures.Concat(pictures))
        {
            row.Children.Add(new Rectangle
            {
                Width = PictureWidth,
                Height = PictureHeight,
                RadiusX = 5,
                RadiusY = 5,
                Margin = new Thickness(0, 0, PictureGap, 0),
                Fill = new ImageBrush(picture) { Stretch = Stretch.UniformToFill },
            });
        }

        return new Border
        {
            Width = 2 * Period,
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 0, 0, StripGap),
            Background = Brushes.Black,
            RenderTransform = new TranslateTransform(),
            CacheMode = new BitmapCache(),
            Child = new Grid { Children = { CreateEdge(VerticalAlignment.Top), CreateEdge(VerticalAlignment.Bottom), row } },
        };
    }

    private static Rectangle CreateEdge(VerticalAlignment side) =>
        new() { Height = 9, VerticalAlignment = side, Margin = new Thickness(0, 5, 0, 5), Fill = Holes };

    private static DrawingBrush CreateHoles()
    {
        var brush = new DrawingBrush(new GeometryDrawing(new SolidColorBrush(Color.FromArgb(0x38, 255, 255, 255)), null, new RectangleGeometry(new Rect(10, 0, 13, 9), 2, 2)))
        {
            TileMode = TileMode.Tile,
            Viewport = new Rect(0, 0, 32, 9),
            ViewportUnits = BrushMappingMode.Absolute,
            Viewbox = new Rect(0, 0, 32, 9),
            ViewboxUnits = BrushMappingMode.Absolute,
        };
        brush.Freeze();
        return brush;
    }
}
