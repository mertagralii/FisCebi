namespace ReceiptPocket.Controls;

public sealed class DonutView : GraphicsView, IDrawable
{
    private readonly IReadOnlyList<(Color Color, double Fraction)> segments;
    private readonly float thickness;
    private double progress;

    public DonutView(IReadOnlyList<(Color Color, double Fraction)> segments, double size = 168, float thickness = 20)
    {
        this.segments = segments;
        this.thickness = thickness;
        Drawable = this;
        WidthRequest = size;
        HeightRequest = size;
        BackgroundColor = Colors.Transparent;
        InputTransparent = true;
    }

    public void AnimateIn()
    {
        _ = Motion.Run(this, "sweep", t =>
        {
            progress = t;
            Invalidate();
        }, 900);
    }

    public void ShowComplete()
    {
        progress = 1;
        Invalidate();
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        var size = Math.Min(dirtyRect.Width, dirtyRect.Height);
        var radius = size / 2 - thickness / 2 - 6;
        var centerX = dirtyRect.Center.X;
        var centerY = dirtyRect.Center.Y;
        var box = new RectF(centerX - radius, centerY - radius, radius * 2, radius * 2);

        canvas.StrokeSize = thickness;
        canvas.StrokeLineCap = LineCap.Butt;
        canvas.StrokeColor = Theme.Divider;
        canvas.DrawEllipse(box);

        var gap = segments.Count > 1 ? (float)(3 / (2 * Math.PI * radius) * 360) : 0f;
        var limit = 360 * progress;
        double start = 0;
        foreach (var (color, fraction) in segments)
        {
            var sweep = 360 * fraction;
            var visibleEnd = Math.Min(start + sweep - gap, limit);
            if (visibleEnd > start && fraction > 0)
            {
                canvas.StrokeColor = color;
                canvas.DrawArc(box, (float)(90 - start), (float)(90 - visibleEnd), true, false);
            }

            start += sweep;
        }
    }
}
