using Good.Family.Client;
using Good.Frame.Frames;

namespace Good.Draw.App.Services;

/// <summary>The page with an open drawing, as the host sees it.</summary>
public interface IOpenWork
{
    /// <summary>Stops all input at once and settles the unfinished mark. Safe to repeat.</summary>
    void Block();

    void Unblock();

    /// <summary>Writes everything that is not saved yet. Throws when that fails; the work stays open.</summary>
    Task SaveAsync(CancellationToken ct);

    void Release();
}

/// <summary>Everything that belongs to the active player. It is dropped as a whole when the session ends.</summary>
public sealed class PlayerSession : IDisposable
{
    private readonly PlayerStateStore _states;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private bool _stateChanged;

    private PlayerSession(Guid id, ArtworkStore store, PlayerStateStore states, PlayerState state)
    {
        Id = id;
        Store = store;
        _states = states;
        State = state;
    }

    public Guid Id { get; }

    public ArtworkStore Store { get; }

    public PlayerState State { get; private set; }

    /// <summary>False as soon as the session ended. Pages check it after every wait.</summary>
    public bool IsOpen { get; private set; } = true;

    public IOpenWork? Work { get; set; }

    public static async Task<PlayerSession> OpenAsync(Guid id, string folder, CancellationToken ct)
    {
        var store = new ArtworkStore(folder);
        try
        {
            await store.ReconcileAsync(ct);
            var states = new PlayerStateStore(folder);
            var state = await Task.Run(states.Load, ct);
            var session = new PlayerSession(id, store, states, state);
            // A drawing may have been finished just before the app stopped.
            await session.ReconcileRewardsAsync(ct);
            return session;
        }
        catch
        {
            store.Dispose();
            throw;
        }
    }

    /// <summary>Applies a change at once and stores it. A failed write is repeated with the next one and when the session ends.</summary>
    public async Task ChangeAsync(Func<PlayerState, PlayerState> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        var next = change(State);
        if (next == State)
        {
            return;
        }

        State = next;
        _stateChanged = true;
        try
        {
            await FlushAsync(CancellationToken.None);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    public async Task FlushAsync(CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        try
        {
            while (_stateChanged)
            {
                _stateChanged = false;
                var state = State;
                try
                {
                    await Task.Run(() => _states.Save(state), ct);
                }
                catch
                {
                    _stateChanged = true;
                    throw;
                }
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>Copies finished drawings into the permanent list and adds the frames they earned.</summary>
    public async Task ReconcileRewardsAsync(CancellationToken ct)
    {
        var achievements = await Store.AchievementsAsync(ct);
        var next = State.Merge(achievements);
        if (!ReferenceEquals(next, State))
        {
            State = next;
            _stateChanged = true;
        }

        await FlushAsync(ct);
    }

    public void Close()
    {
        IsOpen = false;
        Work?.Release();
        Work = null;
    }

    public void Dispose()
    {
        Close();
        Store.Dispose();
        _gate.Dispose();
    }
}

/// <summary>The three avatar frames of this game.</summary>
public static class Frames
{
    private static bool _showing;

    public static IReadOnlyList<AvatarFrame> All => [.. Rewards.Frames.Select(Get).OfType<AvatarFrame>()];

    public static AvatarFrame? Get(string? id) => Content.Find("frame", id) is { } entry ? new AvatarFrame(entry.Id, Content.Name(entry), Content.Picture(entry.File("image"))) : null;

    public static AvatarFrameState StateOf(PlayerState state) => new(state.EarnedFrames, state.EquippedFrame);

    /// <summary>Shows each new frame once. It is marked as shown first, so that it can never come back as a nag.</summary>
    public static async Task AnnounceAsync(INavigation navigation, PlayerSession player, FamilyClient family)
    {
        if (_showing)
        {
            return;
        }

        _showing = true;
        try
        {
            while (player.IsOpen && player.State.EarnedFrames.Except(player.State.AnnouncedFrames).FirstOrDefault() is { } id)
            {
                await player.ChangeAsync(s => s with { AnnouncedFrames = [.. s.AnnouncedFrames, id] });
                if (player.IsOpen && Get(id) is { } frame && await FrameRewardPage.ShowAsync(navigation, frame, family) && player.IsOpen)
                {
                    await player.ChangeAsync(s => s with { EquippedFrame = id });
                }
            }
        }
        finally
        {
            _showing = false;
        }
    }
}
