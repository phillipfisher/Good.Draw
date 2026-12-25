using Good.Draw.Core;
using SkiaSharp;

namespace Good.Draw.Rendering;

/// <summary>Everything that is fixed when a stroke starts.</summary>
public sealed record StrokeStyle(ToolKind Tool, ToolSize Size, Rgb Color, uint Seed, IReadOnlyList<Affine> Transforms, bool StayInRegion = false);

/// <summary>Everything that is fixed when a sticker is held over the paper.</summary>
/// <param name="Image">The master picture, or a mask when <paramref name="Tint"/> is set.</param>
/// <param name="Size">Longest side in artwork pixels.</param>
/// <param name="Degrees">Clockwise rotation.</param>
/// <param name="Tint">Color for a single-color stamp.</param>
/// <param name="Transforms">Mirror Magic copies.</param>
/// <param name="StayInRegion">Clip to the coloring region under the center.</param>
public sealed record StickerStyle(SKImage Image, float Size, float Degrees, Rgb? Tint, IReadOnlyList<Affine> Transforms, bool StayInRegion = false);

/// <summary>
/// One open artwork: opaque paper or scene, editable paint, and optional line art that nothing can change.
/// Unfinished gestures are only visible in <see cref="Display"/>; the paint changes when they are committed.
/// Not thread-safe; the editor's thread owns it.
/// </summary>
public sealed unsafe class ArtCanvas : IDisposable
{
    private const int Tile = 128;
    private const uint InkGuard = 128;
    private const int FillTolerance = 12;

    /// <summary>Lines have a soft rim of up to two pixels, which fill recolors.</summary>
    private const int Rim = 2;

    /// <summary>A rim needs a clear line behind it. Below this it is a gradient of the scene, which stays as it is.</summary>
    private const int RimContrast = 40;
    private static readonly Rgb[] RainbowColors =
        [.. new[] { "#E84E4D", "#F28A35", "#F7CF42", "#38A65D", "#26C6DA", "#365CC4", "#935AC1", "#F184AD" }.Select(Rgb.Parse)];

    private readonly SKBitmap _base;
    private readonly SKBitmap _paint;
    private readonly SKBitmap? _ink;
    private readonly ushort[]? _regions;
    private readonly bool _editablePaper;
    private readonly History _history = new();
    private readonly StrokeMask _mask;
    private readonly List<PixelRect> _changed = [];
    private SKBitmap? _overlay;
    private uint* _overlayPixels;
    private Gesture _gesture;
    private StrokeStyle? _stroke;
    private StrokePath? _path;
    private StickerStyle? _sticker;
    private PixelRect _bounds;
    private readonly List<PixelRect> _overlayRects = [];
    private int _clip;

    /// <param name="paper">Paper color. Free Draw can change it later.</param>
    /// <param name="scene">Opaque background instead of plain paper. Owned by the canvas afterwards.</param>
    /// <param name="paint">Existing paint, or null. Owned by the canvas afterwards.</param>
    /// <param name="ink">Transparent line art, or null. Owned by the canvas afterwards.</param>
    /// <param name="regions">Region map belonging to the line art.</param>
    /// <param name="width">Artwork width.</param>
    /// <param name="height">Artwork height.</param>
    public ArtCanvas(int width, int height, Rgb paper, SKBitmap? scene = null, SKBitmap? paint = null, SKBitmap? ink = null, ushort[]? regions = null)
    {
        Width = width;
        Height = height;
        Paper = paper;
        _editablePaper = scene is null;
        _base = scene ?? Pixels.Create(width, height);
        if (scene is null)
        {
            Pixels.Span(_base).Fill(Pixels.Opaque(paper));
        }

        _paint = paint ?? Pixels.Create(width, height);
        _ink = ink;
        _regions = regions;
        _mask = new StrokeMask(width, height);
        Display = Pixels.Create(width, height);
        Compose(new PixelRect(0, 0, width, height), preview: false);
    }

    private enum Gesture
    {
        None,
        Stroke,
        Sticker,
    }

    public int Width { get; }

    public int Height { get; }

    public Rgb Paper { get; private set; }

    /// <summary>The composition including the gesture in progress. Never contains guides.</summary>
    public SKBitmap Display { get; }

    public bool HasRegions => _regions is not null;

    public bool InGesture => _gesture != Gesture.None;

    public bool CanUndo => _history.CanUndo && !InGesture;

    public bool CanRedo => _history.CanRedo && !InGesture;

