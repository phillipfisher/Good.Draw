using Good.Draw.Core;
using Good.Draw.Rendering;
using SkiaSharp;
using static Good.Draw.Tests.Support;

namespace Good.Draw.Tests;

public sealed class CanvasTests
{
    private static ArtCanvas Blank(int w = 256, int h = 256, Rgb? paper = null) => new(w, h, paper ?? Palette.White);

    [Theory] // E02, E04
    [InlineData(ToolKind.Brush, ToolSize.Medium, 24)]
    [InlineData(ToolKind.Pencil, ToolSize.Small, 3)]
    [InlineData(ToolKind.Marker, ToolSize.Large, 84)]
    [InlineData(ToolKind.Rainbow, ToolSize.Large, 64)]
    public void Tap_MakesOneRoundDot(ToolKind tool, ToolSize size, int width)
    {
        using var art = Blank();
        Assert.True(art.Stroke(Style(tool, size), new Pt(128, 128)));
        var paint = art.Paint();
        var row = Enumerable.Range(0, 256).Count(x => paint[(128 * 256) + x] >> 24 > 0);
        var column = Enumerable.Range(0, 256).Count(y => paint[(y * 256) + 128] >> 24 > 0);
        Assert.InRange(row, width - 1, width + 2);
        Assert.Equal(row, column);
        Assert.Equal(1, art.HistoryCount);
    }

    [Fact] // E02
    public void Stroke_ReachesItsEndsWithoutGaps()
    {
        using var art = Blank();
        art.Stroke(Style(), new Pt(20, 20), new Pt(230, 200));
        for (var i = 0; i <= 100; i++)
        {
            Assert.Equal(255u, art.At((int)(20 + (2.1 * i)), (int)(20 + (1.8 * i))) >> 24);
        }

        Assert.Equal(0u, art.At(245, 215));
    }

    [Fact]
    public void Stroke_CrossingTheEdgeIsClipped()
    {
        using var art = Blank();
        Assert.True(art.Stroke(Style(size: ToolSize.Large), new Pt(250, 100), new Pt(400, 100), new Pt(-300, 150)));
        Assert.NotEqual(0u, art.At(255, 100));
    }

    [Theory] // E02: more samples neither widen nor darken
    [InlineData(ToolKind.Brush)]
    [InlineData(ToolKind.Marker)]
    [InlineData(ToolKind.Pencil)]
    public void SampleRate_DoesNotChangeTheStroke(ToolKind tool)
    {
        using var few = Blank();
        using var many = Blank();
        few.Stroke(Style(tool), new Pt(40, 128), new Pt(216, 128));
        many.Stroke(Style(tool), [.. Enumerable.Range(0, 177).Select(i => new Pt(40 + i, 128))]);
        uint[] a = few.Paint(), b = many.Paint();
        Assert.True(a.Zip(b).Max(p => Math.Abs((int)(p.First >> 24) - (int)(p.Second >> 24))) <= 2);
    }

    [Fact] // E04
    public void Marker_DoesNotDarkenItselfButStacksWithLaterStrokes()
    {
        using var art = Blank();
        art.Stroke(Style(ToolKind.Marker), new Pt(50, 128), new Pt(200, 128), new Pt(50, 128), new Pt(200, 129));
        Assert.Equal(140u, art.At(120, 128) >> 24);
        art.Stroke(Style(ToolKind.Marker), new Pt(120, 50), new Pt(120, 200));
        Assert.True(art.At(120, 128) >> 24 > 180);
    }

    [Fact]
    public void Crayon_IsDeterministicAndGrainy()
    {
        uint[] Draw(uint seed)
        {
            using var art = Blank();
            art.Stroke(Style(ToolKind.Crayon, ToolSize.Large, seed: seed), new Pt(50, 128), new Pt(200, 128));
            return art.Paint();
        }

        var a = Draw(5);
        Assert.Equal(a, Draw(5));
        Assert.NotEqual(a, Draw(6));
        var alphas = Enumerable.Range(60, 130).Select(x => a[(128 * 256) + x] >> 24).ToList();
        Assert.True(alphas.Distinct().Count() > 5 && alphas.Average(v => v) > 120);
    }

