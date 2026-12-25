using Good.Frame;
using SkiaSharp.Views.Maui.Controls.Hosting;
#if WINDOWS
using Microsoft.Maui.LifecycleEvents;
#endif

namespace Good.Draw.App;

public static class MauiProgram
{
    public const string GameId = "good-draw";

    public static MauiApp CreateMauiApp()
    {
#if WINDOWS && DEBUG
        // Development only: a throwaway family store, so that tests never touch the signed-in person's real one.
        if (Environment.GetEnvironmentVariable("GOODFAMILY_TEST_STORE") is { Length: > 0 } store)
        {
            Good.Family.Client.FamilyClientServices.UseTestStore(store);
        }
#endif
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>().UseSkiaSharp().UseGoodFrame<DrawGame>(GameId, Theme.Family);
#if WINDOWS
        builder.ConfigureLifecycleEvents(events => events.AddWindows(windows => windows.OnWindowCreated(WindowsWindowing.Configure)));
#endif
        return builder.Build();
    }
}
