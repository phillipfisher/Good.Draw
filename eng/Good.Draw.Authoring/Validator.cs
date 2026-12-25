using System.Text.Json;
using Good.Draw.Core;
using Good.Draw.Rendering;
using SkiaSharp;

namespace Good.Draw.Authoring;

/// <summary>Checks the finished files the way the app reads them, plus the authoring rules in docs/CONTENT.md.</summary>
public static class Validator
{
    private const int Side = 1536;
    private static readonly Dictionary<string, int> Counts = new() { ["coloring"] = 24, ["lesson"] = 12, ["sticker"] = 40, ["scene"] = 9, ["symmetry"] = 7, ["frame"] = 3, ["mode-card"] = 6 };

    /// <summary>Tier: fewest and most regions, and the smallest square that must fit inside the main part of each region.</summary>
    private static readonly Dictionary<string, (int Min, int Max, int Room)> Tiers = new() { ["simple"] = (4, 12, 40), ["classic"] = (12, 28, 22), ["detailed"] = (28, 90, 12) };

    public static string Summary(string folder)
    {
        var catalog = Catalog.Parse(File.ReadAllBytes(Path.Combine(folder, "catalog.json")));
        return string.Join(", ", Counts.Keys.Select(k => $"{catalog.Of(k).Count()} {k}")) + $", {catalog.Entries.Sum(e => e.Files.Values.Sum(f => f.Bytes)) / 1024} KiB";
    }