    [Fact]
    public void Rainbow_ChangesWithDistanceOnly()
    {
        using var a = Blank(600, 100);
        using var b = Blank(600, 100);
        a.Stroke(Style(ToolKind.Rainbow, color: Red), new Pt(30, 50), new Pt(570, 50));
        b.Stroke(Style(ToolKind.Rainbow, color: Blue), new Pt(30, 50), new Pt(570, 50));
        Assert.Equal(a.Paint(), b.Paint());
        Assert.True(Enumerable.Range(0, 10).Select(i => a.At(40 + (i * 50), 50)).Distinct().Count() > 7);
    }

    [Fact]
    public void Preview_IsExactlyWhatIsCommitted()
    {
        foreach (var tool in Tools.For(ArtMode.FreeDraw).Where(t => t.IsStroke()))
        {
            using var art = Blank();
            art.Stroke(Style(ToolKind.Brush, ToolSize.Large, Red), new Pt(128, 20), new Pt(128, 230));
            var before = art.Paint();
            art.BeginStroke(Style(tool), new Pt(30, 60));
            art.ContinueStroke(new Pt(200, 90));
            art.ContinueStroke(new Pt(100, 200));
            Assert.Equal(before, art.Paint());
            art.Commit();
            using var snapshot = art.Snapshot();
            using var composed = snapshot.Compose();
            Assert.Equal(Pixels.Span(composed).ToArray(), art.Shown());
        }
    }

    [Fact] // E03
    public void Cancel_LeavesNoTrace()
    {
        using var art = Blank();
        art.Stroke(Style(color: Red), new Pt(128, 20), new Pt(128, 230));
        uint[] shown = art.Shown(), paint = art.Paint();
        art.BeginStroke(Style(), new Pt(30, 60));
        art.ContinueStroke(new Pt(200, 90));
        Assert.NotEqual(shown, art.Shown());
        art.Cancel();
        Assert.Equal(shown, art.Shown());
        Assert.Equal(paint, art.Paint());
        Assert.Equal(1, art.HistoryCount);
    }

    [Fact] // E05
    public void Eraser_OnlyRemovesPaint()
    {
        var scene = Pixels.Create(256, 256);
        scene.Erase(SKColors.SeaGreen);
        using var art = new ArtCanvas(256, 256, Palette.White, scene);
        var empty = art.Shown();
        art.Stroke(Style(size: ToolSize.Medium), new Pt(60, 128), new Pt(200, 128));
        art.Stroke(Style(ToolKind.Eraser, ToolSize.Large), new Pt(40, 128), new Pt(220, 128));
        Assert.All(art.Paint(), p => Assert.Equal(0u, p));
        Assert.Equal(empty, art.Shown());
        Assert.False(art.HasPaint);
        art.Stroke(Style(color: Palette.White), new Pt(100, 128));
        Assert.True(art.HasPaint);
        Assert.Equal(0xFFFFFFFF, art.Shown()[(128 * 256) + 100]);
    }

    [Fact] // E06
    public void UndoRedo_IsPixelExactForEveryAction()
    {
        using var art = Blank();
        using var image = Square(64, SKColors.HotPink);
        var states = new List<(uint[] Paint, uint[] Shown, Rgb Paper)> { State() };
        Action[] actions =
        [
            .. Tools.For(ArtMode.FreeDraw).Where(t => t.IsStroke()).Select(t => (Action)(() => Assert.True(art.Stroke(Style(t, ToolSize.Large, Palette.Colors[(int)t].Color), new Pt(30, 40), new Pt(200, 160))))),
            () => Assert.True(art.Fill(new Pt(250, 5), Red)),
            () => { Assert.True(art.BeginSticker(new StickerStyle(image, 60, 15, null, Symmetry.None), new Pt(90, 90))); Assert.True(art.Commit()); },
            () => Assert.True(art.SetPaper(Rgb.Parse("#242632"))),
            () => Assert.True(art.Clear()),
        ];
        foreach (var action in actions)
        {
            action();
            states.Add(State());
        }

        for (var i = states.Count - 2; i >= 0; i--)
        {
            Assert.True(art.Undo());
            Same(states[i]);
        }

        Assert.False(art.Undo());
        for (var i = 1; i < states.Count; i++)
        {
            Assert.True(art.Redo());
            Same(states[i]);
        }

        Assert.False(art.Redo());

        (uint[], uint[], Rgb) State() => (art.Paint(), art.Shown(), art.Paper);

        void Same((uint[] Paint, uint[] Shown, Rgb Paper) s)
        {
            Assert.Equal(s.Paint, art.Paint());
            Assert.Equal(s.Shown, art.Shown());
            Assert.Equal(s.Paper, art.Paper);
        }
    }

