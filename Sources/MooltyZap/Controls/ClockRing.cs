using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using MooltyZap.Services;

namespace MooltyZap.Controls;

public sealed class ClockRing : FrameworkElement
{
    public static readonly DependencyProperty FractionProperty = DependencyProperty.Register(
        nameof(Fraction), typeof(double), typeof(ClockRing), new PropertyMetadata(1.0, OnFractionChanged));

    public static readonly DependencyProperty StrokeProperty = DependencyProperty.Register(
        nameof(Stroke), typeof(Brush), typeof(ClockRing), new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.AffectsRender));

    private static readonly DependencyProperty ShownProperty = DependencyProperty.Register(
        "Shown", typeof(double), typeof(ClockRing), new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsRender));

    private static readonly Brush TrackBrush = CreateTrackBrush();

    public double Fraction
    {
        get => (double)GetValue(FractionProperty);
        set => SetValue(FractionProperty, value);
    }

    public Brush Stroke
    {
        get => (Brush)GetValue(StrokeProperty);
        set => SetValue(StrokeProperty, value);
    }

    public double Thickness { get; set; } = 6;

    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);

        var center = new Point(ActualWidth / 2, ActualHeight / 2);
        var radius = (Math.Min(ActualWidth, ActualHeight) / 2) - Thickness;
        if (radius <= 0)
        {
            return;
        }

        drawingContext.DrawEllipse(null, new Pen(TrackBrush, Thickness), center, radius, radius);

        var fraction = Math.Clamp((double)GetValue(ShownProperty), 0, 1);
        if (fraction <= 0.001)
        {
            return;
        }

        var pen = new Pen(Stroke, Thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        if (fraction >= 0.999)
        {
            drawingContext.DrawEllipse(null, pen, center, radius, radius);
            return;
        }

        var angle = 2 * Math.PI * fraction;
        var end = new Point(center.X + (radius * Math.Sin(angle)), center.Y - (radius * Math.Cos(angle)));
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(new Point(center.X, center.Y - radius), isFilled: false, isClosed: false);
            context.ArcTo(end, new Size(radius, radius), 0, fraction > 0.5, SweepDirection.Clockwise, isStroked: true, isSmoothJoin: false);
        }

        geometry.Freeze();
        drawingContext.DrawGeometry(null, pen, geometry);
    }

    private static void OnFractionChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var ring = (ClockRing)sender;
        var fraction = (double)e.NewValue;
        ring.BeginAnimation(ShownProperty, null);

        if (Motion.IsActive && fraction < (double)e.OldValue)
        {
            ring.BeginAnimation(ShownProperty, new DoubleAnimation((double)e.OldValue, fraction, TimeSpan.FromSeconds(1)));
        }
        else
        {
            ring.SetValue(ShownProperty, fraction);
        }
    }

    private static SolidColorBrush CreateTrackBrush()
    {
        var brush = new SolidColorBrush(Color.FromArgb(0x24, 0xFF, 0xFF, 0xFF));
        brush.Freeze();
        return brush;
    }
}
