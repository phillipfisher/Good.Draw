using SkiaSharp;

namespace Good.Draw.App.Services;

/// <summary>Starts new artwork in each mode.</summary>
public static class Studio
{
    public const string BlankScene = "blank";

    public static ArtworkSession FreeDraw(int width = 1536, int height = 1536, Rgb? paper = null)
    {
        var canvas = new ArtCanvas(width, height, Palette.White);
        if (paper is { } color && color != Palette.White)
        {
            // An undoable, deliberate choice, exactly as if it was made after opening.
            canvas.SetPaper(color);
        }

        return ArtworkSession.Create(ArtMode.FreeDraw, Strings.Drawing, canvas, new ModeState());
    }

    public static Task<ArtworkSession> CreateAsync(ArtMode mode, string? contentId, bool littleHands) => Task.Run(async () =>
    {
        const int side = 1536;
        var library = Content.Library;
        switch (mode)
        {
            case ArtMode.ColoringBook:
                {
                    var page = Require("coloring");
                    byte[] ink = await library.ReadAsync(page.File("line")).ConfigureAwait(false), map = await library.ReadAsync(page.File("regions")).ConfigureAwait(false);
                    var labels = await library.ReadLabelsAsync(page).ConfigureAwait(false);
                    var canvas = new ArtCanvas(side, side, Palette.White, ink: Png.Decode(ink, side, side), regions: Png.DecodeRegions(map, side, side));
                    return ArtworkSession.Create(mode, Content.Name(page), canvas, new ModeState { StayInLines = true, RegionLabels = labels }, new ContentRef(page.Id, page.Revision), new ArtworkParts(ink, map));
                }

            case ArtMode.LearnToDraw:
                {
                    var entry = Require("lesson");
                    var lesson = await library.ReadLessonAsync(entry).ConfigureAwait(false);
                    return ArtworkSession.Create(mode, Content.Name(entry), new ArtCanvas(side, side, Palette.White), new ModeState { Step = 0, TraceEnabled = littleHands, GuideVisible = true },
                        new ContentRef(entry.Id, entry.Revision), new ArtworkParts(Lesson: lesson.ToJson()), lesson);
                }

            case ArtMode.MirrorMagic:
                {
                    var pattern = contentId ?? Symmetry.Default;
                    return ArtworkSession.Create(mode, Content.Name(Require("symmetry")), new ArtCanvas(side, side, Palette.White), new ModeState { Pattern = pattern, AxesVisible = true });
                }

            case ArtMode.StampsStickers:
                {
                    var scene = Require("scene");
                    SKBitmap background = await library.ReadImageAsync(scene.File("background")).ConfigureAwait(false);
                    return ArtworkSession.Create(mode, scene.Id == BlankScene ? Strings.StickerPicture : Content.Name(scene), new ArtCanvas(side, side, Palette.White, background), new ModeState(), new ContentRef(scene.Id, scene.Revision));
                }

            default:
                return FreeDraw();
        }

        CatalogEntry Require(string kind) => Content.Find(kind, contentId) ?? throw new ContentException("Unknown content.");
    });
}
