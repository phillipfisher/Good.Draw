using System.Globalization;

namespace Good.Draw.Core;

/// <summary>An opaque sRGB color.</summary>
public readonly record struct Rgb(byte R, byte G, byte B)
{
    public static Rgb Parse(string text) => TryParse(text, out var color) ? color : throw new FormatException("Expected #RRGGBB.");

    public static bool TryParse(string? text, out Rgb color)
    {
        color = default;
        if (text is not { Length: 7 } || text[0] != '#' || !uint.TryParse(text.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var v))
        {
            return false;
        }

        color = new Rgb((byte)(v >> 16), (byte)(v >> 8), (byte)v);
        return true;
    }

    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"#{R:X2}{G:X2}{B:X2}");

    /// <summary>Hue 0-360, saturation and lightness 0-1.</summary>
    public static Rgb FromHsl(double hue, double saturation, double lightness)
    {
        hue = ((hue % 360) + 360) % 360;
        saturation = Math.Clamp(saturation, 0, 1);
        lightness = Math.Clamp(lightness, 0, 1);
        var a = saturation * Math.Min(lightness, 1 - lightness);
        return new Rgb(Channel(0), Channel(8), Channel(4));

        byte Channel(int n)
        {
            var k = (n + (hue / 30)) % 12;
            return (byte)Math.Round(255 * (lightness - (a * Math.Max(-1, Math.Min(Math.Min(k - 3, 9 - k), 1)))));
        }
    }

    public (double Hue, double Saturation, double Lightness) ToHsl()
    {
        double r = R / 255.0, g = G / 255.0, b = B / 255.0;
        double max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), l = (max + min) / 2, d = max - min;
        if (d == 0)
        {
            return (0, 0, l);
        }

        var s = d / (1 - Math.Abs((2 * l) - 1));
        var h = max == r ? ((g - b) / d) % 6 : max == g ? ((b - r) / d) + 2 : ((r - g) / d) + 4;
        return (((h * 60) + 360) % 360, s, l);
    }

    public double Luminance
    {
        get
        {
            return (0.2126 * Linear(R)) + (0.7152 * Linear(G)) + (0.0722 * Linear(B));

            static double Linear(byte c)
            {
                var v = c / 255.0;
                return v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
            }
        }
    }

    public double ContrastWith(Rgb other)
    {
        double a = Luminance, b = other.Luminance;
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    /// <summary>Black or white, whichever is easier to see on this color.</summary>
    public Rgb CheckMark => ContrastWith(new Rgb(0, 0, 0)) >= ContrastWith(new Rgb(255, 255, 255)) ? new Rgb(0, 0, 0) : new Rgb(255, 255, 255);
}

/// <param name="Key">Resource key of the localized name.</param>
/// <param name="Name">English fallback.</param>
/// <param name="Color">The color.</param>
public sealed record Swatch(string Key, string Name, Rgb Color);

public static class Palette
{
    public static IReadOnlyList<Swatch> Colors { get; } =
    [
        S("Red", "#E84E4D"), S("Orange", "#F28A35"), S("Yellow", "#F7CF42"), S("Lime", "#A5C94B"), S("Green", "#38A65D"),
        S("Teal", "#26ADA6"), S("Sky", "#63C5E8"), S("Blue", "#365CC4"), S("Indigo", "#5F64B5"), S("Purple", "#935AC1"),
        S("Pink", "#F184AD"), S("Peach", "#F7B28F"), S("Lavender", "#C3B2E7"), S("Mint", "#A9DFC5"), S("Pale yellow", "#FAE7A0"),
        S("White", "#FFFFFF"), S("Cream", "#F4E7CB"), S("Brown", "#A46B47"), S("Gray", "#818895"), S("Black", "#242632"),
    ];

    /// <summary>First ten bright colors plus white and black.</summary>
    public static IReadOnlyList<Swatch> LittleHands { get; } = [.. Colors.Take(10), Colors[15], Colors[19]];

    public static IReadOnlyList<Swatch> Papers { get; } =
    [
        new("Paper_White", "White", Rgb.Parse("#FFFFFF")), new("Paper_Cream", "Cream", Rgb.Parse("#FFF6E4")), new("Paper_Sky", "Sky", Rgb.Parse("#E7F4FB")),
        new("Paper_Blush", "Blush", Rgb.Parse("#FCE7EF")), new("Paper_Midnight", "Midnight", Rgb.Parse("#242632")),
    ];

    public static Rgb Default { get; } = Rgb.Parse("#365CC4");

    public static Rgb White { get; } = new(255, 255, 255);

    public static Swatch? Find(Rgb color) => Colors.FirstOrDefault(s => s.Color == color);

    /// <summary>Most recent first, no duplicates, at most eight.</summary>
    public static IReadOnlyList<Rgb> AddRecent(IReadOnlyList<Rgb> recent, Rgb color) => [color, .. recent.Where(c => c != color).Take(7)];

    private static Swatch S(string name, string hex) => new("Color_" + name.Replace(" ", string.Empty, StringComparison.Ordinal), name, Rgb.Parse(hex));
}
