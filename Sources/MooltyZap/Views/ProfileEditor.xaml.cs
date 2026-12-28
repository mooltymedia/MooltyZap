using System.Windows.Controls;
using System.Windows.Threading;

namespace MooltyZap.Views;

public partial class ProfileEditor : UserControl
{
    public ProfileEditor()
    {
        InitializeComponent();
        IsVisibleChanged += (_, e) =>
        {
            if (e.NewValue is true)
            {
                Dispatcher.InvokeAsync(FocusName, DispatcherPriority.Input);
            }
        };
    }

    private void FocusName()
    {
        NameBox.Focus();
        NameBox.SelectAll();
    }
}
