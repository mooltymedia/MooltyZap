using MooltyZap.Mobile.Themes;

namespace MooltyZap.Mobile.Controls;

public sealed class ClockRing : GraphicsView, IDrawable
{
    public static readonly BindableProperty FractionProperty = BindableProperty.Create(
        nameof(Fraction), typeof(double), typeof(ClockRing), 1.0, propertyChanged: OnLookChanged);

    public static readonly BindableProperty IsUrgentProperty = BindableProperty.Create(
        nameof(IsUrgent), typeof(bool), typeof(ClockRing), false, propertyChanged: OnLookChanged);

    private const float Thickness = 5;

    public ClockRing()
    {
        Drawable = this;
        InputTransparent = true;
    }

    public double Fraction
    {
        get => (double)GetValue(FractionProperty);
        set => SetValue(FractionProperty, value);
    }

    public bool IsUrgent
    {
        get => (bool)GetValue(IsUrgentProperty);
        set => SetValue(IsUrgentProperty, value);
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        ArgumentNullException.ThrowIfNull(canvas);

        canvas.FillColor = Color.FromArgb("#171415");
        canvas.FillEllipse(dirtyRect);

        var ring = dirtyRect.Inflate(-Thickness, -Thickness);
        canvas.StrokeSize = Thickness;
        canvas.StrokeLineCap = LineCap.Round;
        canvas.StrokeColor = Color.FromArgb("#33FFFFFF");
        canvas.DrawEllipse(ring);

        canvas.StrokeColor = IsUrgent ? Palette.Coral : Colors.White;
        var share = (float)Math.Clamp(Fraction, 0, 1);
        if (share >= 1)
        {
            canvas.DrawEllipse(ring);
        }
        else if (share > 0)
        {
            canvas.DrawArc(ring, 90, 90 - (360 * share), true, false);
        }
    }

    private static void OnLookChanged(BindableObject bindable, object oldValue, object newValue) => ((ClockRing)bindable).Invalidate();
}
