using System.ComponentModel;
using MooltyZap.Core.Localization;
using MooltyZap.Core.Sync;
using MooltyZap.Mobile.Controls;

namespace MooltyZap.Mobile.Views;

public partial class DevicesView : ContentView
{
    private DeviceLinkViewModel? _link;
    private QrScannerView? _camera;
    private string _lastScan = string.Empty;
    private bool _hasAskedCamera;
    private bool _isPaused;

    public DevicesView()
    {
        InitializeComponent();
        CodeEntry.Keyboard = Keyboard.Create(KeyboardFlags.CapitalizeCharacter);
        JoinHelp.Text = QrScannerView.IsSupported ? Strings.Devices_JoinScanHelp : Strings.Devices_JoinHelp;
    }

    public void Pause()
    {
        _isPaused = true;
        StopCamera();
    }

    public async void Resume()
    {
        _isPaused = false;
        await UpdateCameraAsync();
    }

    public void Detach()
    {
        StopCamera();
        if (_link is not null)
        {
            _link.PropertyChanged -= OnLinkChanged;
            _link = null;
        }
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        if (BindingContext is DeviceLinkViewModel link && !ReferenceEquals(link, _link))
        {
            Detach();
            _link = link;
            link.PropertyChanged += OnLinkChanged;
        }
    }

    private async void OnLinkChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DeviceLinkViewModel.Page))
        {
            _lastScan = string.Empty;
            if (_link is { IsJoinPage: false } && CodeEntry.IsSoftInputShowing())
            {
                await CodeEntry.HideSoftInputAsync(CancellationToken.None);
            }

            await UpdateCameraAsync();
        }
        else if (e.PropertyName == nameof(DeviceLinkViewModel.IsBusy))
        {
            await UpdateCameraAsync();
        }
    }

    private async Task UpdateCameraAsync()
    {
        if (_isPaused || _link is not { IsJoinPage: true, IsBusy: false } || !QrScannerView.IsSupported)
        {
            StopCamera();
            return;
        }

        var status = await Permissions.CheckStatusAsync<Permissions.Camera>();
        if (status != PermissionStatus.Granted && !_hasAskedCamera)
        {
            _hasAskedCamera = true;
            status = await Permissions.RequestAsync<Permissions.Camera>();
        }

        var isGranted = status == PermissionStatus.Granted;
        CameraRefused.IsVisible = !isGranted;
        CameraBox.IsVisible = isGranted;
        if (!isGranted || _isPaused || _link is not { IsJoinPage: true, IsBusy: false })
        {
            return;
        }

        if (_camera is null)
        {
            _camera = new QrScannerView();
            _camera.Scanned += OnScanned;
            CameraHost.Content = _camera;
        }

        _camera.IsScanning = true;
    }

    private void StopCamera()
    {
        if (_camera is { } camera)
        {
            camera.IsScanning = false;
        }
    }

    private void OnScanned(object? sender, string text)
    {
        if (text == _lastScan || _link is not { IsJoinPage: true, IsBusy: false } link)
        {
            return;
        }

        _lastScan = text;
        if (InviteCode.FromQrText(text) is not { } code)
        {
            return;
        }

        link.JoinCode = InviteCode.Format(code);
        if (link.RequestJoinCommand.CanExecute(null))
        {
            link.RequestJoinCommand.Execute(null);
        }
    }

    private void OnOptionClicked(object? sender, EventArgs e)
    {
        if (sender is BindableObject { BindingContext: PlacementOption option })
        {
            option.IsSelected = true;
        }
    }

    private void OnOpenSystemSettingsClicked(object? sender, EventArgs e) => AppInfo.Current.ShowSettingsUI();
}
