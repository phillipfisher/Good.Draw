namespace Good.Draw.Core;

/// <summary>The seven Mirror Magic patterns. IDs are stored in artwork files.</summary>
public static class Symmetry
{
    public const string Default = "mirror";

    public static IReadOnlyList<string> Presets { get; } = ["mirror", "up-down", "four-corners", "pinwheel-4", "flower-6", "star-8", "kaleidoscope"];

    public static IReadOnlyList<Affine> None { get; } = [Affine.Identity];

    /// <summary>All transforms of a pattern around the pixel center ((w-1)/2, (h-1)/2). The identity is first.</summary>
    public static IReadOnlyList<Affine> Transforms(string preset, int width, int height)
    {
        double cx = (width - 1) / 2.0, cy = (height - 1) / 2.0;
        var mirror = new Affine(-1, 0, 0, 1, width - 1, 0);
        var flip = new Affine(1, 0, 0, -1, 0, height - 1);
        return preset switch
        {
            "mirror" => [Affine.Identity, mirror],
            "up-down" => [Affine.Identity, flip],
            "four-corners" => [Affine.Identity, mirror, flip, Rotate(180)],
            "pinwheel-4" => Turns(4),
            "flower-6" => Turns(6),
            "star-8" => Turns(8),
            "kaleidoscope" => [.. Turns(4), .. Turns(4).Select(t => Then(mirror, t))],
            _ => throw new ArgumentException("Unknown pattern.", nameof(preset)),
        };

        IReadOnlyList<Affine> Turns(int count) => [.. Enumerable.Range(0, count).Select(i => Rotate(360.0 * i / count))];

        Affine Rotate(double degrees)
        {
            var (sin, cos) = degrees switch
            {
                0 => (0.0, 1.0),
                90 => (1.0, 0.0),
                180 => (0.0, -1.0),
                270 => (-1.0, 0.0),
                _ => Math.SinCos(degrees * Math.PI / 180),
            };
            return new Affine(cos, sin, -sin, cos, cx - (cos * cx) + (sin * cy), cy - (sin * cx) - (cos * cy));
        }
    }

    private static Affine Then(Affine first, Affine second)
    {
        var origin = second.Apply(first.Apply(new Pt(0, 0)));
        var x = second.Apply(first.Apply(new Pt(1, 0))) - origin;
        var y = second.Apply(first.Apply(new Pt(0, 1))) - origin;
        return new Affine(x.X, x.Y, y.X, y.Y, origin.X, origin.Y);
    }
}