    [Fact]
    public void ActionsWithoutEffect_AreNotRemembered()
    {
        using var art = Blank();
        Assert.False(art.Clear());
        Assert.False(art.SetPaper(Palette.White));
        Assert.False(art.Stroke(Style(ToolKind.Eraser), new Pt(100, 100)));
        Assert.True(art.Fill(new Pt(1, 1), Red));
        Assert.False(art.Fill(new Pt(1, 1), Red));
        Assert.Equal(1, art.HistoryCount);
        art.Undo();
        art.Stroke(Style(), new Pt(9, 9));
        Assert.False(art.CanRedo);
    }

    [Fact] // E06, E14
    public void History_StaysWithinItsBounds()
    {
        using var art = new ArtCanvas(1536, 1536, Palette.White);
        var random = new Random(3);
        for (var i = 0; i < 80; i++)
        {
            art.Stroke(Style(ToolKind.Crayon, ToolSize.Large, seed: (uint)i, color: i % 2 == 0 ? Red : Blue), [.. Enumerable.Range(0, 12).Select(_ => new Pt(random.Next(1536), random.Next(1536)))]);
            Assert.True(art.HistoryCount <= 50 && (art.HistoryBytes <= 48 * 1024 * 1024 || art.HistoryCount == 1));
        }

        Assert.True(art.Clear());
        Assert.False(art.HasPaint);
        Assert.True(art.Undo());
        Assert.True(art.HasPaint);
    }

    [Fact] // E07
    public void Fill_ComparesWithTheTappedColorAndNotWithNeighbors()
    {
        // A slow gradient: every step is similar to the last one, but the far end is not similar to the start.
        var scene = Pixels.Create(256, 8);
        for (var i = 0; i < 256 * 8; i++)
        {
            Pixels.Span(scene)[i] = Pixels.Opaque(new Rgb((byte)(i % 256), 100, 100));
        }

        using var art = new ArtCanvas(256, 8, Palette.White, scene);
        art.Fill(new Pt(100, 4), Red);
        Assert.Equal(25, Enumerable.Range(0, 256).Count(x => art.At(x, 4) != 0));
        Assert.NotEqual(0u, art.At(112, 4));
        Assert.Equal(0u, art.At(113, 4));
    }

    [Fact]
    public void Fill_StopsAtBarriersAndDiagonalCorners()
    {
        var scene = Pixels.Create(8, 8);
        for (var i = 0; i < 64; i++)
        {
            // Two white squares that touch only at one corner.
            Pixels.Span(scene)[i] = (i % 8 < 4) == (i / 8 < 4) ? 0xFFFFFFFF : 0xFF000000;
        }

        using var art = new ArtCanvas(8, 8, Palette.White, scene);
        Assert.True(art.Fill(new Pt(1, 1), Red));
        Assert.NotEqual(0u, art.At(3, 3));
        Assert.Equal(0u, art.At(4, 4));
        Assert.Equal(0u, art.At(4, 0));
        Assert.False(art.Fill(new Pt(-1, 3), Red));
        Assert.False(art.Fill(new Pt(double.NaN, 3), Red));
    }

    [Fact]
    public void Fill_LeavesNoSeamBesideASoftLine()
    {
        using var art = Blank();
        art.Stroke(Style(ToolKind.Brush, ToolSize.Medium, color: Red), new Pt(0, 90), new Pt(256, 150));
        var before = Enumerable.Range(0, 256).Select(y => art.At(128, y)).ToArray();
        Assert.True(art.Fill(new Pt(128, 250), Red));

        // From the middle of the line down to the bottom everything is the one color.
        var paint = art.Paint();
        for (var x = 20; x < 236; x++)
        {
            for (var y = 90 + (x * 60 / 256); y < 256; y++)
            {
                Assert.Equal(Pixels.Opaque(Red), paint[(y * 256) + x]);
            }
        }

        // The other side of the line is as it was.
        Assert.Equal(before[..118], Enumerable.Range(0, 118).Select(y => art.At(128, y)));
        Assert.True(art.Undo());
        Assert.Equal(before, Enumerable.Range(0, 256).Select(y => art.At(128, y)));
    }

