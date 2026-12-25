using Good.Draw.Core;
using Good.Draw.Rendering;
using SkiaSharp;
using static Good.Draw.Authoring.Shapes;

namespace Good.Draw.Authoring;

/// <summary>Scene backgrounds, avatar frames and the pictures on the main menu.</summary>
internal static class Pictures
{
    public static IEnumerable<(string Id, string Title, string Description, Action<Brush> Draw)> Scenes() =>
    [
        ("blank", "Blank", "Plain white paper", b => b.Fill(Rect(0, 0, 1000, 1000), "#FFFFFF")),
        ("garden", "Garden", "A calm garden with stepping stones", Garden),
        ("undersea", "Undersea", "Clear water over a sandy sea floor", Undersea),
        ("woodland", "Woodland", "A mossy clearing between tall trees", Woodland),
        ("space", "Space", "A deep night sky with a small moon", Space),
        ("farm", "Farm", "A sunny pasture with a distant barn", Farm),
        ("seaside", "Seaside", "A wide sandy beach by the sea", Seaside),
        ("winter-village", "Winter Village", "Snowy hills with tiny cottages far away", Winter),
        ("birthday-table", "Birthday Table", "A party table below colorful bunting", Birthday),
    ];

    public static IEnumerable<(string Id, string Title, Action<Brush> Draw)> Frames() =>
    [
        ("first-splash", "First Splash", FirstSplash),
        ("curious-creator", "Curious Creator", CuriousCreator),
        ("rainbow-studio", "Rainbow Studio", RainbowStudio),
    ];

    public static IEnumerable<(string Id, string Title, Action<Brush> Draw)> Cards() =>
    [
        ("free-draw", "Free Draw", b =>
        {
            b.Line(Curve(120, 640, 260, 420, 420, 560, 560, 760, 700, 640, 820, 500), "#365CC4", 92).Line(Curve(130, 632, 262, 416, 422, 552), "#6D8CE0", 22);
            Crayon(b, 620, 300, -38, "#E84E4D", "#B93A3F");
            Crayon(b, 800, 360, -20, "#F7CF42", "#C99A1E");
        }),
        ("coloring-book", "Coloring Book", b =>
        {
            var wing = P("M500 460C450 230 230 110 120 190C40 260 90 450 230 510C350 560 450 530 500 500Z");
            var low = P("M500 500C380 530 220 550 210 680C200 800 340 850 420 760C480 690 500 590 500 520Z");
            b.Fill(low, "#F184AD").Fill(wing, "#F7CF42").Fill(low.Flip(500), "#FFFFFF").Fill(wing.Flip(500), "#FFFFFF").Fill(Ellipse(230, 310, 66, 88, -38), "#F28A35").Fill(Circle(330, 690, 50), "#C3B2E7");
            foreach (var p in new[] { wing, low, wing.Flip(500), low.Flip(500), Ellipse(230, 310, 66, 88, -38), Ellipse(770, 310, 66, 88, 38), Circle(330, 690, 50), Circle(670, 690, 50), Curve(485, 360, 460, 250, 400, 190), Curve(515, 360, 540, 250, 600, 190) })
            {
                b.Line(p, Brush.Ink, 24);
            }

            b.Fill(Rect(464, 350, 72, 440, 36), "#A46B47").Line(Rect(464, 350, 72, 440, 36), Brush.Ink, 24);
        }),
        ("learn-to-draw", "Learn to Draw", b =>
        {
            b.Line(Circle(170, 480, 62), "#7F92C4", 22);
            for (var i = 0; i < 6; i++)
            {
                b.Line(Petal(460, 480, 130, 96, i * 60, 46), "#5B76C8", 20);
                b.Fill(Petal(800, 420, 146, 108, i * 60, 50), "#F184AD").Line(Petal(800, 420, 146, 108, i * 60, 50), Brush.Ink, 20);
            }

            b.Line(Circle(460, 480, 52), "#5B76C8", 20);
            b.Line(Curve(800, 590, 812, 720, 800, 860), Brush.Ink, 22).Fill(Leaf(804, 780, 150, 86, -30), "#38A65D").Line(Leaf(804, 780, 150, 86, -30), Brush.Ink, 20).Fill(Circle(800, 420, 58), "#F7CF42").Line(Circle(800, 420, 58), Brush.Ink, 20);
        }),
        ("mirror-magic", "Mirror Magic", b =>
        {
            string[] colors = ["#935AC1", "#26ADA6", "#F184AD", "#365CC4", "#F28A35"];
            for (var i = 0; i < 10; i++)
            {
                b.Fill(Petal(500, 500, 330, 128, -72 + (i * 36), 60), colors[(i < 5 ? i : 9 - i) % 5]);
            }

            for (var i = 0; i < 10; i++)
            {
                b.Fill(Petal(500, 500, 176, 76, -90 + (i * 36), 40), "#F7CF42");
            }

            b.Fill(Circle(500, 500, 62), "#FFFFFF");
            for (var y = 60; y < 960; y += 74)
            {
                b.Line(Line(500, y, 500, y + 34), Brush.Ink, 12);
            }
        }),
        ("stamps-stickers", "Stamps & Stickers", b =>
        {
            var all = Stickers.All().ToDictionary(s => s.Id);
            b.Sticker(all["oak-leaf"], 300, 330, 500, -18).Sticker(all["star"], 690, 320, 500, 12).Sticker(all["fox"], 500, 660, 600, 0);
        }),
        ("my-gallery", "My Gallery", b =>
        {
            b.Fill(Rect(190, 170, 520, 620, 22).Turn(-9, 450, 480), "#C99A63").Fill(Rect(226, 206, 448, 548, 10).Turn(-9, 450, 480), "#E7F4FB");
            b.Fill(Circle(330, 330, 56).Turn(-9, 450, 480), "#F7CF42");
            b.Fill(Rect(330, 280, 520, 600, 22).Turn(6, 590, 580), "#A46B47").Fill(Rect(368, 318, 444, 524, 10).Turn(6, 590, 580), "#FFF6E4");
            var frame = Rect(368, 318, 444, 524, 10).Turn(6, 590, 580);
            b.Fill(P("M300 700Q480 580 620 700T900 690V900H300Z").And(frame), "#A5C94B").Fill(Heart(600, 540, 210), "#E84E4D");
        }),
    ];

