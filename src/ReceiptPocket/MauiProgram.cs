namespace ReceiptPocket;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("IBMPlexMono-Regular.ttf", Theme.Mono);
                fonts.AddFont("IBMPlexMono-Bold.ttf", Theme.MonoBold);
            });

#if ANDROID
        Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("PlainInput", (handler, _) =>
        {
            handler.PlatformView.Background = null;
            handler.PlatformView.SetPadding(0, 0, 0, 0);
        });
        Microsoft.Maui.Handlers.DatePickerHandler.Mapper.AppendToMapping("PlainInput", (handler, _) =>
        {
            handler.PlatformView.Background = null;
            handler.PlatformView.SetPadding(0, 0, 0, 0);
        });
#endif

        return builder.Build();
    }
}
