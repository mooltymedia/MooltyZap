using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using MooltyZap.Core.ViewModels;
using MooltyZap.Services;

namespace MooltyZap;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    public MainWindow(MainViewModel viewModel, UpdateViewModel update)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;
        UpdateBanner.DataContext = update;
        viewModel.PropertyChanged += OnViewModelChanged;
        Closed += (_, _) => viewModel.PropertyChanged -= OnViewModelChanged;
    }

    public async Task SaveCaptureAsync(string filePath)
    {
        await HomeView.Loading;
        await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
        await Task.Delay(150);
        await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);

        var bitmap = new RenderTargetBitmap((int)Shell.ActualWidth, (int)Shell.ActualHeight, 96, 96, PixelFormats.Pbgra32);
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

        if (e.Key == Key.Escape && _viewModel.IsAboutVisible)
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
