using Good.Draw.App.Pages;

namespace Good.Draw.App.Services;

/// <summary>Page changes, one at a time, so that a double tap never opens two pages.</summary>
public static class Nav
{
    private static bool _busy;

    public static NavigationPage Root(Page menu)
    {
        _busy = false;
        var nav = new NavigationPage(menu);
        nav.SetDynamicResource(VisualElement.BackgroundColorProperty, "FamilyBackground");
#if IOS
        // Going back is the visible button only; a swipe from the edge would interrupt drawing.
        nav.HandlerChanged += (_, _) => DisableSwipeBack(nav);
        nav.Pushed += (_, _) => nav.Dispatcher.Dispatch(() => DisableSwipeBack(nav));
#endif
        return nav;
    }

    public static async Task RunAsync(Func<Task> work)
    {
        ArgumentNullException.ThrowIfNull(work);
        if (_busy)
        {
            return;
        }

        _busy = true;
        try
        {
            await work();
        }
        finally
        {
            _busy = false;
        }
    }

    public static Task PushAsync(this INavigation navigation, Page page, PlayerSession player) => navigation.PushAsync(page, !ReducesMotion(player));

    public static Task PopAsync(this INavigation navigation, PlayerSession player) => navigation.PopAsync(!ReducesMotion(player));

    /// <summary>Opens the start of a mode: the editor for Free Draw, otherwise its picker.</summary>
    public static Task StartAsync(INavigation navigation, PlayerSession player, ArtMode mode) =>
        PushAsync(navigation, mode == ArtMode.FreeDraw ? new EditorPage(player, Studio.FreeDraw()) : new PickerPage(player, mode), player);

    private static bool ReducesMotion(PlayerSession player) => player.State.ReduceMotion || PlatformMotion.IsReduceMotionEnabled();

#if IOS
    private static void DisableSwipeBack(NavigationPage nav)
    {
        var controller = nav.Handler as UIKit.UINavigationController
            ?? (nav.Handler as IPlatformViewHandler)?.ViewController as UIKit.UINavigationController
            ?? (nav.CurrentPage?.Handler as IPlatformViewHandler)?.ViewController?.NavigationController;
        if (controller?.InteractivePopGestureRecognizer is { } edge)
        {
            edge.Enabled = false;
        }

        if (controller is not null && OperatingSystem.IsIOSVersionAtLeast(26) && controller.InteractiveContentPopGestureRecognizer is { } anywhere)
        {
            anywhere.Enabled = false;
        }
    }
#endif
}