    public int HistoryCount => _history.Count;

    public long HistoryBytes => _history.Bytes;

    /// <summary>Increases with every committed change, undo and redo.</summary>
    public int Version { get; private set; }

    /// <summary>True when at least one pixel is painted.</summary>
    public bool HasPaint => Pixels.Span(_paint).ContainsAnyExcept(0u);

    /// <summary>The region at a position, or 0 on ink, outside the paper or without a region map.</summary>
    public int RegionAt(Pt p)
    {
        if (_regions is null || !p.IsFinite || p.X < 0 || p.Y < 0 || p.X >= Width || p.Y >= Height)
        {
            return 0;
        }

        var i = ((int)p.Y * Width) + (int)p.X;
        return _ink is not null && Pixels.Alpha(Pixels.Span(_ink)[i]) >= InkGuard ? 0 : _regions[i];
    }

    public bool BeginStroke(StrokeStyle style, Pt at)
    {
        ArgumentNullException.ThrowIfNull(style);
        if (InGesture || !style.Tool.IsStroke() || !at.IsFinite || !TryClip(style.StayInRegion, at))
        {
            return false;
        }

        _gesture = Gesture.Stroke;
        _stroke = style;
        _path = new StrokePath(at, style.Tool.Width(style.Size));
        _bounds = PixelRect.Empty;
        Draw([_path.Start]);
        return true;
    }

    public void ContinueStroke(Pt to)
    {
        if (_gesture == Gesture.Stroke)
        {
            Draw(_path!.Add(to));
        }
    }

    public bool BeginSticker(StickerStyle style, Pt at)
    {
        ArgumentNullException.ThrowIfNull(style);
        if (InGesture || !at.IsFinite || !TryClip(style.StayInRegion, at))
        {
            return false;
        }

        _gesture = Gesture.Sticker;
        _sticker = style;
        _bounds = PixelRect.Empty;
        _overlay ??= Pixels.Create(Width, Height);
        _overlayPixels = (uint*)_overlay.GetPixels();
        MoveSticker(at);
        return true;
    }

    public void MoveSticker(Pt at)
    {
        if (_gesture != Gesture.Sticker || !at.IsFinite)
        {
            return;
        }

        var before = _overlayRects.ToArray();
        ClearOverlay();
        DrawSticker(at);
        foreach (var rect in before.Concat(_overlayRects))
        {
            Compose(rect, preview: true);
        }
    }

    /// <summary>Makes the gesture permanent as one undoable action. Returns false when nothing changed.</summary>
    public bool Commit()
    {
        if (!InGesture)
        {
            return false;
        }

        if (_gesture == Gesture.Stroke)
        {
            Draw(_path!.Finish());
        }
        else
        {
            _bounds = _overlayRects.Aggregate(PixelRect.Empty, (a, b) => a.Union(b));
        }

        var changed = Change(_bounds, Paper, rect =>
        {
            var paint = Pixels.Span(_paint);
            for (var y = rect.Top; y < rect.Bottom; y++)
            {
                for (var i = (y * Width) + rect.Left; i < (y * Width) + rect.Right; i++)
                {
                    paint[i] = Preview(i, paint[i]);
                }
            }
        });
        EndGesture();
        return changed;
    }

    /// <summary>Reverts the preview. The paint was never touched.</summary>
    public void Cancel()
    {
        if (!InGesture)
        {
            return;
        }

        var bounds = _gesture == Gesture.Stroke ? _bounds : _overlayRects.Aggregate(PixelRect.Empty, (a, b) => a.Union(b));
        EndGesture();
        Compose(bounds, preview: false);
    }

    /// <summary>Colors one whole region and nothing else.</summary>
    public bool FillRegion(int region, Rgb color)
    {
        if (InGesture || _regions is null || region <= 0)
        {
            return false;
        }

        var bounds = RegionBounds(region);
        var value = Pixels.Opaque(color);
        return Change(bounds, Paper, rect =>
        {
            var paint = Pixels.Span(_paint);
            for (var y = rect.Top; y < rect.Bottom; y++)
            {
                for (var i = (y * Width) + rect.Left; i < (y * Width) + rect.Right; i++)
                {
                    if (_regions[i] == region)
                    {
                        paint[i] = value;
                    }
                }
            }
        });
    }

