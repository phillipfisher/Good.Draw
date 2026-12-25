namespace Good.Draw.Core;

public enum ArtMode
{
    FreeDraw,
    ColoringBook,
    LearnToDraw,
    MirrorMagic,
    StampsStickers,
}

/// <summary>Stable strings used in saved files. Never rename them.</summary>
public static class ArtModes
{
    private static readonly string[] Ids = ["free-draw", "coloring-book", "learn-to-draw", "mirror-magic", "stamps-stickers"];

    public static IReadOnlyList<ArtMode> All { get; } = Enum.GetValues<ArtMode>();

    public static string Id(this ArtMode mode) => Ids[(int)mode];

    public static bool TryParse(string? id, out ArtMode mode)
    {
        var index = Array.IndexOf(Ids, id);
        mode = (ArtMode)Math.Max(index, 0);
        return index >= 0;
    }
}

public enum ToolKind
{
    Brush,
    Crayon,
    Marker,
    Pencil,
    Rainbow,
    Eraser,
    Fill,
    Sticker,
    Hand,
}

public enum ToolSize
{
    Small,
    Medium,
    Large,
}

public static class Tools
{
    private static readonly ToolKind[] Strokes = [ToolKind.Brush, ToolKind.Crayon, ToolKind.Marker, ToolKind.Pencil, ToolKind.Rainbow, ToolKind.Eraser];

    public static bool IsStroke(this ToolKind tool) => Array.IndexOf(Strokes, tool) >= 0;

    /// <summary>Rainbow, Eraser and Hand ignore the selected color.</summary>
    public static bool UsesColor(this ToolKind tool) => tool is not (ToolKind.Rainbow or ToolKind.Eraser or ToolKind.Hand);

    /// <summary>Width in artwork pixels, or the longest side for a sticker.</summary>
    public static float Width(this ToolKind tool, ToolSize size) => (tool, size) switch
    {
        (ToolKind.Pencil, ToolSize.Small) => 3,
        (ToolKind.Pencil, ToolSize.Medium) => 7,
        (ToolKind.Pencil, _) => 15,
        (ToolKind.Marker, ToolSize.Small) => 14,
        (ToolKind.Marker, ToolSize.Medium) => 36,
        (ToolKind.Marker, _) => 84,
        (ToolKind.Eraser, ToolSize.Small) => 12,
        (ToolKind.Eraser, ToolSize.Medium) => 36,
        (ToolKind.Eraser, _) => 96,
        (ToolKind.Sticker, ToolSize.Small) => 96,
        (ToolKind.Sticker, ToolSize.Medium) => 180,
        (ToolKind.Sticker, _) => 300,
        (_, ToolSize.Small) => 8,
        (_, ToolSize.Medium) => 24,
        _ => 64,
    };

    /// <summary>Every tool offered in a mode, in toolbar order. Mirror Magic has no fill.</summary>
    public static IReadOnlyList<ToolKind> For(ArtMode mode) => mode switch
    {
        ArtMode.ColoringBook => [ToolKind.Fill, ToolKind.Brush, ToolKind.Crayon, ToolKind.Marker, ToolKind.Pencil, ToolKind.Rainbow, ToolKind.Eraser, ToolKind.Sticker],
        ArtMode.MirrorMagic => [ToolKind.Brush, ToolKind.Crayon, ToolKind.Marker, ToolKind.Pencil, ToolKind.Rainbow, ToolKind.Eraser, ToolKind.Sticker],
        ArtMode.StampsStickers => [ToolKind.Sticker, ToolKind.Brush, ToolKind.Crayon, ToolKind.Marker, ToolKind.Pencil, ToolKind.Rainbow, ToolKind.Eraser, ToolKind.Fill],
        _ => [ToolKind.Brush, ToolKind.Crayon, ToolKind.Marker, ToolKind.Pencil, ToolKind.Rainbow, ToolKind.Eraser, ToolKind.Fill, ToolKind.Sticker],
    };

    /// <summary>The short first row for Little Hands. The others stay reachable under More.</summary>
    public static IReadOnlyList<ToolKind> LittleHandsFor(ArtMode mode) =>
        [.. For(mode).Where(t => t is ToolKind.Brush or ToolKind.Eraser or ToolKind.Fill or ToolKind.Sticker)];

    public static ToolKind DefaultFor(ArtMode mode) => For(mode)[0];

    public static ToolSize DefaultSize(ToolKind tool, bool littleHands) => littleHands && tool != ToolKind.Pencil ? ToolSize.Large : ToolSize.Medium;
}

public static class CanvasSizes
{
    public static (int Width, int Height) Square => (1536, 1536);

    public static (int Width, int Height) Tall => (1152, 1536);

    public static (int Width, int Height) Wide => (1536, 1152);

    public static bool IsAllowed(int width, int height, ArtMode mode) =>
        (width, height) == Square || (mode == ArtMode.FreeDraw && ((width, height) == Tall || (width, height) == Wide));
}
