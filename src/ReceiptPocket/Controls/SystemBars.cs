namespace ReceiptPocket.Controls;

public static class SystemBars
{
    public static void Apply(Color background, bool dark)
    {
#if ANDROID
        var window = Platform.CurrentActivity?.Window;
        if (window is null)
        {
            return;
        }

        if (AndroidX.Core.View.WindowCompat.GetInsetsController(window, window.DecorView) is { } controller)
        {
            controller.AppearanceLightStatusBars = !dark;
            controller.AppearanceLightNavigationBars = !dark;
        }

        var color = Android.Graphics.Color.Argb(255, (int)(background.Red * 255), (int)(background.Green * 255), (int)(background.Blue * 255));
        window.DecorView.SetBackgroundColor(color);
        if (!OperatingSystem.IsAndroidVersionAtLeast(35))
        {
#pragma warning disable CA1422
            window.SetStatusBarColor(color);
            window.SetNavigationBarColor(color);
#pragma warning restore CA1422
        }
#endif
    }
}