    [Fact]
    public void Fill_KeepsTheLineItMeets()
    {
        using var art = Blank();
        art.Stroke(Style(ToolKind.Brush, ToolSize.Medium, color: Blue), new Pt(0, 90), new Pt(256, 150));
        art.Fill(new Pt(128, 250), Red);
        Assert.Equal(Pixels.Opaque(Blue), art.At(125, 120));
        // Between them are only mixes of blue and red: no trace of the white paper.
        for (var y = 121; y < 256; y++)
        {
            var p = art.At(125, y);
            Assert.Equal(255u, p >> 24);
            Assert.True(((p >> 8) & 255) <= Math.Max(Red.G, Blue.G) + 3u, $"{p:X8} at {y}");
        }
    }

    [Fact]
    public void Fill_InsideAClosedLoopDoesNotLeak()
    {
        using var art = Blank();
        art.Stroke(Style(ToolKind.Brush, ToolSize.Small), new Pt(60, 60), new Pt(60, 190), new Pt(190, 190), new Pt(190, 60), new Pt(60, 60));
        art.Fill(new Pt(128, 128), Red);
        Assert.Equal(Pixels.Opaque(Red), art.At(128, 128));
        Assert.Equal(0u, art.At(10, 10));
    }

    [Fact] // E08
    public void Regions_FillExactlyAndProtectInk()
    {
        using var art = TwoRegions();
        Assert.True(art.Fill(new Pt(5, 5), Red));
        for (var y = 0; y < 64; y++)
        {
            for (var x = 0; x < 64; x++)
            {
                Assert.Equal(x < 32 ? Pixels.Opaque(Red) : 0u, art.At(x, y));
            }
        }

        Assert.Equal(0xFF000000, art.Shown()[32]);
        Assert.False(art.Fill(new Pt(32, 5), Blue));
        Assert.False(art.BeginStroke(Style(stay: true), new Pt(32, 5)));
        Assert.True(art.Stroke(Style(ToolKind.Brush, ToolSize.Medium, stay: true), new Pt(10, 30), new Pt(60, 30)));
        Assert.Equal(Pixels.Opaque(Blue), art.At(15, 30));
        Assert.Equal(0u, art.At(50, 30));
        Assert.True(art.Stroke(Style(ToolKind.Brush, ToolSize.Medium), new Pt(10, 30), new Pt(60, 30)));
        Assert.Equal(Pixels.Opaque(Blue), art.At(50, 30));
        Assert.Equal(0xFF000000, art.Shown()[(30 * 64) + 32]);
        Assert.True(art.Fill(new Pt(5, 5), Red));
        Assert.Equal(Pixels.Opaque(Red), art.At(15, 30));
        using var other = TwoRegions();
        other.FillRegion(1, Red);
        Assert.Equal(other.At(5, 5), art.At(5, 5));
        Assert.False(other.FillRegion(9, Red));
        Assert.Equal(new PixelRect(32, 0, 64, 64), other.RegionBounds(2));
    }

    [Theory] // E10
    [MemberData(nameof(Presets))]
    public void Symmetry_CopiesMatchAndCountAsOneAction(string preset)
    {
        const int side = 201;
        foreach (var tool in new[] { ToolKind.Marker, ToolKind.Crayon, ToolKind.Rainbow })
        {
            using var art = Blank(side, side);
            var transforms = Symmetry.Transforms(preset, side, side);
            art.Stroke(Style(tool, ToolSize.Medium, transforms: transforms), new Pt(100, 100), new Pt(140, 60), new Pt(170, 70));
            var paint = art.Paint();
            Assert.Equal(1, art.HistoryCount);
            Assert.True(tool != ToolKind.Marker || paint.Max(p => p >> 24) <= 140, "Overlapping copies got darker.");
            foreach (var t in transforms.Where(t => Math.Abs(Math.Abs(t.A) - Math.Round(Math.Abs(t.A))) < 1e-9))
            {
                var different = 0;
                for (var y = 0; y < side; y++)
                {
                    for (var x = 0; x < side; x++)
                    {
                        var p = t.Apply(new Pt(x, y));
                        uint a = paint[(y * side) + x], b = paint[((int)Math.Round(p.Y) * side) + (int)Math.Round(p.X)];
                        different += Math.Abs((int)(a >> 24) - (int)(b >> 24)) > 2 ? 1 : 0;
                    }
                }

                Assert.Equal(0, different);
            }

            art.Undo();
            Assert.False(art.HasPaint);
        }
    }

    public static TheoryData<string> Presets => [.. Symmetry.Presets];

