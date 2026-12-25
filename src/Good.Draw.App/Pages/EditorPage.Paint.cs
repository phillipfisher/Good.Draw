using SkiaSharp;
using SkiaSharp.Views.Maui;
using SkiaSharp.Views.Maui.Controls;

namespace Good.Draw.App.Pages;

public sealed partial class EditorPage
{
    /// <summary>Opaque wherever the picture is not white, so that helper lines stay behind the paint.</summary>
    private static readonly SKColorFilter WherePainted = SKColorFilter.CreateColorMatrix(
    [
        0, 0, 0, 0, 0,
        0, 0, 0, 0, 0,
        0, 0, 0, 0, 0,
        -12, -12, -12, 0, 36,
    ]);

    private int _highlight;

    private void OnPaint(object? sender, SKPaintSurfaceEventArgs e)
    {
        var canvas = e.Surface.Canvas;
        canvas.Clear(Theme.Surround.ToSKColor());
        if (_released)
        {
            return;
        }

        var density = _surface.Width > 0 ? e.Info.Width / _surface.Width : 1;
        _viewport.Margin = 8 * density;
        _viewport.MinimumVisible = 48 * density;
        _viewport.Resize(e.Info.Width, e.Info.Height);
        var art = _art.Canvas;
        var origin = _viewport.ToView(new Pt(0, 0));
        var scale = (float)_viewport.Scale;
        var paper = SKRect.Create(0, 0, art.Width, art.Height);

        canvas.Save();
        canvas.Translate((float)origin.X, (float)origin.Y);
        canvas.Scale(scale);
        using (var edge = new SKPaint { Color = SKColors.Black.WithAlpha(50), Style = SKPaintStyle.Stroke, StrokeWidth = 2 / scale })
        {
            canvas.DrawRect(paper, edge);
        }

        canvas.ClipRect(paper);
        using (var pixels = art.Display.PeekPixels())
        using (var picture = SKImage.FromPixels(pixels))
        {
            // Small views need averaged pixels to stay smooth; while drawing, speed matters more.
            var sampling = scale >= 2 ? new SKSamplingOptions(SKFilterMode.Nearest)
                : scale < 0.6f && !art.InGesture ? new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear)
                : new SKSamplingOptions(SKFilterMode.Linear);
            canvas.DrawImage(picture, paper, sampling);
            if (_art.Lesson is { } lesson && _art.Record.ModeState is { GuideVisible: true, TraceEnabled: true, Step: { } step })
            {
                canvas.SaveLayer();
                GuideRenderer.DrawTrace(canvas, lesson, step);
                using var painted = new SKPaint { ColorFilter = WherePainted, BlendMode = SKBlendMode.DstOut };
                canvas.DrawImage(picture, paper, new SKSamplingOptions(SKFilterMode.Linear), painted);
                canvas.Restore();
            }
        }

        if (_art.Record.ModeState is { AxesVisible: true, Pattern: { } pattern })
        {
            DrawAxes(canvas, pattern, art.Width, scale / (float)density);
        }

        if (_highlight > 0 && art.RegionBounds(_highlight) is { IsEmpty: false } r)
        {
            using var ring = new SKPaint { Color = new SKColor(0x25, 0x4B, 0xAE), Style = SKPaintStyle.Stroke, StrokeWidth = 3 * (float)density / scale, IsAntialias = true };
            canvas.DrawRoundRect(r.Left, r.Top, r.Width, r.Height, 12, 12, ring);
        }

        canvas.Restore();
    }

    /// <summary>Lines between the repeated parts. They exist only on the screen.</summary>
    private static void DrawAxes(SKCanvas canvas, string pattern, int side, float unit)
    {
        var (spokes, offset) = pattern switch
        {
            "mirror" => (2, 90f),
            "up-down" => (2, 0f),
            "flower-6" => (6, 90f),
            "star-8" or "kaleidoscope" => (8, 90f),
            _ => (4, 0f),
        };
        using var dash = SKPathEffect.CreateDash([6 / unit, 6 / unit], 0);
        using var light = new SKPaint { Color = SKColors.White.WithAlpha(150), Style = SKPaintStyle.Stroke, StrokeWidth = 3 / unit, IsAntialias = true };
        using var line = new SKPaint { Color = new SKColor(0x54, 0x5B, 0x6D, 170), Style = SKPaintStyle.Stroke, StrokeWidth = 1.5f / unit, PathEffect = dash, IsAntialias = true };
        var center = (side - 1) / 2f;
        for (var i = 0; i < spokes; i++)
        {
            var (sin, cos) = MathF.SinCos((offset + (360f * i / spokes)) * MathF.PI / 180);
            var end = new SKPoint(center + (cos * side), center + (sin * side));
            canvas.DrawLine(new SKPoint(center, center), end, light);
            canvas.DrawLine(new SKPoint(center, center), end, line);
        }
    }

    private void OnPaintReference(object? sender, SKPaintSurfaceEventArgs e)
    {
        var canvas = e.Surface.Canvas;
        canvas.Clear(SKColors.White);
        if (_released || _art.Lesson is not { } lesson)
        {
            return;
        }

        var scale = Math.Min(e.Info.Width, e.Info.Height) / (float)lesson.ViewBox;
        canvas.Translate((e.Info.Width - (lesson.ViewBox * scale)) / 2, (e.Info.Height - (lesson.ViewBox * scale)) / 2);
        canvas.Scale(scale);
        if (_showExample)
        {
            GuideRenderer.DrawFinished(canvas, lesson);
        }
        else
        {
            GuideRenderer.DrawReference(canvas, lesson, _art.Record.ModeState.Step ?? 0);
        }
    }
}
