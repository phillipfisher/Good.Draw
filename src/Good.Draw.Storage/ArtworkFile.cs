using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using Good.Draw.Core;
using Good.Draw.Rendering;
using SkiaSharp;

namespace Good.Draw.Storage;

/// <summary>An artwork read from disk. The bitmaps belong to the caller.</summary>
public sealed record LoadedArtwork(ArtworkRecord Record, SKBitmap Base, SKBitmap Paint, SKBitmap? Ink, ushort[]? Regions, Lesson? Lesson) : IDisposable
{
    public void Dispose()
    {
        Base.Dispose();
        Paint.Dispose();
        Ink?.Dispose();
    }
}

/// <summary>Parts that never change after an artwork was created, already encoded.</summary>
public sealed record ArtworkParts(byte[]? Ink = null, byte[]? Regions = null, byte[]? Lesson = null)
{
    public static ArtworkParts None { get; } = new();
}

/// <summary>
/// The .gooddraw format: a small ZIP with a manifest and PNG layers. Every limit is checked before memory is
/// allocated, and every byte is checked against the manifest.
/// </summary>
public static class ArtworkFile
{
    public const long MaxArchive = 64L * 1024 * 1024;
    private const int MaxManifest = 128 * 1024;
    private const string ManifestName = "manifest.json";
    private static readonly Dictionary<string, int> Limits = new(StringComparer.Ordinal)
    {
        [ManifestName] = MaxManifest,
        ["base.png"] = Png.MaxBytes,
        ["paint.png"] = Png.MaxBytes,
        ["ink.png"] = Png.MaxBytes,
        ["regions.png"] = Png.MaxBytes,
        ["thumbnail.png"] = Png.MaxBytes,
        ["lesson.json"] = Lesson.MaxBytes,
    };

    public static byte[] Write(ArtworkRecord record, ArtSnapshot art, ArtworkParts parts)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(art);
        ArgumentNullException.ThrowIfNull(parts);
        using var picture = art.Compose();
        using var thumbnail = ArtSnapshot.Thumbnail(picture);
        var files = new Dictionary<string, byte[]>
        {
            ["base.png"] = Png.EncodeOpaque(art.Base),
            ["paint.png"] = Png.Encode(art.Paint),
            ["thumbnail.png"] = Png.EncodeOpaque(thumbnail),
        };
        if (parts.Ink is not null)
        {
            files["ink.png"] = parts.Ink;
        }

        if (parts.Regions is not null)
        {
            files["regions.png"] = parts.Regions;
        }

        if (parts.Lesson is not null)
        {
            files["lesson.json"] = parts.Lesson;
        }

