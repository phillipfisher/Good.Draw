using Good.Draw.Core;
using Good.Draw.Rendering;

namespace Good.Draw.Storage;

/// <summary>One artwork open in the editor: its pixels, its metadata, and what still has to be saved.</summary>
public sealed class ArtworkSession : IDisposable
{
    private readonly ArtworkParts _parts;
    private readonly TimeProvider _time;
    private bool _stored;
    private bool _dirty;

    private ArtworkSession(ArtworkRecord record, ArtCanvas canvas, ArtworkParts parts, Lesson? lesson, bool stored, TimeProvider time)
    {
        Record = record;
        Canvas = canvas;
        _parts = parts;
        Lesson = lesson;
        _stored = stored;
        _time = time;
        Autosave = new Autosave(time);
    }

    public ArtworkRecord Record { get; private set; }

    public ArtCanvas Canvas { get; }

    public Lesson? Lesson { get; }

    public Autosave Autosave { get; }

    /// <summary>True once the artwork exists in the gallery.</summary>
    public bool IsStored => _stored;

    /// <summary>True when closing now would lose something worth keeping.</summary>
    public bool NeedsSave => _dirty && (_stored || Record.IsFinished || IsMeaningful);

    /// <summary>A visible mark, or paper that was changed on purpose. An untouched template is neither.</summary>
    public bool IsMeaningful => Canvas.HasPaint || (Record.ArtMode == ArtMode.FreeDraw && Canvas.Paper != Palette.White);

    public static ArtworkSession Create(ArtMode mode, string title, ArtCanvas canvas, ModeState state, ContentRef? content = null, ArtworkParts? parts = null, Lesson? lesson = null, TimeProvider? time = null)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        time ??= TimeProvider.System;
        var now = time.GetUtcNow().ToUniversalTime();
        var record = new ArtworkRecord
        {
            SchemaVersion = ArtworkRecord.CurrentSchema,
            ArtworkId = Guid.NewGuid(),
            Revision = 1,
            Mode = mode.Id(),
            Title = Titles.Clean(title) ?? "Drawing",
            CreatedUtc = now,
            ModifiedUtc = now,
            Width = canvas.Width,
            Height = canvas.Height,
            PaperColor = canvas.Paper.ToString(),
            Content = content,
            ModeState = state,
        };
        record.Validate();
        return new ArtworkSession(record, canvas, parts ?? ArtworkParts.None, lesson, stored: false, time);
    }

    /// <summary>Takes over the bitmaps of <paramref name="loaded"/>.</summary>
    public static ArtworkSession Open(LoadedArtwork loaded, TimeProvider? time = null)
    {
        ArgumentNullException.ThrowIfNull(loaded);
        var r = loaded.Record;
        var parts = new ArtworkParts(
            loaded.Ink is null ? null : Png.Encode(loaded.Ink),
            loaded.Regions is null ? null : Png.EncodeRegions(loaded.Regions, r.Width, r.Height),
            loaded.Lesson?.ToJson());
        // Only scenes have a picture as background; everywhere else the stored paper color describes it completely.
        var scene = r.ArtMode == ArtMode.StampsStickers;
        var canvas = new ArtCanvas(r.Width, r.Height, Rgb.Parse(r.PaperColor), scene ? loaded.Base : null, loaded.Paint, loaded.Ink, loaded.Regions);
        if (!scene)
        {
            loaded.Base.Dispose();
        }

        return new ArtworkSession(r, canvas, parts, loaded.Lesson, stored: true, time ?? TimeProvider.System);
    }

    /// <summary>Call after every committed action, undo and redo.</summary>
    public void ArtChanged()
    {
        _dirty = true;
        Autosave.ActionCompleted();
    }

    /// <summary>Changes guide, pattern or coloring options without touching the picture.</summary>
    public void SetModeState(ModeState state)
    {
        if (state != Record.ModeState)
        {
            Record = Record with { ModeState = state };
            _dirty = true;
            Autosave.ActionCompleted();
        }
    }

    public void Finish()
    {
        if (!Record.IsFinished)
        {
            Record = Record.Finish(_time.GetUtcNow().ToUniversalTime(), IsMeaningful);
            _dirty = true;
        }
    }

    /// <summary>
    /// Copies the committed state now and writes it in the background. When that fails the work stays unsaved
    /// here, so the next attempt includes it. Returns false when there was nothing to write.
    /// </summary>
    public async Task<bool> SaveAsync(ArtworkStore store, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        if (!NeedsSave)
        {
            Autosave.SnapshotTaken();
            return false;
        }

        Record = Record.Touch(_time.GetUtcNow().ToUniversalTime()) with { PaperColor = Canvas.Paper.ToString() };
        using var snapshot = Canvas.Snapshot();
        _dirty = false;
        Autosave.SnapshotTaken();
        try
        {
            await store.SaveAsync(Record, snapshot, _parts, ct).ConfigureAwait(false);
            _stored = true;
            return true;
        }
        catch
        {
            _dirty = true;
            Autosave.ActionCompleted();
            throw;
        }
    }

    public void Dispose() => Canvas.Dispose();
}
