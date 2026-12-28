using System.Windows;
using System.Windows.Controls;

namespace MooltyZap.Views;

public partial class DevicesView : UserControl
{
    public DevicesView()
    {
        InitializeComponent();
        CodeBox.IsVisibleChanged += OnCodeBoxVisibleChanged;
    }

    private async void OnCodeBoxVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (CodeBox.IsVisible)
        {
            await Dispatcher.InvokeAsync(CodeBox.Focus, System.Windows.Threading.DispatcherPriority.Input);
        }
    }
}
