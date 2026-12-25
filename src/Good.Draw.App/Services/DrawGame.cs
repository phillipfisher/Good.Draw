using Good.Draw.App.Pages;
using Good.Family.Client;
using Good.Family.Core;
using Good.Frame;
using Good.Frame.Players;

namespace Good.Draw.App.Services;

/// <summary>Connects Good Draw to the shared players. Every player has a separate folder for art and settings.</summary>
public sealed class DrawGame : IGoodGame
{
    private readonly PlayerFolders _folders = new(Path.Combine(FileSystem.Current.AppDataDirectory, "good-draw-data"));

    public PlayerSession? Session { get; private set; }

    public Page CreateMainPage(ProfileSummary player)
    {
        ArgumentNullException.ThrowIfNull(player);
        var session = Session is { } s && s.Id == player.Id ? s : throw new InvalidOperationException("The player is not loaded.");
        // Android can recreate the window during a session. The open drawing was saved when the old one stopped.
        session.Work?.Release();
        session.Work = null;
        return Nav.Root(new MenuPage(session));
    }

    public async Task<GameProfileInfo> GetInfoAsync(Guid profileId, CancellationToken cancellationToken)
    {
        if (_folders.Find(profileId) is not { } folder)
        {
            return new GameProfileInfo();
        }

        await Content.LibraryAsync();
        var (count, state) = await Task.Run(() => (ArtworkStore.Count(folder), PlayerStateStore.Peek(folder)), cancellationToken);
        return new GameProfileInfo(count switch { 0 => null, 1 => Strings.OneDrawing, _ => Text.Format(Strings.DrawingsFormat, count) }, Frames.Get(state?.EquippedFrame));
    }

    public async Task LoadAsync(ProfileSummary profile, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(profile);
        await Content.LibraryAsync();
        var session = await PlayerSession.OpenAsync(profile.Id, _folders.Open(profile.Id), cancellationToken);
        Session?.Dispose();
        Session = session;
        Theme.Use(session.State.Theme);
    }

    /// <summary>The app goes to the background. Input stays blocked until the family rules were checked again.</summary>
    public async Task SaveAsync(Guid profileId, CancellationToken cancellationToken)
    {
        if (Session is not { } session || session.Id != profileId)
        {
            return;
        }

        session.Work?.Block();
        await (session.Work?.SaveAsync(cancellationToken) ?? Task.CompletedTask);
        await session.FlushAsync(cancellationToken);
    }

    public async Task SaveAndCloseAsync(Guid profileId, SessionEndReason reason, CancellationToken cancellationToken)
    {
        if (Session is not { } session || session.Id != profileId)
        {
            return;
        }

        await SaveAsync(profileId, cancellationToken);
        await session.ReconcileRewardsAsync(cancellationToken);
        Session = null;
        session.Dispose();
        Theme.Use("system");
    }

    public Task<bool> HasPreProfileDataAsync(CancellationToken cancellationToken) => Task.FromResult(_folders.HasPreProfileData());

    public Task<MigrationResult> MigrateAsync(MigrationRequest request, CancellationToken cancellationToken) => Task.FromResult(_folders.Migrate(request));
}
