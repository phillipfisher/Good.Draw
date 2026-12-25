namespace Good.Draw.App.Services;

/// <summary>The system's text size, for layouts that need fewer columns when words get long.</summary>
public static class TextScale
{
    public static bool IsLarge => Value > 1.35;

    public static double Value =>
#if ANDROID
        Platform.AppContext.Resources?.Configuration?.FontScale ?? 1;
#elif IOS
        UIKit.UIFontMetrics.DefaultMetrics.GetScaledValue(100) / 100;
#elif WINDOWS
        new Windows.UI.ViewManagement.UISettings().TextScaleFactor;
#else
        1;
#endif
}
