using System.Security.Cryptography;
using System.Text.Json;
using Good.Draw.Core;
using Good.Draw.Rendering;
using SkiaSharp;

namespace Good.Draw.Authoring;

/// <summary>Turns the source shapes into the bundled files and their catalog. The output is the same on every run.</summary>
public static class Builder
{
    private const int CatalogRevision = 1;
    private const int Thumb = 320;

    public static int Run(string[] args)
    {
        var command = args.FirstOrDefault() ?? "check";
        var content = args.ElementAtOrDefault(1) ?? Path.Combine("src", "Good.Draw.App", "Resources", "Raw", "content");
        switch (command)
        {
            case "build":
                Build(content);
                break;
            case "check":
                break;
            case "review":
                Review.Write(content, args.ElementAtOrDefault(2) ?? Path.Combine("artifacts", "review"));
                return 0;
            default:
                Console.Error.WriteLine("Commands: build, check, review.");
                return 2;
        }

        var problems = Validator.Check(content);
        foreach (var problem in problems)
        {
            Console.Error.WriteLine(problem);
        }

        Console.WriteLine(problems.Count == 0 ? "Content is valid: " + Validator.Summary(content) : $"{problems.Count} problems.");
        return problems.Count == 0 ? 0 : 1;
    }

    public static void Build(string folder)
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, true);
        }

        var pages = PagesSimple.All().Concat(PagesClassic.All()).Concat(PagesDetailed.All()).ToList();
        var jobs = new List<Func<CatalogEntry>>();
        jobs.AddRange(pages.Select(p => (Func<CatalogEntry>)(() => Coloring(folder, p))));
        jobs.AddRange(Lessons.All().Select(l => (Func<CatalogEntry>)(() => LessonEntry(folder, l.Lesson, l.Tier, l.Description))));
        jobs.AddRange(Stickers.All().Select(s => (Func<CatalogEntry>)(() => StickerEntry(folder, s))));
        jobs.AddRange(Pictures.Scenes().Select(s => (Func<CatalogEntry>)(() => Scene(folder, s.Id, s.Title, s.Description, s.Draw))));
        jobs.AddRange(Symmetry.Presets.Select(p => (Func<CatalogEntry>)(() => Pattern(folder, p))));
        jobs.AddRange(Pictures.Frames().Select(f => (Func<CatalogEntry>)(() => Entry("frame", f.Id, f.Title, new() { ["image"] = Image(folder, $"frames/{f.Id}.png", Brush.Render(512, f.Draw), false) }))));
        jobs.AddRange(Pictures.Cards().Select(c => (Func<CatalogEntry>)(() => Entry("mode-card", c.Id, c.Title, new() { ["image"] = Image(folder, $"mode-cards/{c.Id}.png", Brush.Render(384, c.Draw), false) }))));
        var entries = jobs.AsParallel().AsOrdered().WithDegreeOfParallelism(Math.Max(1, Environment.ProcessorCount / 2)).Select(j => j()).ToList();
        var catalog = new Catalog(Catalog.CurrentSchema, CatalogRevision, entries);
        catalog.Validate();
        File.WriteAllBytes(Path.Combine(folder, "catalog.json"), catalog.ToJson());
    }

    private static CatalogEntry Coloring(string folder, ColoringPage page)
    {
        var (line, regions) = page.Render();
        var (width, height) = (line.Width, line.Height);
        using var white = Pixels.Create(line.Width, line.Height);
        Pixels.Span(white).Fill(0xFFFFFFFF);
        using (var canvas = new SKCanvas(white))
        {
            canvas.DrawBitmap(line, 0, 0, SKSamplingOptions.Default);
        }

        var labels = JsonSerializer.SerializeToUtf8Bytes([.. page.Labels], CoreJson.Default.RegionLabelArray);
        return Entry("coloring", page.Id, page.Title, new()
        {
            ["line"] = Image(folder, $"coloring/{page.Id}/line.png", line, false),
            ["regions"] = Write(folder, $"coloring/{page.Id}/regions.png", Png.EncodeRegions(regions, width, height), width, height),
            ["labels"] = Write(folder, $"coloring/{page.Id}/labels.json", labels),
            ["thumbnail"] = Image(folder, $"coloring/{page.Id}/thumbnail.png", ArtSnapshot.Thumbnail(white, Thumb), true),
        }) with { Tier = page.Tier, Category = page.Category, Description = page.Description };
    }

    private static CatalogEntry LessonEntry(string folder, Lesson lesson, string tier, string description)
    {
        using var picture = Pixels.Create(768, 768);
        Pixels.Span(picture).Fill(0xFFFFFFFF);
        using (var canvas = new SKCanvas(picture))
        {
            canvas.Scale(.5f);
            GuideRenderer.DrawFinished(canvas, lesson);
        }

        return Entry("lesson", lesson.Id, lesson.Title, new()
        {
            ["guide"] = Write(folder, $"lessons/{lesson.Id}/guide.json", lesson.ToJson()),
            ["thumbnail"] = Image(folder, $"lessons/{lesson.Id}/thumbnail.png", ArtSnapshot.Thumbnail(picture, Thumb), true),
        }) with { Tier = tier, Description = description };
    }

    private static CatalogEntry StickerEntry(string folder, Sticker s)
    {
        var files = new Dictionary<string, CatalogFile> { ["color"] = Image(folder, $"stickers/{s.Id}/color.png", s.Render(), false) };
        if (s.Tintable)
        {
            files["mask"] = Image(folder, $"stickers/{s.Id}/mask.png", s.RenderMask(), false);
        }

        return Entry("sticker", s.Id, s.Title, files) with { Category = s.Category, Description = s.Description };
    }

    private static CatalogEntry Scene(string folder, string id, string title, string description, Action<Brush> draw)
    {
        using var background = Brush.Render(1536, draw);
        // White paper on a white card would look like a missing picture.
        using var preview = Brush.Render(1536, id == "blank" ? new Action<Brush>(b => { draw(b); b.Line(Shapes.Rect(24, 24, 952, 952), "#AEB4C2", 12); }) : draw);
        return Entry("scene", id, title, new()
        {
            ["background"] = Write(folder, $"scenes/{id}/background.png", Png.EncodeOpaque(background, 9), 1536, 1536),
            ["thumbnail"] = Image(folder, $"scenes/{id}/thumbnail.png", ArtSnapshot.Thumbnail(preview, Thumb), true),
        }) with { Description = description };
    }

    /// <summary>Draws the same two strokes with the real engine, so the preview cannot disagree with the pattern.</summary>
    private static CatalogEntry Pattern(string folder, string preset)
    {
        using var art = new ArtCanvas(1536, 1536, Palette.White);
        var transforms = Symmetry.Transforms(preset, 1536, 1536);
        Stroke("#935AC1", ToolSize.Large, (800, 640), (860, 480), (1000, 330), (1180, 300), (1260, 420), (1180, 540), (1040, 560));
        Stroke("#26ADA6", ToolSize.Large, (830, 700), (1010, 690), (1200, 650), (1350, 560));
        Stroke("#F28A35", ToolSize.Large, (900, 260), (905, 262));
        using var snapshot = art.Snapshot();
        using var picture = snapshot.Compose();
        var (title, text) = preset switch
        {
            "mirror" => ("Mirror", "Left and right match"),
            "up-down" => ("Up & Down", "Top and bottom match"),
            "four-corners" => ("Four Corners", "All four corners match"),
            "pinwheel-4" => ("Pinwheel 4", "Four turning copies"),
            "flower-6" => ("Flower 6", "Six turning copies"),
            "star-8" => ("Star 8", "Eight turning copies"),
            _ => ("Kaleidoscope", "Eight mirrored and turning copies"),
        };
        return Entry("symmetry", preset, title, new() { ["thumbnail"] = Image(folder, $"symmetry/{preset}.png", ArtSnapshot.Thumbnail(picture, Thumb), true) }) with { Description = text };

        void Stroke(string color, ToolSize size, params (double X, double Y)[] points)
        {
            art.BeginStroke(new StrokeStyle(ToolKind.Brush, size, Rgb.Parse(color), 1, transforms), new Pt(points[0].X, points[0].Y));
            foreach (var (x, y) in points.Skip(1))
            {
                art.ContinueStroke(new Pt(x, y));
            }

            art.Commit();
        }
    }

    private static CatalogEntry Entry(string kind, string id, string title, Dictionary<string, CatalogFile> files) =>
        new(kind, id, 1, $"{kind switch { "mode-card" => "Mode", "coloring" => "Page", _ => char.ToUpperInvariant(kind[0]) + kind[1..] }}_{id.Replace('-', '_')}", title, files);

    private static CatalogFile Image(string folder, string path, SKBitmap bitmap, bool opaque)
    {
        using (bitmap)
        {
            return Write(folder, path, opaque ? Png.EncodeOpaque(bitmap, 9) : Png.Encode(bitmap, 9), bitmap.Width, bitmap.Height);
        }
    }

    private static CatalogFile Write(string folder, string path, byte[] bytes, int width = 0, int height = 0)
    {
        var full = Path.Combine(folder, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllBytes(full, bytes);
        return new CatalogFile(path, bytes.Length, Convert.ToHexStringLower(SHA256.HashData(bytes)), width, height);
    }
}
