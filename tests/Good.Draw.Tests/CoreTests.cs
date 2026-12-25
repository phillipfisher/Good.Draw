using Good.Draw.Core;

namespace Good.Draw.Tests;

public sealed class CoreTests
{
    [Theory] // E01
    [InlineData(1536, 1536, 390, 500)]
    [InlineData(1152, 1536, 390, 500)]
    [InlineData(1536, 1152, 1024, 700)]
    [InlineData(1152, 1536, 844, 300)]
    public void Fit_ShowsWholePaperAndMapsBack(int w, int h, double vw, double vh)
    {
        var view = new Viewport(w, h);
        view.Resize(vw, vh);
        Pt a = view.ToView(new Pt(0, 0)), b = view.ToView(new Pt(w, h));
        Assert.True(a.X >= 7.99 && a.Y >= 7.99 && b.X <= vw - 7.99 && b.Y <= vh - 7.99);
        Assert.Equal((double)w / h, (b.X - a.X) / (b.Y - a.Y), 6);
        var p = view.ToArt(view.ToView(new Pt(123.4, 567.8)));
        Assert.Equal(123.4, p.X, 6);
        Assert.Equal(567.8, p.Y, 6);
        Assert.False(view.Contains(view.ToArt(new Pt(a.X - 1, a.Y + 5))));
    }

    [Fact]
    public void Zoom_KeepsFocusAndLimits()
    {
        var view = new Viewport(1536, 1536);
        view.Resize(500, 500);
        var focus = new Pt(300, 200);
        var art = view.ToArt(focus);
        view.ZoomAt(focus, 2);
        Assert.True(view.ToArt(focus).DistanceTo(art) < 1e-6);
        view.ZoomAt(focus, 100);
        Assert.Equal(4, view.Zoom);
        view.PanBy(new Pt(1e9, -1e9));
        Pt a = view.ToView(new Pt(0, 0)), b = view.ToView(new Pt(1536, 1536));
        Assert.True(a.X <= 500 - 47 && b.Y >= 47);
        view.ZoomAt(new Pt(double.NaN, 0), 2);
        view.PanBy(new Pt(double.PositiveInfinity, 0));
        Assert.True(view.ToArt(focus).IsFinite);
        view.Fit();
        Assert.True(view.IsFit);
    }

    [Fact]
    public void Resize_KeepsArtUnderTheCenter()
    {
        var view = new Viewport(1536, 1536);
        view.Resize(400, 800);
        view.ZoomAt(new Pt(200, 380), 3);
        var center = view.ToArt(new Pt(200, 400));
        view.Resize(800, 400);
        Assert.True(view.ToArt(new Pt(400, 200)).DistanceTo(center) < 1e-6);
        Assert.Equal(3, view.Zoom, 9);
    }

    [Fact] // E03
    public void SecondPointer_CancelsMarkAndWaitsForAllToLift()
    {
        var (g, log, view) = Gestures();
        g.Down(1, new Pt(250, 250));
        g.Move(1, new Pt(260, 260));
        g.Down(2, new Pt(300, 300));
        Assert.Equal(["begin", "move", "cancel"], log.Calls);
        g.Move(2, new Pt(400, 400));
        Assert.True(view.Zoom > 1);
        g.Up(2, new Pt(400, 400));
        log.Calls.Clear();
        g.Move(1, new Pt(10, 10));
        g.Up(1, new Pt(10, 10));
        Assert.DoesNotContain(log.Calls, c => c is "begin" or "move" or "commit");
        g.Down(3, new Pt(250, 250));
        g.Up(3, new Pt(250, 250));
        Assert.Equal(["begin", "commit"], log.Calls.Where(c => c != "view"));
    }

    [Fact]
    public void PointerOutsidePaper_NeverDraws()
    {
        var (g, log, _) = Gestures();
        g.Down(1, new Pt(2, 2));
        g.Move(1, new Pt(250, 250));
        g.Up(1, new Pt(250, 250));
        Assert.Empty(log.Calls);
    }

