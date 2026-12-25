using Good.Frame.Controls;

namespace Good.Draw.App.Pages;

/// <summary>Six places to go, the current player and settings.</summary>
public sealed class MenuPage : PlayerPage
{
    private readonly PlayerBadge _badge = new() { VerticalOptions = LayoutOptions.Center };
    private readonly ContentView _continue = new() { IsVisible = false };

    public MenuPage(PlayerSession player)
        : base(player)
    {
        var settings = new IconButton { Icon = Icons.Settings, Hint = Strings.Settings, Key = "settings" };
        settings.Clicked += async (_, _) => await Nav.RunAsync(() => Navigation.PushAsync(new SettingsPage(Player), Player));
        var top = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)] };
        top.Add(_badge);
        top.Add(settings, 1);

        var title = Build.Label("Good Draw", "FamilyTitle");
        title.FontSize = 34;
        title.HorizontalTextAlignment = TextAlignment.Start;

        var free = Card("free-draw", Strings.FreeDraw, () => Nav.StartAsync(Navigation, Player, ArtMode.FreeDraw));
        free.HeightRequest = 210;
        var others = new CardGrid(180);
        others.Show(
        [
            Card("coloring-book", Strings.ColoringBook, () => Nav.StartAsync(Navigation, Player, ArtMode.ColoringBook)),
            Card("learn-to-draw", Strings.LearnToDraw, () => Nav.StartAsync(Navigation, Player, ArtMode.LearnToDraw)),
            Card("mirror-magic", Strings.MirrorMagic, () => Nav.StartAsync(Navigation, Player, ArtMode.MirrorMagic)),
            Card("stamps-stickers", Strings.StampsStickers, () => Nav.StartAsync(Navigation, Player, ArtMode.StampsStickers)),
            Card("my-gallery", Strings.MyGallery, () => Navigation.PushAsync(new GalleryPage(Player), Player)),
        ]);
        SetBody(new ScrollView { Content = new VerticalStackLayout { Padding = new Thickness(16, 8, 16, 24), Spacing = 14, MaximumWidthRequest = 760, Children = { top, title, free, _continue, others } } });
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _badge.AvatarFrame = Frames.Get(Player.State.EquippedFrame);
        await ShowContinueAsync();
        if (Player.IsOpen && Navigation.NavigationStack is [.., var top] && top == this)
        {
            await Frames.AnnounceAsync(Navigation, Player, Family);
            _badge.AvatarFrame = Frames.Get(Player.State.EquippedFrame);
        }
    }

    private async Task ShowContinueAsync()
    {
        GalleryItem? last;
        try
        {
            last = await Opening.LastUnfinishedAsync(Player);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ObjectDisposedException)
        {
            return; // My Gallery shows the problem.
        }

        if (last?.Record is not { } record)
        {
            _continue.IsVisible = false;
            return;
        }

        _continue.Content = Opening.ContinueRow(last, record, () => _ = Nav.RunAsync(() => Opening.OpenAsync(this, Player, last.Id)));
        _continue.IsVisible = true;
    }

    private static ArtCard Card(string id, string title, Func<Task> open)
    {
        var card = new ArtCard { Source = Services.Content.Find("mode-card", id) is { } entry ? Services.Content.Picture(entry.File("image")) : null, Title = title, Spoken = title, Key = "mode-" + id };
        card.Clicked += async (_, _) => await Nav.RunAsync(open);
        return card;
    }
}
