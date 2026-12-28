using MooltyZap.Core.ViewModels;
using MooltyZap.Mobile.Controls;

namespace MooltyZap.Mobile.Views;

public partial class HomeView : ContentView
{
    public HomeView()
    {
        InitializeComponent();
    }

    private async void OnPlayTapped(object? sender, TappedEventArgs e)
    {
        if (BindingContext is MainViewModel main && !main.PlayCommand.IsRunning)
        {
            await Motion.PopAsync(PlayButton);
            await main.PlayCommand.ExecuteAsync(null);
        }
    }

    private void OnProfileTapped(object? sender, TappedEventArgs e)
    {
        if (sender is BindableObject { BindingContext: ProfileItem item } && BindingContext is MainViewModel model)
        {
            model.Players.Select(item);
        }
    }
}
