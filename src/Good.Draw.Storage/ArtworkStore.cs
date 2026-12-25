using Good.Draw.Core;
using Good.Draw.Rendering;

namespace Good.Draw.Storage;

public enum GalleryStatus
{
    Ready,

    /// <summary>The newest file is damaged, but an earlier version can be opened.</summary>
    Recoverable,

    /// <summary>Nothing readable is left. The files stay where they are.</summary>
    Damaged,

    /// <summary>Made with a newer app version.</summary>
    Newer,
}

public sealed record GalleryItem(Guid Id, GalleryStatus Status, ArtworkRecord? Record, byte[]? Thumbnail, DateTime FileTimeUtc);

/// <summary>Restoring would replace another drawing with the same ID. Both copies are kept.</summary>
public sealed class ArtworkConflictException() : IOException("Both copies were kept.");

/// <summary>
/// All artwork of one player. Each file is replaced atomically and its last good version is kept.
/// Calls are serialized, so saves always land in order.
/// </summary>
public sealed class ArtworkStore(string playerFolder, FileOps? files = null, TimeProvider? time = null) : IDisposable
{
    private const string Extension = ".gooddraw";
    private const string PreviousExtension = ".prev.gooddraw";
    private readonly string _active = Path.Combine(playerFolder, "artworks");
    private readonly string _trash = Path.Combine(playerFolder, "trash");
    private readonly FileOps _files = files ?? new FileOps();
    private readonly TimeProvider _time = time ?? TimeProvider.System;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly Dictionary<Guid, long> _written = [];
    private readonly Dictionary<string, GalleryItem> _cache = new(StringComparer.Ordinal);

    /// <summary>Removes unfinished writes and finishes moves that were interrupted between their two files.</summary>
    public Task ReconcileAsync(CancellationToken ct = default) => LockedAsync(() =>
    {
        foreach (var (here, there) in new[] { (_active, _trash), (_trash, _active) })
        {
            _files.SweepTemporary(here);
            foreach (var id in Ids(here, PreviousExtension).Except(Ids(here, Extension)).ToList())
            {
                // The main file already moved; its backup follows. Without any main file it stays as a recoverable drawing.
                if (File.Exists(Main(there, id)) && !File.Exists(Previous(there, id)))
                {
                    _files.Move(Previous(here, id), Previous(there, id));
                }
            }
        }

        return true;
    }, ct);

    /// <summary>Writes a snapshot unless a newer revision is already stored.</summary>
    public Task SaveAsync(ArtworkRecord record, ArtSnapshot art, ArtworkParts parts, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(record);
        return LockedAsync(() =>
        {
            if (_written.TryGetValue(record.ArtworkId, out var revision) && revision >= record.Revision)
            {
                return false;
            }

            Put(record.ArtworkId, ArtworkFile.Write(record, art, parts), ct);
            _written[record.ArtworkId] = record.Revision;
            return true;
        }, ct);
    }

    /// <summary>Opens the newest readable version. <c>Recovered</c> is true when that is the backup.</summary>
    public Task<(LoadedArtwork Artwork, bool Recovered)> LoadAsync(Guid id, CancellationToken ct = default) => LockedAsync(() =>
    {
        Exception first;
        try
        {
            return (Opened(ArtworkFile.Read(ReadBounded(Main(_active, id)))), false);
        }
        catch (Exception ex) when (IsUnreadable(ex))
        {
            first = ex;
        }

        try
        {
            return first is NewerVersionException ? throw first : (Opened(ArtworkFile.Read(ReadBounded(Previous(_active, id)))), true);
        }
        catch (Exception ex) when (IsUnreadable(ex))
        {
            throw first;
        }

        // A recovered drawing continues from an older revision, and its next save must not look outdated.
        LoadedArtwork Opened(LoadedArtwork artwork)
        {
            _written[id] = artwork.Record.Revision;
            return artwork;
        }
    }, ct);

