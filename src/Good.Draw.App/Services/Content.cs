using System.Collections.Concurrent;
using SkiaSharp;

namespace Good.Draw.App.Services;

/// <summary>The bundled art, shared by all players.</summary>
public static class Content
{
    private static readonly ConcurrentDictionary<(string Id, bool Mask), Task<SKImage>> Stickers = new();
    private static readonly ConcurrentDictionary<string, Task<byte[]>> SmallStickers = new();
    private static Task<ContentLibrary>? _library;

    public static Task<ContentLibrary> LibraryAsync() => _library ??= ContentLibrary.OpenAsync(Open);

    /// <summary>Available after <see cref="LibraryAsync"/> completed, which happens before any page is shown.</summary>
    public static ContentLibrary Library => _library is { IsCompletedSuccessfully: true } ready ? ready.Result : throw new InvalidOperationException("The art is not loaded yet.");

    public static ImageSource Picture(CatalogFile file) => ImageSource.FromStream(_ => Open(file.Path));

    public static CatalogEntry? Find(string kind, string? id) => Library.Catalog.Of(kind).FirstOrDefault(e => e.Id == id);

    /// <summary>The translated name, or the authored English one.</summary>
    public static string Name(CatalogEntry entry) => Text.Find(entry.TitleKey, entry.Title);

    public static Task<SKImage> StickerAsync(CatalogEntry entry, bool mask) => Stickers.GetOrAdd((entry.Id, mask), _ => Task.Run(async () =>
    {
        using var bitmap = await Library.ReadImageAsync(entry.File(mask ? "mask" : "color")).ConfigureAwait(false);
        return SKImage.FromBitmap(bitmap);
    }));

    /// <summary>A small copy for the row of stickers, where forty full pictures would waste memory.</summary>
    public static ImageSource SmallSticker(CatalogEntry entry) => ImageSource.FromStream(async _ => new MemoryStream(await SmallStickers.GetOrAdd(entry.Id, _ => Task.Run(async () =>
    {
        using var full = await Library.ReadImageAsync(entry.File("color")).ConfigureAwait(false);
        using var small = full.Resize(new SKImageInfo(160, 160, full.ColorType, full.AlphaType), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        using var png = small.Encode(SKEncodedImageFormat.Png, 100);
        return png.ToArray();
    })).ConfigureAwait(false), writable: false));

    private static Task<Stream> Open(string path) => FileSystem.Current.OpenAppPackageFileAsync("content/" + path);
}

/// <summary>Localized text with formatting.</summary>
public static class Text
{
    public static string Format(string format, params object?[] values) => string.Format(System.Globalization.CultureInfo.CurrentCulture, format, values);

    public static string Find(string key, string fallback) => Strings.ResourceManager.GetString(key, Strings.Culture) ?? fallback;

    public static string Name(Swatch swatch) => Find(swatch.Key, swatch.Name);

    /// <summary>Palette name, or a plain description for a custom color.</summary>
    public static string Name(Rgb color) => Palette.Find(color) is { } swatch ? Name(swatch) : Strings.CustomColor;

    public static string Name(ArtMode mode) => mode switch
    {
        ArtMode.ColoringBook => Strings.ColoringBook,
        ArtMode.LearnToDraw => Strings.LearnToDraw,
        ArtMode.MirrorMagic => Strings.MirrorMagic,
        ArtMode.StampsStickers => Strings.StampsStickers,
        _ => Strings.FreeDraw,
    };

    public static string Name(ToolKind tool) => tool switch
    {
        ToolKind.Brush => Strings.Brush,
        ToolKind.Crayon => Strings.Crayon,
        ToolKind.Marker => Strings.Marker,
        ToolKind.Pencil => Strings.Pencil,
        ToolKind.Rainbow => Strings.Rainbow,
        ToolKind.Eraser => Strings.Eraser,
        ToolKind.Fill => Strings.Fill,
        ToolKind.Sticker => Strings.Sticker,
        _ => Strings.Hand,
    };

    public static string Name(ToolSize size) => size switch { ToolSize.Small => Strings.Small, ToolSize.Medium => Strings.Medium, _ => Strings.Large };
}
