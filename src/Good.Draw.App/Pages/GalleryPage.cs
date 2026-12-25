namespace Good.Draw.App.Pages;

/// <summary>One saved drawing in the list.</summary>
public sealed record GalleryTile(GalleryItem Item, string Title, string Spoken, ImageSource? Source, string Icon, string Note)
{
    public string Key => "art-" + Item.Id.ToString("N")[..8];

    /// <summary>Windows uses this as the spoken name of the list item.</summary>
    public override string ToString() => Spoken;
}

/// <summary>All drawings of the player, or the ones in the Trash.</summary>
public sealed class GalleryPage : PlayerPage
{
    private readonly bool _trash;
    private readonly CollectionView _list = new() { SelectionMode = SelectionMode.None };
    private readonly GridItemsLayout _layout = new(2, ItemsLayoutOrientation.Vertical) { HorizontalItemSpacing = 12, VerticalItemSpacing = 12 };
    private readonly ContentView _filters = new() { Padding = new Thickness(12, 0) };
    private readonly VerticalStackLayout _empty = new() { Spacing = 16, Padding = 32, VerticalOptions = LayoutOptions.Center, IsVisible = false };
    private readonly ActivityIndicator _busy = new() { IsRunning = true, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
    private IReadOnlyList<GalleryItem> _items = [];
    private bool? _finished;
    private ArtMode? _mode;

    public GalleryPage(PlayerSession player, bool trash = false)
        : base(player)
    {
        _trash = trash;
        _list.ItemsLayout = _layout;
        _list.ItemTemplate = new DataTemplate(CreateTile);
        _list.Margin = new Thickness(12, 4);
        _list.SizeChanged += (_, _) => _layout.Span = Math.Max(2, (int)(_list.Width / 190));
        IconButton? trashButton = null;
        if (!trash)
        {
            trashButton = new IconButton { Icon = Icons.Trash, Hint = Strings.Trash, Key = "trash" };
            trashButton.Clicked += async (_, _) => await Nav.RunAsync(() => Navigation.PushAsync(new GalleryPage(Player, trash: true), Player));
        }

        var body = new Grid { RowDefinitions = [new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Star)], RowSpacing = 4 };
        body.Add(Header(trash ? Strings.Trash : Strings.MyGallery, trashButton is null ? [] : [trashButton]));
        body.Add(_filters, 0, 1);
        body.Add(_list, 0, 2);
        body.Add(_empty, 0, 2);
        body.Add(_busy, 0, 2);
        SetBody(body);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        try
        {
            _items = await Player.Store.ListAsync(_trash);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ObjectDisposedException)
        {
            _busy.IsVisible = false;
            await TellAsync(Strings.MyGallery, Strings.GalleryMessage);
            return;
        }

        _busy.IsVisible = false;
        if (Player.IsOpen)
        {
            Show();
        }
    }

    private void Show()
    {
        if (!_trash && _items.Count > 0)
        {
            var chips = new List<View>
            {
                Status(Strings.All, "all", null), Status(Strings.InProgress, "in-progress", false), Status(Strings.Finished, "finished", true),
            };
            // The same mode again shows every mode.
            chips.AddRange(ArtModes.All.Where(m => _items.Any(i => i.Record?.ArtMode == m)).Select(m => Build.Chip(Text.Name(m), "filter-" + m.Id(), _mode == m, () =>
            {
                _mode = _mode == m ? null : m;
                Show();
            })));
            _filters.Content = Build.Line(6, chips);
        }
        else
        {
            _filters.Content = null;
        }

        var shown = _items.Where(i => (_finished is null || (i.Record?.IsFinished ?? false) == _finished) && (_mode is null || i.Record?.ArtMode == _mode)).ToList();
        _list.ItemsSource = shown.Select(Tile).ToList();
        _list.IsVisible = shown.Count > 0;
        _empty.IsVisible = shown.Count == 0;
        _empty.Clear();
        if (shown.Count == 0)
        {
            var text = Build.Label(_trash ? Strings.TrashEmpty : _items.Count == 0 ? Strings.GalleryEmpty : Strings.NothingHere, "FamilyBody");
            text.FontSize = 20;
            _empty.Add(text);
            if (!_trash && _items.Count == 0)
            {
                var start = Build.Button(Strings.FreeDraw, "empty-free-draw", () => _ = Nav.RunAsync(() => Nav.StartAsync(Navigation, Player, ArtMode.FreeDraw)), primary: true);
                start.HorizontalOptions = LayoutOptions.Center;
                _empty.Add(start);
            }
        }

        IconButton Status(string text, string key, bool? value) => Build.Chip(text, "filter-" + key, _finished == value, () =>
        {
            _finished = value;
            Show();
        });
    }

    private static GalleryTile Tile(GalleryItem item)
    {
        var record = item.Record;
        var title = record?.Title ?? Strings.UnknownDrawing;
        var note = item.Status switch
        {
            GalleryStatus.Recoverable => Strings.CanBeRecovered,
            GalleryStatus.Newer => Strings.NewerVersion,
            GalleryStatus.Damaged => Strings.Damaged,
            _ => record is { IsFinished: true } ? Strings.Finished : Strings.InProgress,
        };
        var mode = record is null ? null : Text.Name(record.ArtMode);
        return new GalleryTile(item, title, string.Join(", ", new[] { title, mode, note }.Where(t => t is not null)), Opening.Thumbnail(item), record is null ? Icons.Paper : Icons.For(record.ArtMode), note);
    }

