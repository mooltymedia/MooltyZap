using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using MooltyZap.Core.Cloud;
using MooltyZap.Core.ViewModels;
using MooltyZap.Services;

namespace MooltyZap;

public partial class MainWindow : Window
{
    private const double CaptureHeight = 800;

    private readonly MainViewModel _viewModel;
    private readonly CloudRestoreViewModel? _restore;
    private readonly CloudBackupViewModel? _backup;
    private double _captureScale = 1;

    public MainWindow(MainViewModel viewModel, UpdateViewModel update, CloudRestoreViewModel? restore, CloudBackupViewModel? backup)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        InitializeComponent();
        _viewModel = viewModel;
        _restore = restore;
        _backup = backup;
        RestoreLayer.DataContext = restore;
        BackupLayer.DataContext = backup;
        SettingsView.ShowBackup(backup);
        AboutView.ShowBackup(backup is not null);
        DataContext = viewModel;
        UpdateBanner.DataContext = update;
        viewModel.PropertyChanged += OnViewModelChanged;
        Closed += (_, _) => viewModel.PropertyChanged -= OnViewModelChanged;
    }

    public void UseCaptureSize(string size)
    {
        ArgumentNullException.ThrowIfNull(size);

        var sides = size.Split('x');
        var width = int.Parse(sides[0], CultureInfo.InvariantCulture);
        var height = int.Parse(sides[1], CultureInfo.InvariantCulture);
        _captureScale = height / CaptureHeight;
        SizeToContent = SizeToContent.WidthAndHeight;
        Shell.Width = width / _captureScale;
        Shell.Height = CaptureHeight;
    }

    public async Task SaveCaptureAsync(string filePath)
    {
        await HomeView.Loading;
        await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
        await Task.Delay(150);
        await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);

        var bitmap = new RenderTargetBitmap(
            (int)Math.Round(Shell.ActualWidth * _captureScale),
            (int)Math.Round(Shell.ActualHeight * _captureScale),
            96 * _captureScale,
            96 * _captureScale,
            PixelFormats.Pbgra32);
        bitmap.Render(Shell);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        await using var stream = File.Create(filePath);
        encoder.Save(stream);
    }

    protected override async void OnPreviewKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPreviewKeyDown(e);

        if (_restore?.IsVisible == true)
        {
            return;
        }

        if (e.Key == Key.Escape && _backup?.IsConfirming == true)
        {
            e.Handled = true;
            _backup.CancelCommand.Execute(null);
        }
        else if (e.Key == Key.Escape && _viewModel.IsAboutVisible)
        {
            e.Handled = true;
            _viewModel.CloseAbout();
        }
        else if (e.Key == Key.Escape && _viewModel.Devices.IsOpen)
        {
            e.Handled = true;
            _viewModel.Devices.Close();
        }
        else if (e.Key == Key.F1 && !_viewModel.Devices.IsOpen && _viewModel.Screen != AppScreen.Game && !_viewModel.IsWelcomeVisible)
        {
            e.Handled = true;
            _viewModel.OpenAbout();
        }
        else if (e.Key == Key.Escape && _viewModel.Settings.IsEditing)
        {
            e.Handled = true;
            _viewModel.Settings.Close();
        }
        else if (_viewModel.Screen == AppScreen.Game)
        {
            await GameView.HandleKeyAsync(e);
        }
    }

    protected override void OnPreviewTextInput(TextCompositionEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPreviewTextInput(e);

        if (_viewModel.Screen == AppScreen.Game)
        {
            GameView.HandleText(e);
        }
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.Screen))
        {
            Motion.Enter(Screens, 14, 0.3);
        }
    }
}