    private static void Crayon(Brush b, double x, double y, double turn, string color, string dark) => b
        .Fill(P("M-46 -150L-20 -230H20L46 -150Z").Place(x, y, 1, turn), dark).Fill(Rect(-52, -150, 104, 360, 14).Place(x, y, 1, turn), color)
        .Fill(Rect(-52, -96, 104, 22).Place(x, y, 1, turn), dark).Fill(Rect(-52, 130, 104, 22).Place(x, y, 1, turn), dark);

    private static void Garden(Brush b)
    {
        b.Gradient(Rect(0, 0, 1000, 1000), "#DDF0FA", "#FBF8EE").Fill(Cloud(170, 170, 210), "#FFFFFF", .85f).Fill(Cloud(830, 130, 170), "#FFFFFF", .75f);
        b.Fill("M0 640Q150 560 320 620T680 600T1000 590V1000H0Z", "#D5EBC6").Gradient(P("M0 720Q240 650 520 710T1000 680V1000H0Z"), "#C2E2B4", "#A9D5A3");
        for (var i = 0; i < 6; i++)
        {
            b.Fill(Ellipse(110 + (i * 158), 930 - (Math.Sin(i * .75) * 46), 62, 27, -4), "#A3B79A", .5f).Fill(Ellipse(110 + (i * 158), 922 - (Math.Sin(i * .75) * 46), 62, 27, -4), "#EFE8DA");
        }

        foreach (var x in new[] { 40.0, 950 })
        {
            for (var i = 0; i < 5; i++)
            {
                b.Fill(Leaf(x, 745, 120 - (Math.Abs(i - 2) * 14), 34, -140 + (i * 25)), "#8FC58E");
            }
        }
    }

    private static void Undersea(Brush b)
    {
        b.Gradient(Rect(0, 0, 1000, 1000), "#DDF6F5", "#A8DDE4");
        for (var i = 0; i < 4; i++)
        {
            b.Fill(Poly(120 + (i * 240), -10, 210 + (i * 240), -10, 90 + (i * 230), 900, -60 + (i * 230), 900), "#FFFFFF", .16f);
        }

        b.Fill("M0 850Q240 790 520 850T1000 830V1000H0Z", "#EBDDB8").Fill("M0 920Q300 870 620 925T1000 910V1000H0Z", "#F4E9CC");
        Coral(70, 880, 1, "#EFA9B4"); Coral(930, 870, 1.1, "#C4B0E0");
        foreach (var (x, y, r) in new[] { (880.0, 220.0, 18.0), (912, 170, 11), (110, 330, 14), (92, 280, 8) })
        {
            b.Line(Circle(x, y, r), "#FFFFFF", 5, .8f);
        }

        void Coral(double x, double y, double s, string color)
        {
            foreach (var (dx, dy, l, a) in new[] { (0.0, 0.0, 230.0, -90.0), (0, -70, 140, -135), (0, -90, 140, -45), (-50, -120, 90, -95), (52, -140, 90, -85) })
            {
                var (ex, ey) = At(x + (dx * s), y + (dy * s), l * s, a);
                b.Line(Line(x + (dx * s), y + (dy * s), ex, ey), color, 34 * s);
            }
        }
    }

