using Good.Draw.Core;
using Good.Draw.Rendering;
using SkiaSharp;
using static Good.Draw.Tests.Support;

namespace Good.Draw.Tests;

/// <summary>Memory is measured for the whole process, so nothing else may run at the same time.</summary>
[CollectionDefinition(DisableParallelization = true)]
public sealed class RunsAlone;

[Collection(typeof(RunsAlone))]
public sealed class MemoryTests
{
    [Fact] // E14
    public void ThousandActions_KeepMemoryBounded()
    {
        long Run()
        {
            using var art = new ArtCanvas(1536, 1536, Palette.White);
            var random = new Random(1);
            for (var i = 0; i < 1000; i++)
            {
                var at = new Pt(random.Next(1536), random.Next(1536));
                _ = i % 100 == 99 ? art.Clear() : i % 7 == 6 ? art.Undo() : art.Stroke(Style((ToolKind)(i % 6)), at, at + new Pt(80, 40));
            }

            Assert.True(art.HistoryCount <= 50);
            return art.HistoryBytes;
        }

        Run();
        var before = GC.GetTotalMemory(true);
        Assert.True(Run() <= 48 * 1024 * 1024);
        Run();
        Assert.True(GC.GetTotalMemory(true) - before < 8 * 1024 * 1024);
    }
}
