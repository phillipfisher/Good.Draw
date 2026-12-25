using System.Text.Json;

namespace Good.Draw.Core;

/// <summary>A named area of a coloring page.</summary>
/// <param name="Id">The value in the region map, 1 to 512.</param>
/// <param name="LabelKey">Resource key for a translation.</param>
/// <param name="FallbackLabel">English, frozen in saved artwork.</param>
/// <param name="Group">Optional object the region belongs to, for the list of a dense page.</param>
public sealed record RegionLabel(int Id, string LabelKey, string FallbackLabel, string? Group = null)
{
    public const int MaxRegions = 512;
}

public sealed record CatalogFile(string Path, long Bytes, string Sha256, int Width = 0, int Height = 0);

/// <param name="Kind">coloring, lesson, sticker, scene, symmetry, frame or mode-card.</param>
/// <param name="Id">Permanent, unique within its kind.</param>
/// <param name="Revision">Increases when the art changes.</param>
/// <param name="TitleKey">Resource key for a translation.</param>
/// <param name="Title">English title.</param>
/// <param name="Files">Assets by role, such as line, regions, labels, thumbnail, color, mask, guide, background or image.</param>
/// <param name="Tier">Difficulty of a coloring page or lesson.</param>
/// <param name="Category">Theme of a coloring page or sticker.</param>
/// <param name="Description">Short text for screen readers.</param>
public sealed record CatalogEntry(
    string Kind,
    string Id,
    int Revision,
    string TitleKey,
    string Title,
    IReadOnlyDictionary<string, CatalogFile> Files,
    string? Tier = null,
    string? Category = null,
    string? Description = null)
{
    public CatalogFile File(string role) => Files.TryGetValue(role, out var file) ? file : throw new ContentException($"{Kind}:{Id} has no {role} file.");
}

/// <summary>The list of everything bundled with the app, in editorial order.</summary>
public sealed record Catalog(int SchemaVersion, int Revision, IReadOnlyList<CatalogEntry> Entries)
{
    public const int CurrentSchema = 1;
    public const int MaxBytes = 1024 * 1024;

    /// <summary>File roles that must and may exist for each kind.</summary>
    private static readonly Dictionary<string, (string[] Required, string[] Optional)> Roles = new(StringComparer.Ordinal)
    {
        ["coloring"] = (["line", "regions", "labels", "thumbnail"], []),
        ["lesson"] = (["guide", "thumbnail"], []),
        ["sticker"] = (["color"], ["mask"]),
        ["scene"] = (["background", "thumbnail"], []),
        ["symmetry"] = (["thumbnail"], []),
        ["frame"] = (["image"], []),
        ["mode-card"] = (["image"], []),
    };

    public static IReadOnlyList<string> ColoringTiers { get; } = ["simple", "classic", "detailed"];

    public static IReadOnlyList<string> LessonTiers { get; } = ["first-shapes", "fun-shapes", "a-little-detail"];

    public static IReadOnlyList<string> ColoringCategories { get; } = ["animals", "nature", "everyday", "seasons", "patterns"];

    public static IReadOnlyList<string> StickerCategories { get; } = ["animals", "nature", "everyday", "space-magic", "celebrations"];

    public IEnumerable<CatalogEntry> Of(string kind) => Entries.Where(e => e.Kind == kind);

    public CatalogEntry? Find(string kind, string? id) => Entries.FirstOrDefault(e => e.Kind == kind && e.Id == id);

    public byte[] ToJson() => JsonSerializer.SerializeToUtf8Bytes(this, CoreJson.Default.Catalog);

    public static Catalog Parse(ReadOnlySpan<byte> json)
    {
        if (json.Length > MaxBytes)
        {
            throw new ContentException("The catalog is too large.");
        }

        Catalog catalog;
        try
        {
            catalog = JsonSerializer.Deserialize(json, CoreJson.Default.Catalog) ?? throw new ContentException("The catalog is empty.");
        }
        catch (JsonException ex)
        {
            throw new ContentException("The catalog is not valid JSON.", ex);
        }

        catalog.Validate();
        return catalog;
    }

    public void Validate()
    {
        Check(SchemaVersion == CurrentSchema && Revision > 0, "Unsupported catalog version.");
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in Entries)
        {
            var name = $"{entry.Kind}:{entry.Id}";
            Check(Roles.TryGetValue(entry.Kind, out var roles), $"Unknown kind {entry.Kind}.");
            Check(ContentIds.IsValid(entry.Id) && entry.Revision > 0, $"Invalid ID or revision: {name}.");
            Check(ids.Add(name), $"Duplicate ID {name}.");
            Check(Titles.IsValid(entry.Title), $"Invalid title: {name}.");
            Check(roles.Required.All(entry.Files.ContainsKey), $"{name} is missing a file.");
            Check(entry.Files.Keys.All(r => roles.Required.Contains(r) || roles.Optional.Contains(r)), $"{name} has an unknown file.");
            Check(entry.Kind switch
            {
                "coloring" => ColoringTiers.Contains(entry.Tier) && ColoringCategories.Contains(entry.Category),
                "lesson" => LessonTiers.Contains(entry.Tier),
                "sticker" => StickerCategories.Contains(entry.Category),
                "symmetry" => Symmetry.Presets.Contains(entry.Id),
                "frame" => Rewards.Frames.Contains(entry.Id),
                _ => true,
            }, $"{name} has an invalid tier, category or preset.");
            foreach (var (role, file) in entry.Files)
            {
                var json = role is "guide" or "labels";
                Check(IsSafePath(file.Path, json ? ".json" : ".png"), $"{name} has an unsafe path.");
                Check(paths.Add(file.Path), $"{file.Path} is used twice.");
                Check(file.Bytes is > 0 and <= 16 * 1024 * 1024, $"{file.Path} has an invalid size.");
                Check(file.Sha256 is { Length: 64 } h && h.All(char.IsAsciiHexDigitLower), $"{file.Path} has an invalid hash.");
                Check(json || (file.Width is > 0 and <= 1536 && file.Height is > 0 and <= 1536), $"{file.Path} has invalid dimensions.");
            }
        }
    }

    private static bool IsSafePath(string path, string extension) => path.EndsWith(extension, StringComparison.Ordinal)
        && path[..^extension.Length].Split('/') is { Length: >= 1 and <= 4 } parts && parts.All(ContentIds.IsValid);

    private static void Check(bool ok, string message)
    {
        if (!ok)
        {
            throw new ContentException(message);
        }
    }
}
