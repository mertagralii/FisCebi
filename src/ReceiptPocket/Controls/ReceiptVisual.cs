using Microsoft.Maui.Controls.Shapes;
using ReceiptPocket.Models;
using ReceiptPocket.Services;

namespace ReceiptPocket.Controls;

public static class ReceiptVisual
{
    private static readonly Color PaperColor = Color.FromArgb("#FBFAF5");
    private static readonly Color InkColor = Color.FromArgb("#2B2B2B");
    private static readonly Color DashColor = Color.FromArgb("#9A9A9A");

    public static View Frame(Receipt receipt, double height, double paperWidth, double fontSize, double radius,
        bool alignTop = false, bool zoomBadge = false)
    {
        var frame = new Grid { HeightRequest = height, BackgroundColor = Theme.PaperBackdrop };
        if (PhotoStore.Exists(receipt.Id))
        {
            frame.Add(new Image
            {
                Source = ImageSource.FromFile(PhotoStore.PathFor(receipt.Id)),
                Aspect = Aspect.AspectFill
            });
        }
        else
        {
            var paper = Paper(receipt, paperWidth, fontSize);
            paper.VerticalOptions = alignTop ? LayoutOptions.Start : LayoutOptions.Center;
            paper.Margin = new Thickness(0, alignTop ? 14 : 0, 0, 0);
            frame.Add(paper);
        }

        if (zoomBadge)
        {
            frame.Add(new Border
            {
                WidthRequest = 30,
                HeightRequest = 30,
                BackgroundColor = Color.FromRgba(17, 17, 17, 140),
                StrokeThickness = 0,
                StrokeShape = new Ellipse(),
                HorizontalOptions = LayoutOptions.End,
                VerticalOptions = LayoutOptions.End,
                Margin = new Thickness(0, 0, 8, 8),
                InputTransparent = true,
                Content = new IconView("zoom", 16, Colors.White, 2.2f)
            });
        }

        return new Border
        {
            HeightRequest = height,
            StrokeThickness = 0,
            StrokeShape = Ui.Rounded(radius),
            Padding = 0,
            Content = frame
        };
    }

    public static View Large(Receipt receipt, double paperWidth)
    {
        if (PhotoStore.Exists(receipt.Id))
        {
            return new Image
            {
                Source = ImageSource.FromFile(PhotoStore.PathFor(receipt.Id)),
                Aspect = Aspect.AspectFit
            };
        }

        var paper = Paper(receipt, paperWidth, 17.6);
        paper.VerticalOptions = LayoutOptions.Center;
        return paper;
    }

    public static Border Paper(Receipt receipt, double width, double fontSize)
    {
        var scale = fontSize / 7.4;
        var inner = width - 2 * Math.Round(7 * scale);
        var stack = new VerticalStackLayout { Spacing = 0 };
        stack.Add(Line(receipt.Merchant.ToUpper(Theme.Culture), fontSize * 1.35, bold: true, center: true));
        stack.Add(Line($"TARİH: {receipt.Date.ToString("d MMM yyyy", Theme.Culture)}", fontSize, center: true));
        stack.Add(Dash(inner, scale));
        foreach (var item in receipt.Items.Take(14))
        {
            stack.Add(Row(item.Name.ToUpper(Theme.Culture), Theme.Money(item.Price), fontSize, bold: false));
        }

        if (receipt.Items.Count > 0)
        {
            stack.Add(Dash(inner, scale));
        }

        stack.Add(Row("TOPLAM", Theme.Money(receipt.Total), fontSize * 1.15, bold: true));
        var thanks = Line("TEŞEKKÜR EDERİZ", fontSize, center: true);
        thanks.Margin = new Thickness(0, 4 * scale, 0, 0);
        stack.Add(thanks);

        return new Border
        {
            WidthRequest = width,
            BackgroundColor = PaperColor,
            StrokeThickness = 0,
            StrokeShape = Ui.Rounded(Math.Max(4, 4 * scale * 0.7)),
            Padding = new Thickness(Math.Round(7 * scale), Math.Round(8 * scale)),
            Rotation = -0.6,
            HorizontalOptions = LayoutOptions.Center,
            InputTransparent = true,
            Shadow = new Shadow { Brush = new SolidColorBrush(Colors.Black), Opacity = 0.08f, Radius = 3, Offset = new Point(0, 1) },
            Content = stack
        };
    }

