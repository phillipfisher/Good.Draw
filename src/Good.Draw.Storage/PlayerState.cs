using System.Text.Json;
using Good.Draw.Core;

namespace Good.Draw.Storage;

public sealed record StoredReceipt(Guid ArtworkId, string Mode);

/// <summary>One player's settings, recent colors and frames. No name, and nothing about the artwork itself.</summary>
public sealed record PlayerState
{
    public const int CurrentSchema = 1;

    public int SchemaVersion { get; init; } = CurrentSchema;

    /// <summary>system, light or dark.</summary>
    public string Theme { get; init; } = "system";

    public bool LittleHands { get; init; }

    public bool ReduceMotion { get; init; }

    public bool ToolbarLeft { get; init; }

    public IReadOnlyList<string> RecentColors { get; init; } = [];

    /// <summary>Last color.</summary>
    public string Color { get; init; } = Palette.Default.ToString();

    /// <summary>Last tool of each mode.</summary>
    public IReadOnlyDictionary<string, string> LastTools { get; init; } = new Dictionary<string, string>();

    public Guid? LastInProgress { get; init; }

    public IReadOnlyList<string> EarnedFrames { get; init; } = [];

    public string? EquippedFrame { get; init; }

    public IReadOnlyList<string> AnnouncedFrames { get; init; } = [];

    /// <summary>One entry per finished original, kept after the drawing itself is gone.</summary>
    public IReadOnlyList<StoredReceipt> Receipts { get; init; } = [];

    /// <summary>Adds achievements that are not known yet and the frames they earn. Returns the same instance when nothing is new.</summary>
    public PlayerState Merge(IEnumerable<Achievement> achievements)
    {
        var known = Receipts.Select(r => r.ArtworkId).ToHashSet();
        var added = achievements.Where(a => known.Add(a.ArtworkId)).Select(a => new StoredReceipt(a.ArtworkId, a.Mode.Id())).ToList();
        var receipts = added.Count == 0 ? Receipts : [.. Receipts, .. added];
        var earned = Rewards.Earned(receipts.Select(r => new Achievement(r.ArtworkId, ArtModes.TryParse(r.Mode, out var m) ? m : default))).Except(EarnedFrames).ToList();
        return added.Count == 0 && earned.Count == 0 ? this : this with { Receipts = receipts, EarnedFrames = [.. EarnedFrames, .. earned] };
    }

    public void Validate()
    {
        var ok = Theme is "system" or "light" or "dark"
            && RecentColors.Count <= 8 && RecentColors.All(c => Rgb.TryParse(c, out _)) && Rgb.TryParse(Color, out _)
            && LastTools.All(t => ArtModes.TryParse(t.Key, out _))
            && EarnedFrames.Distinct().Count() == EarnedFrames.Count && EarnedFrames.All(ContentIds.IsValid)
            && AnnouncedFrames.Distinct().Count() == AnnouncedFrames.Count
            && (EquippedFrame is null || EarnedFrames.Contains(EquippedFrame))
            && Receipts.All(r => r.ArtworkId != Guid.Empty && ArtModes.TryParse(r.Mode, out _)) && Receipts.DistinctBy(r => r.ArtworkId).Count() == Receipts.Count;
        if (!ok)
        {
            throw new InvalidDataException("Invalid player state.");
        }
    }
}

/// <summary>Keeps profile.json with its last good version. Damaged or newer files are never replaced by defaults.</summary>
public sealed class PlayerStateStore(string playerFolder, FileOps? files = null)
{
    private const int MaxBytes = 8 * 1024 * 1024;
    private readonly string _path = Path.Combine(playerFolder, "profile.json");
    private readonly string _previous = Path.Combine(playerFolder, "profile.prev.json");
    private readonly FileOps _files = files ?? new FileOps();

    /// <summary>Defaults only when this player never had a state. Throws when both versions are unreadable.</summary>
    public PlayerState Load()
    {
        _files.SweepTemporary(playerFolder);
        if (!File.Exists(_path) && !File.Exists(_previous))
        {
            return new PlayerState();
        }

        try
        {
            return Read(_path);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException && ex is not NewerVersionException)
        {
            if (!File.Exists(_previous))
            {
                throw;
            }

            return Read(_previous);
        }
    }

    public void Save(PlayerState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        state.Validate();
        var good = false;
        if (File.Exists(_path))
        {
            try
            {
                good = Read(_path) is not null;
            }
            catch (InvalidDataException)
            {
                _files.Move(_path, $"{_path}.damaged-{Guid.NewGuid():N}");
            }
        }

        _files.WriteWithBackup(_path, _previous, JsonSerializer.SerializeToUtf8Bytes(state, StorageJson.Default.PlayerState), good);
    }

    /// <summary>For the player picker: null instead of an error, and nothing is changed.</summary>
    public static PlayerState? Peek(string playerFolder)
    {
        try
        {
            return Read(Path.Combine(playerFolder, "profile.json"));
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static PlayerState Read(string path)
    {
        if (new FileInfo(path) is { Exists: true, Length: > MaxBytes })
        {
            throw new InvalidDataException("The player state is too large.");
        }

        var json = File.ReadAllBytes(path);
        try
        {
            if (StorageJson.Version(json) > PlayerState.CurrentSchema)
            {
                throw new NewerVersionException();
            }

            var state = JsonSerializer.Deserialize(json, StorageJson.Default.PlayerState) ?? throw new InvalidDataException("Empty player state.");
            if (state.SchemaVersion != PlayerState.CurrentSchema)
            {
                throw new InvalidDataException("Unknown player state version.");
            }

            state.Validate();
            return state;
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("Damaged player state.", ex);
        }
    }
}
