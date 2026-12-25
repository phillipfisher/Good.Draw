namespace Good.Draw.App.Services;

public enum AppKey
{
    None,
    Z,
    Y,
    S,
    Escape,
}

/// <summary>Hardware keyboard shortcuts for the page that is on screen.</summary>
public static class Shortcuts
{
    /// <summary>Set by the visible page. Returns true when it used the key.</summary>
    public static Func<AppKey, bool, bool, bool>? Handler { get; set; }

    public static bool Press(AppKey key, bool control, bool shift) => Handler?.Invoke(key, control, shift) == true;

    /// <summary>True while Space is held, where the platform can tell.</summary>
    public static bool IsSpaceDown =>
#if WINDOWS
        WindowsKeys.Down(Windows.System.VirtualKey.Space);
#else
        false;
#endif
}