        return Pack(record, files);
    }

    /// <summary>Same pixels with other metadata, for renaming and copying.</summary>
    public static byte[] Rewrite(byte[] archive, Func<ArtworkRecord, ArtworkRecord> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        var (record, files) = Unpack(archive);
        return Pack(change(record), files);
    }

    public static LoadedArtwork Read(byte[] archive)
    {
        var (record, files) = Unpack(archive);
        int w = record.Width, h = record.Height;
        Lesson? lesson = null;
        if (files.TryGetValue("lesson.json", out var json))
        {
            try
            {
                lesson = Lesson.Parse(json);
            }
            catch (ContentException ex)
            {
                throw new InvalidDataException("Invalid lesson.", ex);
            }

            if (record.ModeState.Step >= lesson.Steps.Count)
            {
                throw new InvalidDataException("Invalid lesson step.");
            }
        }

        var regions = files.TryGetValue("regions.png", out var map) ? Png.DecodeRegions(map, w, h) : null;
        if (regions is not null)
        {
            var known = record.ModeState.RegionLabels!.Select(l => (ushort)l.Id).ToHashSet();
            if (regions.Distinct().Any(id => id != 0 && !known.Contains(id)))
            {
                throw new InvalidDataException("The region map does not match its labels.");
            }
        }

        SKBitmap? paper = null, paint = null;
        try
        {
            paper = Png.Decode(files["base.png"], w, h);
            if (Pixels.Span(paper).IndexOfAnyExceptInRange(0xFF000000u, 0xFFFFFFFFu) >= 0)
            {
                throw new InvalidDataException("The background is not opaque.");
            }

            paint = Png.Decode(files["paint.png"], w, h);
            return new LoadedArtwork(record, paper, paint, files.TryGetValue("ink.png", out var ink) ? Png.Decode(ink, w, h) : null, regions, lesson);
        }
        catch
        {
            paper?.Dispose();
            paint?.Dispose();
            throw;
        }
    }

    /// <summary>Checks a finished archive completely, as the last step before it replaces an older one.</summary>
    public static ArtworkRecord Verify(byte[] archive) => Unpack(archive).Record;

    /// <summary>Metadata and thumbnail for the gallery, without touching the large layers.</summary>
    public static (ArtworkRecord Record, byte[] Thumbnail) ReadPreview(Stream stream)
    {
        using var zip = Open(stream);
        var record = ReadManifest(zip);
        var thumbnail = ReadChecked(zip, record, "thumbnail.png");
        CheckThumbnail(record, thumbnail);
        return (record, thumbnail);
    }

    private static byte[] Pack(ArtworkRecord record, Dictionary<string, byte[]> files)
    {
        record = record with
        {
            Files = files.OrderBy(f => f.Key, StringComparer.Ordinal).ToDictionary(f => f.Key, f => new FileInfoEntry(Convert.ToHexStringLower(SHA256.HashData(f.Value)), f.Value.Length)),
        };
        record.Validate();
        CheckNames(record, files.Keys);
        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            Add(ManifestName, JsonSerializer.SerializeToUtf8Bytes(record, StorageJson.Default.ArtworkRecord), CompressionLevel.Optimal);
            foreach (var (name, bytes) in files)
            {
                Add(name, bytes, name.EndsWith(".png", StringComparison.Ordinal) ? CompressionLevel.NoCompression : CompressionLevel.Optimal);
            }

            void Add(string name, byte[] bytes, CompressionLevel level)
            {
                using var entry = zip.CreateEntry(name, level).Open();
                entry.Write(bytes);
            }
        }

        return stream.Length <= MaxArchive ? stream.ToArray() : throw new InvalidDataException("The artwork is too large.");
    }

    private static (ArtworkRecord Record, Dictionary<string, byte[]> Files) Unpack(byte[] archive)
    {
        ArgumentNullException.ThrowIfNull(archive);
        using var zip = Open(new MemoryStream(archive, writable: false));
        var record = ReadManifest(zip);
        var files = record.Files.Keys.ToDictionary(name => name, name => ReadChecked(zip, record, name));
        foreach (var name in files.Keys.Where(n => n is not ("thumbnail.png" or "lesson.json")))
        {
            if (Png.Measure(files[name]) != (record.Width, record.Height))
            {
                throw new InvalidDataException($"{name} has the wrong size.");
            }
        }

        CheckThumbnail(record, files["thumbnail.png"]);
        return (record, files);
    }

    private static ZipArchive Open(Stream stream)
    {
        if (stream.Length > MaxArchive)
        {
            stream.Dispose();
            throw new InvalidDataException("The file is too large.");
        }

        var zip = new ZipArchive(stream, ZipArchiveMode.Read);
        try
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            long total = 0;
            if (zip.Entries.Count > 8)
            {
                throw new InvalidDataException("Too many files.");
            }

            foreach (var entry in zip.Entries)
            {
                // Exact known names only, so folders, absolute paths and ".." can never appear. The upper bits hold Unix file types such as links.
                var type = (entry.ExternalAttributes >> 16) & 0xF000;
                if (!Limits.TryGetValue(entry.FullName, out var limit) || !names.Add(entry.FullName) || entry.IsEncrypted || type is not (0 or 0x8000)
                    || entry.Length < 0 || entry.Length > limit || (total += entry.Length) > MaxArchive)
                {
                    throw new InvalidDataException("Unexpected file.");
                }
            }

            return zip;
        }
        catch
        {
            zip.Dispose();
            throw;
        }
    }

    private static ArtworkRecord ReadManifest(ZipArchive zip)
    {
        var json = ReadEntry(zip, ManifestName);
        try
        {
            if (StorageJson.Version(json) > ArtworkRecord.CurrentSchema)
            {
                throw new NewerVersionException();
            }

            var record = JsonSerializer.Deserialize(json, StorageJson.Default.ArtworkRecord) ?? throw new InvalidDataException("Empty manifest.");
            if (record.SchemaVersion != ArtworkRecord.CurrentSchema)
            {
                throw new InvalidDataException("Unknown version.");
            }

            record.Validate();
            CheckNames(record, record.Files.Keys);
            if (zip.Entries.Count != record.Files.Count + 1)
            {
                throw new InvalidDataException("Files do not match the manifest.");
            }

            return record;
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("Invalid manifest.", ex);
        }
    }

    private static void CheckNames(ArtworkRecord record, IEnumerable<string> names)
    {
        string[] expected = record.ArtMode switch
        {
            ArtMode.ColoringBook => ["base.png", "ink.png", "paint.png", "regions.png", "thumbnail.png"],
            ArtMode.LearnToDraw => ["base.png", "lesson.json", "paint.png", "thumbnail.png"],
            _ => ["base.png", "paint.png", "thumbnail.png"],
        };
        if (!names.Order(StringComparer.Ordinal).SequenceEqual(expected))
        {
            throw new InvalidDataException("The files do not belong to this mode.");
        }
    }

    private static void CheckThumbnail(ArtworkRecord record, byte[] thumbnail)
    {
        var scale = (double)ArtSnapshot.ThumbnailSide / Math.Max(record.Width, record.Height);
        if (Png.Measure(thumbnail) != ((int)Math.Round(record.Width * scale), (int)Math.Round(record.Height * scale)))
        {
            throw new InvalidDataException("The preview has the wrong size.");
        }
    }

    private static byte[] ReadChecked(ZipArchive zip, ArtworkRecord record, string name)
    {
        var bytes = ReadEntry(zip, name);
        var expected = record.Files[name];
        return bytes.Length == expected.Bytes && Convert.ToHexStringLower(SHA256.HashData(bytes)) == expected.Sha256
            ? bytes
            : throw new InvalidDataException($"{name} is damaged.");
    }

    /// <summary>Reads at most the declared length, whatever the compressed data really contains.</summary>
    private static byte[] ReadEntry(ZipArchive zip, string name)
    {
        var entry = zip.GetEntry(name) ?? throw new InvalidDataException($"{name} is missing.");
        using var stream = entry.Open();
        var bytes = new byte[entry.Length];
        try
        {
            stream.ReadExactly(bytes);
        }
        catch (EndOfStreamException ex)
        {
            throw new InvalidDataException($"{name} is cut off.", ex);
        }

        return stream.ReadByte() < 0 ? bytes : throw new InvalidDataException($"{name} is longer than declared.");
    }
}
