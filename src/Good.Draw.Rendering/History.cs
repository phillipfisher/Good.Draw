using Good.Draw.Core;

namespace Good.Draw.Rendering;

/// <summary>The pixels of one 128-pixel tile. A tile of a single color needs no array.</summary>
internal readonly struct TilePixels
{
    private readonly uint[]? _pixels;
    private readonly uint _color;

    public TilePixels(ReadOnlySpan<uint> bitmap, int stride, PixelRect rect)
    {
        _color = bitmap[(rect.Top * stride) + rect.Left];
        var uniform = true;
        for (var y = rect.Top; y < rect.Bottom && uniform; y++)
        {
            uniform = !bitmap.Slice((y * stride) + rect.Left, rect.Width).ContainsAnyExcept(_color);
        }

        if (!uniform)
        {
            _pixels = new uint[rect.Width * rect.Height];
            for (var y = 0; y < rect.Height; y++)
            {
                bitmap.Slice(((rect.Top + y) * stride) + rect.Left, rect.Width).CopyTo(_pixels.AsSpan(y * rect.Width));
            }
        }
    }

    public long Bytes => 24 + ((_pixels?.Length ?? 0) * 4L);

    public void Restore(Span<uint> bitmap, int stride, PixelRect rect)
    {
        for (var y = 0; y < rect.Height; y++)
        {
            var row = bitmap.Slice(((rect.Top + y) * stride) + rect.Left, rect.Width);
            if (_pixels is null)
            {
                row.Fill(_color);
            }
            else
            {
                _pixels.AsSpan(y * rect.Width, rect.Width).CopyTo(row);
            }
        }
    }
}

internal sealed record TileChange(PixelRect Rect, TilePixels Before, TilePixels After);

internal sealed record HistoryItem(IReadOnlyList<TileChange> Tiles, Rgb PaperBefore, Rgb PaperAfter)
{
    public long Bytes { get; } = 128 + Tiles.Sum(t => 64 + t.Before.Bytes + t.After.Bytes);
}

/// <summary>Undo and redo for one open editor: at most 50 actions and 48 MiB, oldest dropped first.</summary>
internal sealed class History
{
    public const int MaxActions = 50;
    public const long MaxBytes = 48L * 1024 * 1024;
    private readonly List<HistoryItem> _items = [];
    private int _position;

    public bool CanUndo => _position > 0;

    public bool CanRedo => _position < _items.Count;

    public int Count => _items.Count;

    public long Bytes { get; private set; }

    public void Add(HistoryItem item)
    {
        for (var i = _items.Count - 1; i >= _position; i--)
        {
            Bytes -= _items[i].Bytes;
            _items.RemoveAt(i);
        }

        _items.Add(item);
        Bytes += item.Bytes;
        // The newest action always stays undoable: even a full before and after picture fits the budget.
        while (_items.Count > 1 && (_items.Count > MaxActions || Bytes > MaxBytes))
        {
            Bytes -= _items[0].Bytes;
            _items.RemoveAt(0);
        }

        _position = _items.Count;
    }

    public HistoryItem Undo() => _items[--_position];

    public HistoryItem Redo() => _items[_position++];
}
