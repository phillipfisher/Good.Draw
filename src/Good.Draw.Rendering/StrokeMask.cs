using Good.Draw.Core;

namespace Good.Draw.Rendering;

/// <summary>
/// The area covered by one gesture. Every pixel keeps its highest coverage, so a stroke never gets darker or
/// thicker where its samples or its mirrored copies overlap, and the preview is exactly what is committed.
/// </summary>
internal sealed class StrokeMask(int width, int height)
{
    private readonly byte[] _coverage = new byte[width * height];
    private float[]? _arc;
    private PixelRect _used;

    /// <summary>Distance along the stroke of the last touch at each pixel; only filled for Rainbow.</summary>
    public float[] Arc => _arc ??= new float[width * height];

    public byte[] Coverage => _coverage;

    public void Clear()
    {
        for (var y = _used.Top; y < _used.Bottom; y++)
        {
            Array.Clear(_coverage, (y * width) + _used.Left, _used.Width);
            if (_arc is not null)
            {
                Array.Clear(_arc, (y * width) + _used.Left, _used.Width);
            }
        }

        _used = PixelRect.Empty;
    }

    /// <summary>Adds one round-ended piece in every transform and reports the changed rectangles.</summary>
    public void Add(StrokeSegment segment, double diameter, IReadOnlyList<Affine> transforms, uint? grainSeed, bool trackArc, List<PixelRect> changed)
    {
        foreach (var transform in transforms)
        {
            var from = transform.Apply(segment.From);
            var to = transform.Apply(segment.To);
            var rect = Stamp(from, to, segment, diameter / 2, grainSeed is null ? default : transform.Inverse(), grainSeed, trackArc ? Arc : null);
            if (!rect.IsEmpty)
            {
                changed.Add(rect);
                _used = _used.Union(rect);
            }
        }
    }

    /// <summary>Paper grain between 0 and 1 at an artwork position. Depends only on the position and the seed.</summary>
    private static double Grain(double x, double y, uint seed)
    {
        const double cell = 3.1;
        x = (x / cell) + 4096;
        y = (y / cell) + 4096;
        var ix = (int)x;
        var iy = (int)y;
        double fx = x - ix, fy = y - iy;
        fx = fx * fx * (3 - (2 * fx));
        fy = fy * fy * (3 - (2 * fy));
        var top = Hash(ix, iy, seed) + ((Hash(ix + 1, iy, seed) - Hash(ix, iy, seed)) * fx);
        var bottom = Hash(ix, iy + 1, seed) + ((Hash(ix + 1, iy + 1, seed) - Hash(ix, iy + 1, seed)) * fx);
        return top + ((bottom - top) * fy);
    }

    private static double Hash(int x, int y, uint seed)
    {
        var h = ((uint)x * 0x9E3779B1) ^ ((uint)y * 0x85EBCA77) ^ seed;
        h = (h ^ (h >> 15)) * 0x2C1B3C6D;
        h = (h ^ (h >> 12)) * 0x297A2D39;
        return ((h ^ (h >> 15)) & 0xFFFF) / 65535.0;
    }

    private PixelRect Stamp(Pt a, Pt b, StrokeSegment segment, double radius, Affine inverse, uint? seed, float[]? arc)
    {
        var reach = radius + 1;
        var rect = new PixelRect(
            (int)Math.Floor(Math.Min(a.X, b.X) - reach), (int)Math.Floor(Math.Min(a.Y, b.Y) - reach),
            (int)Math.Ceiling(Math.Max(a.X, b.X) + reach) + 1, (int)Math.Ceiling(Math.Max(a.Y, b.Y) + reach) + 1).Clip(width, height);
        double dx = b.X - a.X, dy = b.Y - a.Y, length2 = (dx * dx) + (dy * dy);
        double inner = Math.Max(0, radius - 0.5), outer = radius + 0.5, inner2 = inner * inner, outer2 = outer * outer;
        for (var y = rect.Top; y < rect.Bottom; y++)
        {
            var row = y * width;
            for (var x = rect.Left; x < rect.Right; x++)
            {
                double px = x - a.X, py = y - a.Y;
                var t = length2 == 0 ? 0 : Math.Clamp(((px * dx) + (py * dy)) / length2, 0, 1);
                double qx = px - (t * dx), qy = py - (t * dy), d2 = (qx * qx) + (qy * qy);
                if (d2 >= outer2)
                {
                    continue;
                }

                var cover = d2 <= inner2 ? 1 : outer - Math.Sqrt(d2);
                if (radius < 0.5)
                {
                    cover *= radius * 2;
                }

                if (seed is { } s)
                {
                    // Waxy pigment catches the high points of the paper, and thins toward the edge of the crayon.
                    var source = inverse.Apply(new Pt(x, y));
                    var edge = Math.Sqrt(d2) / outer;
                    var threshold = 0.27 + (0.30 * edge * edge * edge);
                    cover *= Math.Clamp((Grain(source.X, source.Y, s) - threshold) * 7, 0, 1);
                }

                var value = (byte)((cover * 255) + 0.5);
                var i = row + x;
                if (value > _coverage[i])
                {
                    _coverage[i] = value;
                }

                if (arc is not null && value > 0)
                {
                    var distance = (float)(segment.FromArc + (t * (segment.ToArc - segment.FromArc)));
                    if (distance > arc[i])
                    {
                        arc[i] = distance;
                    }
                }
            }
        }

        return rect;
    }
}
