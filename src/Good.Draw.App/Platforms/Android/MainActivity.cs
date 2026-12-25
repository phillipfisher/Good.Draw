using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Views;
using Good.Draw.App.Services;

namespace Good.Draw.App;

[Activity(
    Theme = "@style/Maui.SplashTheme",
    MainLauncher = true,
    Exported = true,
    LaunchMode = LaunchMode.SingleTask,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.Navigation)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);
        PngExport.OnActivityResult(requestCode, resultCode, data);
    }

    public override bool DispatchKeyEvent(KeyEvent? e)
    {
        if (e is not null && CurrentFocus is not Android.Widget.EditText)
        {
            var key = e.KeyCode switch
            {
                Keycode.Z => AppKey.Z,
                Keycode.Y => AppKey.Y,
                Keycode.Escape => AppKey.Escape,
                _ => AppKey.None,
            };
            if (key != AppKey.None && e.Action == KeyEventActions.Down && Shortcuts.Press(key, e.IsCtrlPressed, e.IsShiftPressed))
            {
                return true;
            }
        }

        return base.DispatchKeyEvent(e);
    }
}