    /// <summary>
    /// Tap fill. A coloring page fills the region under the tap. Elsewhere the touching area of similar
    /// visible color is filled, in four directions, compared with the picture as it was before.
    /// </summary>
    public bool Fill(Pt at, Rgb color)
    {
        if (InGesture || !at.IsFinite || at.X < 0 || at.Y < 0 || at.X >= Width || at.Y >= Height)
        {
            return false;
        }

        if (_regions is not null)
        {
            return FillRegion(RegionAt(at), color);
        }

        var (area, bounds) = Flood((int)at.X, (int)at.Y);
        var value = Pixels.Opaque(color);
        var rim = SoftRim(area, bounds, Pixels.Span(Display)[((int)at.Y * Width) + (int)at.X], value);
        bounds = new PixelRect(bounds.Left - Rim, bounds.Top - Rim, bounds.Right + Rim, bounds.Bottom + Rim).Clip(Width, Height);
        return Change(bounds, Paper, rect =>
        {
            var paint = Pixels.Span(_paint);
            for (var y = rect.Top; y < rect.Bottom; y++)
            {
                for (var i = (y * Width) + rect.Left; i < (y * Width) + rect.Right; i++)
                {
                    if (area[i])
                    {
                        paint[i] = value;
                    }
                    else if (rim.TryGetValue(i, out var mixed))
                    {
                        paint[i] = mixed;
                    }
                }
            }
        });
    }

    /// <summary>Removes all paint. Paper, scene and ink stay.</summary>
    public bool Clear() => !InGesture && Change(new PixelRect(0, 0, Width, Height), Paper, rect =>
    {
        var paint = Pixels.Span(_paint);
        for (var y = rect.Top; y < rect.Bottom; y++)
        {
            paint.Slice((y * Width) + rect.Left, rect.Width).Clear();
        }
    });

    public bool SetPaper(Rgb color) => !InGesture && _editablePaper && Change(PixelRect.Empty, color, _ => { });

    public bool Undo()
    {
        if (!CanUndo)
        {
            return false;
        }

        var item = _history.Undo();
        Apply(item, item.PaperBefore, t => t.Before);
        return true;
    }

    public bool Redo()
    {
        if (!CanRedo)
        {
            return false;
        }

        var item = _history.Redo();
        Apply(item, item.PaperAfter, t => t.After);
        return true;
    }

    /// <summary>Independent copies of the committed layers, safe to encode on another thread.</summary>
    public ArtSnapshot Snapshot() => new(Copy(_base), Copy(_paint), _ink is null ? null : Copy(_ink), Paper);

    /// <summary>The smallest rectangle around a region, for a focus highlight.</summary>
    public PixelRect RegionBounds(int region)
    {
        var bounds = PixelRect.Empty;
        if (_regions is null)
        {
            return bounds;
        }

        for (var y = 0; y < Height; y++)
        {
            var row = _regions.AsSpan(y * Width, Width);
            var first = row.IndexOf((ushort)region);
            if (first >= 0)
            {
                bounds = bounds.Union(new PixelRect(first, y, row.LastIndexOf((ushort)region) + 1, y + 1));
            }
        }

        return bounds;
    }

    public void Dispose()
    {
        _base.Dispose();
        _paint.Dispose();
        _ink?.Dispose();
        _overlay?.Dispose();
        Display.Dispose();
    }

    private static SKBitmap Copy(SKBitmap source)
    {
        var copy = Pixels.Create(source.Width, source.Height);
        Pixels.Span(source).CopyTo(Pixels.Span(copy));
        return copy;
    }

    private bool TryClip(bool stayInRegion, Pt at)
    {
        _clip = stayInRegion && _regions is not null ? RegionAt(at) : 0;
        return !stayInRegion || _regions is null || _clip != 0;
    }

    private void EndGesture()
    {
        _gesture = Gesture.None;
        _mask.Clear();
        ClearOverlay();
        _stroke = null;
        _path = null;
        _sticker = null;
        _clip = 0;
    }

    private void Draw(IReadOnlyList<StrokeSegment> segments)
    {
        var style = _stroke!;
        var width = style.Tool.Width(style.Size);
        foreach (var segment in segments)
        {
            _changed.Clear();
            _mask.Add(segment, width, style.Transforms, style.Tool == ToolKind.Crayon ? style.Seed : null, style.Tool == ToolKind.Rainbow, _changed);
            foreach (var rect in _changed)
            {
                _bounds = _bounds.Union(rect);
                Compose(rect, preview: true);
            }
        }
    }