    [Fact] // E11
    public void Sticker_PreviewMoveCommitAndCancel()
    {
        using var art = Blank();
        using var image = Square(100, SKColors.Red);
        var blank = art.Shown();
        Assert.True(art.BeginSticker(new StickerStyle(image, 40, 0, null, Symmetry.None), new Pt(60, 60)));
        art.MoveSticker(new Pt(180, 100));
        Assert.All(art.Paint(), p => Assert.Equal(0u, p));
        Assert.Equal(blank[(60 * 256) + 60], art.Shown()[(60 * 256) + 60]);
        art.Cancel();
        Assert.Equal(blank, art.Shown());
        art.BeginSticker(new StickerStyle(image, 40, 0, Blue, Symmetry.None), new Pt(60, 60));
        art.MoveSticker(new Pt(180, 100));
        art.Commit();
        Assert.Equal(Pixels.Opaque(Blue), art.At(180, 100));
        Assert.Equal(Pixels.Opaque(Blue), art.At(162, 100));
        Assert.Equal(0u, art.At(158, 100));
        Assert.Equal(0u, art.At(60, 60));
        art.BeginSticker(new StickerStyle(image, 60, 45, null, Symmetry.None), new Pt(60, 180));
        art.Commit();
        Assert.Equal(255u, art.At(60 + 38, 180) >> 24);
        Assert.Equal(0u, art.At(60 + 28, 180 + 28));
        art.BeginSticker(new StickerStyle(image, 60, 0, null, Symmetry.None), new Pt(250, 250));
        Assert.True(art.Commit());
    }

    [Fact]
    public void Sticker_FollowsSymmetryAndRegions()
    {
        using var art = Blank();
        using var image = Square(50, SKColors.Red);
        art.BeginSticker(new StickerStyle(image, 40, 0, null, Symmetry.Transforms("four-corners", 256, 256)), new Pt(60, 50));
        art.Commit();
        Assert.All(new[] { (60, 50), (195, 50), (60, 205), (195, 205) }, p => Assert.Equal(255u, art.At(p.Item1, p.Item2) >> 24));
        Assert.Equal(1, art.HistoryCount);
        using var regions = TwoRegions();
        regions.BeginSticker(new StickerStyle(image, 40, 0, null, Symmetry.None, StayInRegion: true), new Pt(25, 30));
        regions.Commit();
        Assert.NotEqual(0u, regions.At(28, 30));
        Assert.Equal(0u, regions.At(38, 30));
    }

    [Fact] // E13
    public void InvalidPositions_AreIgnored()
    {
        using var art = Blank();
        Assert.False(art.BeginStroke(Style(), new Pt(double.NaN, 1)));
        Assert.True(art.BeginStroke(Style(), new Pt(50, 50)));
        art.ContinueStroke(new Pt(double.PositiveInfinity, 3));
        art.ContinueStroke(new Pt(1e300, -1e300));
        art.ContinueStroke(new Pt(60, 60));
        Assert.True(art.Commit());
    }

    [Fact]
    public void Paper_CannotChangeOverAScene()
    {
        using var art = new ArtCanvas(16, 16, Palette.White, Pixels.Create(16, 16));
        Assert.False(art.SetPaper(Red));
    }

    [Fact] // S03: what is saved is what is loaded, for every possible pixel
    public void Png_RoundTripsEveryPremultipliedValue()
    {
        using var bitmap = Pixels.Create(256, 256);
        for (var i = 0; i < 65536; i++)
        {
            uint a = (uint)i >> 8, c = Math.Min((uint)i & 255, a);
            Pixels.Span(bitmap)[i] = c | ((a - c) << 8) | (c / 2 << 16) | (a << 24);
        }

        using var again = Png.Decode(Png.Encode(bitmap), 256, 256);
        Assert.Equal(Pixels.Span(bitmap).ToArray(), Pixels.Span(again).ToArray());
        var ids = Enumerable.Range(0, 64).Select(i => (ushort)(i * 8)).ToArray();
        Assert.Equal(ids, Png.DecodeRegions(Png.EncodeRegions(ids, 8, 8), 8, 8));
        Assert.Throws<InvalidDataException>(() => Png.Decode(Png.Encode(bitmap), 128, 256));
        Assert.Throws<InvalidDataException>(() => Png.Decode([1, 2, 3], 1, 1));
        Assert.Throws<InvalidDataException>(() => Png.Decode(Png.Encode(bitmap)[..200], 256, 256));
    }
}
