using Good.Draw.Core;
using Good.Draw.Rendering;
using SkiaSharp;

namespace Good.Draw.Authoring;

/// <summary>Contact sheets of the real files, for looking at them.</summary>
internal static class Review
{
    private static readonly SKSamplingOptions Smooth = new(SKFilterMode.Linear, SKMipmapMode.Linear);

    public static void Write(string content, string folder)
    {
        Directory.CreateDirectory(folder);
        var library = ContentLibrary.OpenAsync(p => Task.FromResult<Stream>(File.OpenRead(Path.Combine(content, p)))).GetAwaiter().GetResult();
        var c = library.Catalog;
        Parallel.Invoke(new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, [
            .. Catalog.ColoringTiers.Select(t => (Action)(() => Sheet($"coloring-{t}", 480, 4, [.. c.Of("coloring").Where(e => e.Tier == t)], (canvas, e) => Colored(library, canvas, e)))),
            () => Sheet("lines", 240, 8, [.. c.Of("coloring")], (canvas, e) => Picture(library, canvas, e, "thumbnail")),
            () => Sheet("lessons", 230, 8, [.. c.Of("lesson").SelectMany(e => Enumerable.Repeat(e, 8))], null),
            () => Sheet("stickers", 230, 8, [.. c.Of("sticker")], (canvas, e) => Picture(library, canvas, e, "color"), "#BFD9C7"),
            () => Sheet("stickers-dark", 180, 10, [.. c.Of("sticker")], (canvas, e) => Picture(library, canvas, e, "color"), "#242632"),
            () => Sheet("stamps", 230, 8, [.. c.Of("sticker").Where(e => e.Files.ContainsKey("mask"))], (canvas, e) => Picture(library, canvas, e, "mask", new SKColor(0x36, 0x5C, 0xC4))),
            () => Sheet("scenes", 480, 3, [.. c.Of("scene")], (canvas, e) => Scene(library, canvas, e)),
            () => Sheet("symmetry", 300, 4, [.. c.Of("symmetry")], (canvas, e) => Picture(library, canvas, e, "thumbnail")),
            () => Sheet("frames", 300, 3, [.. c.Of("frame")], (canvas, e) => Picture(library, canvas, e, "image"), "#E7E2D9"),
            () => Sheet("frames-56", 56, 3, [.. c.Of("frame")], (canvas, e) => Picture(library, canvas, e, "image"), "#E7E2D9"),
            () => Sheet("cards", 300, 3, [.. c.Of("mode-card")], (canvas, e) => Picture(library, canvas, e, "image"), "#FAF7F0"),
        ]);

        void Sheet(string name, int cell, int columns, CatalogEntry[] entries, Action<SKCanvas, CatalogEntry>? draw, string background = "#FFFFFF")
        {
            using var bitmap = Pixels.Create(cell * columns, cell * ((entries.Length + columns - 1) / columns));
            using var canvas = new SKCanvas(bitmap);
            canvas.Clear(SKColor.Parse(background));
            for (var i = 0; i < entries.Length; i++)
            {
                canvas.Save();
                canvas.Translate(i % columns * cell, i / columns * cell);
                canvas.Scale((cell - 4) / 1536f);
                if (draw is not null)
                {
                    draw(canvas, entries[i]);
                }
                else
                {
                    var lesson = library.ReadLessonAsync(entries[i]).GetAwaiter().GetResult();
                    if (i % 8 < lesson.Steps.Count)
                    {
                        GuideRenderer.DrawReference(canvas, lesson, i % 8);
                    }
                    else if (i % 8 == lesson.Steps.Count)
                    {
                        GuideRenderer.DrawFinished(canvas, lesson);
                    }
                }

                canvas.Restore();
            }

            canvas.Flush();
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), Png.EncodeOpaque(bitmap));
        }
    }

    private static void Picture(ContentLibrary library, SKCanvas canvas, CatalogEntry entry, string role, SKColor? tint = null)
    {
        using var bitmap = library.ReadImageAsync(entry.File(role)).GetAwaiter().GetResult();
        using var image = SKImage.FromBitmap(bitmap);
        using var paint = new SKPaint { ColorFilter = tint is { } t ? SKColorFilter.CreateBlendMode(t, SKBlendMode.SrcIn) : null };
        canvas.DrawImage(image, new SKRect(0, 0, 1536, 1536), Smooth, paint);
    }

    /// <summary>Every region in its own color, painted by the engine.</summary>
    private static void Colored(ContentLibrary library, SKCanvas canvas, CatalogEntry entry)
    {
        var ids = Png.DecodeRegions(library.ReadAsync(entry.File("regions")).GetAwaiter().GetResult(), 1536, 1536);
        using var art = new ArtCanvas(1536, 1536, Palette.White, ink: library.ReadImageAsync(entry.File("line")).GetAwaiter().GetResult(), regions: ids);
        foreach (var label in library.ReadLabelsAsync(entry).GetAwaiter().GetResult())
        {
            art.FillRegion(label.Id, Rgb.FromHsl(label.Id * 137.5, .6, .8));
        }

        using var image = SKImage.FromBitmap(art.Display);
        canvas.DrawImage(image, new SKRect(0, 0, 1536, 1536), Smooth);
    }

    private static void Scene(ContentLibrary library, SKCanvas canvas, CatalogEntry entry)
    {
        Picture(library, canvas, entry, "background");
        var stickers = library.Catalog.Of("sticker").ToList();
        var start = library.Catalog.Of("scene").ToList().IndexOf(entry) * 4;
        for (var i = 0; i < 6; i++)
        {
            canvas.Save();
            canvas.Translate(170 + (i % 3 * 440), 520 + (i / 3 * 430));
            canvas.Scale(300 / 1536f);
            Picture(library, canvas, stickers[(start + (i * 7)) % stickers.Count], "color");
            canvas.Restore();
        }
    }
}