    private void DrawSticker(Pt at)
    {
        var style = _sticker!;
        using var canvas = new SKCanvas(_overlay!);
        using var paint = new SKPaint { IsAntialias = true };
        if (style.Tint is { } tint)
        {
            paint.ColorFilter = SKColorFilter.CreateBlendMode(new SKColor(tint.R, tint.G, tint.B), SKBlendMode.SrcIn);
        }

        var anchors = new List<Pt>();
        var scale = style.Size / Math.Max(style.Image.Width, style.Image.Height);
        var reach = style.Size * 0.75;
        foreach (var t in style.Transforms)
        {
            // Copies that would land on the same spot, such as on a mirror axis, are drawn once.
            var center = t.Apply(at);
            if (anchors.Any(a => a.DistanceTo(center) < 1))
            {
                continue;
            }

            anchors.Add(center);
            canvas.Save();
            canvas.Concat(new SKMatrix((float)t.A, (float)t.C, (float)t.E, (float)t.B, (float)t.D, (float)t.F, 0, 0, 1));
            canvas.Translate((float)at.X, (float)at.Y);
            canvas.RotateDegrees(style.Degrees);
            canvas.Scale(scale);
            canvas.DrawImage(style.Image, -style.Image.Width / 2f, -style.Image.Height / 2f, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear), paint);
            canvas.Restore();
            var rect = new PixelRect((int)(center.X - reach), (int)(center.Y - reach), (int)(center.X + reach) + 1, (int)(center.Y + reach) + 1).Clip(Width, Height);
            if (!rect.IsEmpty)
            {
                _overlayRects.Add(rect);
            }
        }

