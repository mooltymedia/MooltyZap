using MooltyZap.Core.ViewModels;

namespace MooltyZap.Mobile.Views;

public partial class ScoresView : ContentView
{
    public ScoresView()
    {
        InitializeComponent();
    }

    private void OnBackClicked(object? sender, EventArgs e)
    {
        if (this.FindMain() is { } main)
        {
            main.NavigateCommand.Execute(AppScreen.Home);
        }
    }

    private void OnProfileTapped(object? sender, TappedEventArgs e)
    {
        if (sender is BindableObject { BindingContext: ProfileItem item } && BindingContext is ScoresViewModel model)
        {
            model.Players.Select(item);
        }
    }
}
