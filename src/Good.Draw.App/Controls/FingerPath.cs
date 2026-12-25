using SkiaSharp.Views.Maui.Controls;
#if IOS
using Foundation;
using UIKit;
#endif

namespace Good.Draw.App.Controls;

/// <summary>
/// Every position a finger passed. While the app is busy, iOS and Android put several positions into one event,
/// and SkiaSharp reports only the newest, which cuts the corners of quick strokes. SkiaSharp still reports
/// presses and releases, so both use its pointer IDs.
/// </summary>
public static class FingerPath
{
    /// <summary>When true, moves come only from here and the ones from SkiaSharp must be ignored.</summary>
    public static bool IsSupported =>
#if IOS || ANDROID
        true;
#else
        false;
#endif

    /// <summary>Positions are in the pixels of the surface.</summary>
    public static void Follow(SKCanvasView surface, Action<long, Pt> moved)
    {
        ArgumentNullException.ThrowIfNull(surface);
#if IOS
        surface.HandlerChanged += (_, _) =>
        {
            if (surface.Handler?.PlatformView is UIView view && view.GestureRecognizers?.OfType<Recognizer>().Any() != true)
            {
                view.AddGestureRecognizer(new Recognizer(moved));
            }
        };
#elif ANDROID
        Android.Views.View? followed = null;
        surface.HandlerChanged += (_, _) =>
        {
            var view = surface.Handler?.PlatformView as Android.Views.View;
            if (view == followed)
            {
                return;
            }

            if (followed is { } old && old.Handle != IntPtr.Zero)
            {
                old.Touch -= OnTouch;
            }

            followed = view;
            view?.Touch += OnTouch;
        };

        void OnTouch(object? sender, Android.Views.View.TouchEventArgs e)
        {
            if (e.Event is not { ActionMasked: Android.Views.MotionEventActions.Move } move)
            {
                return;
            }

            for (var time = 0; time <= move.HistorySize; time++)
            {
                for (var i = 0; i < move.PointerCount; i++)
                {
                    var at = time < move.HistorySize ? new Pt(move.GetHistoricalX(i, time), move.GetHistoricalY(i, time)) : new Pt(move.GetX(i), move.GetY(i));
                    moved(move.GetPointerId(i), at);
                }
            }
        }
#endif
    }

#if IOS
    /// <summary>Only listens. It never recognizes anything, so it does not compete with SkiaSharp's own recognizer.</summary>
    private sealed class Recognizer : UIGestureRecognizer
    {
        private readonly Action<long, Pt> _moved;

        public Recognizer(Action<long, Pt> moved)
        {
            _moved = moved;
            CancelsTouchesInView = false;
        }

        public override void TouchesMoved(NSSet touches, UIEvent evt)
        {
            base.TouchesMoved(touches, evt);
            if (View is not { } view)
            {
                return;
            }

            foreach (var touch in touches.Cast<UITouch>())
            {
                foreach (var step in evt.GetCoalescedTouches(touch) is { Length: > 0 } all ? all : [touch])
                {
                    var at = step.LocationInView(view);
                    Report(touch, at.X * view.ContentScaleFactor, at.Y * view.ContentScaleFactor);
                }
            }
        }

        private void Report(UITouch touch, double x, double y) => _moved(((IntPtr)touch.Handle).ToInt64(), new Pt(x, y));
    }
#endif
}
