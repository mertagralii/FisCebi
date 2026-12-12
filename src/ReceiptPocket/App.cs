using System.Globalization;
using ReceiptPocket.Pages;
using ReceiptPocket.Services;

namespace ReceiptPocket;

public sealed class App : Application
{
    private Window? window;
    private bool themeReloadPending;

    public App()
    {
        var culture = new CultureInfo("tr-TR");
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        AppState.EnsureSeedData();
        Microsoft.Maui.Controls.PlatformConfiguration.AndroidSpecific.Application.SetWindowSoftInputModeAdjust(this,
            Microsoft.Maui.Controls.PlatformConfiguration.AndroidSpecific.WindowSoftInputModeAdjust.Resize);
        UserAppTheme = AppSettings.AppThemeValue;
        Theme.IsDark = ResolveDark();
        RequestedThemeChanged += (_, _) =>
        {
            if (AppSettings.ThemeMode != ThemeMode.System || Theme.IsDark == ResolveDark())
            {
                return;
            }

            if (window?.Page is NavigationPage { Navigation.NavigationStack.Count: > 1 })
            {
                themeReloadPending = true;
                return;
            }

            Reload("home");
        };
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        window = new Window(BuildRoot("home"));
        return window;
    }

    public static void ApplyTheme(string tab)
    {
        if (Current is App app)
        {
            app.Reload(tab);
            app.UserAppTheme = AppSettings.AppThemeValue;
        }
    }

    public static bool ApplyPendingTheme()
    {
        if (Current is not App { themeReloadPending: true } app)
        {
            return false;
        }

        app.themeReloadPending = false;
        if (app.IsThemeCurrent())
        {
            return false;
        }

        app.Dispatcher.Dispatch(() => app.Reload("home"));
        return true;
    }

    private bool IsThemeCurrent() => Theme.IsDark == ResolveDark();

    private void Reload(string tab)
    {
        Theme.IsDark = ResolveDark();
        if (window is not null)
        {
            window.Page = BuildRoot(tab);
        }
    }

    private bool ResolveDark() => AppSettings.ThemeMode switch
    {
        ThemeMode.Dark => true,
        ThemeMode.System => PlatformAppTheme == AppTheme.Dark,
        _ => false
    };

    private static NavigationPage BuildRoot(string tab) => new(new RootPage(tab))
    {
        BarBackgroundColor = Theme.PageBackground,
        BarTextColor = Theme.Text,
        BackgroundColor = Theme.PageBackground
    };
}
