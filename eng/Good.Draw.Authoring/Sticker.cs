using Good.Draw.Core;
using Good.Draw.Rendering;
using SkiaSharp;
using static Good.Draw.Authoring.Shapes;

namespace Good.Draw.Authoring;

/// <summary>
/// A die-cut sticker: colored shapes with a darker outline of the same color and a white edge around everything.
/// It is scaled to fill a 512 square with 24 pixels to spare.
/// </summary>
public sealed class Sticker(string id, string title, string category, string description, bool tintable)
{
    public const int Side = 512;
    private const float Edge = 13;
    private static readonly SKColor Ink = new(0x34, 0x35, 0x48);
    private readonly List<(SKPath Path, SKColor? Fill, SKColor? Line, float Width)> _items = [];

    public string Id => id;

    public string Title => title;

    public string Category => category;

    public string Description => description;

    public bool Tintable => tintable;

    /// <summary>A filled shape.</summary>
    public Sticker F(SKPath path, string color, float outline = 7)
    {
        var c = SKColor.Parse(color);
        _items.Add((path, c, outline > 0 ? Darker(c) : null, outline));
        return this;
    }

    public Sticker F(string svg, string color, float outline = 7) => F(P(svg), color, outline);

    /// <summary>A line.</summary>
    public Sticker L(SKPath path, string color, float width = 7)
    {
        _items.Add((path, null, SKColor.Parse(color), width));
        return this;
    }

    public Sticker L(string svg, string color, float width = 7) => L(P(svg), color, width);

    public Sticker Eyes(double x, double y, double gap, double r = 9, bool smile = true)
    {
        foreach (var ex in new[] { x - (gap / 2), x + (gap / 2) })
        {
            _items.Add((Circle(ex, y, r), Ink, null, 0));
            _items.Add((Circle(ex + (r * .3), y - (r * .35), r * .33), SKColors.White, null, 0));
        }

        return smile ? L(FormattableString.Invariant($"M{x - (gap * .22)} {y + (gap * .34)}Q{x} {y + (gap * .6)} {x + (gap * .22)} {y + (gap * .34)}"), "#343548", 6) : this;
    }

    public SKBitmap Render() => Draw((canvas, silhouette) =>
    {
        using var paint = new SKPaint { IsAntialias = true, StrokeJoin = SKStrokeJoin.Round, StrokeCap = SKStrokeCap.Round };
        paint.Color = SKColors.White;
        paint.Style = SKPaintStyle.StrokeAndFill;
        paint.StrokeWidth = Edge * 2;
        canvas.DrawPath(silhouette, paint);
        foreach (var (path, fill, line, width) in _items)
        {
            if (fill is { } f)
            {
                paint.Style = SKPaintStyle.Fill;
                paint.Color = f;
                canvas.DrawPath(path, paint);
            }

            if (line is { } l)
            {
                paint.Style = SKPaintStyle.Stroke;
                paint.StrokeWidth = width;
                paint.Color = l;
                canvas.DrawPath(path, paint);
            }
        }
    });

    /// <summary>One solid shape with the inner lines left open, like a rubber stamp.</summary>
    public SKBitmap RenderMask() => Draw((canvas, _) =>
    {
        using var paint = new SKPaint { IsAntialias = true, StrokeJoin = SKStrokeJoin.Round, StrokeCap = SKStrokeCap.Round, Color = SKColors.White };
        using var stroke = new SKPaint { IsAntialias = true, IsStroke = true, StrokeJoin = SKStrokeJoin.Round, StrokeCap = SKStrokeCap.Round, Color = SKColors.White };
        using var clear = new SKPaint { IsAntialias = true, StrokeJoin = SKStrokeJoin.Round, StrokeCap = SKStrokeCap.Round, BlendMode = SKBlendMode.Clear };
        foreach (var (path, fill, line, width) in _items)
        {
            if (fill == Ink && Inside(path))
            {
                clear.Style = SKPaintStyle.Fill;
                canvas.DrawPath(path, clear);
                continue;
            }

            if (fill is not null)
            {
                canvas.DrawPath(path, paint);
            }

            // Lines that stand alone, such as strings and stems, have to stay; lines on a shape are cut out.
            if (fill is null && !Inside(path))
            {
                stroke.StrokeWidth = width;
                canvas.DrawPath(path, stroke);
            }
            else if (line is not null && (fill is not null || Inside(path)))
            {
                clear.Style = SKPaintStyle.Stroke;
                clear.StrokeWidth = Math.Max(width, 7);
                canvas.DrawPath(path, clear);
            }
        }
    });

    private static SKColor Darker(SKColor c)
    {
        c.ToHsl(out var h, out var s, out var l);
        return SKColor.FromHsl(h, Math.Min(s, 62), l * (l > 85 ? .72f : .66f));
    }

    private bool Inside(SKPath path)
    {
        using var measure = new SKPathMeasure(path);
        var middle = measure.GetPosition(measure.Length / 2);
        return _items.Any(i => i.Fill is not null && i.Fill != Ink && i.Path.Contains(middle.X, middle.Y));
    }

    private SKBitmap Draw(Action<SKCanvas, SKPath> draw)
    {
        using var outline = new SKPaint { Style = SKPaintStyle.Stroke, StrokeJoin = SKStrokeJoin.Round, StrokeCap = SKStrokeCap.Round };
        var silhouette = new SKPath();
        foreach (var (path, fill, line, width) in _items)
        {
            if (fill is not null)
            {
                silhouette = silhouette.Op(path, SKPathOp.Union);
            }

            if (line is not null)
            {
                outline.StrokeWidth = width;
                using var stroke = outline.GetFillPath(path);
                silhouette = silhouette.Op(stroke, SKPathOp.Union);
            }
        }

        var bounds = silhouette.TightBounds;
        bounds.Inflate(Edge, Edge);
        var scale = (Side - 50f) / Math.Max(bounds.Width, bounds.Height);
        var bitmap = Pixels.Create(Side, Side);
        using var canvas = new SKCanvas(bitmap);
        canvas.Translate(Side / 2f, Side / 2f);
        canvas.Scale(scale);
        canvas.Translate(-bounds.MidX, -bounds.MidY);
        draw(canvas, silhouette);
        canvas.Flush();
        return bitmap;
    }
}
