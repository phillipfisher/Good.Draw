using Good.Family.Client;
using Good.Family.Client.Views;
using Good.Frame.Controls;

namespace Good.Draw.App.Pages;

/// <summary>Common parts of every page: safe areas, the back button, the shared time notice, sheets and shortcuts.</summary>
public abstract class PlayerPage : ContentPage
{
    private readonly Grid _root = new() { SafeAreaEdges = SafeAreaEdges.Container };

    protected PlayerPage(PlayerSession player)
    {
        Player = player;
        NavigationPage.SetHasNavigationBar(this, false);
        // Windows would offer its own button, which knows nothing about saving.
        NavigationPage.SetHasBackButton(this, false);
        this.SetDynamicResource(BackgroundColorProperty, "FamilyBackground");
        Content = _root;
    }

    protected PlayerSession Player { get; }

    protected static FamilyClient Family { get; } = IPlatformApplication.Current!.Services.GetRequiredService<FamilyClient>();

    protected Sheet Sheet { get; } = new();

    /// <summary>Everything below the sheet and the notice.</summary>
    protected View Body { get; private set; } = null!;

    protected void SetBody(View body)
    {
        Body = body;
        _root.Children.Clear();
        _root.Add(body);
        _root.Add(Sheet);
        _root.Add(new FamilyNotices());
    }

    protected void ShowSheet(string title, View content) => Sheet.Show(title, content, Body);

    /// <summary>Back button, title and optional buttons on the right.</summary>
    protected Grid Header(string title, params View[] actions)
    {
        var back = new IconButton { Icon = Icons.Back, Hint = Strings.Back, Key = "back" };
        back.Clicked += async (_, _) => await GoBackAsync();
        var label = Build.Label(title, "PageTitle");
        label.LineBreakMode = LineBreakMode.TailTruncation;
        label.MaxLines = 2;
        var header = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)], ColumnSpacing = 4, Padding = new Thickness(8, 4) };
        header.Add(back);
        header.Add(label, 1);
        foreach (var action in actions)
        {
            header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            header.Add(action, header.ColumnDefinitions.Count - 1);
        }

        return header;
    }

    protected virtual Task GoBackAsync() => Nav.RunAsync(() => Navigation.NavigationStack.Count > 1 ? Navigation.PopAsync(Player) : Task.CompletedTask);

    protected virtual bool OnKey(AppKey key, bool control, bool shift)
    {
        if (key == AppKey.Escape && Sheet.IsVisible)
        {
            Sheet.Close();
            return true;
        }

        return false;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Shortcuts.Handler = OnKey;
    }

    protected override bool OnBackButtonPressed()
    {
        if (Sheet.IsVisible)
        {
            Sheet.Close();
            return true;
        }

        if (Navigation.NavigationStack.Count <= 1)
        {
            return base.OnBackButtonPressed();
        }

        _ = GoBackAsync();
        return true;
    }

    protected Task TellAsync(string title, string message) => Player.IsOpen ? DisplayAlertAsync(title, message, Strings.OK) : Task.CompletedTask;

    /// <summary>False when the player said no, or when the session ended while the question was open.</summary>
    protected async Task<bool> ConfirmAsync(string title, string message, string yes) =>
        Player.IsOpen && await DisplayAlertAsync(title, message, yes, Strings.Cancel) && Player.IsOpen;

    /// <summary>
    /// For everything that destroys art. A player with Prevent In-Game Deletes needs the Family PIN each time;
    /// after that, or at once for everybody else, the usual question follows.
    /// </summary>
    protected async Task<bool> ConfirmDeleteAsync(string title, string art, string message) =>
        Player.IsOpen
        && await IPlatformApplication.Current!.Services.GetRequiredService<FamilyDeleteGuard>().AllowAsync(this, Text.Format(Strings.DeleteActionFormat, title, art))
        && await ConfirmAsync(title, message, title);
}
