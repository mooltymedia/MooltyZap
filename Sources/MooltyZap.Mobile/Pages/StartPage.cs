namespace MooltyZap.Mobile.Pages;

public sealed class StartPage : ContentPage
{
    private readonly Label _message = new()
    {
        TextColor = Colors.White,
        FontSize = 15,
        HorizontalTextAlignment = TextAlignment.Center,
        Margin = new Thickness(32, 0),
        IsVisible = false,
    };

    public StartPage()
    {
        BackgroundColor = Color.FromArgb("#1C1A1B");
        Content = new VerticalStackLayout
        {
            VerticalOptions = LayoutOptions.Center,
            Spacing = 18,
            Children =
            {
                new Image { Source = "mooltyzaplogo.png", WidthRequest = 280, HeightRequest = 76, Aspect = Aspect.AspectFit },
                _message,
            },
        };
    }

    public void ShowError(string message)
    {
        _message.Text = message;
        _message.IsVisible = true;
    }
}
