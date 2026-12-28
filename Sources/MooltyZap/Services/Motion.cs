using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace MooltyZap.Services;

public static class Motion
{
    public static readonly DependencyProperty PopInProperty = DependencyProperty.RegisterAttached(
        "PopIn", typeof(bool), typeof(Motion), new PropertyMetadata(false, OnPopInChanged));

    public static bool IsEnabled { get; set; } = true;

    public static bool IsActive => IsEnabled && SystemParameters.ClientAreaAnimation;

    public static bool GetPopIn(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(PopInProperty);
    }

    public static void SetPopIn(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(PopInProperty, value);
    }

    public static void Enter(FrameworkElement element, double distance, double seconds, IEasingFunction? easing = null)
    {
        ArgumentNullException.ThrowIfNull(element);

        if (!IsActive)
        {
            return;
        }

        var shift = new TranslateTransform();
        element.RenderTransform = shift;
        element.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromSeconds(Math.Min(seconds, 0.25))) { FillBehavior = FillBehavior.Stop });
        shift.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(distance, 0, TimeSpan.FromSeconds(seconds))
        {
            EasingFunction = easing ?? new CubicEase { EasingMode = EasingMode.EaseOut },
            FillBehavior = FillBehavior.Stop,
        });
    }

    private static void OnPopInChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is not FrameworkElement element)
        {
            return;
        }

        element.IsVisibleChanged -= OnVisibleChanged;
        if (e.NewValue is true)
        {
            element.IsVisibleChanged += OnVisibleChanged;
        }
    }

    private static void OnVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true)
        {
            Enter((FrameworkElement)sender, 70, 0.42, new BackEase { Amplitude = 0.35, EasingMode = EasingMode.EaseOut });
        }
    }
}