    private static void Woodland(Brush b)
    {
        b.Gradient(Rect(0, 0, 1000, 1000), "#EAF4E4", "#D7EACB");
        foreach (var (x, w, c) in new[] { (60.0, 60.0, "#CFE0C0"), (190, 44, "#D3E4C6"), (300, 30, "#DAE9CF"), (940, 64, "#CFE0C0"), (810, 46, "#D3E4C6"), (700, 30, "#DAE9CF") })
        {
            b.Fill(Rect(x - (w / 2), -20, w, 720), c);
        }

        foreach (var (x, y, r) in new[] { (40.0, 60.0, 190.0), (230, 20, 140), (960, 60, 200), (780, 10, 140) })
        {
            b.Fill(Blob(x - r, y, x - (r * .6), y + (r * .75), x, y + (r * .9), x + (r * .7), y + (r * .7), x + r, y, x, y - r), "#BBD8AC", .9f);
        }

        b.Fill("M0 640Q240 590 500 630T1000 610V1000H0Z", "#C0DBAA").Gradient(P("M0 730Q260 670 540 720T1000 700V1000H0Z"), "#B0D29A", "#97C188").Fill(Ellipse(500, 850, 330, 74), "#A6CB92", .7f);
        foreach (var (x, y) in new[] { (90.0, 800.0), (920, 790) })
        {
            for (var i = 0; i < 5; i++)
            {
                b.Fill(Leaf(x, y, 150 - (Math.Abs(i - 2) * 18), 40, -150 + (i * 30)), "#82B47B");
            }
        }
    }

    private static void Space(Brush b)
    {
        b.Gradient(Rect(0, 0, 1000, 1000), "#1B1F4B", "#3A2A63").Fill(Ellipse(300, 760, 520, 170, -18), "#5B3F86", .28f).Fill(Ellipse(720, 330, 420, 120, -18), "#37508F", .28f);
        var random = new Random(7);
        for (var i = 0; i < 90; i++)
        {
            b.Fill(Circle(random.NextDouble() * 1000, random.NextDouble() * 1000, 1.6 + (random.NextDouble() * 3)), "#FFFFFF", .35f + (random.NextSingle() * .4f));
        }

        b.Fill(Crescent(865, 135, 74, -20), "#F6E9C4").Fill("M0 960Q260 900 520 950T1000 930V1000H0Z", "#4B3C78");
    }

    private static void Farm(Brush b)
    {
        b.Gradient(Rect(0, 0, 1000, 1000), "#E3F3FA", "#FDF7E6").Fill(Circle(150, 150, 70), "#FBE59B").Fill(Cloud(620, 170, 200), "#FFFFFF", .85f);
        b.Fill("M0 520Q260 440 540 500T1000 470V1000H0Z", "#D9EBC0");
        b.Fill(Rect(812, 400, 120, 96), "#D9756B").Fill("M796 408L828 352H916L948 408Z", "#B9574F").Fill(Rect(850, 436, 44, 60), "#F6E4D3").Line(Line(850, 436, 894, 496), "#B9574F", 5).Line(Line(894, 436, 850, 496), "#B9574F", 5);
        b.Gradient(P("M0 580Q300 520 620 570T1000 550V1000H0Z"), "#CBE4AC", "#B0D592");
        for (var i = 0; i < 9; i++)
        {
            b.Fill(Rect(18 + (i * 86), 552 - (Math.Sin((i * .55) + .3) * 16), 14, 72, 5), "#E9DCC3");
        }

        b.Line(Curve(0, 578, 180, 556, 360, 552, 540, 574, 740, 590), "#E9DCC3", 11).Line(Curve(0, 604, 180, 582, 360, 578, 540, 600, 740, 614), "#E9DCC3", 11);
    }

