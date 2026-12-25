using System.Globalization;
using System.Text;

namespace Good.Draw.Core;

public static class Titles
{
    public const int MaxLength = 80;

    /// <summary>Trims, removes control characters and limits the length. Returns null when nothing is left.</summary>
    public static string? Clean(string? title)
    {
        var text = new StringBuilder();
        var count = 0;
        foreach (var rune in (title ?? string.Empty).Trim().EnumerateRunes())
        {
            if (Rune.GetUnicodeCategory(rune) is UnicodeCategory.Control or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator || rune == Rune.ReplacementChar)
            {
                continue;
            }

            if (count++ == MaxLength)
            {
                break;
            }

            text.Append(rune);
        }

        var result = text.ToString().Trim();
        return result.Length == 0 ? null : result;
    }

    public static bool IsValid(string? title) => title is not null && title == Clean(title);

    /// <summary>A portable file name that contains nothing but the title and a short artwork ID.</summary>
    public static string ExportFileName(string title, Guid artworkId)
    {
        var text = new StringBuilder();
        foreach (var rune in (Clean(title) ?? string.Empty).EnumerateRunes())
        {
            text.Append(Rune.IsLetterOrDigit(rune) || rune.Value is '-' or '_' ? rune.ToString() : " ");
        }

        var name = string.Join(' ', text.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        name = new string([.. name.Take(60)]).Trim();
        if (name.Length > 0 && char.IsHighSurrogate(name[^1]))
        {
            name = name[..^1];
        }

        return $"{(name.Length == 0 ? "Good Draw" : name)} {artworkId.ToString("N")[..8]}.png";
    }
}