    /// <summary>Newest first; equal times are ordered by ID.</summary>
    public Task<IReadOnlyList<GalleryItem>> ListAsync(bool trash = false, CancellationToken ct = default) => LockedAsync<IReadOnlyList<GalleryItem>>(() =>
    {
        var folder = trash ? _trash : _active;
        var items = new List<GalleryItem>();
        foreach (var id in Ids(folder, Extension).Union(Ids(folder, PreviousExtension)))
        {
            ct.ThrowIfCancellationRequested();
            items.Add(Describe(folder, id));
        }

        return [.. items.OrderByDescending(i => i.Record?.ModifiedUtc.UtcDateTime ?? i.FileTimeUtc).ThenBy(i => i.Id)];
    }, ct);

    public Task RenameAsync(Guid id, string title, CancellationToken ct = default) => LockedAsync(() =>
    {
        var clean = Titles.Clean(title) ?? throw new ArgumentException("A title needs at least one character.", nameof(title));
        var bytes = ArtworkFile.Rewrite(ReadBounded(Main(_active, id)), r => (r with { Title = clean }).Touch(_time.GetUtcNow()));
        Put(id, bytes, ct);
        _written[id] = ArtworkFile.Verify(bytes).Revision;
        return true;
    }, ct);

    /// <summary>An independent, unfinished copy that can never earn a frame.</summary>
    public Task<Guid> DuplicateAsync(Guid id, Func<string, string> title, CancellationToken ct = default) => LockedAsync(() =>
    {
        var copy = Guid.NewGuid();
        var now = _time.GetUtcNow();
        var bytes = ArtworkFile.Rewrite(ReadBounded(Main(_active, id)), r => r with
        {
            ArtworkId = copy,
            Revision = 1,
            Title = Titles.Clean(title(r.Title)) ?? r.Title,
            CreatedUtc = now,
            ModifiedUtc = now,
            FinishedUtc = null,
            CompletionReceipt = null,
            DuplicateOf = id,
        });
        Put(copy, bytes, ct);
        return copy;
    }, ct);

    public Task TrashAsync(Guid id, CancellationToken ct = default) => LockedAsync(() => Transfer(_active, _trash, id), ct);

    public Task RestoreAsync(Guid id, CancellationToken ct = default) => LockedAsync(() => Transfer(_trash, _active, id), ct);

    /// <summary>Permanently removes one drawing from the Trash, and its backup.</summary>
    public Task DeleteForeverAsync(Guid id, CancellationToken ct = default) => LockedAsync(() =>
    {
        foreach (var path in new[] { Previous(_trash, id), Main(_trash, id) }.Where(File.Exists))
        {
            _files.Delete(path);
        }

        _cache.Remove(Main(_trash, id));
        return true;
    }, ct);

    /// <summary>Every finished original that counts, including the ones in the Trash.</summary>
    public async Task<IReadOnlyList<Achievement>> AchievementsAsync(CancellationToken ct = default) =>
        [.. (await ListAsync(false, ct).ConfigureAwait(false)).Concat(await ListAsync(true, ct).ConfigureAwait(false)).Select(i => i.Record?.Achievement).OfType<Achievement>()];

    public Task<(long Artwork, long Trash)> UsageAsync(CancellationToken ct = default) => LockedAsync(() => (Size(_active), Size(_trash)), ct);

    /// <summary>For the player picker: counts files without opening or creating anything.</summary>
    public static int Count(string playerFolder)
    {
        var folder = Path.Combine(playerFolder, "artworks");
        return Directory.Exists(folder) ? Ids(folder, Extension).Count() : 0;
    }

    public void Dispose() => _gate.Dispose();

    private static bool IsUnreadable(Exception ex) => ex is IOException or InvalidDataException or UnauthorizedAccessException or NotSupportedException;

    private static string Main(string folder, Guid id) => Path.Combine(folder, id.ToString("D") + Extension);

