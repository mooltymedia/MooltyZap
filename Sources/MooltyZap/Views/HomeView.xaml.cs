using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using MooltyZap.Services;

namespace MooltyZap.Views;

public partial class HomeView : UserControl
{
    public HomeView()
    {
        InitializeComponent();
        IsVisibleChanged += OnVisibleChanged;
    }

    public Task Loading => Film.Loading;

    private void OnVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        var isVisible = e.NewValue is true;
        var pulse = isVisible && Motion.IsActive
            ? new DoubleAnimation(1, 1.13, TimeSpan.FromSeconds(1.3))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
            }
            : null;
        HaloScale.BeginAnimation(ScaleTransform.ScaleXProperty, pulse);
        HaloScale.BeginAnimation(ScaleTransform.ScaleYProperty, pulse);

        if (isVisible)
        {
            Dispatcher.InvokeAsync(() => Keyboard.Focus(PlayButton), DispatcherPriority.Input);
        }
    }
}