    private Grid CreateTile()
    {
        var card = new ArtCard();
        card.SetBinding(ArtCard.SourceProperty, static (GalleryTile t) => t.Source);
        card.SetBinding(ArtCard.TitleProperty, static (GalleryTile t) => t.Title);
        card.SetBinding(ArtCard.SpokenProperty, static (GalleryTile t) => t.Spoken);
        card.SetBinding(ArtCard.KeyProperty, static (GalleryTile t) => t.Key);
        card.Clicked += async (s, _) =>
        {
            if (((View)s!).BindingContext is GalleryTile tile)
            {
                await Nav.RunAsync(() => _trash ? ShowMoreAsync(tile) : Opening.OpenAsync(this, Player, tile.Item.Id));
            }
        };

        var icon = new IconButton { Icon = Icons.Free, IsEnabled = true, InputTransparent = true, HorizontalOptions = LayoutOptions.Start };
        AutomationProperties.SetExcludedWithChildren(icon, true);
        var note = Build.Label(string.Empty, "Note");
        note.LineBreakMode = LineBreakMode.TailTruncation;
        note.SetBinding(Label.TextProperty, static (GalleryTile t) => t.Note);
        AutomationProperties.SetIsInAccessibleTree(note, false);
        var more = new IconButton { Icon = Icons.More, Key = "art-more" };
        more.Clicked += async (s, _) =>
        {
            if (((View)s!).BindingContext is GalleryTile tile)
            {
                await ShowMoreAsync(tile);
            }
        };

        var foot = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)] };
        foot.Add(icon);
        foot.Add(note, 1);
        foot.Add(more, 2);
        var tile = new Grid { RowDefinitions = [new(200), new(GridLength.Auto)] };
        tile.Add(card);
        tile.Add(foot, 0, 1);
        tile.BindingContextChanged += (_, _) =>
        {
            if (tile.BindingContext is GalleryTile t)
            {
                icon.Icon = t.Icon;
                more.Hint = Text.Format(Strings.MoreForFormat, t.Title);
            }
        };
        return tile;
    }

    private Task ShowMoreAsync(GalleryTile tile)
    {
        var id = tile.Item.Id;
        var readable = tile.Item.Status is GalleryStatus.Ready or GalleryStatus.Recoverable;
        var rows = new List<View>();
        if (_trash)
        {
            rows.Add(Row(Icons.Restore, Strings.Restore, "restore", () => ChangeAsync(() => Player.Store.RestoreAsync(id))));
            rows.Add(Row(Icons.Trash, Strings.DeleteForever, "delete-forever", async () =>
            {
                if (await ConfirmAsync(Strings.DeleteForever, Text.Format(Strings.DeleteForeverFormat, tile.Title), Strings.DeleteForever))
                {
                    await ChangeAsync(() => Player.Store.DeleteForeverAsync(id));
                }
            }));
        }
        else
        {
            if (readable)
            {
                rows.Add(Row(Icons.Rename, Strings.Rename, "rename", async () =>
                {
                    var title = Titles.Clean(await DisplayPromptAsync(Strings.Rename, Strings.RenameMessage, Strings.Save, Strings.Cancel, maxLength: Titles.MaxLength, initialValue: tile.Title));
                    if (title is not null && title != tile.Title && Player.IsOpen)
                    {
                        await ChangeAsync(() => Player.Store.RenameAsync(id, title));
                    }
                }));
                rows.Add(Row(Icons.Copy, Strings.Duplicate, "duplicate", () => ChangeAsync(() => Player.Store.DuplicateAsync(id, t => Text.Format(Strings.CopyFormat, t)))));
                rows.Add(Row(Icons.Export, Strings.SavePng, "export", () => ExportAsync(id)));
            }

            rows.Add(Row(Icons.Trash, Strings.MoveToTrash, "move-to-trash", async () =>
            {
                if (await ConfirmAsync(Strings.MoveToTrash, Strings.TrashMessage, Strings.MoveToTrash))
                {
                    await ChangeAsync(() => Player.Store.TrashAsync(id));
                }
            }));
        }

        ShowSheet(tile.Title, Build.Column(rows));
        return Task.CompletedTask;

        IconButton Row(string icon, string text, string key, Func<Task> run) => Build.Row(icon, text, key, async () =>
        {
            Sheet.Close();
            await run();
        });
    }

    private async Task ChangeAsync(Func<Task> change)
    {
        try
        {
            await change();
        }
        catch (ArtworkConflictException)
        {
            await TellAsync(Strings.Restore, Strings.ConflictMessage);
        }
        catch (NewerVersionException)
        {
            await TellAsync(Strings.MyGallery, Strings.NewerMessage);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or ContentException)
        {
            await TellAsync(Strings.MyGallery, Strings.ChangeFailed);
        }
        catch (ObjectDisposedException)
        {
            return;
        }

        if (Player.IsOpen)
        {
            await ReloadAsync();
        }
    }

    private async Task ExportAsync(Guid id)
    {
        ExportResult result;
        try
        {
            var (artwork, _) = await Player.Store.LoadAsync(id);
            using var session = await Task.Run(() => ArtworkSession.Open(artwork));
            using var snapshot = session.Canvas.Snapshot();
            result = await PngExport.SaveAsync(snapshot, Titles.ExportFileName(session.Record.Title, id));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or ContentException or ObjectDisposedException)
        {
            result = ExportResult.Failed;
        }

        if (result != ExportResult.Canceled)
        {
            await TellAsync(Strings.SavePng, result == ExportResult.Done ? Strings.ExportDone : Strings.ExportFailed);
        }
    }
}
