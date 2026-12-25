namespace Good.Draw.Core;

/// <summary>Decides when finished actions are written: after two quiet seconds, or ten seconds of steady drawing.</summary>
public sealed class Autosave(TimeProvider time)
{
    public static readonly TimeSpan Quiet = TimeSpan.FromSeconds(2);
    public static readonly TimeSpan Longest = TimeSpan.FromSeconds(10);
    private long? _first;
    private long _last;

    public bool IsPending => _first is not null;

    public void ActionCompleted()
    {
        _last = time.GetTimestamp();
        _first ??= _last;
    }

    public bool IsDue => _first is { } first && (time.GetElapsedTime(_last) >= Quiet || time.GetElapsedTime(first) >= Longest);

    /// <summary>Call when a snapshot was taken. A failed save calls <see cref="ActionCompleted"/> again.</summary>
    public void SnapshotTaken() => _first = null;
}
