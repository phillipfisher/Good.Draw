using Good.Family.Client;

namespace Good.Draw.App.Services;

/// <summary>Interface colors from docs/UX.md. The artwork never depends on them.</summary>
public static class Theme
{
    // MAUI keeps only a weak reference to the handler.
    private static EventHandler<AppThemeChangedEventArgs>? _follow;

    public static FamilyTheme Family { get; } = new(
        new FamilyPalette(C("#FAF7F0"), C("#FFFFFF"), C("#222638"), C("#545B6D"), C("#365CC4"), C("#FFFFFF"), C("#CFD2DA"), C("#A12C36")),
        new FamilyPalette(C("#191C2E"), C("#272C42"), C("#F7F5EF"), C("#C4CBDA"), C("#A6B8FF"), C("#172146"), C("#646D86"), C("#FFB5B6")));

    /// <summary>Raised after the colors changed, for views that paint themselves.</summary>
    public static event EventHandler? Changed;

    public static bool IsDark { get; private set; }

    public static Color Surround => IsDark ? C("#111421") : C("#E7E2D9");

    public static void Start(Application app)
    {
        ArgumentNullException.ThrowIfNull(app);
        Publish(app, app.RequestedTheme);
        _follow = (_, e) => Publish(app, e.RequestedTheme);
        app.RequestedThemeChanged += _follow;
    }

    /// <summary>system, light or dark, from the player's settings.</summary>
    public static void Use(string setting)
    {
        if (Application.Current is { } app)
        {
            app.UserAppTheme = setting switch { "light" => AppTheme.Light, "dark" => AppTheme.Dark, _ => AppTheme.Unspecified };
        }
    }

    private static void Publish(Application app, AppTheme theme)
    {
        IsDark = theme == AppTheme.Dark;
        app.Resources["DrawFocus"] = C(IsDark ? "#B7C8FF" : "#254BAE");
        app.Resources["DrawSuccess"] = C(IsDark ? "#9DDDB2" : "#246748");
        app.Resources["DrawSelected"] = C(IsDark ? "#3A4468" : "#E1E8FB");
        app.Resources["DrawSurround"] = Surround;
        Changed?.Invoke(app, EventArgs.Empty);
    }

    private static Color C(string hex) => Color.FromArgb(hex);
}
