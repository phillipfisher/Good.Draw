namespace Good.Draw.Core;

/// <summary>One deliberately finished, original and meaningful artwork.</summary>
public sealed record Achievement(Guid ArtworkId, ArtMode Mode);

/// <summary>Three permanent cosmetic frames. Nothing expires and nothing is counted for the player.</summary>
public static class Rewards
{
    public const string FirstSplash = "first-splash";
    public const string CuriousCreator = "curious-creator";
    public const string RainbowStudio = "rainbow-studio";

    public static IReadOnlyList<string> Frames { get; } = [FirstSplash, CuriousCreator, RainbowStudio];

    public static IReadOnlyList<string> Earned(IEnumerable<Achievement> achievements)
    {
        var distinct = achievements.DistinctBy(a => a.ArtworkId).ToList();
        var result = new List<string>();
        if (distinct.Count >= 1)
        {
            result.Add(FirstSplash);
        }

        if (distinct.Select(a => a.Mode).Distinct().Count() >= 3)
        {
            result.Add(CuriousCreator);
        }

        if (distinct.Count >= 10)
        {
            result.Add(RainbowStudio);
        }

        return result;
    }
}
