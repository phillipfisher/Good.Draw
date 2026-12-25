using System.Text.Json;
using System.Text.Json.Serialization;
using Good.Draw.Core;

namespace Good.Draw.Storage;

public sealed record ContentRef(string Id, int Revision);

/// <summary>Stored on the first Done and never changed again.</summary>
public sealed record CompletionReceipt(bool Eligible, string Mode);

/// <summary>Per-mode state. Only the members of the artwork's own mode are present.</summary>
public sealed record ModeState
{
    public bool? StayInLines { get; init; }

    public IReadOnlyList<RegionLabel>? RegionLabels { get; init; }

    public int? Step { get; init; }

    public bool? TraceEnabled { get; init; }

    public bool? GuideVisible { get; init; }

    public string? Pattern { get; init; }

    public bool? AxesVisible { get; init; }
}

public sealed record FileInfoEntry(string Sha256, long Bytes);

/// <summary>Everything about an artwork except its pixels. Contains no player ID or name.</summary>
public sealed record ArtworkRecord
{
    public const int CurrentSchema = 1;

    public required int SchemaVersion { get; init; }

    public required Guid ArtworkId { get; init; }

    public required long Revision { get; init; }

    public required string Mode { get; init; }

    public required string Title { get; init; }

    public required DateTimeOffset CreatedUtc { get; init; }

    public required DateTimeOffset ModifiedUtc { get; init; }

    public DateTimeOffset? FinishedUtc { get; init; }

    public Guid? DuplicateOf { get; init; }

    public CompletionReceipt? CompletionReceipt { get; init; }

    public required int Width { get; init; }

    public required int Height { get; init; }

    public required string PaperColor { get; init; }

    public ContentRef? Content { get; init; }

    public required ModeState ModeState { get; init; }

    public IReadOnlyDictionary<string, FileInfoEntry> Files { get; init; } = new Dictionary<string, FileInfoEntry>();

    [JsonIgnore]
    public ArtMode ArtMode => ArtModes.TryParse(Mode, out var mode) ? mode : throw new InvalidDataException("Unknown mode.");

    [JsonIgnore]
    public bool IsFinished => FinishedUtc is not null;

    [JsonIgnore]
    public Achievement? Achievement => CompletionReceipt is { Eligible: true } receipt && ArtModes.TryParse(receipt.Mode, out var mode) ? new Achievement(ArtworkId, mode) : null;

    /// <summary>Marks as finished once. Later calls, and artwork that is a copy or untouched, never earn anything.</summary>
    public ArtworkRecord Finish(DateTimeOffset now, bool meaningful) => IsFinished ? this : this with
    {
        FinishedUtc = now < CreatedUtc ? CreatedUtc : now,
        CompletionReceipt = new CompletionReceipt(meaningful && DuplicateOf is null, Mode),
    };

    /// <summary>The next revision. A clock that went backwards never makes an artwork older.</summary>
    public ArtworkRecord Touch(DateTimeOffset now) => this with { Revision = Revision + 1, ModifiedUtc = now < ModifiedUtc ? ModifiedUtc : now };

    /// <summary>Throws <see cref="InvalidDataException"/> unless every value is one this version could have written.</summary>
    public void Validate()
    {
        Check(ArtworkId != Guid.Empty && Revision > 0, "identity");
        Check(ArtModes.TryParse(Mode, out var mode), "mode");
        Check(Titles.IsValid(Title), "title");
        Check(CreatedUtc.Offset == TimeSpan.Zero && ModifiedUtc.Offset == TimeSpan.Zero && ModifiedUtc >= CreatedUtc, "times");
        Check(FinishedUtc is null || (FinishedUtc.Value.Offset == TimeSpan.Zero && FinishedUtc >= CreatedUtc), "finish time");
        Check(FinishedUtc is null == CompletionReceipt is null, "receipt");
        Check(CompletionReceipt is null || (CompletionReceipt.Mode == Mode && !(CompletionReceipt.Eligible && DuplicateOf is not null)), "receipt");
        Check(DuplicateOf != ArtworkId && DuplicateOf != Guid.Empty, "copy source");
        Check(CanvasSizes.IsAllowed(Width, Height, mode), "size");
        Check(Rgb.TryParse(PaperColor, out _), "paper");
        Check(Content is null || (ContentIds.IsValid(Content.Id) && Content.Revision > 0), "content");
        Check(Content is not null == mode is ArtMode.ColoringBook or ArtMode.LearnToDraw or ArtMode.StampsStickers, "content");
        var s = ModeState;
        Check((s.StayInLines is not null && s.RegionLabels is not null) == (mode == ArtMode.ColoringBook), "coloring state");
        Check((s.Step is >= 0 and < 7 && s.TraceEnabled is not null && s.GuideVisible is not null) == (mode == ArtMode.LearnToDraw), "lesson state");
        Check((s.Pattern is not null && s.AxesVisible is not null) == (mode == ArtMode.MirrorMagic), "pattern state");
        Check(s.Pattern is null || Symmetry.Presets.Contains(s.Pattern), "pattern");
        if (s.RegionLabels is { } labels)
        {
            Check(labels.Count is > 0 and <= RegionLabel.MaxRegions && labels.All(l => l.Id is > 0 and <= RegionLabel.MaxRegions && Titles.IsValid(l.FallbackLabel) && l.LabelKey.Length <= 100)
                && labels.DistinctBy(l => l.Id).Count() == labels.Count, "regions");
        }

        static void Check(bool ok, string what)
        {
            if (!ok)
            {
                throw new InvalidDataException($"Invalid artwork {what}.");
            }
        }
    }
}

/// <summary>Written by a newer version of Good Draw. The file is kept and never changed.</summary>
public sealed class NewerVersionException() : IOException("This was made with a newer version of Good Draw.");

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, DefaultIgnoreCondition = JsonIgnoreCondition.Never, RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true, MaxDepth = 12)]
[JsonSerializable(typeof(ArtworkRecord))]
[JsonSerializable(typeof(PlayerState))]
internal sealed partial class StorageJson : JsonSerializerContext
{
    /// <summary>Reads only the version, so that a newer file is recognized before its unknown content is parsed.</summary>
    public static int Version(ReadOnlySpan<byte> json)
    {
        var reader = new Utf8JsonReader(json);
        while (reader.Read())
        {
            if (reader.CurrentDepth == 1 && reader.TokenType == JsonTokenType.PropertyName && reader.ValueTextEquals("schemaVersion"u8))
            {
                return reader.Read() && reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out var version) ? version : 0;
            }
        }

        return 0;
    }
}