    private static string Previous(string folder, Guid id) => Path.Combine(folder, id.ToString("D") + PreviousExtension);

    private static IEnumerable<Guid> Ids(string folder, string extension) => !Directory.Exists(folder) ? [] : Directory.EnumerateFiles(folder, "*" + extension)
        .Select(Path.GetFileName)
        .Select(name => name!.Length == 36 + extension.Length && Guid.TryParseExact(name[..36], "D", out var id) ? id : Guid.Empty)
        .Where(id => id != Guid.Empty);

    private static long Size(string folder) => Directory.Exists(folder) ? new DirectoryInfo(folder).EnumerateFiles().Sum(f => f.Length) : 0;

    private static byte[] ReadBounded(string path)
    {
        var info = new FileInfo(path);
        return !info.Exists ? throw new FileNotFoundException("The drawing is missing.")
            : info.Length <= ArtworkFile.MaxArchive ? File.ReadAllBytes(path) : throw new InvalidDataException("The file is too large.");
    }

    private void Put(Guid id, byte[] bytes, CancellationToken ct)
    {
        ArtworkFile.Verify(bytes);
        ct.ThrowIfCancellationRequested();
        var path = Main(_active, id);
        var good = false;
        if (File.Exists(path))
        {
            try
            {
                ArtworkFile.Verify(ReadBounded(path));
                good = true;
            }
            catch (NewerVersionException)
            {
                throw;
            }
            catch (InvalidDataException)
            {
                // Set the damaged file aside instead of losing whatever might still be in it.
                _files.Move(path, $"{path}.damaged-{Guid.NewGuid():N}");
            }
        }

        _files.WriteWithBackup(path, Previous(_active, id), bytes, good);
        _cache.Remove(path);
    }

    private bool Transfer(string from, string to, Guid id)
    {
        Directory.CreateDirectory(to);
        if (File.Exists(Main(to, id)) || File.Exists(Previous(to, id)))
        {
            throw new ArtworkConflictException();
        }

        // The main file decides where the drawing is. If the app stops after it, ReconcileAsync moves the backup too.
        if (File.Exists(Main(from, id)))
        {
            _files.Move(Main(from, id), Main(to, id));
        }

        if (File.Exists(Previous(from, id)))
        {
            _files.Move(Previous(from, id), Previous(to, id));
        }

        _cache.Remove(Main(from, id));
        _cache.Remove(Main(to, id));
        return true;
    }

    private GalleryItem Describe(string folder, Guid id)
    {
        var path = Main(folder, id);
        var stamp = File.Exists(path) ? File.GetLastWriteTimeUtc(path) : DateTime.MinValue;
        if (_cache.TryGetValue(path, out var known) && known.FileTimeUtc == stamp && known.Status == GalleryStatus.Ready)
        {
            return known;
        }

        GalleryItem item;
        try
        {
            item = Preview(path, GalleryStatus.Ready);
        }
        catch (NewerVersionException)
        {
            return new GalleryItem(id, GalleryStatus.Newer, null, null, stamp);
        }
        catch (Exception ex) when (IsUnreadable(ex))
        {
            try
            {
                return Preview(Previous(folder, id), GalleryStatus.Recoverable);
            }
            catch (Exception again) when (IsUnreadable(again))
            {
                return new GalleryItem(id, GalleryStatus.Damaged, null, null, stamp);
            }
        }

        _cache[path] = item;
        return item;

        GalleryItem Preview(string file, GalleryStatus status)
        {
            using var stream = File.OpenRead(file);
            var (record, thumbnail) = ArtworkFile.ReadPreview(stream);
            return record.ArtworkId == id ? new GalleryItem(id, status, record, thumbnail, stamp) : throw new InvalidDataException("The file has another ID.");
        }
    }

    private async Task<T> LockedAsync<T>(Func<T> work, CancellationToken ct)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            return await Task.Run(work, ct).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }
}
