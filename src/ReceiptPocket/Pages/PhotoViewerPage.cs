using ReceiptPocket.Controls;
using ReceiptPocket.Models;
using ReceiptPocket.Services;

namespace ReceiptPocket.Pages;

public sealed class PhotoViewerPage : AppPage
{
    private static readonly Color ViewerSurface = Color.FromArgb("#1E2321");
    private static readonly Color ViewerMuted = Color.FromArgb("#B5B5B5");

    private readonly List<Receipt> receipts;
    private int index;
    private ZoomView? zoom;

    public PhotoViewerPage(IReadOnlyList<Receipt> receipts, int index)
    {
        this.receipts = receipts.ToList();
        this.index = index;
        BackgroundColor = Theme.CameraBackground;
        Build();
    }

    protected override bool DarkSystemBars => true;

    private Receipt Current => receipts[index];

    protected override void OnAppearing()
    {
        if (ReceiptStore.Instance.Find(Current.Id) is not { } fresh)
        {
            _ = Navigation.PopAsync();
            return;
        }

        if (!ReferenceEquals(fresh, Current))
        {
            receipts[index] = fresh;
            Build();
        }

        base.OnAppearing();
    }

    private void Build()
    {
        var receipt = Current;
        var top = new Grid
        {
            HeightRequest = 60,
            Padding = new Thickness(4, 0, 16, 0),
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        top.Add(Ui.IconButton("close", () => Navigation.PopAsync(), Colors.White), 0, 0);
        var title = Ui.Text(receipt.Merchant, 17, Colors.White, medium: true);
        title.LineBreakMode = LineBreakMode.TailTruncation;
        top.Add(new VerticalStackLayout
        {
            Spacing = 1,
            Margin = new Thickness(8, 0, 0, 0),
            VerticalOptions = LayoutOptions.Center,
            Children = { title, Ui.Text(Theme.LongDate(receipt.Date, receipt.HasTime), 13, ViewerMuted) }
        }, 1, 0);
        if (receipts.Count > 1)
        {
            top.Add(Ui.MonoText($"{index + 1} / {receipts.Count}", 13, ViewerMuted), 2, 0);
        }

        zoom = new ZoomView(ReceiptVisual.Large(receipt, 300)) { Margin = new Thickness(28, 8) };
        zoom.Swiped += Move;

        var hint = Ui.Text(receipts.Count > 1 ? "İki parmakla yakınlaştır · kaydırarak geç" : "İki parmakla yakınlaştır", 12,
            Color.FromArgb("#8C8C8C"));
        hint.HorizontalOptions = LayoutOptions.Center;
        hint.Margin = new Thickness(0, 0, 0, 10);

        var detail = new Border
        {
            HeightRequest = 40,
            Padding = new Thickness(14, 0, 10, 0),
            BackgroundColor = Colors.White,
            StrokeThickness = 0,
            StrokeShape = Ui.Rounded(12),
            VerticalOptions = LayoutOptions.Center,
            Content = new HorizontalStackLayout
            {
                Spacing = 4,
                VerticalOptions = LayoutOptions.Center,
                Children = { Ui.Text("Detay", 14, Color.FromArgb("#111111"), medium: true), new IconView("chevR", 16, Color.FromArgb("#111111"), 2.4f) }
            }
        };
        Ui.OnTap(detail, () => PushAsync(new ReceiptDetailPage(Current.Id)));

        var itemsText = receipt.Items.Count > 0 ? $"{receipt.Category} · {receipt.Items.Count} kalem" : receipt.Category;
        var infoGrid = new Grid
        {
            ColumnSpacing = 12,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        infoGrid.Add(Ui.Tile(receipt.Category, 40, 12, 20), 0, 0);
        var amount = Ui.Money(receipt.Total, 17, Theme.Mint, bold: true);
        amount.HorizontalOptions = LayoutOptions.Start;
        infoGrid.Add(new VerticalStackLayout
        {
            Spacing = 1,
            VerticalOptions = LayoutOptions.Center,
            Children = { Ui.Text(itemsText, 15, Colors.White, medium: true), amount }
        }, 1, 0);
        infoGrid.Add(detail, 2, 0);
        var info = Ui.Panel(infoGrid, ViewerSurface, new Thickness(16, 14), 18);
        info.Margin = new Thickness(16, 0, 16, 20);

        SetLayout(top, zoom, new VerticalStackLayout { Spacing = 0, Children = { hint, info } });
    }

    private void Move(int step)
    {
        if (zoom is { IsZoomed: true })
        {
            return;
        }

        var next = index + step;
        if (next < 0 || next >= receipts.Count)
        {
            return;
        }

        index = next;
        Build();
        if (zoom is not null)
        {
            _ = Motion.FadeIn(zoom, 180);
        }
    }
}
