using SkiaSharp;
using SkiaSharp.Views.Maui.Controls;

namespace Good.Draw.App.Pages;

public sealed partial class EditorPage
{
    private readonly Label _status = Build.Label(string.Empty, "Note");
    private readonly IconButton _undo = new() { Icon = Icons.Undo, Hint = Strings.Undo, Key = "undo" };
    private readonly IconButton _redo = new() { Icon = Icons.Redo, Hint = Strings.Redo, Key = "redo" };
    private readonly Label _bannerText = Build.Label(string.Empty, "Body");
    private readonly Button _bannerRetry;
    private readonly Border _banner = new() { StrokeThickness = 1, Padding = new Thickness(12, 6), Margin = new Thickness(8, 0), IsVisible = false };
    private readonly ContentView _doneBar = new() { IsVisible = false, Padding = new Thickness(8, 0) };
    private readonly ContentView _lessonTop = new();
    private readonly ContentView _rail = new();
    private readonly ContentView _bottom = new();
    private ContentView _optionsHost = new();
    private readonly Grid _middle = new() { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)] };
    private readonly Dictionary<ToolKind, IconButton> _toolButtons = [];
    private readonly Dictionary<ToolSize, IconButton> _sizeButtons = [];
    private readonly List<SwatchButton> _swatches = [];
    private readonly Dictionary<ToolKind, ToolSize> _sizes = [];
    private IconButton? _allColors;
    private ScrollView? _swatchLine;
    private readonly List<StickerButton> _stickerButtons = [];
    private View? _palette;
    private ContentView _picker = new();
    private ScrollView? _stickerLine;
    private SKCanvasView? _reference;
    private Label? _stepLabel;
    private Label? _prompt;
    private bool? _wide;
    private double _railHeight;
    private bool _showExample;

    private ToolKind _tool;
    private Rgb _color;
    private CatalogEntry? _sticker;
    private SKImage? _stickerImage;
    private bool _tint;
    private int _turn;
    private string _stickerCategory = Catalog.StickerCategories[0];

    private bool Little => Player.State.LittleHands;

    private double Touch => Little ? 60 : 48;

    private ToolSize Size => _sizes.TryGetValue(_tool, out var size) ? size : Tools.DefaultSize(_tool, Little);

    private void LoadChoices()
    {
        _color = Rgb.TryParse(Player.State.Color, out var color) ? color : Palette.Default;
        _tool = Player.State.LastTools.TryGetValue(_mode.Id(), out var name) && Enum.TryParse<ToolKind>(name, out var last) && Tools.For(_mode).Contains(last) && last != ToolKind.Eraser
            ? last
            : Tools.DefaultFor(_mode);
        _ = ChooseStickerAsync(Services.Content.Library.Catalog.Of("sticker").First(), tint: false);
    }

    private void BuildPage()
    {
        _undo.Clicked += (_, _) => Undo();
        _redo.Clicked += (_, _) => Redo();
        var done = new IconButton { Icon = Icons.Done, Text = Strings.Done, Key = "done", IsPrimary = true, MinimumWidthRequest = 64 };
        done.Clicked += async (_, _) => await DoneAsync();
        var header = Header(_art.Record.Title, _undo, _redo, done);
        // The status shares the title's cell, so that the paper never moves when it appears.
        var title = (Label)header.Children[1];
        title.FontSize = 18;
        title.MaxLines = 1;
        header.Remove(title);
        var heading = new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Children = { title, _status } };
        _status.FontSize = 12;
        _status.MaxLines = 1;
        _status.AutomationId = "status";
        header.Add(heading, 1);

        _banner.SetDynamicResource(BackgroundColorProperty, "FamilySurface");
        _banner.SetDynamicResource(Border.StrokeProperty, "FamilyDanger");
        var banner = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto)], ColumnSpacing = 6 };
        banner.Add(_bannerText);
        banner.Add(_bannerRetry, 1);
        var hide = new IconButton { Icon = Icons.Close, Hint = Strings.Close, Key = "banner-close" };
        hide.Clicked += (_, _) => _banner.IsVisible = false;
        banner.Add(hide, 2);
        _banner.Content = banner;
        var choices = new[]
        {
            Build.Button(Strings.ViewInGallery, "view-gallery", () => _ = ViewGalleryAsync()),
            Build.Button(Strings.NewDrawing, "new-drawing", () => _ = NewDrawingAsync()),
            Build.Button(Strings.KeepDrawing, "keep-drawing", () => _doneBar.IsVisible = false),
        };
        foreach (var choice in choices)
        {
            choice.FontSize = 14;
            choice.Padding = new Thickness(12, 8);
        }

        _doneBar.Content = Build.Line(6, choices);

        SemanticProperties.SetDescription(_surface, Text.Format(Strings.PaperFormat, _art.Record.Title));
        SemanticProperties.SetHint(_surface, Strings.PaperHint);
        _middle.Add(_surface, 1);
        var body = new Grid { RowDefinitions = [new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)], RowSpacing = 4 };
        body.Add(header);
        body.Add(_banner, 0, 1);
        body.Add(_doneBar, 0, 2);
        body.Add(_lessonTop, 0, 3);
        body.Add(_middle, 0, 4);
        body.Add(_bottom, 0, 5);
        SetBody(body);
        body.SizeChanged += (_, _) => Arrange(body.Width, body.Height);
        Sheet.Closed += (_, _) =>
        {
            _highlight = 0;
            _surface.InvalidateSurface();
        };
        ShowHistory();
        ShowStatus(null);
        if (_notice is not null)
        {
            ShowBanner(_notice, retry: false);
        }
    }

    /// <summary>Tools go beside the paper when there is room, or when the screen is low; otherwise below it.</summary>
    private void Arrange(double width, double height)
    {
        if (width <= 0 || height <= 0)
        {
            return;
        }

        var wide = width >= 760 || width > height * 1.15;
        if (wide == _wide && (!wide || Math.Abs(height - _railHeight) < 1))
        {
            return;
        }

        _railHeight = height;
        if (wide != _wide)
        {
            _wide = wide;
            // Not during this layout pass: rows added now would keep their old height.
            Dispatcher.Dispatch(BuildTools);
        }
    }

    private void BuildTools()
    {
        if (_wide is not { } wide || _released)
        {
            return;
        }

        _toolButtons.Clear();
        _sizeButtons.Clear();
        _swatches.Clear();
        _swatchLine = _stickerLine = null;
        _stickerButtons.Clear();
        _picker = new ContentView { IsVisible = false };
        _rail.Content = _bottom.Content = _lessonTop.Content = null;
        // A view that still belongs to the previous toolbar cannot be added to the next one.
        _optionsHost = new ContentView();
        foreach (var tool in Little ? Tools.LittleHandsFor(_mode) : Tools.For(_mode))
        {
            _toolButtons[tool] = ToolButton(tool);
        }

        foreach (var size in Enum.GetValues<ToolSize>())
        {
            var button = new IconButton { Icon = Icons.Dot(size switch { ToolSize.Small => 3, ToolSize.Medium => 6, _ => 10 }), IsSolid = true, Hint = Text.Name(size), Key = "size-" + size.ToString().ToLowerInvariant(), MinimumWidthRequest = Touch, MinimumHeightRequest = Touch };
            button.Clicked += (_, _) =>
            {
                _sizes[_tool] = size;
                ShowChoices();
            };
            _sizeButtons[size] = button;
        }

        foreach (var swatch in Little ? Palette.LittleHands : Palette.Colors)
        {
            _swatches.Add(new SwatchButton(swatch.Color, Text.Name(swatch), "color-" + swatch.Key[6..].ToLowerInvariant(), Touch, () => ChooseColor(swatch.Color)));
        }

        var more = new IconButton { Icon = Icons.More, Text = Strings.More, Key = "more", MinimumWidthRequest = Little ? 72 : 60, MinimumHeightRequest = Touch + 8 };
        more.Clicked += (_, _) => ShowMore();
        var colors = _allColors = new IconButton { Icon = Icons.Palette, Text = Strings.AllColors, Key = "all-colors", MinimumWidthRequest = 60, MinimumHeightRequest = Touch };
        colors.Clicked += (_, _) => ShowColors();
        var lesson = BuildLesson(wide);
        if (wide)
        {
            var stack = new VerticalStackLayout { Spacing = 10, Padding = new Thickness(8, 4, 8, 12) };
            if (lesson is not null)
            {
                stack.Add(lesson);
            }

            stack.Add(Build.IconTiles(3, [.. _toolButtons.Values, more]));
            stack.Add(Build.Tiles(3, 4, _sizeButtons.Values));
            stack.Add(_optionsHost);
            _palette = new VerticalStackLayout { Spacing = 10, Children = { Build.Tiles(4, 2, _swatches), colors } };
            stack.Add(_palette);
            stack.Add(_picker);
            _rail.Content = new ScrollView { Content = stack, WidthRequest = Little ? 268 : 236 };
            _middle.Remove(_rail);
            _middle.Add(_rail, Player.State.ToolbarLeft ? 0 : 2);
        }
        else
        {
            _middle.Remove(_rail);
            _lessonTop.Content = lesson;
            // Always room for a button with a label, so that the paper keeps its place when options appear.
            var sizes = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)], ColumnSpacing = 8, MinimumHeightRequest = Math.Max(Touch, 56) };
            sizes.Add(new HorizontalStackLayout { Children = { _sizeButtons[ToolSize.Small], _sizeButtons[ToolSize.Medium], _sizeButtons[ToolSize.Large] } });
            sizes.Add(_optionsHost, 1);
            _swatchLine = Build.Line(0, _swatches);
            _palette = WithEnd(_swatchLine, colors);
            _bottom.Content = new VerticalStackLayout
            {
                Padding = new Thickness(8, 2, 8, 6),
                Spacing = 4,
                Children = { WithEnd(Build.Line(4, _toolButtons.Values), more), _palette, _picker, sizes },
            };
        }

        ShowChoices();
    }

    private static Grid WithEnd(View line, View end)
    {
        var grid = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)], ColumnSpacing = 4 };
        grid.Add(line);
        grid.Add(end, 1);
        return grid;
    }

    private IconButton ToolButton(ToolKind tool)
    {
        var button = new IconButton { Icon = Icons.For(tool), Text = Text.Name(tool), Key = "tool-" + tool.ToString().ToLowerInvariant(), MinimumWidthRequest = Little ? 72 : 54, MinimumHeightRequest = Touch + 8 };
        button.Clicked += (_, _) => ChooseTool(tool);
        return button;
    }

    private void ChooseTool(ToolKind tool)
    {
        if (_art.Canvas.InGesture)
        {
            return;
        }

        var again = _tool == tool && !_gestures.HandTool;
        _gestures.HandTool = false;
        _tool = tool;
        ShowChoices();
        if (tool == ToolKind.Sticker && again)
        {
            ShowStickers();
        }

        if (tool != ToolKind.Eraser)
        {
            _ = Player.ChangeAsync(s => s.LastTools.GetValueOrDefault(_mode.Id()) == tool.ToString() ? s : s with { LastTools = new Dictionary<string, string>(s.LastTools) { [_mode.Id()] = tool.ToString() } });
        }
    }

    private void ChooseColor(Rgb color)
    {
        if (_art.Canvas.InGesture)
        {
            return;
        }

        _color = color;
        // A color is for coloring: the eraser would silently ignore it.
        if (_tool is ToolKind.Eraser or ToolKind.Rainbow)
        {
            _tool = Tools.DefaultFor(_mode) is var first && first != ToolKind.Sticker ? first : ToolKind.Brush;
        }

        ShowChoices();
        _ = Player.ChangeAsync(s => s.Color == color.ToString() ? s : s with { Color = color.ToString() });
    }

    private void RememberColor()
    {
        var recent = Palette.AddRecent([.. Player.State.RecentColors.Select(Rgb.Parse)], _color).Select(c => c.ToString()).ToList();
        if (!recent.SequenceEqual(Player.State.RecentColors))
        {
            _ = Player.ChangeAsync(s => s with { RecentColors = recent });
        }
    }

    /// <summary>Updates the selected states in place, which keeps keyboard focus and scroll positions.</summary>
    private void ShowChoices()
    {
        foreach (var (tool, button) in _toolButtons)
        {
            button.IsSelected = tool == _tool && !_gestures.HandTool;
        }

        foreach (var (size, button) in _sizeButtons)
        {
            button.IsSelected = size == Size;
            button.IsEnabled = _tool != ToolKind.Fill;
        }

        var used = _tool.UsesColor() && (_tool != ToolKind.Sticker || _tint);
        foreach (var swatch in _swatches)
        {
            swatch.Show(used && swatch.Color == _color);
            swatch.Opacity = used ? 1 : 0.45;
        }

        ShowPicker();

        // A color from the sheet may be outside the row, or not be in it at all.
        var shown = _swatches.Find(b => b.Color == _color);
        if (_allColors is not null)
        {
            _allColors.IsSelected = used && shown is null;
        }

        if (used)
        {
            Reveal(_swatchLine, shown);
        }

        ShowOptions();
    }

    private static void Reveal(ScrollView? line, View? shown)
    {
        if (shown is not null && line is { Width: > 0 } && (shown.X < line.ScrollX || shown.X + shown.Width > line.ScrollX + line.Width))
        {
            _ = line.ScrollToAsync(shown, ScrollToPosition.Center, false);
        }
    }

    /// <summary>With the sticker tool, the stickers take the place of the colors. Both have the same height below the paper, so it does not move.</summary>
    private void ShowPicker()
    {
        var stickers = _tool == ToolKind.Sticker;
        if (stickers && _picker.Content is null)
        {
            BuildPicker();
        }

        _picker.IsVisible = stickers;
        _palette?.IsVisible = !stickers;
        foreach (var button in _stickerButtons)
        {
            button.Show(button.Id == _sticker?.Id);
        }

        Reveal(_stickerLine, _stickerButtons.Find(b => b.Id == _sticker?.Id));
    }

    private void BuildPicker()
    {
        foreach (var entry in Services.Content.Library.Catalog.Of("sticker").OrderBy(e => Catalog.StickerCategories.ToList().IndexOf(e.Category!)))
        {
            _stickerButtons.Add(new StickerButton(entry.Id, Services.Content.Name(entry), Services.Content.SmallSticker(entry), Touch, () =>
            {
                if (!_art.Canvas.InGesture)
                {
                    _ = ChooseStickerAsync(entry, _tint && entry.Files.ContainsKey("mask"));
                }
            }));
        }

        var all = new IconButton { Icon = Icons.Sticker, Text = Strings.Choose, Key = "choose-sticker", MinimumWidthRequest = 60, MinimumHeightRequest = Touch };
        all.Clicked += (_, _) => ShowStickers();
        if (_wide == true)
        {
            _picker.Content = new VerticalStackLayout { Spacing = 10, Children = { all, Build.Tiles(4, 4, _stickerButtons) } };
            return;
        }

        var line = _stickerLine = Build.Line(4, _stickerButtons);
        // The chosen sticker can be far along the row, whose positions are known only after it is laid out.
        line.SizeChanged += (_, _) => Dispatcher.Dispatch(() =>
        {
            // Turning or unfolding the device can replace the row before this runs.
            if (line == _stickerLine)
            {
                Reveal(line, _stickerButtons.Find(b => b.Id == _sticker?.Id));
            }
        });
        _picker.Content = WithEnd(line, all);
    }

    /// <summary>The few extra buttons that belong to this mode and tool.</summary>
    private void ShowOptions()
    {
        var options = new List<View>();
        var state = _art.Record.ModeState;
        if (_gestures.HandTool)
        {
            options.Add(Option(Icons.Hand, Strings.Hand, "option-hand", true, () => ChooseTool(_tool)));
            options.Add(Option(Icons.Fit, Strings.Fit, "option-fit", null, Fit));
        }

        if (_tool == ToolKind.Sticker)
        {
            if (_tint)
            {
                options.Add(Option(Icons.Palette, Strings.AllColors, "sticker-color", null, ShowColors));
            }

            options.Add(Option(Icons.Place, Strings.Place, "place-sticker", null, ShowPlaces));
            if (!Little)
            {
                options.Add(Option(Icons.Turn, Strings.Turn, "turn-sticker", null, () =>
                {
                    _turn = (_turn + 45) % 360;
                    ShowStatus(Text.Format(Strings.TurnedFormat, _turn));
                }));
            }
        }

        if (_mode == ArtMode.ColoringBook)
        {
            options.Add(Option(Icons.Lines, Strings.StayInLines, "stay-in-lines", state.StayInLines == true, () => ChangeOption(s => s with { StayInLines = s.StayInLines != true })));
            options.Add(Option(Icons.Shapes, Strings.ColorShape, "color-shape", null, ShowRegions));
        }

        if (_mode == ArtMode.MirrorMagic)
        {
            options.Add(Option(Icons.Pattern, Strings.Pattern, "pattern", null, ShowPatterns));
            options.Add(Option(Icons.Axes, Strings.Guides, "axes", state.AxesVisible == true, () => ChangeOption(s => s with { AxesVisible = s.AxesVisible != true })));
        }

        if (_mode == ArtMode.LearnToDraw)
        {
            options.Add(Option(Icons.Trace, Strings.Trace, "trace", state.TraceEnabled == true, () => ChangeOption(s => s with { TraceEnabled = s.TraceEnabled != true, GuideVisible = true })));
            options.Add(Option(Icons.Guide, Strings.Guide, "guide", state.GuideVisible == true, () =>
            {
                ChangeOption(s => s with { GuideVisible = s.GuideVisible != true });
                BuildTools();
            }));
        }

        _optionsHost.Content = options.Count == 0 ? null : _wide == true ? Build.IconTiles(3, options) : Build.Line(4, options);

        IconButton Option(string icon, string text, string key, bool? on, Action run)
        {
            var button = new IconButton { Icon = icon, Text = text, Key = key, IsToggle = on is not null, IsSelected = on == true, MinimumWidthRequest = Touch + 12, MinimumHeightRequest = Touch };
            button.Clicked += (_, _) => run();
            return button;
        }
    }

    private void ChangeOption(Func<ModeState, ModeState> change)
    {
        if (!_art.Canvas.InGesture && !_blocked)
        {
            ChangeMode(change);
            ShowOptions();
        }
    }

    // ---- Lessons ----

    private View? BuildLesson(bool wide)
    {
        _reference = null;
        if (_art.Lesson is not { } lesson || _art.Record.ModeState.GuideVisible != true)
        {
            return null;
        }

        _stepLabel = Build.Label(string.Empty, "Section");
        _prompt = Build.Label(string.Empty, "Body");
        _reference = new SKCanvasView { AutomationId = "reference", EnableTouchEvents = false };
        _reference.PaintSurface += OnPaintReference;
        var previous = new IconButton { Icon = Icons.Back, Text = Strings.Previous, Key = "previous-step" };
        var next = new IconButton { Icon = Icons.Next, Text = Strings.Next, Key = "next-step" };
        var example = new IconButton { Icon = Icons.Guide, Text = Strings.Example, Key = "example", IsToggle = true, IsSelected = _showExample };
        previous.Clicked += (_, _) => Go(-1);
        next.Clicked += (_, _) => Go(1);
        example.Clicked += (_, _) =>
        {
            _showExample = example.IsSelected = !_showExample;
            _reference.InvalidateSurface();
        };
        var buttons = Build.Line(4, previous, next, example);
        Go(0);
        if (wide)
        {
            _reference.WidthRequest = _reference.HeightRequest = _railHeight < 560 ? 130 : 200;
            _reference.HorizontalOptions = LayoutOptions.Center;
            return new VerticalStackLayout { Spacing = 6, Children = { _reference, _stepLabel, _prompt, buttons } };
        }

        _reference.WidthRequest = _reference.HeightRequest = 112;
        _reference.VerticalOptions = LayoutOptions.Start;
        var strip = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)], ColumnSpacing = 12, Padding = new Thickness(12, 0) };
        strip.Add(_reference);
        strip.Add(new VerticalStackLayout { Spacing = 2, Children = { _stepLabel, _prompt, buttons } }, 1);
        return strip;

        void Go(int by)
        {
            var step = Math.Clamp((_art.Record.ModeState.Step ?? 0) + by, 0, lesson.Steps.Count - 1);
            if (by != 0)
            {
                ChangeMode(s => s with { Step = step });
            }

            _stepLabel!.Text = Text.Format(Strings.StepFormat, step + 1, lesson.Steps.Count);
            _prompt!.Text = Text.Find(lesson.Steps[step].PromptKey, lesson.Steps[step].Prompt);
            previous.IsEnabled = step > 0;
            next.IsEnabled = step < lesson.Steps.Count - 1;
            SemanticProperties.SetDescription(_reference!, $"{_stepLabel.Text}. {_prompt.Text}");
            if (by != 0)
            {
                SemanticScreenReader.Default.Announce($"{_stepLabel.Text}. {_prompt.Text}");
            }
        }
    }

    // ---- Stickers ----

    private async Task ChooseStickerAsync(CatalogEntry entry, bool tint)
    {
        try
        {
            var image = await Services.Content.StickerAsync(entry, tint);
            if (!_released)
            {
                (_sticker, _stickerImage, _tint, _turn) = (entry, image, tint, 0);
                ShowChoices();
            }
        }
        catch (Exception ex) when (ex is ContentException or IOException or InvalidDataException)
        {
            ShowBanner(Strings.ContentMessage, retry: false);
        }
    }

    private StickerStyle? CurrentSticker(IReadOnlyList<Affine> transforms, bool clip) => _stickerImage is { } image
        ? new StickerStyle(image, Tools.Width(ToolKind.Sticker, Size), _turn, _tint ? _color : null, transforms, clip)
        : null;

    private void ShowStickers() => ShowStickers(_tint);

    private void ShowStickers(bool oneColor)
    {
        var chips = Build.Line(6, Catalog.StickerCategories.Select(c => Build.Chip(Text.Find("Category_" + c, c), "stickers-" + c, c == _stickerCategory, () =>
        {
            _stickerCategory = c;
            ShowStickers(oneColor);
        })));
        var tint = new IconButton { Icon = Icons.Fill, Text = Strings.OneColor, Key = "one-color", IsRow = true, IsToggle = true, IsSelected = oneColor };
        var cards = new List<(CatalogEntry Entry, ArtCard Card)>();
        foreach (var entry in Services.Content.Library.Catalog.Of("sticker").Where(e => e.Category == _stickerCategory))
        {
            var name = Services.Content.Name(entry);
            var card = new ArtCard { Source = Services.Content.Picture(entry.File("color")), Title = name, Spoken = entry.Id == _sticker?.Id ? $"{name}, {Strings.Selected}" : name, Key = "sticker-" + entry.Id, HeightRequest = 120 };
            card.Clicked += async (_, _) =>
            {
                Sheet.Close();
                await ChooseStickerAsync(entry, tint.IsSelected && entry.Files.ContainsKey("mask"));
            };
            cards.Add((entry, card));
        }

        tint.Clicked += (_, _) =>
        {
            tint.IsSelected = oneColor = !oneColor;
            ShowMasks();
        };
        ShowMasks();
        ShowSheet(Strings.ChooseSticker, Build.Column(chips, tint, Build.Tiles(Width >= 560 ? 4 : 3, 8, cards.Select(c => c.Card))));

        // Not every sticker works in a single color.
        void ShowMasks()
        {
            foreach (var (entry, card) in cards)
            {
                card.IsEnabled = !tint.IsSelected || entry.Files.ContainsKey("mask");
                card.Opacity = card.IsEnabled ? 1 : 0.35;
            }
        }
    }

    /// <summary>Places a sticker without touching the paper.</summary>
    private void ShowPlaces()
    {
        string[] names = [Strings.TopLeft, Strings.Top, Strings.TopRight, Strings.Left, Strings.Center, Strings.Right, Strings.BottomLeft, Strings.Bottom, Strings.BottomRight];
        var buttons = names.Select((name, i) => Build.Button(name, "place-" + i, () =>
        {
            if (_blocked || _art.Canvas.InGesture || !IsAlive)
            {
                return;
            }

            var at = new Pt(_art.Canvas.Width * ((i % 3 * 2) + 1) / 6.0, _art.Canvas.Height * ((i / 3 * 2) + 1) / 6.0);
            if (((ICanvasActions)this).Begin(at))
            {
                ((ICanvasActions)this).Commit(at);
                SemanticScreenReader.Default.Announce(Text.Format(Strings.PlacedFormat, _sticker is { } s ? Services.Content.Name(s) : Strings.Sticker, name));
            }
        })).ToList();
        foreach (var button in buttons)
        {
            button.FontSize = 14;
            button.Padding = new Thickness(4, 8);
        }

        ShowSheet(Strings.Place, Build.Column(Build.Label(_sticker is { } s ? Services.Content.Name(s) : string.Empty, "Body"), Build.Tiles(3, 8, buttons)));
    }

    // ---- Coloring and mirrors ----

    /// <summary>Colors a named shape. The shape is outlined on the paper while its button has focus.</summary>
    private void ShowRegions()
    {
        var labels = _art.Record.ModeState.RegionLabels ?? [];
        var column = Build.Column(ColorRow());
        foreach (var group in labels.GroupBy(l => l.Group ?? string.Empty))
        {
            if (group.Key.Length > 0)
            {
                column.Add(Build.Label(Text.Find("Group_" + group.Key, group.Key), "Section"));
            }

            column.Add(Build.Tiles(2, 6, group.Select(region =>
            {
                var button = Build.Button(Text.Find(region.LabelKey, region.FallbackLabel), "region-" + region.Id, () =>
                {
                    Highlight(region.Id);
                    RememberColor();
                    Apply(c => c.FillRegion(region.Id, _color));
                });
                button.Focused += (_, _) => Highlight(region.Id);
                return button;
            })));
        }

        ShowSheet(Strings.ColorShape, column);

        void Highlight(int region)
        {
            _highlight = region;
            _surface.InvalidateSurface();
        }
    }

    private Grid ColorRow()
    {
        var row = Build.Row(Icons.Palette, Text.Format(Strings.ColorFormat, Text.Name(_color)), "region-color", ShowColors);
        var dot = new SwatchButton(_color, Text.Name(_color), "region-swatch", 48, ShowColors);
        var grid = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)], ColumnSpacing = 8 };
        grid.Add(dot);
        grid.Add(row, 1);
        return grid;
    }

    private void ShowPatterns() => ShowSheet(Strings.Pattern, Build.Tiles(Width >= 560 ? 4 : 3, 8, Services.Content.Library.Catalog.Of("symmetry").Select(entry =>
    {
        var name = Services.Content.Name(entry);
        var card = new ArtCard { Source = Services.Content.Picture(entry.File("thumbnail")), Title = name, Spoken = _art.Record.ModeState.Pattern == entry.Id ? $"{name}, {Strings.Selected}" : name, Key = "pattern-" + entry.Id, HeightRequest = 130 };
        card.Clicked += (_, _) =>
        {
            Sheet.Close();
            ChangeOption(s => s with { Pattern = entry.Id });
        };
        return card;
    })));

    // ---- Sheets for everyone ----

    private void ShowColors()
    {
        var size = Math.Max(Touch, 52);
        var column = Build.Column(Build.Tiles(5, 4, Palette.Colors.Select(s => Swatch(s.Color, Text.Name(s), "sheet-" + s.Key[6..].ToLowerInvariant()))));
        var recent = Player.State.RecentColors.Select(Rgb.Parse).ToList();
        if (recent.Count > 0)
        {
            column.Add(Build.Label(Strings.Recent, "Section"));
            column.Add(Build.Line(4, recent.Select((c, i) => Swatch(c, Text.Name(c), "recent-" + i))));
        }

        column.Add(Build.Label(Strings.CustomColor, "Section"));
        var (h, s, l) = _color.ToHsl();
        var preview = new BoxView { HeightRequest = 48, CornerRadius = 14, Color = _color.ToMaui() };
        AutomationProperties.SetIsInAccessibleTree(preview, false);
        Slider hue = Slider(Strings.Hue, "hue", 0, 359, h), saturation = Slider(Strings.Strength, "strength", 0, 1, s), lightness = Slider(Strings.Lightness, "lightness", 0, 1, l);
        hue.ValueChanged += ShowCustom;
        saturation.ValueChanged += ShowCustom;
        lightness.ValueChanged += ShowCustom;
        column.Add(preview);
        column.Add(Build.Button(Strings.UseColor, "use-color", () => Use(Custom()), primary: true));
        ShowSheet(Strings.AllColors, column);

        SwatchButton Swatch(Rgb color, string name, string key)
        {
            var button = new SwatchButton(color, name, key, size, () => Use(color));
            button.Show(color == _color);
            return button;
        }

        Rgb Custom() => Rgb.FromHsl(hue.Value, saturation.Value, lightness.Value);

        void ShowCustom(object? sender, ValueChangedEventArgs e) => preview.Color = Custom().ToMaui();

        void Use(Rgb color)
        {
            Sheet.Close();
            ChooseColor(color);
        }

        Slider Slider(string name, string key, double min, double max, double value)
        {
            var slider = new Slider(min, max, Math.Clamp(value, min, max)) { AutomationId = key, MinimumHeightRequest = 44 };
            SemanticProperties.SetDescription(slider, name);
            column.Add(Build.Label(name, "Note"));
            column.Add(slider);
            return slider;
        }
    }

    private void ShowMore()
    {
        var column = Build.Column();
        if (Little)
        {
            var rest = Tools.For(_mode).Except(_toolButtons.Keys).Select(tool =>
            {
                var button = ToolButton(tool);
                button.IsSelected = tool == _tool;
                button.Clicked += (_, _) => Sheet.Close();
                return button;
            });
            column.Add(Build.IconTiles(4, rest));
        }

        column.Add(Build.Label(Strings.View, "Section"));
        column.Add(Build.IconTiles(4, Small(Icons.ZoomIn, Strings.ZoomIn, "zoom-in", () => Zoom(1.5)), Small(Icons.ZoomOut, Strings.ZoomOut, "zoom-out", () => Zoom(1 / 1.5)), Small(Icons.Fit, Strings.Fit, "fit", Fit), Small(Icons.Hand, Strings.Hand, "hand", () =>
        {
            Sheet.Close();
            _gestures.HandTool = true;
            ShowChoices();
        })));
        if (_mode == ArtMode.FreeDraw)
        {
            AddPaper(column);
        }

        column.Add(Build.Label(Strings.Drawing, "Section"));
        column.Add(Build.Row(Icons.Export, Strings.SavePng, "export", () => _ = ExportAsync()));
        column.Add(Build.Row(Icons.Clear, Strings.Clear, "clear", async () =>
        {
            Sheet.Close();
            if (await ConfirmDeleteAsync(Strings.Clear, _art.Record.Title, Strings.ClearMessage))
            {
                Apply(c => c.Clear());
            }
        }));
        var little = Build.Row(Icons.Hand, Strings.LittleHands, "little-hands", () =>
        {
            Sheet.Close();
            _ = Player.ChangeAsync(s => s with { LittleHands = !s.LittleHands });
            BuildTools();
        });
        little.IsToggle = true;
        little.IsSelected = Little;
        column.Add(little);
        ShowSheet(Strings.More, column);

        static IconButton Small(string icon, string text, string key, Action run)
        {
            var button = new IconButton { Icon = icon, Text = text, Key = key, MinimumHeightRequest = 60 };
            button.Clicked += (_, _) => run();
            return button;
        }

        void Zoom(double factor)
        {
            _viewport.ZoomAt(new Pt(_surface.CanvasSize.Width / 2, _surface.CanvasSize.Height / 2), factor);
            _surface.InvalidateSurface();
        }
    }

    private void Fit()
    {
        _viewport.Fit();
        _surface.InvalidateSurface();
    }

    private void AddPaper(VerticalStackLayout column)
    {
        column.Add(Build.Label(Strings.PaperColor, "Section"));
        column.Add(Build.Line(4, Palette.Papers.Select(p =>
        {
            var swatch = new SwatchButton(p.Color, Text.Name(p), p.Key.ToLowerInvariant().Replace('_', '-'), Touch, () =>
            {
                Apply(c => c.SetPaper(p.Color));
                Sheet.Close();
            });
            swatch.Show(p.Color == _art.Canvas.Paper);
            return swatch;
        })));
        // A drawing never changes its shape. Once something is on the paper, a new one is started instead.
        var fresh = !_art.IsStored && !_art.Canvas.HasPaint;
        column.Add(Build.Label(fresh ? Strings.PaperShape : Strings.NewPaper, "Section"));
        column.Add(Build.Tiles(3, 6, Shape(Strings.Square, "square", CanvasSizes.Square), Shape(Strings.Tall, "tall", CanvasSizes.Tall), Shape(Strings.Wide, "wide", CanvasSizes.Wide)));

        Button Shape(string name, string key, (int Width, int Height) size) => Build.Button(name, "paper-" + key, () =>
        {
            Sheet.Close();
            var paper = _art.Canvas.Paper;
            if (fresh)
            {
                // Only the color was chosen so far, and it moves to the new sheet.
                while (_art.Canvas.Undo())
                {
                }
            }

            _ = ReplaceAsync(() => new EditorPage(Player, Studio.FreeDraw(size.Width, size.Height, paper)));
        });
    }

    // ---- Status ----

    private void ShowHistory()
    {
        _undo.IsEnabled = _art.Canvas.CanUndo;
        _redo.IsEnabled = _art.Canvas.CanRedo;
    }

    private void ShowStatus(string? text) => _status.Text = text ?? (_art.Record.IsFinished ? Strings.Finished : Text.Name(_mode));

    private void ShowBanner(string text, bool retry)
    {
        if (_banner.IsVisible && _bannerText.Text == text)
        {
            return;
        }

        _bannerText.Text = text;
        _bannerRetry.IsVisible = retry;
        _banner.IsVisible = true;
        SemanticScreenReader.Default.Announce(text);
    }
}
