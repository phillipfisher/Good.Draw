using SkiaSharp;

namespace Good.Draw.Authoring;

/// <summary>Vector building blocks. Angles are degrees; 0 points right and 90 points down.</summary>
public static class Shapes
{
    public static SKPath P(string svg) => SKPath.ParseSvgPathData(svg) ?? throw new FormatException(svg);

    public static SKPath Circle(double x, double y, double r) => Ellipse(x, y, r, r);

    public static SKPath Ellipse(double x, double y, double rx, double ry, double turn = 0)
    {
        using var b = new SKPathBuilder();
        b.AddOval(new SKRect((float)(x - rx), (float)(y - ry), (float)(x + rx), (float)(y + ry)));
        return Turn(b.Detach(), turn, x, y);
    }

    public static SKPath Rect(double x, double y, double w, double h, double r = 0)
    {
        using var b = new SKPathBuilder();
        b.AddRoundRect(new SKRoundRect(new SKRect((float)x, (float)y, (float)(x + w), (float)(y + h)), (float)r));
        return b.Detach();
    }

    public static SKPath Poly(params double[] xy)
    {
        using var b = new SKPathBuilder();
        b.MoveTo((float)xy[0], (float)xy[1]);
        for (var i = 2; i < xy.Length; i += 2)
        {
            b.LineTo((float)xy[i], (float)xy[i + 1]);
        }

        b.Close();
        return b.Detach();
    }

    /// <summary>A closed smooth outline through all points.</summary>
    public static SKPath Blob(params double[] xy) => Spline(xy, true);

    /// <summary>An open smooth line through all points.</summary>
    public static SKPath Curve(params double[] xy) => Spline(xy, false);

    public static SKPath Star(double x, double y, double outer, double inner, int points = 5, double turn = -90)
    {
        var xy = new double[points * 4];
        for (var i = 0; i < points * 2; i++)
        {
            var (px, py) = At(x, y, i % 2 == 0 ? outer : inner, turn + (180.0 * i / points));
            xy[i * 2] = px;
            xy[(i * 2) + 1] = py;
        }

        return Poly(xy);
    }

    /// <summary>Rounds the corners of a polygon.</summary>
    public static SKPath Soft(SKPath path, double radius)
    {
        using var paint = new SKPaint { PathEffect = SKPathEffect.CreateCorner((float)radius), Style = SKPaintStyle.Fill };
        return paint.GetFillPath(path)!;
    }

    /// <summary>A round-ended petal that starts at a point and grows outward.</summary>
    public static SKPath Petal(double x, double y, double length, double width, double angle, double start = 0)
    {
        double s = start, l = length, w = width / 2;
        return Place(P(FormattableString.Invariant($"M{s} 0C{s + (l * .15)} {-w * .75} {s + (l * .45)} {-w * 1.15} {s + (l * .75)} {-w}C{s + (l * 1.08)} {-w * .8} {s + (l * 1.08)} {w * .8} {s + (l * .75)} {w}C{s + (l * .45)} {w * 1.15} {s + (l * .15)} {w * .75} {s} 0Z")), x, y, 1, angle);
    }

    /// <summary>A pointed leaf that starts at a point and grows outward.</summary>
    public static SKPath Leaf(double x, double y, double length, double width, double angle)
    {
        double l = length, w = width * .66;
        return Place(P(FormattableString.Invariant($"M0 0C{l * .2} {-w} {l * .65} {-w} {l} 0C{l * .65} {w} {l * .2} {w} 0 0Z")), x, y, 1, angle);
    }

    public static SKPath Vein(double x, double y, double length, double angle, double from = .12, double to = .8)
    {
        var (ax, ay) = At(x, y, length * from, angle);
        var (bx, by) = At(x, y, length * to, angle);
        return Line(ax, ay, bx, by);
    }

    public static SKPath Line(params double[] xy)
    {
        using var b = new SKPathBuilder();
        b.MoveTo((float)xy[0], (float)xy[1]);
        for (var i = 2; i < xy.Length; i += 2)
        {
            b.LineTo((float)xy[i], (float)xy[i + 1]);
        }

        return b.Detach();
    }

