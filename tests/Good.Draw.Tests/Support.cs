using Good.Draw.Core;
using Good.Draw.Rendering;
using Good.Draw.Storage;
using SkiaSharp;

namespace Good.Draw.Tests;

internal static class Support
{
    public static readonly Rgb Red = Rgb.Parse("#E84E4D");
    public static readonly Rgb Blue = Rgb.Parse("#365CC4");
    private static ContentLibrary? _library;

    public static string Repository
    {
        get
        {
            var folder = new DirectoryInfo(AppContext.BaseDirectory);
            while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "Good.Draw.slnx")))
            {
                folder = folder.Parent;
            }

            return folder?.FullName ?? throw new DirectoryNotFoundException("Repository not found.");
        }
    }

    public static string Content => Path.Combine(Repository, "src", "Good.Draw.App", "Resources", "Raw", "content");

    public static ContentLibrary Library => _library ??= ContentLibrary.OpenAsync(p => Task.FromResult<Stream>(File.OpenRead(Path.Combine(Content, p)))).GetAwaiter().GetResult();

    public static StrokeStyle Style(ToolKind tool = ToolKind.Brush, ToolSize size = ToolSize.Medium, Rgb? color = null, IReadOnlyList<Affine>? transforms = null, bool stay = false, uint seed = 1) =>
        new(tool, size, color ?? Blue, seed, transforms ?? Symmetry.None, stay);

    public static bool Stroke(this ArtCanvas art, StrokeStyle style, params Pt[] points)
    {
        if (!art.BeginStroke(style, points[0]))
        {
            return false;
        }

        foreach (var p in points.Skip(1))
        {
            art.ContinueStroke(p);
        }

        return art.Commit();
    }

    /// <summary>The committed paint.</summary>
    public static uint[] Paint(this ArtCanvas art)
    {
        using var s = art.Snapshot();
        return Pixels.Span(s.Paint).ToArray();
    }

    public static uint[] Shown(this ArtCanvas art) => Pixels.Span(art.Display).ToArray();

    public static uint At(this ArtCanvas art, int x, int y) => art.Paint()[(y * art.Width) + x];

    public static SKImage Square(int side, SKColor color)
    {
        using var bitmap = Pixels.Create(side, side);
        bitmap.Erase(color);
        return SKImage.FromBitmap(bitmap);
    }

    /// <summary>Region 1 on the left, 2 on the right, and a column of ink between them.</summary>
    public static ArtCanvas TwoRegions(int side = 64)
    {
        var ink = Pixels.Create(side, side);
        var regions = new ushort[side * side];
        for (var y = 0; y < side; y++)
        {
            for (var x = 0; x < side; x++)
            {
                var i = (y * side) + x;
                regions[i] = (ushort)(x < side / 2 ? 1 : 2);
                if (Math.Abs(x - (side / 2)) <= 2)
                {
                    Pixels.Span(ink)[i] = 0xFF000000;
                }
            }
        }

        return new ArtCanvas(side, side, Palette.White, ink: ink, regions: regions);
    }

    public static ArtworkSession FreeDraw(TimeProvider? time = null, string title = "Drawing") =>
        ArtworkSession.Create(ArtMode.FreeDraw, title, new ArtCanvas(1536, 1536, Palette.White), new ModeState(), time: time);

    public static void Mark(this ArtworkSession session, double x = 700, double y = 700, Rgb? color = null)
    {
        Assert.True(session.Canvas.Stroke(Style(color: color), new Pt(x, y), new Pt(x + 60, y + 20)));
        session.ArtChanged();
    }
}

internal sealed class TempFolder : IDisposable
{
    public string Path { get; } = Directory.CreateTempSubdirectory("good-draw-tests-").FullName;

    public void Dispose()
    {
        try
        {
            Directory.Delete(Path, true);
        }
        catch (IOException)
        {
        }
    }
}

internal sealed class FakeTime : TimeProvider
{
    private DateTimeOffset _now = new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);
    private long _ticks;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override DateTimeOffset GetUtcNow() => _now;

    public override long GetTimestamp() => _ticks;

    public void Advance(double seconds)
    {
        _now += TimeSpan.FromSeconds(seconds);
        _ticks += TimeSpan.FromSeconds(seconds).Ticks;
    }

    public void SetClockBack(double seconds) => _now -= TimeSpan.FromSeconds(seconds);
}

/// <summary>Fails at one chosen file operation, like a full disk.</summary>
internal sealed class FailingFiles : FileOps
{
    private int _count;

    public int FailAt { get; set; } = -1;

    public int Calls => _count;

    public void Reset(int failAt = -1) => (_count, FailAt) = (0, failAt);

    public override void Write(string path, ReadOnlySpan<byte> bytes)
    {
        if (_count++ == FailAt)
        {
            File.WriteAllBytes(path, bytes[..(bytes.Length / 2)].ToArray());
            throw new IOException("Disk full.");
        }

        base.Write(path, bytes);
    }

    public override void Replace(string source, string target)
    {
        Step();
        base.Replace(source, target);
    }

    public override void Move(string source, string target)
    {
        Step();
        base.Move(source, target);
    }

    private void Step()
    {
        if (_count++ == FailAt)
        {
            throw new UnauthorizedAccessException("Access denied.");
        }
    }
}
