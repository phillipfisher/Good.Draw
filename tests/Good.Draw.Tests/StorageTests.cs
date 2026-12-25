using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using Good.Draw.Core;
using Good.Draw.Rendering;
using Good.Draw.Storage;
using static Good.Draw.Tests.Support;

namespace Good.Draw.Tests;

public sealed class StorageTests : IDisposable
{
    private readonly TempFolder _folder = new();
    private readonly FakeTime _time = new();
    private readonly FailingFiles _files = new();
    private readonly ArtworkStore _store;

    public StorageTests() => _store = new ArtworkStore(_folder.Path, _files, _time);

    private string Active => Path.Combine(_folder.Path, "artworks");

    public void Dispose()
    {
        _store.Dispose();
        _folder.Dispose();
    }

    [Fact] // S01
    public async Task UntouchedArtwork_IsNotSavedUnlessDone()
    {
        using var session = FreeDraw(_time);
        Assert.False(await session.SaveAsync(_store));
        Assert.False(Directory.Exists(Active));
        session.Finish();
        Assert.True(await session.SaveAsync(_store));
        Assert.Empty(await _store.AchievementsAsync());
        Assert.True((await _store.ListAsync()).Single().Record!.IsFinished);
        using var paper = FreeDraw(_time);
        paper.Canvas.SetPaper(Red);
        paper.ArtChanged();
        Assert.True(await paper.SaveAsync(_store));
    }

    [Theory] // S03
    [InlineData(ArtMode.FreeDraw)]
    [InlineData(ArtMode.ColoringBook)]
    [InlineData(ArtMode.LearnToDraw)]
    [InlineData(ArtMode.MirrorMagic)]
    [InlineData(ArtMode.StampsStickers)]
    public async Task EveryMode_ReopensExactly(ArtMode mode)
    {
        using var session = await Create(mode);
        session.Mark();
        var (shown, record) = (session.Canvas.Shown(), session.Record);
        Assert.True(await session.SaveAsync(_store));
        var (loaded, recovered) = await _store.LoadAsync(record.ArtworkId);
        Assert.False(recovered);
        using var again = ArtworkSession.Open(loaded, _time);
        Assert.Equal(shown, again.Canvas.Shown());
        Assert.Equal(record.ModeState.Step, again.Record.ModeState.Step);
        Assert.Equal(record.ModeState.Pattern, again.Record.ModeState.Pattern);
        Assert.Equal(record.Content, again.Record.Content);
        Assert.Equal(mode == ArtMode.ColoringBook, again.Canvas.HasRegions);
        Assert.Equal(mode == ArtMode.LearnToDraw, again.Lesson is not null);
        Assert.False(again.Canvas.CanUndo);
        again.Mark(300, 300, Red);
        Assert.True(await again.SaveAsync(_store));
        Assert.Equal(again.Record.Revision, (await _store.ListAsync()).Single().Record!.Revision);
    }

    [Fact] // S02
    public async Task OlderWrite_NeverReplacesNewer()
    {
        using var session = FreeDraw(_time);
        session.Mark();
        var old = session.Record.Touch(_time.GetUtcNow());
        using var oldArt = session.Canvas.Snapshot();
        await session.SaveAsync(_store);
        session.Mark(200, 200);
        await session.SaveAsync(_store);
        await _store.SaveAsync(old, oldArt, ArtworkParts.None);
        using var loaded = (await _store.LoadAsync(old.ArtworkId)).Artwork;
        Assert.Equal(session.Record.Revision, loaded.Record.Revision);
        Assert.Equal(session.Canvas.Paint(), Pixels.Span(loaded.Paint).ToArray());
    }

    [Fact] // S04
    public async Task FailureAtEveryStep_KeepsTheOldVersionAndTheUnsavedWork()
    {
        using var session = FreeDraw(_time);
        session.Mark();
        await session.SaveAsync(_store);
        session.Mark(300, 300);
        _files.Reset();
        await session.SaveAsync(_store);
        var steps = _files.Calls;
        Assert.Equal(4, steps);
        for (var fail = 0; fail < steps; fail++)
        {
            session.Mark(100 + (fail * 90), 900);
            var stored = (await _store.ListAsync()).Single().Record!.Revision;
            _files.Reset(fail);
            var error = await Record.ExceptionAsync(() => session.SaveAsync(_store));
            Assert.True(error is IOException or UnauthorizedAccessException);
            Assert.True(session.NeedsSave);
            Assert.True(session.Autosave.IsPending);
            _files.Reset();
            Assert.Empty(Directory.GetFiles(Active, "*.tmp"));
            using (var loaded = (await _store.LoadAsync(session.Record.ArtworkId)).Artwork)
            {
                Assert.Equal(stored, loaded.Record.Revision);
            }

            Assert.True(await session.SaveAsync(_store));
            Assert.False(session.NeedsSave);
            using var saved = (await _store.LoadAsync(session.Record.ArtworkId)).Artwork;
            Assert.Equal(session.Canvas.Paint(), Pixels.Span(saved.Paint).ToArray());
        }
    }