    /// <summary>A puffy cloud, w wide, with its flat bottom at y.</summary>
    public static SKPath Cloud(double x, double y, double w) => Place(
        P("M-46 0C-62 0 -62 -24 -44 -25C-44 -44 -20 -50 -12 -37C-4 -56 28 -52 28 -30C48 -36 62 -8 42 0Z"), x, y, w / 110, 0);

    /// <summary>Part of a ring between two radii and two angles.</summary>
    public static SKPath Sector(double x, double y, double inner, double outer, double from, double to)
    {
        using var b = new SKPathBuilder();
        var o = new SKRect((float)(x - outer), (float)(y - outer), (float)(x + outer), (float)(y + outer));
        b.ArcTo(o, (float)from, (float)(to - from), true);
        if (inner > 0)
        {
            b.ArcTo(new SKRect((float)(x - inner), (float)(y - inner), (float)(x + inner), (float)(y + inner)), (float)to, (float)(from - to), false);
        }
        else
        {
            b.LineTo((float)x, (float)y);
        }

        b.Close();
        return b.Detach();
    }

    public static SKPath Arc(double x, double y, double r, double from, double to)
    {
        using var b = new SKPathBuilder();
        b.ArcTo(new SKRect((float)(x - r), (float)(y - r), (float)(x + r), (float)(y + r)), (float)from, (float)(to - from), true);
        return b.Detach();
    }

    public static SKPath Heart(double x, double y, double size) => Place(P("M0 42C-70 0 -52 -48 -24 -48C-8 -48 0 -36 0 -28C0 -36 8 -48 24 -48C52 -48 70 0 0 42Z"), x, y, size / 100, 0);

    public static SKPath Crescent(double x, double y, double r, double turn = 0) =>
        Turn(Circle(x, y, r).Op(Circle(x + (r * .5), y - (r * .12), r * .82), SKPathOp.Difference), turn, x, y);

    public static SKPath And(this SKPath a, SKPath b) => a.Op(b, SKPathOp.Intersect);

    public static SKPath Minus(this SKPath a, SKPath b) => a.Op(b, SKPathOp.Difference);

    public static SKPath Plus(this SKPath a, SKPath b) => a.Op(b, SKPathOp.Union);

    /// <summary>Scale, turn, then move.</summary>
    public static SKPath Place(this SKPath path, double x, double y, double scale = 1, double turn = 0, bool flip = false)
    {
        var m = SKMatrix.CreateScale((float)(flip ? -scale : scale), (float)scale)
            .PostConcat(SKMatrix.CreateRotationDegrees((float)turn))
            .PostConcat(SKMatrix.CreateTranslation((float)x, (float)y));
        return Map(path, m);
    }

    public static SKPath Turn(this SKPath path, double degrees, double x, double y) =>
        degrees == 0 ? path : Map(path, SKMatrix.CreateRotationDegrees((float)degrees, (float)x, (float)y));

    /// <summary>The mirror image across a vertical line.</summary>
    public static SKPath Flip(this SKPath path, double x) => Map(path, SKMatrix.CreateScale(-1, 1, (float)x, 0));

    public static SKPath Map(SKPath path, SKMatrix m)
    {
        using var b = new SKPathBuilder();
        b.AddPath(path, m);
        return b.Detach();
    }

    public static (double X, double Y) At(double x, double y, double r, double degrees)
    {
        var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
        return (x + (r * cos), y + (r * sin));
    }

    private static SKPath Spline(double[] xy, bool closed)
    {
        var n = xy.Length / 2;
        using var b = new SKPathBuilder();
        b.MoveTo((float)xy[0], (float)xy[1]);
        for (var i = 0; i < (closed ? n : n - 1); i++)
        {
            var (ax, ay) = Pt(i - 1);
            var (bx, by) = Pt(i);
            var (cx, cy) = Pt(i + 1);
            var (dx, dy) = Pt(i + 2);
            b.CubicTo((float)(bx + ((cx - ax) / 6)), (float)(by + ((cy - ay) / 6)), (float)(cx - ((dx - bx) / 6)), (float)(cy - ((dy - by) / 6)), (float)cx, (float)cy);
        }

        if (closed)
        {
            b.Close();
        }

        return b.Detach();

        (double X, double Y) Pt(int i)
        {
            i = closed ? (i + n) % n : Math.Clamp(i, 0, n - 1);
            return (xy[i * 2], xy[(i * 2) + 1]);
        }
    }
}
