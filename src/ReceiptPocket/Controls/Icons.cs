using static ReceiptPocket.Controls.SvgPath;

namespace ReceiptPocket.Controls;

public static class Icons
{
    private static readonly Dictionary<string, string[]> Definitions = new()
    {
        ["back"] = ["M19 12H5M11 18l-6-6 6-6"],
        ["close"] = ["M6 6l12 12M18 6L6 18"],
        ["chevR"] = ["M9 6l6 6-6 6"],
        ["chevD"] = ["M6 9l6 6 6-6"],
        ["home"] = ["M4 11l8-7 8 7v9a1 1 0 0 1-1 1h-4v-6h-6v6H5a1 1 0 0 1-1-1z"],
        ["chart"] = ["M12 3v9h9", "M20.5 15.5A9 9 0 1 1 8.5 3.7"],
        ["users"] = [Circle(9, 8, 3.5), "M2.5 20a6.5 6.5 0 0 1 13 0", "M16 4.5a3.5 3.5 0 0 1 0 7M18 14.5a6.5 6.5 0 0 1 3.5 5.5"],
        ["settings"] =
        [
            Circle(12, 12, 3),
            "M19.4 15a1.7 1.7 0 0 0 .3 1.8l.1.1a2 2 0 1 1-2.8 2.8l-.1-.1a1.7 1.7 0 0 0-1.8-.3 1.7 1.7 0 0 0-1 1.5V21a2 2 0 1 1-4 0v-.1a1.7 1.7 0 0 0-1.1-1.5 1.7 1.7 0 0 0-1.8.3l-.1.1a2 2 0 1 1-2.8-2.8l.1-.1a1.7 1.7 0 0 0 .3-1.8 1.7 1.7 0 0 0-1.5-1H3a2 2 0 1 1 0-4h.1a1.7 1.7 0 0 0 1.5-1.1 1.7 1.7 0 0 0-.3-1.8l-.1-.1a2 2 0 1 1 2.8-2.8l.1.1a1.7 1.7 0 0 0 1.8.3H9a1.7 1.7 0 0 0 1-1.5V3a2 2 0 1 1 4 0v.1a1.7 1.7 0 0 0 1 1.5 1.7 1.7 0 0 0 1.8-.3l.1-.1a2 2 0 1 1 2.8 2.8l-.1.1a1.7 1.7 0 0 0-.3 1.8V9a1.7 1.7 0 0 0 1.5 1H21a2 2 0 1 1 0 4h-.1a1.7 1.7 0 0 0-1.5 1z"
        ],
        ["scan"] = ["M4 8V6a2 2 0 0 1 2-2h2M16 4h2a2 2 0 0 1 2 2v2M20 16v2a2 2 0 0 1-2 2h-2M8 20H6a2 2 0 0 1-2-2v-2M4 12h16"],
        ["camera"] = ["M4 8h3l2-3h6l2 3h3v11H4z", Circle(12, 13, 3.5)],
        ["image"] = [Rect(3, 4, 18, 16, 2), Circle(9, 10, 2), "M21 16l-5-5-9 9"],
        ["edit"] = ["M4 20h4L19 9l-4-4L4 16z", "M13 7l4 4"],
        ["pen"] = ["M12 20h9", "M16.5 3.5a2.1 2.1 0 0 1 3 3L7 19l-4 1 1-4z"],
        ["trash"] = ["M4 7h16M9 7V4h6v3M6 7l1 13h10l1-13"],
        ["alert"] = [Circle(12, 12, 9), "M12 7v6M12 16.5v.5"],
        ["refresh"] = ["M20 11a8 8 0 1 0-2.3 5.7M20 5v6h-6"],
        ["check"] = ["M5 12l5 5 9-10"],
        ["plus"] = ["M12 5v14M5 12h14"],
        ["calendar"] = [Rect(4, 5, 16, 15, 2), "M4 10h16M9 3v4M15 3v4"],
        ["bulb"] = ["M9 18h6M10 21h4", "M12 3a6 6 0 0 0-3.5 10.9c.6.4 1 1.1 1 1.8V16h5v-.3c0-.7.4-1.4 1-1.8A6 6 0 0 0 12 3z"],
        ["arrowR"] = ["M5 12h14M13 6l6 6-6 6"],
        ["up"] = ["M12 19V5M6 11l6-6 6 6"],
        ["down"] = ["M12 5v14M6 13l6 6 6-6"],
        ["receipt"] = ["M6 3h12v18l-3-2-3 2-3-2-3 2z", "M9 8h6M9 12h6M9 16h3"],
        ["card"] = [Rect(3, 5, 18, 14, 2), "M3 10h18M7 15h3"],
        ["blur"] = [Circle(12, 12, 9), "M8 12h.01M12 12h.01M16 12h.01M12 8h.01M12 16h.01"],
        ["sun"] = [Circle(12, 12, 4), "M12 2v2M12 20v2M4.9 4.9l1.4 1.4M17.7 17.7l1.4 1.4M2 12h2M20 12h2M4.9 19.1l1.4-1.4M17.7 6.3l1.4-1.4"],
        ["zoom"] = [Circle(11, 11, 6.5), "M16 16l4.5 4.5M11 8v6M8 11h6"],
        ["mic"] = [Rect(9, 3, 6, 11, 3), "M5.5 11a6.5 6.5 0 0 0 13 0M12 17.5V21"],
        ["send"] = ["M12 19V5M6 11l6-6 6 6"],
        ["moon"] = ["M20 14.5A8 8 0 1 1 9.5 4a6.5 6.5 0 0 0 10.5 10.5z"],
        ["phone"] = [Rect(7, 2.5, 10, 19, 2.5), "M11 18.5h2"],
        ["coins"] = [Circle(9, 9, 5.5), "M14.5 9.6a5.5 5.5 0 1 1-5 5"],
        ["crop"] = ["M6 2v14a2 2 0 0 0 2 2h14M18 22V8a2 2 0 0 0-2-2H2"],
        ["userplus"] = [Circle(9, 8, 3.5), "M2.5 20a6.5 6.5 0 0 1 13 0M19 8v6M16 11h6"],
        ["sparkle"] = ["M12 3l1.8 5.2L19 10l-5.2 1.8L12 17l-1.8-5.2L5 10l5.2-1.8z", "M19 16l.7 1.8 1.8.7-1.8.7-.7 1.8-.7-1.8-1.8-.7 1.8-.7z"],
        ["Market"] = ["M3 4h2l2.5 11h11L21 7H7", Circle(9, 19.5, 1.5), Circle(17, 19.5, 1.5)],
        ["Yemek"] = ["M5 9h12v4a6 6 0 0 1-12 0z", "M17 10h1.5a2.5 2.5 0 0 1 0 5H17M8 3v3M12 3v3"],
        ["Ulaşım"] = [Rect(5, 3, 14, 15, 3), "M5 11h14M8 18v3M16 18v3"],
        ["Fatura"] = ["M13 3L5 14h6l-1 7 8-11h-6z"],
        ["Giyim"] = ["M8 4l-5 3 2 4 3-1v10h8V10l3 1 2-4-5-3a4 4 0 0 1-8 0z"],
        ["Diğer"] = [Circle(6, 12, 1), Circle(12, 12, 1), Circle(18, 12, 1)],
        ["Manav"] = ["M12 21c-4.5 0-7-3.5-7-8 0-3.5 2.5-6 5.5-6 .6 0 1 .2 1.5.4.5-.2.9-.4 1.5-.4 3 0 5.5 2.5 5.5 6 0 4.5-2.5 8-7 8z", "M12 7c0-2 1-3.5 3-4"],
        ["Şarküteri"] = ["M3 14l9-9 9 9-9 7z", "M8 13h.01M12 10h.01M14 15h.01"],
        ["corner"] = ["M2 32V16A14 14 0 0 1 16 2H32"]
    };

