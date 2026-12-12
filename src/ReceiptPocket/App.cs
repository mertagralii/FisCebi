using System.Globalization;
using ReceiptPocket.Pages;

namespace ReceiptPocket;

public sealed class App : Application
{
    public App()
    {
        var culture = new CultureInfo("tr-TR");
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        UserAppTheme = AppTheme.Light;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var navigation = new NavigationPage(new ReceiptListPage())
        {
            BarBackgroundColor = Theme.Surface,
            BarTextColor = Theme.Text
        };
        return new Window(navigation);
    }
}
