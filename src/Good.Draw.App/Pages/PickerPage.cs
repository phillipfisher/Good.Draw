namespace Good.Draw.App.Pages;

/// <summary>Coloring pages, lessons, mirror patterns or scenes. Everything is open from the start.</summary>
public sealed class PickerPage : PlayerPage
{
    private readonly ArtMode _mode;
    private readonly string _kind;
    private readonly CardGrid _grid;
    private readonly VerticalStackLayout _filters = new() { Spacing = 4 };
    private readonly ContentView _continue = new() { IsVisible = false };
    private string? _tier;
    private string? _category;

    public PickerPage(PlayerSession player, ArtMode mode)
        : base(player)
    {
        _mode = mode;
        _kind = mode switch { ArtMode.ColoringBook => "coloring", ArtMode.LearnToDraw => "lesson", ArtMode.MirrorMagic => "symmetry", _ => "scene" };
        _grid = new CardGrid(player.State.LittleHands ? 220 : 170);
        // Little Hands starts with the easy ones; the others stay one tap away.
        _tier = player.State.LittleHands && Tiers.Count > 0 ? Tiers[0] : null;
        var scroll = new ScrollView { Content = new VerticalStackLayout { Padding = new Thickness(16, 4, 16, 24), Spacing = 12, MaximumWidthRequest = 1000, Children = { _filters, _continue, _grid } } };
        var body = new Grid { RowDefinitions = [new(GridLength.Auto), new(GridLength.Star)] };
        body.Add(Header(Text.Name(mode)));
        body.Add(scroll, 0, 1);
        SetBody(body);
        Show();
    }

    private IReadOnlyList<string> Tiers => _mode switch { ArtMode.ColoringBook => Catalog.ColoringTiers, ArtMode.LearnToDraw => Catalog.LessonTiers, _ => [] };

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            if (await Opening.LastUnfinishedAsync(Player, _mode) is { Record: { } record } item)
            {
                _continue.Content = Opening.ContinueRow(item, record, () => _ = Nav.RunAsync(() => Opening.OpenAsync(this, Player, item.Id)));
                _continue.IsVisible = true;
            }
            else
            {
                _continue.IsVisible = false;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ObjectDisposedException)
        {
        }
    }

    private void Show()
    {
        _filters.Clear();
        if (Tiers.Count > 0)
        {
            _filters.Add(Chips(Tiers, _tier, "Tier_", v => _tier = v));
        }

        if (_mode == ArtMode.ColoringBook)
        {
            _filters.Add(Chips(Catalog.ColoringCategories, _category, "Category_", v => _category = v));
        }

        var entries = Services.Content.Library.Catalog.Of(_kind).Where(e => (_tier is null || e.Tier == _tier) && (_category is null || e.Category == _category)).ToList();
        _grid.Show([.. entries.Select(Card)]);
    }

    private ScrollView Chips(IReadOnlyList<string> values, string? selected, string prefix, Action<string?> choose) => Build.Line(6,
        values.Prepend(null).Select(v => Build.Chip(v is null ? Strings.All : Text.Find(prefix + v, v), $"filter-{v ?? prefix.TrimEnd('_') + "-all"}", v == selected, () =>
        {
            choose(v);
            Show();
        })));

    private ArtCard Card(CatalogEntry entry)
    {
        var name = Services.Content.Name(entry);
        var card = new ArtCard { Source = Services.Content.Picture(entry.File("thumbnail")), Title = name, Spoken = entry.Description is { } d ? $"{name}. {d}" : name, Key = $"{_kind}-{entry.Id}" };
        card.Clicked += async (_, _) => await Nav.RunAsync(() => OpenAsync(entry.Id));
        return card;
    }

    private async Task OpenAsync(string id)
    {
        ArtworkSession session;
        try
        {
            session = await Studio.CreateAsync(_mode, id, Player.State.LittleHands);
        }
        catch (Exception ex) when (ex is ContentException or IOException or InvalidDataException)
        {
            await TellAsync(Strings.CannotOpen, Strings.ContentMessage);
            return;
        }

        if (!Player.IsOpen)
        {
            session.Dispose();
            return;
        }

        await Navigation.PushAsync(new EditorPage(Player, session), Player);
    }
}
