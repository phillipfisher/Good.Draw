using Good.Draw.Core;
using SkiaSharp;

namespace Good.Draw.Rendering;

/// <summary>Draws lesson steps. Guides are only ever painted on the screen, never into the artwork.</summary>
public static class GuideRenderer
{
    private static readonly SKColor Ink = new(0x30, 0x33, 0x45);
    private static readonly SKColor Earlier = new(0x7F, 0x92, 0xC4);
    private static readonly SKColor Current = new(0x25, 0x4B, 0xAE);

    /// <summary>The faint helper lines over the paper. The canvas is already scaled to artwork pixels.</summary>
    public static void DrawTrace(SKCanvas canvas, Lesson lesson, int step)
    {
        // White under the line keeps the guide visible on dark paint.
        Draw(canvas, lesson, step, (_, now) => (new SKColor(255, 255, 255, 120), now ? 13 : 9, false));
        Draw(canvas, lesson, step, (_, now) => ((now ? Current : Earlier).WithAlpha(now ? (byte)170 : (byte)120), now ? 8 : 5, !now));
    }

    /// <summary>The small reference picture: earlier lines are quiet, the new part stands out.</summary>
    public static void DrawReference(SKCanvas canvas, Lesson lesson, int step) =>
        Draw(canvas, lesson, step, (_, now) => (now ? Current : Earlier, now ? 22 : 14, false));

    /// <summary>The finished example in color.</summary>
    public static void DrawFinished(SKCanvas canvas, Lesson lesson)
    {
        using var fill = new SKPaint { IsAntialias = true };
        using var line = new SKPaint { IsAntialias = true, IsStroke = true, StrokeWidth = 14, StrokeCap = SKStrokeCap.Round, StrokeJoin = SKStrokeJoin.Round, Color = Ink };
        foreach (var shape in lesson.Steps.SelectMany(s => s.Shapes).Where(s => s is { Behind: true, Color: not null }))
        {
            using var path = ToPath(shape);
            fill.Color = ToSk(Rgb.Parse(shape.Color!));
            canvas.DrawPath(path, fill);
        }

        foreach (var shape in lesson.Steps.SelectMany(s => s.Shapes))
        {
            using var path = ToPath(shape);
            if (shape is { Behind: false, Color: { } color })
            {
                fill.Color = ToSk(Rgb.Parse(color));
                canvas.DrawPath(path, fill);
            }

            if (shape.Solid)
            {
                fill.Color = Ink;
                canvas.DrawPath(path, fill);
            }

            canvas.DrawPath(path, line);
        }
    }

    public static SKColor ToSk(Rgb c) => new(c.R, c.G, c.B);

    public static SKPath ToPath(GuideShape shape)
    {
        using var path = new SKPathBuilder();
        var n = shape.Numbers;
        switch (shape.Kind)
        {
            case "circle":
                path.AddCircle(F(0), F(1), F(2));
                break;
            case "ellipse":
                path.AddOval(new SKRect(F(0) - F(2), F(1) - F(3), F(0) + F(2), F(1) + F(3)));
                break;
            case "rect":
                path.AddRoundRect(new SKRoundRect(new SKRect(F(0), F(1), F(0) + F(2), F(1) + F(3)), F(4)));
                break;
            default:
                var i = 0;
                foreach (var c in shape.Commands ?? string.Empty)
                {
                    switch (c)
                    {
                        case 'M':
                            path.MoveTo(F(i), F(i + 1));
                            i += 2;
                            break;
                        case 'L':
                            path.LineTo(F(i), F(i + 1));
                            i += 2;
                            break;
                        case 'Q':
                            path.QuadTo(F(i), F(i + 1), F(i + 2), F(i + 3));
                            i += 4;
                            break;
                        case 'C':
                            path.CubicTo(F(i), F(i + 1), F(i + 2), F(i + 3), F(i + 4), F(i + 5));
                            i += 6;
                            break;
                        case 'Z':
                            path.Close();
                            break;
                    }
                }

                break;
        }

        return path.Detach();

        float F(int index) => (float)n[index];
    }

    private static void Draw(SKCanvas canvas, Lesson lesson, int step, Func<GuideShape, bool, (SKColor Color, float Width, bool Dashed)> style)
    {
        using var paint = new SKPaint { IsAntialias = true, StrokeCap = SKStrokeCap.Round, StrokeJoin = SKStrokeJoin.Round };
        using var dash = SKPathEffect.CreateDash([22, 18], 0);
        for (var i = 0; i <= Math.Min(step, lesson.Steps.Count - 1); i++)
        {
            foreach (var shape in lesson.Steps[i].Shapes)
            {
                var (color, width, dashed) = style(shape, i == step);
                using var path = ToPath(shape);
                paint.Color = color;
                paint.StrokeWidth = width;
                paint.PathEffect = dashed ? dash : null;
                paint.Style = shape.Solid ? SKPaintStyle.StrokeAndFill : SKPaintStyle.Stroke;
                canvas.DrawPath(path, paint);
            }
        }
    }
}