    private static void Seaside(Brush b)
    {
        b.Gradient(Rect(0, 0, 1000, 420), "#DCF0FB", "#F6FAFB").Fill(Circle(820, 130, 62), "#FBE59B").Fill(Cloud(260, 170, 210), "#FFFFFF", .9f);
        b.Gradient(Rect(0, 380, 1000, 300), "#9FD3E8", "#C3E8EE").Line(Line(120, 440, 260, 440), "#FFFFFF", 7, .6f).Line(Line(600, 460, 760, 460), "#FFFFFF", 7, .6f).Line(Line(380, 500, 480, 500), "#FFFFFF", 7, .6f);
        b.Fill("M0 640Q200 560 430 590T1000 520V1000H0Z", "#FFFFFF", .9f).Gradient(P("M0 668Q210 590 440 618T1000 552V1000H0Z"), "#F6E7C4", "#EED9AC");
        foreach (var (x, y) in new[] { (130.0, 900.0), (860, 820), (640, 940), (300, 780) })
        {
            b.Fill(Ellipse(x, y, 12, 7), "#DFC691");
        }
    }

    private static void Winter(Brush b)
    {
        b.Gradient(Rect(0, 0, 1000, 1000), "#C9D3F0", "#F9E3DD").Fill(Circle(800, 160, 48), "#FFF6DF");
        b.Fill("M0 470Q220 360 460 440T1000 390V1000H0Z", "#E3EAF8");
        foreach (var (x, y, s, c) in new[] { (170.0, 420.0, 1.0, "#C98B86"), (262, 412, .8, "#8FA8C9"), (720, 416, .9, "#A9B98E"), (812, 404, 1.0, "#C98B86"), (896, 402, .75, "#B79BC4") })
        {
            b.Fill(Rect(x - (24 * s), y, 48 * s, 42 * s), "#F4E3CF").Fill(Poly(x - (34 * s), y + 2, x, y - (34 * s), x + (34 * s), y + 2), c).Fill(Rect(x - (8 * s), y + (12 * s), 16 * s, 16 * s), "#FBE08A");
        }

        b.Fill("M0 500Q260 420 540 480T1000 450V1000H0Z", "#EFF3FC").Gradient(P("M0 620Q300 550 620 600T1000 580V1000H0Z"), "#FAFCFF", "#E6EDFA");
        foreach (var (x, y, s) in new[] { (56.0, 560.0, 1.0), (128, 575, .7), (950, 545, .95) })
        {
            b.Fill(Poly(x - (44 * s), y, x, y - (120 * s), x + (44 * s), y), "#A9C4BE").Fill(Poly(x - (34 * s), y - (48 * s), x, y - (150 * s), x + (34 * s), y - (48 * s)), "#B9D1CB");
        }
    }

    private static void Birthday(Brush b)
    {
        b.Gradient(Rect(0, 0, 1000, 1000), "#FDE9DD", "#FBDCCB");
        string[] colors = ["#F5AFC4", "#FBE08A", "#A9DFC5", "#AFCDF2", "#D0BEEB"];
        foreach (var (start, end) in new[] { (0, 7), (7, 14) })
        {
            for (var i = start; i < end; i++)
            {
                var t = ((i - start) + .5) / 7;
                var x = ((start / 7) * 500) + (t * 500);
                var y = 46 + (Math.Sin(t * Math.PI) * 60);
                b.Fill(Poly(x - 30, y - 4, x + 30, y - 4, x, y + 62), colors[i % 5]);
            }
        }

        b.Line(Curve(0, 42, 120, 82, 250, 106, 380, 82, 500, 42, 620, 82, 750, 106, 880, 82, 1000, 42), "#C99A8B", 6);
        b.Gradient(P("M0 390H1000V1000H0Z"), "#E4F1F8", "#D3E6F2").Fill(Rect(0, 380, 1000, 26), "#FFFFFF");
        for (var i = 0; i < 9; i++)
        {
            b.Fill(Circle(56 + (i * 111), 406, 56).And(Rect(0, 404, 1000, 80)), "#FFFFFF", .75f);
        }
    }

    private static void FirstSplash(Brush b)
    {
        b.Line(Circle(500, 500, 418), "#365CC4", 44);
        string[] colors = ["#F7CF42", "#F184AD", "#38A65D", "#26ADA6", "#F28A35", "#935AC1", "#E84E4D", "#63C5E8"];
        for (var i = 0; i < 8; i++)
        {
            var (x, y) = At(500, 500, 420, (i * 45) - 90);
            var r = i % 2 == 0 ? 54 : 46;
            b.Fill(Circle(x, y, r + 14), "#FFFFFF").Fill(Circle(x, y, r), colors[i]);
            var (dx, dy) = At(500, 500, 446, (i * 45) - 90 + 21);
            b.Fill(Circle(dx, dy, 30), "#FFFFFF").Fill(Circle(dx, dy, 19), colors[(i + 3) % 8]);
        }
    }

