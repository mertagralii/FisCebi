using ReceiptPocket.Controls;
using ReceiptPocket.Services;

namespace ReceiptPocket.Pages;

public sealed record ScanTarget(Guid? EventId, string? Payer)
{
    public static ScanTarget Personal { get; } = new(null, null);

    public bool IsSplit => EventId.HasValue;
}

public static class ScanFlow
{
    public static async Task<bool> StartReadingAsync(AppPage from, byte[] photo, ScanTarget target)
    {
        if (target.IsSplit && target.Payer is null)
        {
            var splitEvent = SplitStore.Instance.Find(target.EventId!.Value);
            if (splitEvent is null)
            {
                return false;
            }

            var payer = await from.DisplayActionSheetAsync("Bu fişi kim ödedi?", "Vazgeç", null, splitEvent.People.ToArray());
            if (payer is null || !splitEvent.People.Contains(payer))
            {
                return false;
            }

            target = target with { Payer = payer };
        }

        await from.Navigation.PushAsync(new ReadingPage(photo, target));
        from.Navigation.RemovePage(from);
        return true;
    }

    public static async Task<byte[]?> GetPhotoAsync(Page page, bool fromCamera)
    {
        try
        {
            return fromCamera ? await PhotoService.CaptureAsync() : await PhotoService.PickAsync();
        }
        catch (PermissionException)
        {
            await page.DisplayAlertAsync("İzin gerekli", "Fotoğraf için kamera ya da galeri izni vermen gerekiyor.", "Tamam");
        }
        catch (Exception ex)
        {
            await page.DisplayAlertAsync("Fotoğraf alınamadı", ex.Message, "Tamam");
        }

        return null;
    }
}

public sealed class ScanPage : AppPage
{
    private readonly ScanTarget target;
    private readonly BoxView scanLine = Ui.ScanLine(Theme.Mint, 2);
    private readonly Grid frame;

    public ScanPage(ScanTarget target)
    {
        this.target = target;
        BackgroundColor = Theme.CameraBackground;

        var receipt = Ui.MiniReceipt(190, 290, 2.4);
        receipt.Rotation = -3;
        receipt.Opacity = 0.9;
        receipt.HorizontalOptions = LayoutOptions.Center;
        receipt.VerticalOptions = LayoutOptions.Center;

        scanLine.Margin = new Thickness(24, 0);
        var viewport = new Border
        {
            BackgroundColor = Theme.CameraFrame,
            StrokeThickness = 0,
            StrokeShape = Ui.Rounded(24),
            Content = new Grid { Children = { receipt, scanLine } }
        };

        var hint = Ui.Badge("Fişi çerçeveye hizala", Colors.White, Color.FromRgba(0, 0, 0, 140), "scan", 32);
        hint.HorizontalOptions = LayoutOptions.Center;
        hint.VerticalOptions = LayoutOptions.Start;
        hint.Margin = new Thickness(0, 20, 0, 0);

        frame = new Grid { Margin = new Thickness(20, 8, 20, 0), Children = { viewport } };
        foreach (var (rotation, horizontal, vertical) in new[]
                 {
                     (0d, LayoutOptions.Start, LayoutOptions.Start),
                     (90d, LayoutOptions.End, LayoutOptions.Start),
                     (180d, LayoutOptions.End, LayoutOptions.End),
                     (270d, LayoutOptions.Start, LayoutOptions.End)
                 })
        {
            frame.Add(new IconView("corner", 34, Theme.Mint, 4f, 34)
            {
                Rotation = rotation,
                HorizontalOptions = horizontal,
                VerticalOptions = vertical,
                Margin = new Thickness(12)
            });
        }

        frame.Add(hint);

        var caption = Ui.Text("Fişin tamamı çerçevede görünsün", 14, Color.FromArgb("#D5D5D5"));
        caption.HorizontalOptions = LayoutOptions.Center;
        caption.Margin = new Thickness(0, 16, 0, 0);

        var body = new Grid { RowDefinitions = { new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto) } };
        body.Add(frame, 0, 0);
        body.Add(caption, 0, 1);

        SetLayout(
            Ui.TopBar("Fiş tara", leading: "close", onLeading: () => Navigation.PopAsync(), foreground: Colors.White, centerTitle: true),
            body,
            BuildControls());
    }

    protected override bool DarkSystemBars => true;

    protected override void OnAppearing()
    {
        base.OnAppearing();
        frame.SizeChanged -= OnFrameSized;
        frame.SizeChanged += OnFrameSized;
        if (frame.Height > 0)
        {
            Ui.AnimateScanLine(scanLine, frame.Height - 40);
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        Motion.Stop(scanLine, "scan");
    }

    private void OnFrameSized(object? sender, EventArgs e)
    {
        if (frame.Height > 0)
        {
            scanLine.Margin = new Thickness(24, 20, 24, 0);
            Ui.AnimateScanLine(scanLine, frame.Height - 44);
        }
    }

    private View BuildControls()
    {
        var gallery = CameraButton("image", "Galeriden seç", () => UsePhotoAsync(fromCamera: false));
        var manual = CameraButton("pen", "Elle gir", OpenManualAsync);
        manual.IsVisible = !target.IsSplit;

        var shutter = new Border
        {
            WidthRequest = 78,
            HeightRequest = 78,
            BackgroundColor = Colors.Transparent,
            Stroke = new SolidColorBrush(Colors.White),
            StrokeThickness = 4,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.Ellipse(),
            Padding = new Thickness(5),
            Content = new Border
            {
                BackgroundColor = Colors.White,
                StrokeThickness = 0,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.Ellipse()
            }
        };
        SemanticProperties.SetDescription(shutter, "Fotoğraf çek");
        Ui.OnTap(shutter, () => UsePhotoAsync(fromCamera: true));

        var grid = new Grid
        {
            HeightRequest = 150,
            Padding = new Thickness(40, 0),
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star)
            }
        };
        gallery.HorizontalOptions = LayoutOptions.Start;
        manual.HorizontalOptions = LayoutOptions.End;
        grid.Add(gallery, 0, 0);
        grid.Add(shutter, 1, 0);
        grid.Add(manual, 2, 0);
        return grid;
    }

    private static Border CameraButton(string icon, string description, Func<Task> action)
    {
        var button = new Border
        {
            WidthRequest = 52,
            HeightRequest = 52,
            BackgroundColor = Theme.CameraButton,
            StrokeThickness = 0,
            StrokeShape = Ui.Rounded(14),
            VerticalOptions = LayoutOptions.Center,
            Content = new IconView(icon, 24, Colors.White)
        };
        SemanticProperties.SetDescription(button, description);
        return Ui.OnTap(button, action);
    }

    private async Task UsePhotoAsync(bool fromCamera)
    {
        var photo = await ScanFlow.GetPhotoAsync(this, fromCamera);
        if (photo is not null)
        {
            await ScanFlow.StartReadingAsync(this, photo, target);
        }
    }

    private Task OpenManualAsync() => ReplaceWithAsync(new ReceiptEditPage(null));
}
