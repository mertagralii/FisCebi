using System.Globalization;
using ReceiptPocket.Pages;
using ReceiptPocket.Services;

namespace ReceiptPocket;

public sealed class App : Application
{
    public App()
    {
        var culture = new CultureInfo("tr-TR");
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        UserAppTheme = AppTheme.Light;
        AppState.EnsureSeedData();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var navigation = new NavigationPage(new RootPage())
        {
            BarBackgroundColor = Theme.PageBackground,
            BarTextColor = Theme.Text,
            BackgroundColor = Theme.PageBackground
        };
        return new Window(navigation);
    }
}
