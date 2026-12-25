using System.Text.Json;
using System.Text.Json.Serialization;

namespace Good.Draw.Core;

/// <summary>
/// One guide shape. Paths use a flat list: each command letter (M, L, Q, C, Z) followed by its coordinates.
/// Other kinds use only the numbers. Nothing here can refer to a file, a URL or code.
/// </summary>
/// <param name="Kind">path, circle, ellipse or rect.</param>
/// <param name="Commands">For a path: the command letters in order.</param>
/// <param name="Numbers">Path coordinates; cx cy r; cx cy rx ry; or x y width height radius.</param>
/// <param name="Color">Fill used in the finished example, or null for a line.</param>
/// <param name="Solid">Filled with ink in the guide too, for eyes and dots.</param>
/// <param name="Behind">Its color lies behind everything else in the finished example.</param>
public sealed record GuideShape(string Kind, [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] string? Commands, IReadOnlyList<double> Numbers, string? Color = null, bool Solid = false, bool Behind = false);

public sealed record LessonStep(string PromptKey, string Prompt, IReadOnlyList<GuideShape> Shapes);

public sealed record Lesson(int SchemaVersion, string Id, int Revision, string TitleKey, string Title, int ViewBox, IReadOnlyList<LessonStep> Steps)
{
    public const int CurrentSchema = 1;
    public const int MaxBytes = 256 * 1024;
    public const int MaxOperations = 512;

    public byte[] ToJson() => JsonSerializer.SerializeToUtf8Bytes(this, CoreJson.Default.Lesson);

    /// <summary>Reads and fully validates a guide. Throws <see cref="ContentException"/> for anything unexpected.</summary>
    public static Lesson Parse(ReadOnlySpan<byte> json)
    {
        if (json.Length > MaxBytes)
        {
            throw new ContentException("The lesson is too large.");
        }

        Lesson lesson;
        try
        {
            lesson = JsonSerializer.Deserialize(json, CoreJson.Default.Lesson) ?? throw new ContentException("The lesson is empty.");
        }
        catch (JsonException ex)
        {
            throw new ContentException("The lesson is not valid JSON.", ex);
        }

        lesson.Validate();
        return lesson;
    }

    public void Validate()
    {
        Check(SchemaVersion == CurrentSchema, "Unsupported lesson version.");
        Check(ContentIds.IsValid(Id) && Revision > 0, "Invalid lesson ID.");
        Check(ViewBox == 1536, "Unsupported lesson size.");
        Check(Titles.IsValid(Title), "Invalid lesson title.");
        Check(Steps is { Count: >= 3 and <= 7 }, "A lesson has 3 to 7 steps.");
        var operations = 0;
        foreach (var step in Steps)
        {
            Check(step is not null && Titles.Clean(step.Prompt) is not null && step.Prompt.Length <= 200, "Invalid prompt.");
            Check(step!.Shapes is { Count: > 0 }, "Every step must add something.");
            foreach (var shape in step.Shapes)
            {
                Check(shape?.Numbers is not null, "Invalid shape.");
                operations += shape!.Kind == "path" ? shape.Commands?.Length ?? 0 : 1;
                Check(operations <= MaxOperations, "Too many guide operations.");
                ValidateShape(shape);
            }
        }
    }

    private static void ValidateShape(GuideShape shape)
    {
        var n = shape.Numbers;
        Check(n.All(v => double.IsFinite(v) && v is >= -256 and <= 1792), "A guide coordinate is out of range.");
        Check(shape.Color is null || Rgb.TryParse(shape.Color, out _), "Invalid guide color.");
        switch (shape.Kind)
        {
            case "circle":
                Check(n.Count == 3 && n[2] > 0, "Invalid circle.");
                break;
            case "ellipse":
                Check(n.Count == 4 && n[2] > 0 && n[3] > 0, "Invalid ellipse.");
                break;
            case "rect":
                Check(n.Count == 5 && n[2] > 0 && n[3] > 0 && n[4] >= 0, "Invalid rectangle.");
                break;
            case "path":
                Check(shape.Commands is { Length: > 1 } c && c[0] == 'M', "A path starts with a move.");
                var needed = shape.Commands!.Sum(c => c switch { 'M' or 'L' => 2, 'Q' => 4, 'C' => 6, 'Z' => 0, _ => 1_000_000 });
                Check(needed == n.Count, "Invalid path.");
                break;
            default:
                throw new ContentException("Unknown guide shape.");
        }
    }

    private static void Check(bool ok, string message)
    {
        if (!ok)
        {
            throw new ContentException(message);
        }
    }
}

public sealed class ContentException : Exception
{
    public ContentException()
    {
    }

    public ContentException(string message)
        : base(message)
    {
    }

    public ContentException(string message, Exception inner)
        : base(message, inner)
    {
    }
}

public static class ContentIds
{
    /// <summary>Lower-case words and digits separated by single hyphens.</summary>
    public static bool IsValid(string? id) => id is { Length: > 0 and <= 64 } && id[0] != '-' && id[^1] != '-' && !id.Contains("--", StringComparison.Ordinal)
        && id.All(c => c is '-' or (>= 'a' and <= 'z') or (>= '0' and <= '9'));
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true, MaxDepth = 16)]
[JsonSerializable(typeof(Lesson))]
[JsonSerializable(typeof(Catalog))]
[JsonSerializable(typeof(RegionLabel[]))]
public sealed partial class CoreJson : JsonSerializerContext;
