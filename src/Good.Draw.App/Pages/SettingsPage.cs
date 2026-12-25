using Good.Family.Client;
using Good.Frame.Frames;

namespace Good.Draw.App.Pages;

public sealed class SettingsPage : PlayerPage
{
    private readonly ContentView _appearance = new();
    private readonly Label _storage = Build.Label(" ", "Note");

    public SettingsPage(PlayerSession player)
        : base(player)
    {
        ShowAppearance();
        var content = new VerticalStackLayout
        {
            Padding = new Thickness(16, 4, 16, 32),
            Spacing = 12,
            MaximumWidthRequest = 640,
            Children =
            {
                Build.Label(Strings.Drawing, "Section"),
                Toggle(Strings.LittleHands, Strings.LittleHandsNote, "little-hands", player.State.LittleHands, v => Change(s => s with { LittleHands = v })),
                Toggle(Strings.ToolsLeft, Strings.ToolsLeftNote, "tools-left", player.State.ToolbarLeft, v => Change(s => s with { ToolbarLeft = v })),
                Build.Label(Strings.Appearance, "Section"),
                _appearance,
                Toggle(Strings.ReduceMotion, Strings.ReduceMotionNote, "reduce-motion", player.State.ReduceMotion, v => Change(s => s with { ReduceMotion = v })),
                Build.Label(Strings.YourThings, "Section"),
                Build.Row(Icons.Palette, Strings.AvatarFrames, "frames", () => _ = Nav.RunAsync(ShowFramesAsync)),
                Build.Row(Icons.Trash, Strings.Trash, "trash", () => _ = Nav.RunAsync(() => Navigation.PushAsync(new GalleryPage(Player, trash: true), Player))),
                _storage,
                Build.Label(Strings.Help, "Section"),
                Build.Label(Strings.HelpText, "Body"),
                Build.Label(Strings.About, "Section"),
                Build.Label(Text.Format(Strings.AboutFormat, AppInfo.Current.VersionString), "Body"),
                Build.Label(Strings.GoodFamilyNote, "Note"),
                Build.Button(Strings.OpenGoodFamily, "good-family", () => _ = OpenFamilyAsync()),
                Build.Button(Strings.SourceCode, "source", () => _ = OpenSourceAsync()),
            },
        };
        var body = new Grid { RowDefinitions = [new(GridLength.Auto), new(GridLength.Star)] };
        body.Add(Header(Strings.Settings));
        body.Add(new ScrollView { Content = content }, 0, 1);
        SetBody(body);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            var (art, trash) = await Player.Store.UsageAsync();
            _storage.Text = Text.Format(Strings.StorageFormat, Megabytes(art), Megabytes(trash));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ObjectDisposedException)
        {
            _storage.IsVisible = false;
        }

        static string Megabytes(long bytes) => (bytes / 1048576.0).ToString("0.0", System.Globalization.CultureInfo.CurrentCulture);
    }

    private void Change(Func<PlayerState, PlayerState> change)
    {
        if (Player.IsOpen)
        {
            _ = Player.ChangeAsync(change);
        }
    }

    private void ShowAppearance() => _appearance.Content = Build.Line(6,
        new[] { ("system", Strings.System), ("light", Strings.Light), ("dark", Strings.Dark) }.Select(o => Build.Chip(o.Item2, "theme-" + o.Item1, Player.State.Theme == o.Item1, () =>
        {
            Change(s => s with { Theme = o.Item1 });
            Theme.Use(o.Item1);
            ShowAppearance();
        })));

    private static Grid Toggle(string title, string note, string key, bool value, Action<bool> changed)
    {
        var control = new Switch { IsToggled = value, AutomationId = key, VerticalOptions = LayoutOptions.Center, MinimumHeightRequest = 48 };
        SemanticProperties.SetDescription(control, title);
        SemanticProperties.SetHint(control, note);
        control.Toggled += (_, e) => changed(e.Value);
        var row = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)], ColumnSpacing = 12, MinimumHeightRequest = 56 };
        var text = Build.Column(Build.Label(title, "Body"), Build.Label(note, "Note"));
        text.Spacing = 2;
        text.VerticalOptions = LayoutOptions.Center;
        row.Add(text);
        row.Add(control, 1);
        return row;
    }

    private Task ShowFramesAsync() => Navigation.PushModalAsync(new FrameGalleryPage(Frames.All, Frames.StateOf(Player.State), Family, id => Player.IsOpen ? Player.ChangeAsync(s => s with { EquippedFrame = id }) : Task.CompletedTask));

    private async Task OpenFamilyAsync()
    {
        if (!await IPlatformApplication.Current!.Services.GetRequiredService<IFamilyAppLauncher>().OpenAsync())
        {
            await TellAsync(Strings.OpenGoodFamily, Strings.GoodFamilyMissing);
        }
    }

    private async Task OpenSourceAsync()
    {
        try
        {
            await Launcher.Default.OpenAsync(new Uri("https://github.com/phillipfisher/Good.Draw"));
        }
        catch (Exception ex) when (ex is NotSupportedException or InvalidOperationException or FeatureNotSupportedException)
        {
            await TellAsync(Strings.SourceCode, "github.com/phillipfisher/Good.Draw");
        }
    }
}
