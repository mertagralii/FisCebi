using System.Globalization;
using System.Text.RegularExpressions;

namespace ReceiptPocket.Controls;

public static partial class SvgPath
{
    [GeneratedRegex(@"[A-Za-z]|-?(?:\d+\.?\d*|\.\d+)")]
    private static partial Regex TokenPattern();

    public static string Circle(double cx, double cy, double r) => FormattableString.Invariant(
        $"M{cx - r} {cy}a{r} {r} 0 1 0 {2 * r} 0a{r} {r} 0 1 0 {-2 * r} 0z");

    public static string Rect(double x, double y, double w, double h, double r) => FormattableString.Invariant(
        $"M{x + r} {y}H{x + w - r}a{r} {r} 0 0 1 {r} {r}V{y + h - r}a{r} {r} 0 0 1 {-r} {r}H{x + r}a{r} {r} 0 0 1 {-r} {-r}V{y + r}a{r} {r} 0 0 1 {r} {-r}z");

    public static PathF Parse(string data)
    {
        var path = new PathF();
        var tokens = TokenPattern().Matches(data).Select(m => m.Value).ToList();
        var index = 0;
        var command = 'M';
        var previous = ' ';
        float x = 0, y = 0, startX = 0, startY = 0, controlX = 0, controlY = 0;

        bool IsCommand(int i) => i < tokens.Count && char.IsLetter(tokens[i][0]);
        float Next() => float.Parse(tokens[index++], CultureInfo.InvariantCulture);

        while (index < tokens.Count)
        {
            if (IsCommand(index))
            {
                command = tokens[index++][0];
            }

            var relative = char.IsLower(command);
            var ox = relative ? x : 0;
            var oy = relative ? y : 0;
            var upper = char.ToUpperInvariant(command);

            switch (upper)
            {
                case 'M':
                    x = Next() + ox;
                    y = Next() + oy;
                    path.MoveTo(x, y);
                    startX = x;
                    startY = y;
                    command = relative ? 'l' : 'L';
                    break;
                case 'L':
                    x = Next() + ox;
                    y = Next() + oy;
                    path.LineTo(x, y);
                    break;
                case 'H':
                    x = Next() + ox;
                    path.LineTo(x, y);
                    break;
                case 'V':
                    y = Next() + oy;
                    path.LineTo(x, y);
                    break;
                case 'C':
                {
                    var x1 = Next() + ox;
                    var y1 = Next() + oy;
                    controlX = Next() + ox;
                    controlY = Next() + oy;
                    x = Next() + ox;
                    y = Next() + oy;
                    path.CurveTo(x1, y1, controlX, controlY, x, y);
                    break;
                }
                case 'S':
                {
                    var x1 = previous is 'C' or 'S' ? 2 * x - controlX : x;
                    var y1 = previous is 'C' or 'S' ? 2 * y - controlY : y;
                    controlX = Next() + ox;
                    controlY = Next() + oy;
                    x = Next() + ox;
                    y = Next() + oy;
                    path.CurveTo(x1, y1, controlX, controlY, x, y);
                    break;
                }
                case 'Q':
                {
                    var qx = Next() + ox;
                    var qy = Next() + oy;
                    x = Next() + ox;
                    y = Next() + oy;
                    path.QuadTo(qx, qy, x, y);
                    break;
                }
                case 'A':
                {
                    var rx = Math.Abs(Next());
                    var ry = Math.Abs(Next());
                    Next();
                    var large = Next() != 0;
                    var sweep = Next() != 0;
                    var endX = Next() + ox;
                    var endY = Next() + oy;
                    ArcTo(path, x, y, rx, ry, large, sweep, endX, endY);
                    x = endX;
                    y = endY;
                    break;
                }
                case 'Z':
                    path.Close();
                    x = startX;
                    y = startY;
                    if (index < tokens.Count && !IsCommand(index))
                    {
                        return path;
                    }

                    break;
                default:
                    return path;
            }

            previous = upper;
        }

        return path;
    }

    private static void ArcTo(PathF path, float x1, float y1, double rx, double ry, bool large, bool sweep, float x2, float y2)
    {
        if (rx == 0 || ry == 0 || (x1 == x2 && y1 == y2))
        {
            path.LineTo(x2, y2);
            return;
        }

        var dx = (x1 - x2) / 2.0;
        var dy = (y1 - y2) / 2.0;
        var lambda = dx * dx / (rx * rx) + dy * dy / (ry * ry);
        if (lambda > 1)
        {
            var scale = Math.Sqrt(lambda);
            rx *= scale;
            ry *= scale;
        }

        var rxs = rx * rx;
        var rys = ry * ry;
        var numerator = rxs * rys - rxs * dy * dy - rys * dx * dx;
        var denominator = rxs * dy * dy + rys * dx * dx;
        var coefficient = Math.Sqrt(Math.Max(0, numerator / denominator)) * (large == sweep ? -1 : 1);
        var centerPrimeX = coefficient * rx * dy / ry;
        var centerPrimeY = coefficient * -ry * dx / rx;
        var centerX = centerPrimeX + (x1 + x2) / 2.0;
        var centerY = centerPrimeY + (y1 + y2) / 2.0;
        var theta1 = Math.Atan2((dy - centerPrimeY) / ry, (dx - centerPrimeX) / rx);
        var theta2 = Math.Atan2((-dy - centerPrimeY) / ry, (-dx - centerPrimeX) / rx);
        var delta = theta2 - theta1;
        if (sweep && delta < 0)
        {
            delta += 2 * Math.PI;
        }
        else if (!sweep && delta > 0)
        {
            delta -= 2 * Math.PI;
        }

        var segments = Math.Max(1, (int)Math.Ceiling(Math.Abs(delta) / (Math.PI / 2)));
        var step = delta / segments;
        var tangent = 4.0 / 3.0 * Math.Tan(step / 4);
        var angle = theta1;
        for (var i = 0; i < segments; i++)
        {
            var cos1 = Math.Cos(angle);
            var sin1 = Math.Sin(angle);
            var next = angle + step;
            var cos2 = Math.Cos(next);
            var sin2 = Math.Sin(next);
            path.CurveTo(
                (float)(centerX + rx * (cos1 - tangent * sin1)), (float)(centerY + ry * (sin1 + tangent * cos1)),
                (float)(centerX + rx * (cos2 + tangent * sin2)), (float)(centerY + ry * (sin2 - tangent * cos2)),
                (float)(centerX + rx * cos2), (float)(centerY + ry * sin2));
            angle = next;
        }
    }
}
