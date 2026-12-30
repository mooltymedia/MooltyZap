using System.Windows.Controls;
using MooltyZap.Core.Cloud;

namespace MooltyZap.Views;

public partial class SettingsView : UserControl
{
    public SettingsView()
    {
        InitializeComponent();
    }

    public void ShowBackup(CloudBackupViewModel? backup) => BackupPanel.DataContext = backup;
}
