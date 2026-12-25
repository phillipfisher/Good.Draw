using Good.Draw.Core;
using Good.Draw.Rendering;
using SkiaSharp;

namespace Good.Draw.Authoring;

/// <summary>
/// A coloring page as a stack of closed shapes on a 1000-unit square. Each shape hides what lies below it, in the
/// region map and in the line art alike, so the two always agree and neighbors meet under the ink.
/// </summary>
public sealed class ColoringPage(string id, string title, string tier, string category, string description, double stroke)
{
    public const int Side = 1536;
    private const float Unit = Side / 1000f;
    private readonly List<(SKPath Path, int Region, double Width, bool Solid)> _items = [];
    private readonly List<RegionLabel> _labels = [];

    public string Id => id;

    public string Title => title;

    public string Tier => tier;

    public string Category => category;

    public string Description => description;

    public IReadOnlyList<RegionLabel> Labels => _labels;

    /// <summary>The whole background. Always first.</summary>
    public ColoringPage Back(string label) => Add(label, Shapes.Rect(-10, -10, 1020, 1020), null, 0);

    /// <summary>A fillable shape. Shapes with the same label are one region on purpose.</summary>
    public ColoringPage R(string label, SKPath path, string? group = null) => Add(label, path, group, stroke);

    public ColoringPage R(string label, string svg, string? group = null) => R(label, Shapes.P(svg), group);

    /// <summary>Ink-only line.</summary>
    public ColoringPage Ink(SKPath path, double? width = null)
    {
        _items.Add((path, 0, width ?? stroke, false));
        return this;
    }

    public ColoringPage Ink(string svg, double? width = null) => Ink(Shapes.P(svg), width);

    public ColoringPage Dot(double x, double y, double r)
    {
        _items.Add((Shapes.Circle(x, y, r), 0, 0, true));
        return this;
    }

    /// <summary>Two eyes and a smile.</summary>
    public ColoringPage Face(double x, double y, double gap, double r, bool cheeks = false)
    {
        Dot(x - (gap / 2), y, r).Dot(x + (gap / 2), y, r);
        Ink(FormattableString.Invariant($"M{x - (gap * .28)} {y + (gap * .32)}Q{x} {y + (gap * .62)} {x + (gap * .28)} {y + (gap * .32)}"), stroke * .75);
        return this;
    }

    public (SKBitmap Line, ushort[] Regions) Render()
    {
        var line = Pixels.Create(Side, Side);
        using var ids = Pixels.Create(Side, Side);
        using var lineCanvas = new SKCanvas(line);
        using var idCanvas = new SKCanvas(ids);
        lineCanvas.Scale(Unit);
        idCanvas.Scale(Unit);
        using var erase = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Clear };
        using var ink = new SKPaint { IsAntialias = true, Color = new SKColor(0x30, 0x33, 0x45), StrokeCap = SKStrokeCap.Round, StrokeJoin = SKStrokeJoin.Round };
        using var flat = new SKPaint { IsAntialias = false };
        foreach (var (path, region, width, solid) in _items)
        {
            if (region > 0)
            {
                lineCanvas.DrawPath(path, erase);
                flat.Color = new SKColor((byte)(region & 255), (byte)(region >> 8), 0);
                idCanvas.DrawPath(path, flat);
            }

            if (solid || width > 0)
            {
                ink.Style = solid ? SKPaintStyle.Fill : SKPaintStyle.Stroke;
                ink.StrokeWidth = (float)(width / Unit);
                lineCanvas.DrawPath(path, ink);
            }
        }

        lineCanvas.Flush();
        idCanvas.Flush();
        return (line, Array.ConvertAll(Pixels.Span(ids).ToArray(), p => (ushort)(p & 0xFFFF)));
    }

    private ColoringPage Add(string label, SKPath path, string? group, double width)
    {
        var region = _labels.FirstOrDefault(l => l.FallbackLabel == label);
        if (region is null)
        {
            var number = _labels.Count + 1;
            region = new RegionLabel(number, $"Region_{id.Replace('-', '_')}_{number}", label, group);
            _labels.Add(region);
        }

        _items.Add((path, region.Id, width, false));
        return this;
    }
}
