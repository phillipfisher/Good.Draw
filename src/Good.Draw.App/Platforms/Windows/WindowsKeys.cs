using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using Windows.UI.Core;

namespace Good.Draw.App.Services;

/// <summary>Passes shortcuts to the open page unless a text field has the keyboard.</summary>
internal static class WindowsKeys
{
    public static void Attach(Microsoft.UI.Xaml.Window window)
    {
        window.Content.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler((sender, e) =>
        {
            if (e.OriginalSource is Microsoft.UI.Xaml.Controls.TextBox)
            {
                return;
            }

            var key = e.Key switch
            {
                VirtualKey.Z => AppKey.Z,
                VirtualKey.Y => AppKey.Y,
                VirtualKey.S => AppKey.S,
                VirtualKey.Escape => AppKey.Escape,
                _ => AppKey.None,
            };
            if (key != AppKey.None && Shortcuts.Press(key, Down(VirtualKey.Control), Down(VirtualKey.Shift)))
            {
                e.Handled = true;
            }
        }), true);
    }

    public static bool Down(VirtualKey key) => InputKeyboardSource.GetKeyStateForCurrentThread(key).HasFlag(CoreVirtualKeyStates.Down);
}
