namespace Good.Draw.App.Services;

public static class PlatformMotion
{
    public static bool IsReduceMotionEnabled() => UIKit.UIAccessibility.IsReduceMotionEnabled;
}
