namespace Good.Draw.Core;

public readonly record struct Pt(double X, double Y)
{
    public bool IsFinite => double.IsFinite(X) && double.IsFinite(Y);

    public static Pt operator +(Pt a, Pt b) => new(a.X + b.X, a.Y + b.Y);

    public static Pt operator -(Pt a, Pt b) => new(a.X - b.X, a.Y - b.Y);

    public static Pt operator *(Pt a, double k) => new(a.X * k, a.Y * k);

    public static Pt Mid(Pt a, Pt b) => new((a.X + b.X) / 2, (a.Y + b.Y) / 2);

    public double DistanceTo(Pt other) => Math.Sqrt(((X - other.X) * (X - other.X)) + ((Y - other.Y) * (Y - other.Y)));
}

/// <summary>Half-open pixel rectangle.</summary>
public readonly record struct PixelRect(int Left, int Top, int Right, int Bottom)
{
    public static PixelRect Empty => default;

    public bool IsEmpty => Right <= Left || Bottom <= Top;

    public int Width => Right - Left;

    public int Height => Bottom - Top;

    public PixelRect Union(PixelRect o) => IsEmpty ? o : o.IsEmpty ? this
        : new(Math.Min(Left, o.Left), Math.Min(Top, o.Top), Math.Max(Right, o.Right), Math.Max(Bottom, o.Bottom));

    public PixelRect Clip(int width, int height)
    {
        var r = new PixelRect(Math.Clamp(Left, 0, width), Math.Clamp(Top, 0, height), Math.Clamp(Right, 0, width), Math.Clamp(Bottom, 0, height));
        return r.IsEmpty ? Empty : r;
    }
}

/// <summary>An affine map: x' = A x + C y + E, y' = B x + D y + F.</summary>
public readonly record struct Affine(double A, double B, double C, double D, double E, double F)
{
    public static Affine Identity => new(1, 0, 0, 1, 0, 0);

    public Pt Apply(Pt p) => new((A * p.X) + (C * p.Y) + E, (B * p.X) + (D * p.Y) + F);

    public double Determinant => (A * D) - (B * C);

    public Affine Inverse()
    {
        var k = 1 / Determinant;
        double a = D * k, b = -B * k, c = -C * k, d = A * k;
        return new Affine(a, b, c, d, -((a * E) + (c * F)), -((b * E) + (d * F)));
    }
}

/// <summary>Maps art to the view. Zoom 1 is the whole paper. Units are whatever the view uses.</summary>
public sealed class Viewport(int artWidth, int artHeight)
{
    public const double MaxZoom = 4;
    private double _viewWidth = 1;
    private double _viewHeight = 1;
    private Pt _center = new(artWidth / 2.0, artHeight / 2.0);

    public double Margin { get; set; } = 8;

    /// <summary>The number of view units in 48 logical units.</summary>
    public double MinimumVisible { get; set; } = 48;

    public double Zoom { get; private set; } = 1;

    public double Scale => FitScale * Zoom;

    public bool IsFit => Zoom == 1 && _center == new Pt(artWidth / 2.0, artHeight / 2.0);

    private double FitScale => Math.Max(0.01, Math.Min((_viewWidth - (2 * Margin)) / artWidth, (_viewHeight - (2 * Margin)) / artHeight));

    public Pt ToView(Pt art) => new(((art.X - _center.X) * Scale) + (_viewWidth / 2), ((art.Y - _center.Y) * Scale) + (_viewHeight / 2));

    public Pt ToArt(Pt view) => new(((view.X - (_viewWidth / 2)) / Scale) + _center.X, ((view.Y - (_viewHeight / 2)) / Scale) + _center.Y);

    public bool Contains(Pt art) => art.X >= 0 && art.Y >= 0 && art.X < artWidth && art.Y < artHeight;

    /// <summary>Keeps the zoom and the art under the view center.</summary>
    public void Resize(double width, double height)
    {
        if (width > 0 && height > 0 && double.IsFinite(width) && double.IsFinite(height))
        {
            _viewWidth = width;
            _viewHeight = height;
            Clamp();
        }
    }

    public void Fit()
    {
        Zoom = 1;
        _center = new Pt(artWidth / 2.0, artHeight / 2.0);
    }

    public void ZoomAt(Pt view, double factor)
    {
        if (!view.IsFinite || !double.IsFinite(factor) || factor <= 0)
        {
            return;
        }

        var anchor = ToArt(view);
        Zoom = Math.Clamp(Zoom * factor, 1, MaxZoom);
        _center += anchor - ToArt(view);
        Clamp();
    }

    public void PanBy(Pt delta)
    {
        if (delta.IsFinite)
        {
            _center -= delta * (1 / Scale);
            Clamp();
        }
    }

    private void Clamp()
    {
        _center = new Pt(Limit(_center.X, artWidth, _viewWidth), Limit(_center.Y, artHeight, _viewHeight));

        double Limit(double center, double art, double view)
        {
            var visible = Math.Min(Math.Max(art * Scale * 0.2, MinimumVisible), Math.Min(art * Scale, view)) / Scale;
            var half = view / 2 / Scale;
            return Math.Clamp(center, visible - half, art - visible + half);
        }
    }
}
