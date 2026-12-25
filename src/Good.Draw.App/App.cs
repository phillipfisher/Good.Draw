using Good.Frame;

namespace Good.Draw.App;

public sealed class App : Application
{
    private readonly GoodFrameShell _shell;

    public App(GoodFrameShell shell)
    {
        _shell = shell;
        Resources.MergedDictionaries.Add(new Styles());
        Theme.Start(this);
        PngExport.CleanUp();
    }

    protected override Window CreateWindow(IActivationState? activationState) => _shell.CreateWindow("Good Draw");
}
