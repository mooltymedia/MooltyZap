using MooltyZap.Core.ViewModels;

namespace MooltyZap.Mobile.Views;

internal static class ViewExtensions
{
    public static MainViewModel? FindMain(this Element element)
    {
        for (var parent = element.Parent; parent is not null; parent = parent.Parent)
        {
            if (parent.BindingContext is MainViewModel main)
            {
                return main;
            }
        }

        return null;
    }
}