    [Fact]
    public void HandAndPanButton_OnlyMoveTheView()
    {
        var (g, log, _) = Gestures();
        g.HandTool = true;
        g.Down(1, new Pt(250, 250));
        g.Move(1, new Pt(260, 250));
        g.Up(1, new Pt(260, 250));
        g.HandTool = false;
        g.Down(1, new Pt(250, 250), PointerKind.Pan);
        g.Move(1, new Pt(260, 250));
        g.Up(1, new Pt(260, 250));
        Assert.All(log.Calls, c => Assert.Equal("view", c));
    }

    [Fact]
    public void SystemCancelAndEscape_RevertTheMark()
    {
        var (g, log, _) = Gestures();
        g.Down(1, new Pt(250, 250));
        g.PointerCanceled(1);
        g.Down(1, new Pt(250, 250));
        g.CancelMark();
        g.Move(1, new Pt(300, 300));
        g.Up(1, new Pt(300, 300));
        Assert.Equal(["begin", "cancel", "begin", "cancel"], log.Calls);
    }

    [Theory] // F04, portable part
    [InlineData(true, "commit")]
    [InlineData(false, "cancel")]
    public void Block_SettlesTheMarkAndIgnoresLaterInput(bool keep, string expected)
    {
        var (g, log, _) = Gestures();
        g.Down(1, new Pt(250, 250));
        g.Block(keep);
        g.Move(1, new Pt(300, 300));
        g.Up(1, new Pt(300, 300));
        g.Down(2, new Pt(250, 250));
        Assert.Equal(["begin", expected], log.Calls);
        g.Unblock();
        g.Move(1, new Pt(300, 300));
        g.Down(3, new Pt(250, 250));
        Assert.Equal(["begin", expected, "begin"], log.Calls);
    }

    [Fact] // E10
    public void Symmetry_HasCanonicalTransforms()
    {
        Assert.Equal([2, 2, 4, 4, 6, 8, 8], Symmetry.Presets.Select(p => Symmetry.Transforms(p, 1536, 1536).Count));
        foreach (var preset in Symmetry.Presets)
        {
            var all = Symmetry.Transforms(preset, 1536, 1536);
            Assert.Equal(Affine.Identity, all[0]);
            Assert.All(all, t => Assert.True(t.Apply(new Pt(767.5, 767.5)).DistanceTo(new Pt(767.5, 767.5)) < 1e-6));
            Assert.All(all, t => Assert.Equal(1, Math.Abs(t.Determinant), 6));
            Assert.All(all, t => Assert.True(t.Inverse().Apply(t.Apply(new Pt(12, 34))).DistanceTo(new Pt(12, 34)) < 1e-6));
            Assert.Equal(all.Count, all.Select(t => t.Apply(new Pt(100, 333))).Select(p => (Math.Round(p.X, 3), Math.Round(p.Y, 3))).Distinct().Count());
        }

        Assert.Equal(new Pt(1535, 5), Symmetry.Transforms("mirror", 1536, 1536)[1].Apply(new Pt(0, 5)));
        Assert.Throws<ArgumentException>(() => Symmetry.Transforms("nope", 8, 8));
    }

    [Fact] // S02
    public void Autosave_WaitsForQuietButNotForever()
    {
        var time = new FakeTime();
        var auto = new Autosave(time);
        Assert.False(auto.IsDue);
        auto.ActionCompleted();
        time.Advance(1.9);
        Assert.False(auto.IsDue);
        time.Advance(0.1);
        Assert.True(auto.IsDue);
        auto.SnapshotTaken();
        Assert.False(auto.IsDue);
        for (var i = 0; i < 9; i++)
        {
            auto.ActionCompleted();
            time.Advance(1);
        }

        auto.ActionCompleted();
        Assert.False(auto.IsDue);
        time.Advance(1);
        Assert.True(auto.IsDue);
    }

    [Theory] // S07
    [InlineData("  Hello\u0007 World  ", "Hello World")]
    [InlineData("\n\t", null)]
    [InlineData(null, null)]
    [InlineData("龍と🌈", "龍と🌈")]
    public void Title_IsCleaned(string? input, string? expected) => Assert.Equal(expected, Titles.Clean(input));