    private static readonly Dictionary<string, PathF[]> Cache = new();

    public static PathF[] Get(string name)
    {
        if (Cache.TryGetValue(name, out var cached))
        {
            return cached;
        }

        var definition = Definitions.GetValueOrDefault(name, Definitions["Diğer"]);
        var paths = definition.Select(SvgPath.Parse).ToArray();
        Cache[name] = paths;
        return paths;
    }
}

public sealed class IconView : GraphicsView, IDrawable
{
    private PathF[] paths;
    private Color color;
    private readonly float strokeWidth;
    private readonly float viewBox;

    public IconView(string name, double size = 24, Color? color = null, float strokeWidth = 1.9f, float viewBox = 24)
    {
        paths = Icons.Get(name);
        this.color = color ?? Theme.Text;
        this.strokeWidth = strokeWidth;
        this.viewBox = viewBox;
        Drawable = this;
        WidthRequest = size;
        HeightRequest = size;
        BackgroundColor = Colors.Transparent;
        InputTransparent = true;
        HorizontalOptions = LayoutOptions.Center;
        VerticalOptions = LayoutOptions.Center;
    }

    public void SetColor(Color value)
    {
        color = value;
        Invalidate();
    }

    public void SetIcon(string name)
    {
        paths = Icons.Get(name);
        Invalidate();
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        var scale = Math.Min(dirtyRect.Width, dirtyRect.Height) / viewBox;
        canvas.SaveState();
        canvas.Translate(dirtyRect.X + (dirtyRect.Width - viewBox * scale) / 2, dirtyRect.Y + (dirtyRect.Height - viewBox * scale) / 2);
        canvas.Scale(scale, scale);
        canvas.StrokeColor = color;
        canvas.StrokeSize = strokeWidth;
        canvas.StrokeLineCap = LineCap.Round;
        canvas.StrokeLineJoin = LineJoin.Round;
        foreach (var path in paths)
        {
            canvas.DrawPath(path);
        }

        canvas.RestoreState();
    }
}
