using System.Windows;
using System.Windows.Media;

namespace MooltyZap.Controls;

public static class Rounded
{
    public static readonly DependencyProperty RadiusProperty = DependencyProperty.RegisterAttached(
        "Radius", typeof(double), typeof(Rounded), new PropertyMetadata(0.0, OnRadiusChanged));

    public static double GetRadius(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(RadiusProperty);
    }

    public static void SetRadius(DependencyObject element, double value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(RadiusProperty, value);
    }

    private static void OnRadiusChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is not FrameworkElement element)
        {
            return;
        }

        element.SizeChanged -= OnSizeChanged;
        element.SizeChanged += OnSizeChanged;
    }

    private static void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        var element = (FrameworkElement)sender;
        var radius = GetRadius(element);
        element.Clip = new RectangleGeometry(new Rect(e.NewSize), radius, radius);
    }
}
