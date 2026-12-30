using System.Windows;
using System.Windows.Controls;

namespace MooltyZap.Views;

public partial class AboutView : UserControl
{
    public AboutView()
    {
        InitializeComponent();
    }

    public void ShowBackup(bool isVisible) => BackupText.Visibility = isVisible ? Visibility.Visible : Visibility.Collapsed;
}