        paint.ColorFilter?.Dispose();
    }

    private void ClearOverlay()
    {
        if (_overlay is not null)
        {
            var pixels = Pixels.Span(_overlay);
            foreach (var rect in _overlayRects)
            {
                for (var y = rect.Top; y < rect.Bottom; y++)
                {
                    pixels.Slice((y * Width) + rect.Left, rect.Width).Clear();
                }
            }
        }

        _overlayRects.Clear();
    }

    /// <summary>The paint at one pixel as it would be after committing the gesture.</summary>
    private uint Preview(int i, uint paint)
    {
        if (_clip != 0 && _regions![i] != _clip)
        {
            return paint;
        }

        if (_gesture == Gesture.Sticker)
        {
            return Pixels.Over(_overlayPixels[i], paint);
        }

        uint cover = _mask.Coverage[i];
        if (_gesture != Gesture.Stroke || cover == 0)
        {
            return paint;
        }

        var style = _stroke!;
        switch (style.Tool)
        {
            case ToolKind.Eraser:
                return Pixels.Scale(paint, 255 - cover);
            case ToolKind.Marker:
                cover = Pixels.Mul(cover, 140);
                break;
            case ToolKind.Pencil:
                cover = Pixels.Mul(cover, 217);
                break;
            case ToolKind.Rainbow:
                return Pixels.Over(Pixels.Scale(Pixels.Opaque(RainbowAt(_mask.Arc[i], style.Size)), cover), paint);
        }

        return Pixels.Over(Pixels.Scale(Pixels.Opaque(style.Color), cover), paint);
    }

    /// <summary>Depends only on the distance drawn, never on time.</summary>
    private static Rgb RainbowAt(float arc, ToolSize size)
    {
        var step = Math.Max(48, ToolKind.Rainbow.Width(size) * 1.5f);
        var position = arc / step;
        var index = (int)position;
        var t = position - index;
        var a = RainbowColors[index % RainbowColors.Length];
        var b = RainbowColors[(index + 1) % RainbowColors.Length];
        return new Rgb(Mix(a.R, b.R), Mix(a.G, b.G), Mix(a.B, b.B));

        byte Mix(byte x, byte y) => (byte)(x + ((y - x) * t) + 0.5f);
    }

    private void Compose(PixelRect rect, bool preview)
    {
        var paint = Pixels.Span(_paint);
        var paper = Pixels.Span(_base);
        var display = Pixels.Span(Display);
        var ink = _ink is null ? default : Pixels.Span(_ink);
        for (var y = rect.Top; y < rect.Bottom; y++)
        {
            for (var i = (y * Width) + rect.Left; i < (y * Width) + rect.Right; i++)
            {
                var p = preview ? Preview(i, paint[i]) : paint[i];
                var pixel = Pixels.Over(p, paper[i]);
                display[i] = ink.IsEmpty ? pixel : Pixels.Over(ink[i], pixel);
            }
        }
    }

    /// <summary>Runs an edit, records the tiles that really changed, and forgets edits that changed nothing.</summary>
    private bool Change(PixelRect bounds, Rgb paper, Action<PixelRect> edit)
    {
        var tiles = new List<TileChange>();
        var paint = Pixels.Span(_paint);
        for (var top = bounds.Top / Tile * Tile; top < bounds.Bottom; top += Tile)
        {
            for (var left = bounds.Left / Tile * Tile; left < bounds.Right; left += Tile)
            {
                var rect = new PixelRect(left, top, left + Tile, top + Tile).Clip(Width, Height);
                var before = new TilePixels(paint, Width, rect);
                var copy = CopyTile(rect);
                edit(rect);
                if (Differs(rect, copy))
                {
                    tiles.Add(new TileChange(rect, before, new TilePixels(paint, Width, rect)));
                    Compose(rect, preview: false);
                }
            }
        }

        if (tiles.Count == 0 && paper == Paper)
        {
            return false;
        }

        _history.Add(new HistoryItem(tiles, Paper, paper));
        ApplyPaper(paper);
        Version++;
        return true;
    }

    private uint[] CopyTile(PixelRect rect)
    {
        var copy = new uint[rect.Width * rect.Height];
        for (var y = 0; y < rect.Height; y++)
        {
            Pixels.Span(_paint).Slice(((rect.Top + y) * Width) + rect.Left, rect.Width).CopyTo(copy.AsSpan(y * rect.Width));
        }

        return copy;
    }

    private bool Differs(PixelRect rect, uint[] copy)
    {
        for (var y = 0; y < rect.Height; y++)
        {
            if (!Pixels.Span(_paint).Slice(((rect.Top + y) * Width) + rect.Left, rect.Width).SequenceEqual(copy.AsSpan(y * rect.Width, rect.Width)))
            {
                return true;
            }
        }

        return false;
    }

    private void Apply(HistoryItem item, Rgb paper, Func<TileChange, TilePixels> side)
    {
        foreach (var tile in item.Tiles)
        {
            side(tile).Restore(Pixels.Span(_paint), Width, tile.Rect);
            Compose(tile.Rect, preview: false);
        }

        ApplyPaper(paper);
        Version++;
    }

    private void ApplyPaper(Rgb paper)
    {
        if (paper != Paper)
        {
            Paper = paper;
            Pixels.Span(_base).Fill(Pixels.Opaque(paper));
            Compose(new PixelRect(0, 0, Width, Height), preview: false);
        }
    }

    private (bool[] Area, PixelRect Bounds) Flood(int x, int y)
    {
        // No gesture is active, so Display is exactly the committed composition and does not change in here.
        var source = Pixels.Span(Display);
        var seed = source[(y * Width) + x];
        var area = new bool[Width * Height];
        var bounds = PixelRect.Empty;
        var pending = new Stack<(int X, int Y)>();
        pending.Push((x, y));
        while (pending.TryPop(out var at))
        {
            var row = at.Y * Width;
            if (area[row + at.X])
            {
                continue;
            }

            int left = at.X, right = at.X;
            while (left > 0 && !area[row + left - 1] && Similar(source[row + left - 1], seed))
            {
                left--;
            }

            while (right < Width - 1 && !area[row + right + 1] && Similar(source[row + right + 1], seed))
            {
                right++;
            }

            area.AsSpan(row + left, right - left + 1).Fill(true);
            bounds = bounds.Union(new PixelRect(left, at.Y, right + 1, at.Y + 1));
            for (var next = at.Y - 1; next <= at.Y + 1; next += 2)
            {
                if (next < 0 || next >= Height)
                {
                    continue;
                }

                var inside = false;
                for (var i = left; i <= right; i++)
                {
                    var open = !area[(next * Width) + i] && Similar(source[(next * Width) + i], seed);
                    if (open && !inside)
                    {
                        pending.Push((i, next));
                    }

                    inside = open;
                }
            }
        }

        return (area, bounds);
    }

    /// <summary>
    /// The half-transparent edge pixels of the lines around a filled area. They are a mix of the line and the old
    /// color, so without this a thin seam of the old color stays between the line and the fill.
    /// </summary>
    private Dictionary<int, uint> SoftRim(bool[] area, PixelRect bounds, uint seed, uint fill)
    {
        var source = Pixels.Span(Display);
        var rim = new Dictionary<int, uint>();
        for (var y = Math.Max(0, bounds.Top - Rim); y < Math.Min(Height, bounds.Bottom + Rim); y++)
        {
            for (var x = Math.Max(0, bounds.Left - Rim); x < Math.Min(Width, bounds.Right + Rim); x++)
            {
                var i = (y * Width) + x;
                if (area[i] || Similar(source[i], seed) || DistanceTo(area, x, y) is not { } distance)
                {
                    continue;
                }

                // The line itself is the pixel nearby that differs most from the old color.
                var reach = Rim + 1 - distance;
                uint line = source[i];
                var contrast = Difference(line, seed);
                for (var v = Math.Max(0, y - reach); v <= Math.Min(Height - 1, y + reach); v++)
                {
                    for (var u = Math.Max(0, x - reach); u <= Math.Min(Width - 1, x + reach); u++)
                    {
                        if (Difference(source[(v * Width) + u], seed) is var d && d > contrast)
                        {
                            (line, contrast) = (source[(v * Width) + u], d);
                        }
                    }
                }

                var share = Difference(source[i], seed);
                if (contrast >= RimContrast && share < contrast && Near(source[i], Mix(seed, line, share, contrast), 2 * FillTolerance))
                {
                    rim[i] = Mix(fill, line, share, contrast);
                }
            }
        }

        return rim;
    }

    /// <summary>1 or 2 when the filled area is that close, otherwise null.</summary>
    private int? DistanceTo(bool[] area, int x, int y)
    {
        for (var distance = 1; distance <= Rim; distance++)
        {
            for (var v = Math.Max(0, y - distance); v <= Math.Min(Height - 1, y + distance); v++)
            {
                for (var u = Math.Max(0, x - distance); u <= Math.Min(Width - 1, x + distance); u++)
                {
                    if (area[(v * Width) + u])
                    {
                        return distance;
                    }
                }
            }
        }

        return null;
    }

    private static int Difference(uint a, uint b) => Math.Max(Part(a, b, 0), Math.Max(Part(a, b, 8), Part(a, b, 16)));

    private static int Part(uint a, uint b, int shift) => Math.Abs((int)((a >> shift) & 255) - (int)((b >> shift) & 255));

    /// <summary>From <paramref name="a"/> to <paramref name="b"/> by share/whole. Both are opaque.</summary>
    private static uint Mix(uint a, uint b, int share, int whole)
    {
        return 0xFF000000 | Channel(0) | Channel(8) | Channel(16);

        uint Channel(int shift)
        {
            var from = (int)((a >> shift) & 255);
            var to = (int)((b >> shift) & 255);
            return (uint)(((from * (whole - share)) + (to * share) + (whole / 2)) / whole) << shift;
        }
    }

    private static bool Near(uint a, uint b, int tolerance) => Difference(a, b) <= tolerance;

    private static bool Similar(uint a, uint b) => Near(a, b) && Near(a >> 8, b >> 8) && Near(a >> 16, b >> 16);

    private static bool Near(uint a, uint b) => Math.Abs((int)(a & 255) - (int)(b & 255)) <= FillTolerance;
}