    public static IReadOnlyList<string> Check(string folder)
    {
        ContentLibrary library;
        try
        {
            library = ContentLibrary.OpenAsync(p => Task.FromResult<Stream>(File.OpenRead(Path.Combine(folder, p)))).GetAwaiter().GetResult();
        }
        catch (Exception ex) when (ex is ContentException or IOException)
        {
            return [ex.Message];
        }

        var problems = new List<string>();
        var catalog = library.Catalog;
        foreach (var (kind, count) in Counts)
        {
            if (catalog.Of(kind).Count() != count)
            {
                problems.Add($"Expected {count} {kind} entries.");
            }
        }

        if (Catalog.ColoringTiers.Any(t => catalog.Of("coloring").Count(e => e.Tier == t) != 8) || Catalog.LessonTiers.Any(t => catalog.Of("lesson").Count(e => e.Tier == t) != 4)
            || Catalog.StickerCategories.Any(c => catalog.Of("sticker").Count(e => e.Category == c) != 8))
        {
            problems.Add("Wrong number of entries in a tier or category.");
        }

        var listed = catalog.Entries.SelectMany(e => e.Files.Values).Select(f => f.Path).Append("catalog.json").ToHashSet(StringComparer.Ordinal);
        problems.AddRange(Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(folder, f).Replace('\\', '/')).Where(f => !listed.Contains(f)).Select(f => $"{f} is not in the catalog."));
        problems.AddRange(catalog.Entries.SelectMany(e => e.Files.Select(f => (Entry: e, f.Key, f.Value))).GroupBy(f => f.Value.Sha256).Where(g => g.Count() > 1).Select(g => $"Same picture twice: {string.Join(", ", g.Select(f => f.Value.Path))}"));
        problems.AddRange(catalog.Entries.AsParallel().AsOrdered().WithDegreeOfParallelism(Math.Max(1, Environment.ProcessorCount / 2)).SelectMany(e => CheckEntry(library, e)));
        return problems;
    }

    /// <summary>All problems of one region map with its labels and line art.</summary>
    public static IEnumerable<string> CheckRegions(ushort[] ids, SKBitmap line, IReadOnlyList<RegionLabel> labels, string tier, int width, int height)
    {
        var problems = new List<string>();
        var known = labels.Select(l => l.Id).ToHashSet();
        var used = ids.Distinct().Select(i => (int)i).ToHashSet();
        if (used.Contains(0))
        {
            problems.Add("Some paper belongs to no region.");
        }

        problems.AddRange(used.Where(i => i != 0 && !known.Contains(i)).Select(i => $"Region {i} has no label."));
        problems.AddRange(known.Where(i => !used.Contains(i)).Select(i => $"{labels.First(l => l.Id == i).FallbackLabel} is not visible."));
        var (min, max, room) = Tiers[tier];
        if (labels.Count < min || labels.Count > max)
        {
            problems.Add($"{labels.Count} regions; {tier} pages have {min} to {max}.");
        }

        // Largest ink-free square per region: big enough means that a finger or the zoomed-in tap can hit it.
        var largest = new int[RegionLabel.MaxRegions + 1];
        var square = new int[ids.Length];
        var ink = Pixels.Span(line);
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var i = (y * width) + x;
                if (Pixels.Alpha(ink[i]) >= 128)
                {
                    continue;
                }

                var size = 1;
                if (x > 0 && y > 0 && ids[i - 1] == ids[i] && ids[i - width] == ids[i] && ids[i - width - 1] == ids[i])
                {
                    size = 1 + Math.Min(square[i - 1], Math.Min(square[i - width], square[i - width - 1]));
                }

                square[i] = size;
                largest[ids[i]] = Math.Max(largest[ids[i]], size);
            }
        }

        problems.AddRange(labels.Where(l => used.Contains(l.Id) && largest[l.Id] < room).Select(l => $"{l.FallbackLabel} is too small ({largest[l.Id]} of {room} pixels)."));

        // Two regions may only meet under ink. The page edge and shapes without an outline are the exceptions to look for here.
        var leaks = 0;
        for (var y = 1; y < height; y++)
        {
            for (var x = 1; x < width; x++)
            {
                var i = (y * width) + x;
                if ((ids[i] != ids[i - 1] || ids[i] != ids[i - width]) && Pixels.Alpha(ink[i]) < 128)
                {
                    leaks++;
                }
            }
        }

        if (leaks > 0)
        {
            problems.Add($"{leaks} border pixels are not covered by ink.");
        }

        return problems;
    }

    private static List<string> CheckEntry(ContentLibrary library, CatalogEntry entry)
    {
        var problems = new List<string>();
        try
        {
            foreach (var file in entry.Files.Values)
            {
                var bytes = library.ReadAsync(file).GetAwaiter().GetResult();
                if (file.Width > 0 && Png.Measure(bytes) != (file.Width, file.Height))
                {
                    problems.Add("Wrong picture size in the catalog.");
                }
            }

            switch (entry.Kind)
            {
                case "coloring":
                    using (var line = library.ReadImageAsync(entry.File("line")).GetAwaiter().GetResult())
                    {
                        var ids = Png.DecodeRegions(library.ReadAsync(entry.File("regions")).GetAwaiter().GetResult(), Side, Side);
                        problems.AddRange(CheckRegions(ids, line, library.ReadLabelsAsync(entry).GetAwaiter().GetResult(), entry.Tier!, Side, Side));
                    }

                    break;
                case "lesson":
                    problems.AddRange(CheckLesson(library.ReadLessonAsync(entry).GetAwaiter().GetResult()));
                    break;
                case "sticker":
                    foreach (var file in entry.Files.Values)
                    {
                        using var image = library.ReadImageAsync(file).GetAwaiter().GetResult();
                        problems.AddRange(CheckMargin(image, 24));
                    }

                    break;
                case "scene":
                    using (var image = library.ReadImageAsync(entry.File("background")).GetAwaiter().GetResult())
                    {
                        if ((image.Width, image.Height) != (Side, Side) || Pixels.Span(image).ToArray().Any(p => Pixels.Alpha(p) != 255))
                        {
                            problems.Add("The background is not an opaque square.");
                        }
                    }

                    break;
                case "frame":
                    using (var image = library.ReadImageAsync(entry.File("image")).GetAwaiter().GetResult())
                    {
                        var pixels = Pixels.Span(image);
                        for (var i = 0; i < pixels.Length; i++)
                        {
                            double x = (i % 512) - 255.5, y = (i / 512) - 255.5;
                            if (Pixels.Alpha(pixels[i]) > 0 && Math.Sqrt((x * x) + (y * y)) < 256 * .7)
                            {
                                problems.Add("The frame covers the avatar.");
                                break;
                            }
                        }
                    }

                    break;
            }
        }
        catch (Exception ex) when (ex is ContentException or IOException or InvalidDataException)
        {
            problems.Add(ex.Message);
        }

        return [.. problems.Select(p => $"{entry.Kind}:{entry.Id}: {p}")];
    }

    private static IEnumerable<string> CheckLesson(Lesson lesson)
    {
        uint[]? before = null;
        for (var step = 0; step < lesson.Steps.Count; step++)
        {
            // One style for all steps, so that only new geometry makes a difference.
            using var bitmap = Pixels.Create(384, 384);
            using (var canvas = new SKCanvas(bitmap))
            using (var paint = new SKPaint { IsStroke = true, StrokeWidth = 14 })
            {
                canvas.Scale(.25f);
                foreach (var shape in lesson.Steps.Take(step + 1).SelectMany(s => s.Shapes))
                {
                    using var path = GuideRenderer.ToPath(shape);
                    canvas.DrawPath(path, paint);
                    if (path.TightBounds is var b && (b.Left < 20 || b.Top < 20 || b.Right > 1516 || b.Bottom > 1516))
                    {
                        yield return $"Step {step + 1} is cut off at the edge.";
                    }
                }
            }

            var now = Pixels.Span(bitmap).ToArray();
            if (before is not null && now.Zip(before).Count(p => p.First != p.Second) < 40)
            {
                yield return $"Step {step + 1} adds nothing visible.";
            }

            before = now;
        }
    }

    private static IEnumerable<string> CheckMargin(SKBitmap image, int margin)
    {
        var pixels = Pixels.Span(image).ToArray();
        if (pixels.Where((p, i) => p != 0 && (i % image.Width < margin || i / image.Width < margin || i % image.Width >= image.Width - margin || i / image.Width >= image.Height - margin)).Any())
        {
            yield return "The sticker touches its margin.";
        }

        if (pixels.Count(p => Pixels.Alpha(p) == 255) < pixels.Length / 25)
        {
            yield return "The sticker is almost empty.";
        }
    }
}