    [Fact]
    public void Title_LimitAndFileNameAreSafe()
    {
        Assert.Equal(80, Titles.Clean(string.Concat(Enumerable.Repeat("🌈", 100)))!.EnumerateRunes().Count());
        var id = Guid.Parse("12345678-0000-0000-0000-000000000001");
        Assert.Equal("evil name CON 12345678.png", Titles.ExportFileName("../evil\\name:*?\"CON", id));
        Assert.Equal("Good Draw 12345678.png", Titles.ExportFileName("///", id));
        Assert.True(Titles.ExportFileName(new string('a', 500), id).Length < 80);
    }

    [Fact] // E12
    public void Palette_MatchesTheSpec()
    {
        Assert.Equal(20, Palette.Colors.Count);
        Assert.Equal(20, Palette.Colors.Select(c => c.Color).Distinct().Count());
        Assert.Equal(12, Palette.LittleHands.Count);
        Assert.All(Palette.Colors, c => Assert.True(c.Color.CheckMark.ContrastWith(c.Color) >= 4.5));
        IReadOnlyList<Rgb> recent = [];
        foreach (var c in Palette.Colors.Take(10))
        {
            recent = Palette.AddRecent(recent, c.Color);
        }

        recent = Palette.AddRecent(recent, Palette.Colors[5].Color);
        Assert.Equal(8, recent.Count);
        Assert.Equal(Palette.Colors[5].Color, recent[0]);
        foreach (var c in Palette.Colors)
        {
            var (h, s, l) = c.Color.ToHsl();
            Assert.Equal(c.Color, Rgb.FromHsl(h, s, l));
            Assert.Equal(c.Color, Rgb.Parse(c.Color.ToString()));
        }

        Assert.False(Rgb.TryParse("#12", out _));
        Assert.False(ToolKind.Rainbow.UsesColor() || ToolKind.Eraser.UsesColor());
        Assert.All(ArtModes.All, m => Assert.All(Tools.LittleHandsFor(m), t => Assert.Contains(t, Tools.For(m))));
        Assert.DoesNotContain(ToolKind.Fill, Tools.For(ArtMode.MirrorMagic));
    }

    [Fact] // R01, R02
    public void Rewards_CountDistinctArtworkAndModes()
    {
        var id = Guid.NewGuid();
        Assert.Empty(Rewards.Earned([]));
        Assert.Equal([Rewards.FirstSplash], Rewards.Earned([new(id, ArtMode.FreeDraw), new(id, ArtMode.MirrorMagic), new(id, ArtMode.LearnToDraw)]));
        Assert.Equal([Rewards.FirstSplash, Rewards.CuriousCreator], Rewards.Earned([new(id, ArtMode.FreeDraw), new(Guid.NewGuid(), ArtMode.MirrorMagic), new(Guid.NewGuid(), ArtMode.LearnToDraw)]));
        Assert.Equal([Rewards.FirstSplash], Rewards.Earned(Enumerable.Range(0, 9).Select(_ => new Achievement(Guid.NewGuid(), ArtMode.FreeDraw))));
        Assert.Equal([Rewards.FirstSplash, Rewards.RainbowStudio], Rewards.Earned(Enumerable.Range(0, 10).Select(_ => new Achievement(Guid.NewGuid(), ArtMode.FreeDraw))));
    }

    private static (CanvasGestures Gestures, Log Log, Viewport View) Gestures()
    {
        var view = new Viewport(1536, 1536);
        view.Resize(500, 500);
        var log = new Log();
        return (new CanvasGestures(view, log), log, view);
    }

    private sealed class Log : ICanvasActions
    {
        public List<string> Calls { get; } = [];

        public bool Begin(Pt art)
        {
            Calls.Add("begin");
            return true;
        }

        public void Move(Pt art) => Calls.Add("move");

        public void Commit(Pt art) => Calls.Add("commit");

        public void Cancel() => Calls.Add("cancel");

        public void ViewChanged() => Calls.Add("view");
    }
}
