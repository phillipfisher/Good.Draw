using System.Text;
using Good.Draw.Authoring;
using Good.Draw.Core;
using Good.Draw.Rendering;
using static Good.Draw.Tests.Support;

namespace Good.Draw.Tests;

public sealed class ContentTests
{
    [Fact] // C01-C05
    public void BundledContent_IsValid() => Assert.Empty(Validator.Check(Content));

    [Fact]
    public void BundledContent_MatchesTheInventory()
    {
        using var json = System.Text.Json.JsonDocument.Parse(File.ReadAllBytes(Path.Combine(Repository, "content", "starter-content.json")));
        var text = json.RootElement.GetRawText();
        foreach (var entry in Library.Catalog.Entries.Where(e => e.Kind is "coloring" or "lesson" or "sticker"))
        {
            Assert.Contains($"\"{entry.Id}\"", text, StringComparison.Ordinal);
        }
    }

    [Fact] // C06
    public void BundledContent_HasNoAddressesOrScripts()
    {
        foreach (var file in Directory.EnumerateFiles(Content, "*.json", SearchOption.AllDirectories))
        {
            var text = File.ReadAllText(file);
            Assert.DoesNotContain("://", text, StringComparison.Ordinal);
            Assert.DoesNotContain("<script", text, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact] // C02
    public void RegionProblems_AreFound()
    {
        const int side = 96;
        using var ink = Pixels.Create(side, side);
        var ids = new ushort[side * side];
        for (var i = 0; i < ids.Length; i++)
        {
            ids[i] = (ushort)(i % side < 48 ? 1 : 2);
        }

        RegionLabel[] labels = [new(1, "a", "A"), new(3, "c", "C")];
        var problems = Validator.CheckRegions(ids, ink, labels, "simple", side, side).ToList();
        Assert.Contains(problems, p => p.Contains("no label", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Contains("not visible", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Contains("not covered by ink", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Contains("2 regions", StringComparison.Ordinal));
        ids[5] = 0;
        Assert.Contains(Validator.CheckRegions(ids, ink, labels, "simple", side, side), p => p.Contains("no region", StringComparison.Ordinal));
    }

    [Theory] // C01, C03
    [InlineData("\"schemaVersion\":1", "\"schemaVersion\":2")]
    [InlineData("\"kind\":\"circle\"", "\"kind\":\"script\"")]
    [InlineData("\"viewBox\":1536", "\"viewBox\":10")]
    [InlineData("\"commands\":\"ML\"", "\"commands\":\"MX\"")]
    [InlineData("[768,768,270]", "[768,768,1e9]")]
    [InlineData("[768,768,270]", "[768,768]")]
    [InlineData("#F7CF42", "url(x)")]
    [InlineData("\"steps\":[", "\"steps\":[null,")]
    public void DamagedLesson_IsRejected(string from, string to)
    {
        var json = File.ReadAllText(Path.Combine(Content, "lessons", "round-sun", "guide.json"));
        Assert.Contains(from, json, StringComparison.Ordinal);
        Assert.NotNull(Lesson.Parse(Encoding.UTF8.GetBytes(json)));
        Assert.Throws<ContentException>(() => Lesson.Parse(Encoding.UTF8.GetBytes(json.Replace(from, to, StringComparison.Ordinal))));
    }

    [Theory]
    [InlineData("coloring/busy-bee/line.png", "../busy-bee/line.png")]
    [InlineData("coloring/busy-bee/line.png", "coloring/busy-bee/regions.png")]
    [InlineData("\"id\":\"busy-bee\"", "\"id\":\"Busy Bee\"")]
    [InlineData("\"tier\":\"simple\"", "\"tier\":\"expert\"")]
    public void DamagedCatalog_IsRejected(string from, string to)
    {
        var json = File.ReadAllText(Path.Combine(Content, "catalog.json"));
        Assert.Contains(from, json, StringComparison.Ordinal);
        Assert.Throws<ContentException>(() => Catalog.Parse(Encoding.UTF8.GetBytes(json.Replace(from, to, StringComparison.Ordinal))));
    }

    [Fact]
    public async Task ChangedFile_IsNotUsed()
    {
        var library = await ContentLibrary.OpenAsync(p =>
        {
            var bytes = File.ReadAllBytes(Path.Combine(Content, p));
            if (p != "catalog.json")
            {
                bytes[^10] ^= 1;
            }

            return Task.FromResult<Stream>(new MemoryStream(bytes));
        });
        await Assert.ThrowsAsync<ContentException>(() => library.ReadImageAsync(library.Catalog.Of("sticker").First().File("color")));
    }

    [Fact] // E09
    public async Task Guide_NeverEntersTheArtwork()
    {
        var lesson = await Library.ReadLessonAsync(Library.Catalog.Of("lesson").First());
        using var art = new ArtCanvas(1536, 1536, Palette.White);
        using var trace = Pixels.Create(1536, 1536);
        using (var canvas = new SkiaSharp.SKCanvas(trace))
        {
            for (var i = 0; i < lesson.Steps.Count; i++)
            {
                GuideRenderer.DrawTrace(canvas, lesson, i);
            }
        }

        Assert.True(Pixels.Span(trace).ContainsAnyExcept(0u));
        using var snapshot = art.Snapshot();
        using var export = snapshot.Compose();
        Assert.All(Pixels.Span(export).ToArray(), p => Assert.Equal(0xFFFFFFFF, p));
    }
}
