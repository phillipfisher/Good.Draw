using Foundation;
using Good.Draw.App.Services;
using ObjCRuntime;
using UIKit;

namespace Good.Draw.App;

[Register("AppDelegate")]
public class AppDelegate : MauiUIApplicationDelegate
{
    private UIKeyCommand[]? _commands;

    /// <summary>Hardware keyboard shortcuts; text fields handle theirs before this end of the responder chain.</summary>
    public override UIKeyCommand[] KeyCommands => _commands ??=
    [
        UIKeyCommand.Create(new NSString("z"), UIKeyModifierFlags.Command, new Selector("goodDrawUndo:")),
        UIKeyCommand.Create(new NSString("z"), UIKeyModifierFlags.Command | UIKeyModifierFlags.Shift, new Selector("goodDrawRedo:")),
        UIKeyCommand.Create(UIKeyCommand.Escape, 0, new Selector("goodDrawEscape:")),
    ];

    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

    // Selectors are found on the instance, so these cannot be static.
#pragma warning disable CA1822
    [Export("goodDrawUndo:")]
    public void Undo(UIKeyCommand command) => Shortcuts.Press(AppKey.Z, true, false);

    [Export("goodDrawRedo:")]
    public void Redo(UIKeyCommand command) => Shortcuts.Press(AppKey.Z, true, true);

    [Export("goodDrawEscape:")]
    public void Escape(UIKeyCommand command) => Shortcuts.Press(AppKey.Escape, false, false);
}