    [Fact]
    public async Task Canceled_SaveKeepsTheWork()
    {
        using var session = FreeDraw(_time);
        session.Mark();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => session.SaveAsync(_store, new CancellationToken(true)));
        Assert.True(session.NeedsSave);
        Assert.True(await session.SaveAsync(_store));
    }

    [Fact]
    public async Task DamagedFile_IsRecoveredFromBackupAndSavesAgain()
    {
        using var session = FreeDraw(_time);
        session.Mark();
        await session.SaveAsync(_store);
        var first = session.Canvas.Paint();
        session.Mark(300, 300);
        await session.SaveAsync(_store);
        using var other = FreeDraw(_time);
        other.Mark();
        await other.SaveAsync(_store);
        var id = session.Record.ArtworkId;
        Damage(id);
        Assert.Equal(GalleryStatus.Recoverable, (await _store.ListAsync()).Single(i => i.Id == id).Status);
        Assert.Equal(GalleryStatus.Ready, (await _store.ListAsync()).Single(i => i.Id != id).Status);
        var (loaded, recovered) = await _store.LoadAsync(id);
        Assert.True(recovered);
        using var again = ArtworkSession.Open(loaded, _time);
        Assert.Equal(first, again.Canvas.Paint());
        again.Mark(900, 300, Red);
        await again.SaveAsync(_store);
        Assert.Single(Directory.GetFiles(Active, "*.damaged-*"));
        using (var saved = (await _store.LoadAsync(id)).Artwork)
        {
            Assert.Equal(again.Canvas.Paint(), Pixels.Span(saved.Paint).ToArray());
        }

        File.Delete(Path.Combine(Active, $"{id:D}.prev.gooddraw"));
        Damage(id);
        Assert.Equal(GalleryStatus.Damaged, (await _store.ListAsync()).Single(i => i.Id == id).Status);
        await Assert.ThrowsAnyAsync<Exception>(() => _store.LoadAsync(id));
        Assert.True(File.Exists(Path.Combine(Active, $"{id:D}.gooddraw")));
    }

    [Theory] // S05
    [InlineData("extra")]
    [InlineData("traversal")]
    [InlineData("duplicate")]
    [InlineData("case")]
    [InlineData("missing")]
    [InlineData("hash")]
    [InlineData("bomb")]
    [InlineData("lying-size")]
    [InlineData("mode")]
    [InlineData("title")]
    [InlineData("dimensions")]
    [InlineData("null")]
    [InlineData("json")]
    [InlineData("wrong-picture")]
    [InlineData("not-a-zip")]
    [InlineData("receipt")]
    public void HostileFiles_AreRejected(string kind)
    {
        var good = Archive();
        using (ArtworkFile.Read(good))
        {
        }

        var bad = kind switch
        {
            "extra" => Edit(good, z => Add(z, "notes.txt", [1])),
            "traversal" => Edit(good, z => Add(z, "../evil.png", [1])),
            "duplicate" => Edit(good, z => Add(z, "paint.png", [1])),
            "case" => Edit(good, z => Add(z, "PAINT.png", [1])),
            "missing" => Edit(good, z => z.GetEntry("paint.png")!.Delete()),
            "hash" => Edit(good, z => Swap(z, "paint.png", b => b[^20] ^= 1)),
            "bomb" => Edit(good, z => { z.GetEntry("paint.png")!.Delete(); Add(z, "paint.png", new byte[40 * 1024 * 1024]); }),
            "lying-size" => LieAboutSize(good),
            "mode" => Manifest(good, m => m["mode"] = "surprise"),
            "title" => Manifest(good, m => m["title"] = "a\nb"),
            "dimensions" => Manifest(good, m => m["width"] = 100000),
            "null" => Manifest(good, m => m["modeState"] = null),
            "json" => Edit(good, z => { z.GetEntry("manifest.json")!.Delete(); Add(z, "manifest.json", "{\"schemaVersion\":1,"u8.ToArray()); }),
            "wrong-picture" => Manifest(good, m => (m["width"], m["height"]) = (1152, 1536)),
            "receipt" => Manifest(good, m => m["finishedUtc"] = "2026-01-02T03:04:05Z"),
            _ => Encoding.UTF8.GetBytes("this is not an archive"),
        };
        var error = Record.Exception(() => ArtworkFile.Read(bad).Dispose());
        Assert.True(error is InvalidDataException, error?.ToString() ?? "Accepted.");
    }

    [Fact] // S11
    public async Task NewerFile_IsShownButNeverTouched()
    {
        using var session = FreeDraw(_time);
        session.Mark();
        await session.SaveAsync(_store);
        session.Mark(200, 200);
        await session.SaveAsync(_store);
        var id = session.Record.ArtworkId;
        var path = Path.Combine(Active, $"{id:D}.gooddraw");
        var newer = Manifest(File.ReadAllBytes(path), m => (m["schemaVersion"], m["future"]) = (2, "x"));
        File.WriteAllBytes(path, newer);
        Assert.Equal(GalleryStatus.Newer, (await _store.ListAsync()).Single().Status);
        await Assert.ThrowsAsync<NewerVersionException>(() => _store.LoadAsync(id));
        session.Mark(400, 400);
        await Assert.ThrowsAsync<NewerVersionException>(() => session.SaveAsync(_store));
        Assert.Equal(newer, File.ReadAllBytes(path));
    }

    [Fact] // S07
    public async Task RenameDuplicateFinish()
    {
        using var session = FreeDraw(_time, "Sun");
        session.Mark();
        session.Finish();
        var finished = session.Record.FinishedUtc;
        await session.SaveAsync(_store);
        var id = session.Record.ArtworkId;
        await _store.RenameAsync(id, " 太陽 ☀ ");
        await Assert.ThrowsAsync<ArgumentException>(() => _store.RenameAsync(id, "\u0001"));
        _time.Advance(60);
        var copy = await _store.DuplicateAsync(id, t => t + " copy");
        var items = await _store.ListAsync();
        Assert.Equal([copy, id], items.Select(i => i.Id));
        Assert.Equal("太陽 ☀ copy", items[0].Record!.Title);
        Assert.Equal((id, false), (items[0].Record!.DuplicateOf!.Value, items[0].Record!.IsFinished));
        using var again = ArtworkSession.Open((await _store.LoadAsync(copy)).Artwork, _time);
        again.Mark(300, 300);
        again.Finish();
        await again.SaveAsync(_store);
        Assert.Equal(id, Assert.Single(await _store.AchievementsAsync()).ArtworkId);
        using var original = ArtworkSession.Open((await _store.LoadAsync(id)).Artwork, _time);
        original.Mark(500, 500);
        original.Finish();
        Assert.Equal(finished, original.Record.FinishedUtc);
        _time.SetClockBack(9000);
        await original.SaveAsync(_store);
        Assert.True(original.Record.ModifiedUtc >= original.Record.CreatedUtc);
    }

    [Fact] // S08, S12
    public async Task Trash_RestoreConflictAndDelete()
    {
        using var session = FreeDraw(_time);
        session.Mark();
        session.Finish();
        await session.SaveAsync(_store);
        session.Mark(200, 200);
        await session.SaveAsync(_store);
        var id = session.Record.ArtworkId;
        await _store.TrashAsync(id);
        Assert.Empty(await _store.ListAsync());
        Assert.Single(await _store.ListAsync(trash: true));
        Assert.Single(await _store.AchievementsAsync());
        var (art, trash) = await _store.UsageAsync();
        Assert.True(art == 0 && trash > 0);
        await _store.RestoreAsync(id);
        Assert.Equal(2, Directory.GetFiles(Active).Length);

        await _store.TrashAsync(id);
        File.Copy(Path.Combine(_folder.Path, "trash", $"{id:D}.gooddraw"), Path.Combine(Active, $"{id:D}.gooddraw"));
        await Assert.ThrowsAsync<ArtworkConflictException>(() => _store.RestoreAsync(id));
        Assert.Single(await _store.ListAsync());
        Assert.Single(await _store.ListAsync(trash: true));
        await _store.DeleteForeverAsync(id);
        Assert.Empty(await _store.ListAsync(trash: true));
        Assert.Single(await _store.ListAsync());
    }

    [Fact]
    public async Task InterruptedMove_IsFinishedOnTheNextStart()
    {
        using var session = FreeDraw(_time);
        session.Mark();
        await session.SaveAsync(_store);
        session.Mark(200, 200);
        await session.SaveAsync(_store);
        _files.Reset(1);
        await Assert.ThrowsAnyAsync<Exception>(() => _store.TrashAsync(session.Record.ArtworkId));
        File.WriteAllText(Path.Combine(Active, "x.gooddraw.123.tmp"), "half");
        _files.Reset();
        using var next = new ArtworkStore(_folder.Path);
        await next.ReconcileAsync();
        Assert.Empty(Directory.GetFiles(Active));
        Assert.Equal(2, Directory.GetFiles(Path.Combine(_folder.Path, "trash")).Length);
        await next.ReconcileAsync();
        Assert.Equal(GalleryStatus.Ready, (await next.ListAsync(trash: true)).Single().Status);
    }

    [Fact] // S10
    public async Task Players_AreIndependent()
    {
        using var other = new TempFolder();
        using var store = new ArtworkStore(other.Path);
        using FakePair a = new(FreeDraw(title: "Same")), b = new(FreeDraw(title: "Same"));
        a.Session.Mark();
        b.Session.Mark(300, 300, Red);
        await Task.WhenAll(a.Session.SaveAsync(_store), b.Session.SaveAsync(store));
        Assert.Equal(a.Session.Record.ArtworkId, (await _store.ListAsync()).Single().Id);
        Assert.Equal(b.Session.Record.ArtworkId, (await store.ListAsync()).Single().Id);
        Assert.Equal(1, ArtworkStore.Count(_folder.Path));
        var missing = Path.Combine(other.Path, "nobody");
        Assert.Equal(0, ArtworkStore.Count(missing));
        Assert.Null(PlayerStateStore.Peek(missing));
        Assert.False(Directory.Exists(missing));
        Assert.DoesNotContain("player", Encoding.UTF8.GetString(ManifestBytes(File.ReadAllBytes(Directory.GetFiles(Active).Single()))), StringComparison.OrdinalIgnoreCase);
    }

    [Fact] // S06, R03
    public async Task Rewards_AreReconciledAfterACrash()
    {
        var profile = new PlayerStateStore(_folder.Path);
        using var session = FreeDraw(_time);
        session.Mark();
        session.Finish();
        await session.SaveAsync(_store);
        // The app stopped before the profile was written.
        var state = profile.Load().Merge(await _store.AchievementsAsync());
        Assert.Equal([Rewards.FirstSplash], state.EarnedFrames);
        Assert.Null(state.EquippedFrame);
        Assert.Same(state, state.Merge(await _store.AchievementsAsync()));
        profile.Save(state with { AnnouncedFrames = [Rewards.FirstSplash], EquippedFrame = Rewards.FirstSplash });
        await _store.TrashAsync(session.Record.ArtworkId);
        await _store.DeleteForeverAsync(session.Record.ArtworkId);
        var later = profile.Load();
        Assert.Same(later, later.Merge(await _store.AchievementsAsync()));
        Assert.Equal((Rewards.FirstSplash, 1), (later.EquippedFrame, later.EarnedFrames.Count));
    }

    [Fact]
    public void PlayerState_RecoversButNeverResets()
    {
        var profile = new PlayerStateStore(_folder.Path);
        profile.Save(new PlayerState { Theme = "dark" });
        profile.Save(new PlayerState { Theme = "dark", LittleHands = true, RecentColors = ["#112233"] });
        Assert.True(profile.Load().LittleHands);
        var path = Path.Combine(_folder.Path, "profile.json");
        File.WriteAllText(path, "{\"schemaVersion\":1,\"theme\":");
        Assert.Equal(("dark", false), (profile.Load().Theme, profile.Load().LittleHands));
        profile.Save(profile.Load() with { ToolbarLeft = true });
        Assert.Single(Directory.GetFiles(_folder.Path, "profile.json.damaged-*"));
        Assert.True(profile.Load().ToolbarLeft);
        File.WriteAllText(path, "{\"schemaVersion\":9,\"what\":1}");
        Assert.Throws<NewerVersionException>(() => profile.Load());
        Assert.Throws<NewerVersionException>(() => profile.Save(new PlayerState()));
        File.WriteAllText(path, "x");
        File.WriteAllText(Path.Combine(_folder.Path, "profile.prev.json"), "x");
        Assert.Throws<InvalidDataException>(() => profile.Load());
        Assert.Throws<InvalidDataException>(() => profile.Save(new PlayerState { EquippedFrame = "first-splash" }));
    }

    private sealed record FakePair(ArtworkSession Session) : IDisposable
    {
        public void Dispose() => Session.Dispose();
    }

    private async Task<ArtworkSession> Create(ArtMode mode)
    {
        const int s = 1536;
        switch (mode)
        {
            case ArtMode.ColoringBook:
                var page = Library.Catalog.Of("coloring").First();
                byte[] ink = await Library.ReadAsync(page.File("line")), map = await Library.ReadAsync(page.File("regions"));
                return ArtworkSession.Create(mode, page.Title, new ArtCanvas(s, s, Palette.White, ink: Png.Decode(ink, s, s), regions: Png.DecodeRegions(map, s, s)),
                    new ModeState { StayInLines = true, RegionLabels = await Library.ReadLabelsAsync(page) }, new ContentRef(page.Id, page.Revision), new ArtworkParts(ink, map), time: _time);
            case ArtMode.LearnToDraw:
                var lesson = await Library.ReadLessonAsync(Library.Catalog.Of("lesson").First());
                return ArtworkSession.Create(mode, lesson.Title, new ArtCanvas(s, s, Palette.White), new ModeState { Step = 2, TraceEnabled = true, GuideVisible = false }, new ContentRef(lesson.Id, 1),
                    new ArtworkParts(Lesson: lesson.ToJson()), lesson, _time);
            case ArtMode.MirrorMagic:
                return ArtworkSession.Create(mode, "Pattern", new ArtCanvas(s, s, Palette.White), new ModeState { Pattern = "flower-6", AxesVisible = true }, time: _time);
            case ArtMode.StampsStickers:
                var scene = Library.Catalog.Of("scene").Last();
                return ArtworkSession.Create(mode, scene.Title, new ArtCanvas(s, s, Palette.White, await Library.ReadImageAsync(scene.File("background"))), new ModeState(), new ContentRef(scene.Id, 1), time: _time);
            default:
                return ArtworkSession.Create(mode, "Tall", new ArtCanvas(1152, s, Rgb.Parse("#E7F4FB")), new ModeState(), time: _time);
        }
    }

    private byte[] Archive()
    {
        using var session = FreeDraw(_time);
        session.Mark();
        using var snapshot = session.Canvas.Snapshot();
        return ArtworkFile.Write(session.Record, snapshot, ArtworkParts.None);
    }

    private void Damage(Guid id)
    {
        var path = Path.Combine(Active, $"{id:D}.gooddraw");
        var bytes = File.ReadAllBytes(path);
        File.WriteAllBytes(path, bytes[..(bytes.Length / 2)]);
    }

    private static byte[] ManifestBytes(byte[] archive)
    {
        using var zip = new ZipArchive(new MemoryStream(archive));
        using var stream = zip.GetEntry("manifest.json")!.Open();
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    }

    private static byte[] Edit(byte[] archive, Action<ZipArchive> change)
    {
        using var stream = new MemoryStream();
        stream.Write(archive);
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Update, leaveOpen: true))
        {
            change(zip);
        }

        return stream.ToArray();
    }

    private static byte[] Manifest(byte[] archive, Action<JsonNode> change)
    {
        var json = JsonNode.Parse(ManifestBytes(archive))!;
        change(json);
        return Edit(archive, z =>
        {
            z.GetEntry("manifest.json")!.Delete();
            Add(z, "manifest.json", Encoding.UTF8.GetBytes(json.ToJsonString()));
        });
    }

    private static void Add(ZipArchive zip, string name, byte[] bytes)
    {
        using var stream = zip.CreateEntry(name).Open();
        stream.Write(bytes);
    }

    private static void Swap(ZipArchive zip, string name, Action<byte[]> change)
    {
        using var stream = zip.GetEntry(name)!.Open();
        var bytes = new byte[stream.Length];
        stream.ReadExactly(bytes);
        change(bytes);
        stream.Position = 0;
        stream.Write(bytes);
    }

    /// <summary>The directory at the end says one byte less than the compressed data contains.</summary>
    private static byte[] LieAboutSize(byte[] archive)
    {
        var bytes = (byte[])archive.Clone();
        for (var i = 0; i < bytes.Length - 46; i++)
        {
            if (bytes.AsSpan(i, 4).SequenceEqual<byte>([0x50, 0x4B, 1, 2]) && bytes.AsSpan(i + 46, 13).SequenceEqual("manifest.json"u8))
            {
                bytes[i + 24]--;
                return bytes;
            }
        }

        throw new InvalidOperationException("No directory.");
    }
}