    private static Label Line(string text, double size, bool bold = false, bool center = false) => new()
    {
        Text = text,
        FontSize = size,
        FontFamily = bold ? Theme.MonoBold : Theme.Mono,
        TextColor = InkColor,
        LineBreakMode = LineBreakMode.TailTruncation,
        HorizontalTextAlignment = center ? TextAlignment.Center : TextAlignment.Start,
        MaxLines = 1
    };

    private static Grid Row(string name, string price, double size, bool bold)
    {
        var grid = new Grid
        {
            ColumnSpacing = 6,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
        };
        grid.Add(Line(name, size, bold), 0, 0);
        grid.Add(Line(price, size, bold), 1, 0);
        return grid;
    }

    private static Line Dash(double width, double scale) => new()
    {
        X1 = 0,
        X2 = width,
        Stroke = new SolidColorBrush(DashColor),
        StrokeThickness = 1,
        StrokeDashArray = [3, 2],
        HeightRequest = 1,
        Margin = new Thickness(0, 2 * scale)
    };
}

public sealed class ZoomView : ContentView
{
    private double panStartX;
    private double swipeX;
    private double panStartY;

    public ZoomView(View content)
    {
        Content = content;
        IsClippedToBounds = true;
        var pinch = new PinchGestureRecognizer();
        pinch.PinchUpdated += OnPinch;
        GestureRecognizers.Add(pinch);
        var pan = new PanGestureRecognizer { TouchPoints = 1 };
        pan.PanUpdated += OnPan;
        GestureRecognizers.Add(pan);
        var doubleTap = new TapGestureRecognizer { NumberOfTapsRequired = 2 };
        doubleTap.Tapped += (_, _) => _ = ToggleZoom();
        GestureRecognizers.Add(doubleTap);
    }

    public event Action<int>? Swiped;

    public bool IsZoomed => Content.Scale > 1.01;

    public void Reset()
    {
        Content.Scale = 1;
        Content.TranslationX = 0;
        Content.TranslationY = 0;
    }

    private async Task ToggleZoom()
    {
        var target = IsZoomed ? 1 : 2.2;
        var from = Content.Scale;
        await Motion.Run(Content, "zoom", t => Content.Scale = from + (target - from) * t, 180, Easing.CubicOut);
        if (target == 1)
        {
            Content.TranslationX = 0;
            Content.TranslationY = 0;
        }
    }

    private void OnPinch(object? sender, PinchGestureUpdatedEventArgs e)
    {
        switch (e.Status)
        {
            case GestureStatus.Running:
                Content.Scale = Math.Clamp(Content.Scale * e.Scale, 1, 4);
                break;
            case GestureStatus.Completed:
                if (Content.Scale < 1.05)
                {
                    Reset();
                }

                break;
        }
    }

    private void OnPan(object? sender, PanUpdatedEventArgs e)
    {
        if (!IsZoomed)
        {
            if (e.StatusType == GestureStatus.Running)
            {
                swipeX = e.TotalX;
            }
            else if (e.StatusType is GestureStatus.Completed or GestureStatus.Canceled)
            {
                if (Math.Abs(swipeX) > 70)
                {
                    Swiped?.Invoke(swipeX < 0 ? 1 : -1);
                }

                swipeX = 0;
            }

            return;
        }

        switch (e.StatusType)
        {
            case GestureStatus.Started:
                panStartX = Content.TranslationX;
                panStartY = Content.TranslationY;
                break;
            case GestureStatus.Running:
                var limitX = Width * (Content.Scale - 1) / 2;
                var limitY = Height * (Content.Scale - 1) / 2;
                Content.TranslationX = Math.Clamp(panStartX + e.TotalX, -limitX, limitX);
                Content.TranslationY = Math.Clamp(panStartY + e.TotalY, -limitY, limitY);
                break;
        }
    }
}
