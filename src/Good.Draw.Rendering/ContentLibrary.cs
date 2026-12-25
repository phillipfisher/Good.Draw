using System.Security.Cryptography;
using System.Text.Json;
using Good.Draw.Core;
using SkiaSharp;

namespace Good.Draw.Rendering;

/// <summary>Reads the bundled art. Every file is checked against the catalog before it is decoded.</summary>
public sealed class ContentLibrary
{
    private readonly Func<string, Task<Stream>> _open;

    private ContentLibrary(Catalog catalog, Func<string, Task<Stream>> open)
    {
        Catalog = catalog;
        _open = open;
    }

    public Catalog Catalog { get; }

    public static async Task<ContentLibrary> OpenAsync(Func<string, Task<Stream>> open)
    {
        ArgumentNullException.ThrowIfNull(open);
        return new ContentLibrary(Catalog.Parse(await ReadAsync(open, "catalog.json", Catalog.MaxBytes).ConfigureAwait(false)), open);
    }

    public async Task<byte[]> ReadAsync(CatalogFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        var bytes = await ReadAsync(_open, file.Path, file.Bytes).ConfigureAwait(false);
        return bytes.Length == file.Bytes && Convert.ToHexStringLower(SHA256.HashData(bytes)) == file.Sha256
            ? bytes
            : throw new ContentException($"{file.Path} is damaged.");
    }

    public async Task<SKBitmap> ReadImageAsync(CatalogFile file)
    {
        var bytes = await ReadAsync(file).ConfigureAwait(false);
        return Png.Decode(bytes, file.Width, file.Height);
    }

    public async Task<Lesson> ReadLessonAsync(CatalogEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        var lesson = Lesson.Parse(await ReadAsync(entry.File("guide")).ConfigureAwait(false));
        return lesson.Id == entry.Id && lesson.Revision == entry.Revision ? lesson : throw new ContentException("The lesson does not match the catalog.");
    }

    public async Task<IReadOnlyList<RegionLabel>> ReadLabelsAsync(CatalogEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return ParseLabels(await ReadAsync(entry.File("labels")).ConfigureAwait(false));
    }

    public static IReadOnlyList<RegionLabel> ParseLabels(byte[] json)
    {
        try
        {
            var labels = JsonSerializer.Deserialize(json, CoreJson.Default.RegionLabelArray);
            return labels is { Length: > 0 and <= RegionLabel.MaxRegions } && labels.All(l => l.Id is > 0 and <= RegionLabel.MaxRegions && Titles.IsValid(l.FallbackLabel))
                && labels.DistinctBy(l => l.Id).Count() == labels.Length && labels.DistinctBy(l => l.FallbackLabel).Count() == labels.Length
                ? labels
                : throw new ContentException("Invalid region labels.");
        }
        catch (JsonException ex)
        {
            throw new ContentException("Invalid region labels.", ex);
        }
    }

    private static async Task<byte[]> ReadAsync(Func<string, Task<Stream>> open, string path, long limit)
    {
        await using var stream = await open(path).ConfigureAwait(false);
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await stream.ReadAsync(chunk).ConfigureAwait(false)) > 0)
        {
            if (buffer.Length + read > limit)
            {
                throw new ContentException($"{path} is larger than expected.");
            }

            buffer.Write(chunk, 0, read);
        }

        return buffer.ToArray();
    }
}