    private static void CuriousCreator(Brush b)
    {
        b.Line(Circle(500, 500, 414), "#935AC1", 44);
        string[] colors = ["#26ADA6", "#F184AD", "#F28A35", "#63C5E8"];
        for (var i = 0; i < 4; i++)
        {
            var (x, y) = At(500, 500, 424, i * 90);
            var nib = P("M-40 -70H40V20L0 72L-40 20Z").Place(x, y, .74, (i * 90) + 90);
            b.Line(nib, "#FFFFFF", 28).Fill(nib, colors[i]).Fill(P("M-19 47L0 72L19 47Z").Place(x, y, .74, (i * 90) + 90), Brush.Ink);
            var (sx, sy) = At(500, 500, 424, (i * 90) + 45);
            var star = Soft(Star(sx, sy, 58, 29, 5, -90), 8);
            b.Line(star, "#FFFFFF", 28).Fill(star, "#F7CF42");
        }
    }

    private static void RainbowStudio(Brush b)
    {
        b.Line(Circle(500, 500, 400), "#365CC4", 40);
        string[] arcs = ["#E84E4D", "#F7CF42", "#38A65D", "#63C5E8"];
        for (var i = 0; i < 4; i++)
        {
            b.Line(Arc(500, 500, 472 - (i * 32), 180, 360), arcs[i], 33);
        }

        string[] swatches = ["#F184AD", "#F28A35", "#935AC1", "#26ADA6", "#A5C94B"];
        for (var i = 0; i < 5; i++)
        {
            var a = 130 - (i * 20);
            var (x, y) = At(500, 500, 420, a);
            var s = Rect(-38, -38, 76, 76, 20).Place(x, y, 1, a - 90);
            b.Line(s, "#FFFFFF", 26).Fill(s, swatches[i]);
        }
    }
}

/// <summary>Paints flat shapes on a 1000-unit square.</summary>
internal sealed class Brush(SKCanvas canvas)
{
    public const string Ink = "#303345";

    public Brush Fill(SKPath path, string color, float opacity = 1)
    {
        using var paint = new SKPaint { IsAntialias = true, Color = SKColor.Parse(color).WithAlpha((byte)(opacity * 255)) };
        canvas.DrawPath(path, paint);
        return this;
    }

    public Brush Fill(string svg, string color, float opacity = 1) => Fill(P(svg), color, opacity);

    public Brush Line(SKPath path, string color, double width, float opacity = 1)
    {
        using var paint = new SKPaint { IsAntialias = true, IsStroke = true, StrokeWidth = (float)width, StrokeCap = SKStrokeCap.Round, StrokeJoin = SKStrokeJoin.Round, Color = SKColor.Parse(color).WithAlpha((byte)(opacity * 255)) };
        canvas.DrawPath(path, paint);
        return this;
    }

    public Brush Gradient(SKPath path, string top, string bottom)
    {
        var bounds = path.TightBounds;
        using var shader = SKShader.CreateLinearGradient(new SKPoint(0, bounds.Top), new SKPoint(0, bounds.Bottom), [SKColor.Parse(top), SKColor.Parse(bottom)], SKShaderTileMode.Clamp);
        using var paint = new SKPaint { IsAntialias = true, Shader = shader };
        canvas.DrawPath(path, paint);
        return this;
    }

    public Brush Sticker(Sticker sticker, double x, double y, double size, double turn)
    {
        using var bitmap = sticker.Render();
        using var image = SKImage.FromBitmap(bitmap);
        canvas.Save();
        canvas.Translate((float)x, (float)y);
        canvas.RotateDegrees((float)turn);
        canvas.DrawImage(image, SKRect.Create((float)(-size / 2), (float)(-size / 2), (float)size, (float)size), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        canvas.Restore();
        return this;
    }

    public static SKBitmap Render(int side, Action<Brush> draw)
    {
        var bitmap = Pixels.Create(side, side);
        using var canvas = new SKCanvas(bitmap);
        canvas.Scale(side / 1000f);
        draw(new Brush(canvas));
        canvas.Flush();
        return bitmap;
    }
}