/// <summary>An immutable copy of the committed layers.</summary>
public sealed record ArtSnapshot(SKBitmap Base, SKBitmap Paint, SKBitmap? Ink, Rgb Paper) : IDisposable
{
    public const int ThumbnailSide = 384;

    /// <summary>The finished picture without guides. The caller disposes it.</summary>
    public SKBitmap Compose()
    {
        var result = Pixels.Create(Base.Width, Base.Height);
        var target = Pixels.Span(result);
        var paper = Pixels.Span(Base);
        var paint = Pixels.Span(Paint);
        for (var i = 0; i < target.Length; i++)
        {
            target[i] = Pixels.Over(paint[i], paper[i]);
        }

        if (Ink is not null)
        {
            var ink = Pixels.Span(Ink);
            for (var i = 0; i < target.Length; i++)
            {
                target[i] = Pixels.Over(ink[i], target[i]);
            }
        }

        return result;
    }

    public static SKBitmap Thumbnail(SKBitmap picture, int side = ThumbnailSide)
    {
        var scale = (float)side / Math.Max(picture.Width, picture.Height);
        var result = Pixels.Create((int)Math.Round(picture.Width * scale), (int)Math.Round(picture.Height * scale));
        using var canvas = new SKCanvas(result);
        using var image = SKImage.FromBitmap(picture);
        canvas.DrawImage(image, new SKRect(0, 0, result.Width, result.Height), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        return result;
    }

    public void Dispose()
    {
        Base.Dispose();
        Paint.Dispose();
        Ink?.Dispose();
    }
}
