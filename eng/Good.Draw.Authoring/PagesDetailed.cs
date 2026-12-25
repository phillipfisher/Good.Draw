using SkiaSharp;
using static Good.Draw.Authoring.Shapes;

namespace Good.Draw.Authoring;

internal static class PagesDetailed
{
    public static IEnumerable<ColoringPage> All() => [BotanicalWreath(), OceanCoral(), MountainLake(), QuiltStars(), HummingbirdBloom(), HolidayWindow(), FlowerMosaic(), OldTownGarden()];

    private static ColoringPage New(string id, string title, string category, string description) => new(id, title, "detailed", category, description, 8);

    private static ColoringPage BotanicalWreath()
    {
        var p = New("botanical-wreath", "Botanical Wreath", "patterns", "A ring of flowers, ferns, leaves and berries");
        p.Back("Background").Ink(Circle(500, 500, 330));
        for (var i = 0; i < 6; i++)
        {
            var a = (i * 60) + 30;
            var (x, y) = At(500, 500, 330, a);
            var group = $"Spray {i + 1}";
            for (var k = 0; k < 4; k++)
            {
                var (sx, sy) = At(500, 500, 330, a - 13 + (k * 9));
                p.R($"Spray {i + 1} outer leaves", Leaf(sx, sy, 118 - (k * 8), 44, a - 20 + (k * 16)), group);
                p.R($"Spray {i + 1} inner leaves", Leaf(sx, sy, 104 - (k * 8), 42, a + 200 - (k * 16)), group);
            }

            var (bx, by) = At(500, 500, 442, a - 8);
            var (cx, cy) = At(500, 500, 456, a + 9);
            var (dx, dy) = At(500, 500, 218, a);
            p.Ink(Line(x, y, bx, by)).Ink(Line(x, y, cx, cy)).Ink(Line(x, y, dx, dy))
                .R($"Spray {i + 1} berries", Circle(bx, by, 24), group).R($"Spray {i + 1} berries", Circle(cx, cy, 20), group).R($"Spray {i + 1} berries", Circle(dx, dy, 20), group);
        }

        for (var i = 0; i < 6; i++)
        {
            var a = i * 60;
            var (x, y) = At(500, 500, 335, a);
            var group = $"Flower {i + 1}";
            for (var k = 0; k < 6; k++)
            {
                p.R($"Flower {i + 1} {(k % 2 == 0 ? "wide" : "narrow")} petals", Petal(x, y, k % 2 == 0 ? 112 : 104, k % 2 == 0 ? 92 : 72, a + (k * 60), 18), group);
            }

            p.R($"Flower {i + 1} ring", Circle(x, y, 40), group).R($"Flower {i + 1} middle", Circle(x, y, 20), group);
        }

        return p;
    }

    private static ColoringPage OceanCoral()
    {
        var p = New("ocean-coral", "Ocean Coral", "animals", "Two reef fish between coral, kelp and shells");
        p.Back("Water").R("Light water", "M-20 -20H1020V120Q880 180 760 120T500 130T240 120T-20 150Z");
        for (var i = 0; i < 3; i++)
        {
            var x = 60 + (i * 62);
            for (var k = 0; k < 7; k++)
            {
                p.R(k % 2 == 0 ? $"Kelp {i + 1} left blades" : $"Kelp {i + 1} right blades", Leaf(x + (Math.Sin(k) * 12), 830 - (k * (86 + (i * 6))), 120, 46, k % 2 == 0 ? -140 : -42), "Kelp");
            }
        }

        p.R("Back sand", "M-20 800Q200 740 420 800T820 790T1020 780V1020H-20Z");
        Branch(800, 830, 1.0, "Branch coral");
        p.R("Branch coral base", Ellipse(800, 830, 90, 38), "Branch coral");
        (double X, double Y, double R)[] lobes = [(420, 760, 62), (520, 730, 72), (620, 770, 60), (470, 830, 58), (570, 835, 64)];
        for (var i = 0; i < lobes.Length; i++)
        {
            var (x, y, r) = lobes[i];
            p.R($"Brain coral lobe {i + 1}", Circle(x, y, r), "Brain coral").Ink(Curve(x - (r * .5), y + 6, x - (r * .2), y - (r * .4), x + (r * .15), y, x + (r * .5), y - (r * .35)), 6);
        }

        for (var i = 0; i < 9; i++)
        {
            p.R(i % 2 == 0 ? "Anemone long arms" : "Anemone short arms", Petal(265, 900, i % 2 == 0 ? 170 : 130, 36, -160 + (i * 17.5), 10), "Anemone");
        }

        p.R("Anemone base", "M190 900Q265 850 340 900L325 975H205Z", "Anemone").R("Front sand", "M-20 930Q250 890 520 940T1020 920V1020H-20Z");
        Fish(560, 330, 1.28, false, "Big fish");
        Fish(330, 560, .8, true, "Little fish");
        Scallop(480, 965, 1, "Left shell"); Scallop(880, 955, 1.1, "Right shell");
        p.R("Starfish", Soft(Star(690, 950, 58, 26, 5, -70), 12)).R("Bubbles", Circle(322, 222, 24)).R("Bubbles", Circle(282, 170, 15)).R("Bubbles", Circle(930, 330, 26)).R("Bubbles", Circle(960, 268, 17));
        return p;

        void Branch(double x, double y, double s, string name)
        {
            (double Dx, double Dy, double L, double W, double A, string Part)[] arms =
            [
                (0, 0, 420, 70, -92, "trunk"), (-6, -150, 230, 50, -138, "left arm"), (6, -110, 220, 50, -40, "right arm"),
                (-10, -270, 170, 42, -128, "upper left arm"), (4, -240, 190, 42, -52, "upper right arm"),
                (-110, -250, 120, 36, -88, "left tip"), (120, -210, 130, 36, -86, "right tip"),
            ];
            foreach (var a in arms.Reverse())
            {
                p.R($"{name} {a.Part}", Petal(x + (a.Dx * s), y + (a.Dy * s), a.L * s, a.W * s, a.A), name);
            }
        }

        void Fish(double x, double y, double s, bool flip, string name)
        {
            SKPath T(SKPath path) => path.Place(x, y, s, 0, flip);
            var body = P("M-190 0C-120 -110 60 -140 170 0C60 140 -120 110 -190 0Z");
            p.R($"{name} tail", T(P("M160 0C190 -60 230 -90 270 -88C250 -40 250 40 270 88C230 90 190 60 160 0Z")), name)
                .R($"{name} top fin", T(P("M-60 -80C-20 -160 80 -160 120 -110L90 -50Z")), name)
                .R($"{name} lower fin", T(P("M-20 84C10 150 70 150 100 110L70 50Z")), name)
                .R($"{name} face", T(body), name);
            string[] stripes = ["first stripe", "second stripe", "third stripe", "fourth stripe", "fifth stripe"];
            for (var i = 0; i < 5; i++)
            {
                p.R($"{name} {stripes[i]}", T(P(FormattableString.Invariant($"M{-85 + (i * 52)} -150Q{-50 + (i * 52)} 0 {-85 + (i * 52)} 150H200V-150Z")).And(body)), name);
            }

            p.R($"{name} side fin", T(Leaf(-30, 20, 95, 56, 25)), name);
            var (ex, ey) = flip ? (x + (128 * s), y - (18 * s)) : (x - (128 * s), y - (18 * s));
            p.Dot(ex, ey, 11 * s).Ink(T(Curve(-176, 18, -160, 30, -142, 28)), 6);
        }

        void Scallop(double x, double y, double s, string name)
        {
            for (var i = 0; i < 5; i++)
            {
                p.R(i % 2 == 0 ? $"{name} outer ribs" : $"{name} inner ribs", Petal(x, y + (30 * s), 96 * s, 40 * s, -150 + (i * 30)), name);
            }
        }
    }

    private static ColoringPage MountainLake()
    {
        var p = New("mountain-lake", "Mountain Lake", "nature", "Mountains and a cabin beside a calm lake");
        p.Back("Sky").R("Sun ring", Circle(760, 150, 118)).R("Sun", Circle(760, 150, 80))
            .R("Left cloud", Cloud(190, 170, 220)).R("Right cloud", Cloud(500, 110, 160));
        Peak(230, 210, 340, "Left mountain"); Peak(790, 270, 310, "Right mountain"); Peak(510, 170, 330, "Tall mountain");
        p.R("Far ridge", "M-20 500Q120 430 260 490T540 480T800 490T1020 460V700H-20Z").R("Near ridge", "M-20 560Q200 500 420 555T820 550T1020 530V700H-20Z")
            .R("Far lake", "M-20 620H1020V1020H-20Z").R("Near lake", "M-20 720Q200 700 420 725T1020 705V1020H-20Z").R("Lake edge", "M-20 820Q260 790 520 825T1020 800V1020H-20Z")
            .R("Tall reflection", "M420 640Q510 800 600 640Q510 660 420 640Z").R("Left reflection", "M150 655Q240 790 330 655Q240 672 150 655Z")
            .R("Shore", "M480 1020Q520 860 760 830T1020 790V1020Z").R("Left shore", "M-20 860Q160 830 260 920T330 1020H-20Z");
        p.R("Cabin wall", Rect(700, 690, 190, 150)).R("Cabin gable", "M700 690L795 600L890 690Z").R("Cabin roof", "M670 700L795 575L920 700L895 722L795 625L695 722Z")
            .R("Cabin door", Rect(768, 745, 54, 95)).R("Cabin windows", Rect(716, 745, 38, 40)).R("Cabin windows", Rect(836, 745, 38, 40)).R("Cabin chimney", Rect(850, 590, 32, 62));
        Tree(110, 940, 1.15, "First tree"); Tree(240, 985, .85, "Second tree"); Tree(950, 930, 1.05, "Third tree"); Tree(600, 975, .75, "Fourth tree");
        p.R("Stones", Ellipse(400, 960, 46, 26)).R("Stones", Ellipse(465, 985, 36, 22)).R("Stones", Ellipse(730, 960, 44, 24)).R("Stones", Ellipse(815, 985, 40, 22));
        return p;

        void Peak(double x, double y, double w, string name) => p
            .R($"{name} sunny side", Poly(x - w, 620, x, y, x + w, 620), name)
            .R($"{name} shady side", Poly(x, y, x + w, 620, x + (w * .2), 620, x - (w * .08), y + 220, x + (w * .1), y + 130), name)
            .R($"{name} snow", Poly(x, y, x + (w * .3), y + ((620 - y) * .3), x + (w * .15), y + ((620 - y) * .24), x + (w * .04), y + ((620 - y) * .36), x - (w * .12), y + ((620 - y) * .25), x - (w * .3), y + ((620 - y) * .3)), name);

        void Tree(double x, double y, double s, string name)
        {
            p.R("Tree trunks", Rect(x - (13 * s), y - 30, 26 * s, 60));
            string[] parts = ["top", "upper boughs", "lower boughs", "bottom boughs"];
            for (var i = 3; i >= 0; i--)
            {
                var w = (46 + (i * 20)) * s;
                var top = y - ((300 - (i * 62)) * s);
                p.R($"{name} {parts[i]}", P(FormattableString.Invariant($"M{x} {top}L{x + w} {top + (108 * s)}Q{x + (w * .5)} {top + (128 * s)} {x} {top + (112 * s)}Q{x - (w * .5)} {top + (128 * s)} {x - w} {top + (108 * s)}Z")), name);
            }
        }
    }

    private static ColoringPage QuiltStars()
    {
        var p = New("quilt-stars", "Quilt Stars", "patterns", "A patchwork of nine star and diamond blocks");
        p.Back("Border").R("Inner border", Rect(50, 50, 900, 900));
        string[] rows = ["Top", "Middle", "Bottom"], columns = ["left", "center", "right"];
        for (var r = 0; r < 3; r++)
        {
            for (var c = 0; c < 3; c++)
            {
                double x = 215 + (c * 285), y = 215 + (r * 285);
                const double h = 128;
                var name = $"{rows[r]} {columns[c]}";
                p.R($"{name} corners", Rect(x - h, y - h, h * 2, h * 2), name);
                if ((r + c) % 2 == 0)
                {
                    for (var i = 0; i < 8; i++)
                    {
                        var (ax, ay) = At(x, y, h * .56, (i * 45) - 22.5);
                        var (bx, by) = At(x, y, h * .98, i * 45);
                        var (dx, dy) = At(x, y, h * .56, (i * 45) + 22.5);
                        p.R(i % 2 == 0 ? $"{name} straight points" : $"{name} slanted points", Poly(x, y, ax, ay, bx, by, dx, dy), name);
                    }

                    p.R($"{name} middle", Poly([.. Enumerable.Range(0, 8).SelectMany(i => { var (a, b) = At(x, y, h * .34, (i * 45) + 22.5); return new[] { a, b }; })]), name);
                }
                else
                {
                    p.R($"{name} diamond", Poly(x, y - h, x + h, y, x, y + h, x - h, y), name)
                        .R($"{name} upper triangles", Poly(x, y - h, x + (h / 2), y - (h / 2), x - (h / 2), y - (h / 2)), name).R($"{name} upper triangles", Poly(x, y + h, x + (h / 2), y + (h / 2), x - (h / 2), y + (h / 2)), name)
                        .R($"{name} side triangles", Poly(x - h, y, x - (h / 2), y - (h / 2), x - (h / 2), y + (h / 2)), name).R($"{name} side triangles", Poly(x + h, y, x + (h / 2), y - (h / 2), x + (h / 2), y + (h / 2)), name)
                        .R($"{name} center diamond", Poly(x, y - (h * .42), x + (h * .42), y, x, y + (h * .42), x - (h * .42), y), name);
                }
            }
        }

        return p;
    }

    private static ColoringPage HummingbirdBloom()
    {
        var p = New("hummingbird-bloom", "Hummingbird Bloom", "animals", "A hummingbird visiting trumpet flowers");
        p.Back("Background");
        p.Ink(Curve(1010, 120, 900, 200, 905, 330, 850, 470, 890, 620, 800, 760, 830, 900, 760, 1010), 14);
        p.Ink(Curve(850, 470, 790, 500, 770, 470, 790, 440, 815, 455), 7).Ink(Curve(830, 830, 900, 850, 930, 820, 910, 790, 885, 805), 7);
        (double X, double Y, double L, double A)[] leaves = [(905, 300, 150, -30), (890, 380, 130, 200), (865, 560, 150, 10), (850, 700, 150, 25), (815, 790, 150, 165), (815, 900, 150, 12), (775, 980, 130, 190), (950, 160, 120, 80)];
        for (var i = 0; i < leaves.Length; i++)
        {
            var l = leaves[i];
            p.R($"Leaf {i + 1} upper half", Leaf(l.X, l.Y, l.L, 76, l.A), "Vine leaves");
            p.R($"Leaf {i + 1} lower half", Leaf(l.X, l.Y, l.L, 76, l.A).And(Rect(0, 0, 400, 200).Place(l.X, l.Y, 1, l.A)), "Vine leaves");
        }

        Trumpet(800, 250, 150, 1.05, "Top flower"); Trumpet(770, 640, 165, 1.0, "Middle flower"); Trumpet(690, 880, 185, .92, "Lower flower");

        // The bird hovers on the left with its beak toward the top flower.
        string[] tail = ["left", "middle", "right"];
        for (var i = 0; i < 3; i++)
        {
            p.R($"Tail feather {tail[i]}", Leaf(170, 640, 300, 62, 118 - (i * 17)), "Tail");
        }

        for (var i = 0; i < 6; i++)
        {
            p.R($"Back wing feather {i + 1}", Petal(300, 400, 330 - (i * 24), 62, -62 - (i * 13)), "Back wing");
        }

        p.R("Lower belly", "M150 640C170 520 220 420 320 360C420 320 470 400 430 500C390 610 260 680 150 640Z", "Body")
            .R("Upper belly", P("M150 640C170 520 220 420 320 360C420 320 470 400 430 500C390 610 260 680 150 640Z").And(P("M200 300H520V520Q360 560 260 460Z")), "Body")
            .R("Throat", "M330 380C350 300 460 290 470 370C470 440 420 480 370 470C330 460 320 420 330 380Z", "Head")
            .R("Beak", "M470 268L720 232L474 300Z", "Head").R("Head", Ellipse(410, 290, 82, 72, -10), "Head").R("Cheek", Ellipse(392, 318, 40, 26, 10), "Head").Dot(436, 276, 13);
        for (var i = 5; i >= 0; i--)
        {
            p.R($"Front wing feather {i + 1}", Petal(290, 440, 330 - (i * 34), 66, -172 + (i * 15)), "Front wing");
        }

        for (var i = 0; i < 4; i++)
        {
            p.R($"Shoulder feather {i + 1}", Petal(300, 440, 150, 52, -176 + (i * 20)), "Front wing");
        }

        return p;

        void Trumpet(double x, double y, double turn, double s, string name)
        {
            SKPath T(SKPath path) => path.Place(x, y, s, turn);
            p.R($"{name} base", T(Ellipse(-85, 0, 34, 24)), name).R($"{name} tube", T(P("M-70 -18C0 -22 40 -44 78 -70V70C40 44 0 22 -70 18Z")), name).R($"{name} tube stripe", T(P("M-66 -6C0 -8 40 -16 80 -24V24C40 16 0 8 -66 6Z")), name);
            string[] petals = ["first", "second", "third", "fourth", "fifth"];
            for (var i = 0; i < 5; i++)
            {
                p.R($"{name} {petals[i]} petal", T(Petal(88, 0, 92, 72, 36 + (i * 72))), name);
            }

            p.R($"{name} middle", T(Circle(88, 0, 26)), name);
        }
    }

    private static ColoringPage HolidayWindow()
    {
        var p = New("holiday-window", "Holiday Window", "seasons", "A snowy village seen through a decorated window");
        p.Back("Wall").R("Window frame", Rect(150, 130, 700, 680, 16)).R("Evening sky", Rect(190, 170, 620, 600));
        var view = Rect(190, 170, 620, 600);
        p.R("Moon", Circle(690, 270, 44)).R("Far snow", P("M150 560Q330 470 520 540T860 510V800H150Z").And(view));
        House(250, 500, 1, "Left house"); House(430, 470, .9, "Middle house"); House(620, 485, 1.05, "Right house");
        p.R("Near snow", P("M150 660Q340 590 520 650T860 625V800H150Z").And(view));
        VillageTree(345, 690, .9, "Left village tree"); VillageTree(745, 690, 1.1, "Right village tree"); VillageTree(545, 715, .8, "Middle village tree");
        p.R("Window bars", Rect(484, 165, 32, 610)).R("Window bars", Rect(185, 440, 630, 30));
        p.R("Window sill", Rect(100, 800, 800, 56, 10)).R("Wall panel", Rect(-20, 900, 1040, 130));
        p.R("Left curtain", "M-20 60H230C230 260 190 430 90 520C110 640 130 720 130 800H-20Z", "Curtains").R("Left curtain fold", "M-20 60H90C100 250 60 420 20 520C30 640 40 720 40 800H-20Z", "Curtains").R("Left tie", Rect(-20, 495, 130, 44, 18), "Curtains")
            .R("Right curtain", P("M-20 60H230C230 260 190 430 90 520C110 640 130 720 130 800H-20Z").Flip(500), "Curtains").R("Right curtain fold", P("M-20 60H90C100 250 60 420 20 520C30 640 40 720 40 800H-20Z").Flip(500), "Curtains").R("Right tie", Rect(890, 495, 130, 44, 18), "Curtains")
            .R("Curtain rail", Rect(-20, 40, 1040, 34, 12));
        for (var i = 0; i < 13; i++)
        {
            var t = i / 12.0;
            var (x, y) = (120 + (t * 760), 90 + (Math.Sin(t * Math.PI * 2) is var w ? Math.Abs(w) * 105 : 0));
            p.R("Garland upper leaves", Leaf(x, y, 92, 40, -60 + (i % 2 * 30)), "Garland").R("Garland lower leaves", Leaf(x, y, 92, 40, 70 + (i % 2 * 40)), "Garland");
        }

        Ornament(310, 215, 44, "Left ornament"); Ornament(690, 215, 44, "Right ornament");
        p.R("Bow left loop", Blob(500, 95, 420, 50, 380, 85, 420, 130), "Bow").R("Bow right loop", Blob(500, 95, 580, 50, 620, 85, 580, 130), "Bow").R("Bow tails", "M490 100L450 190L485 178L500 110L515 178L550 190L510 100Z", "Bow").R("Bow knot", Circle(500, 95, 26), "Bow")
            .R("Left star", Soft(Star(240, 320, 40, 19), 5)).R("Right star", Soft(Star(595, 330, 34, 16), 5)).R("Middle star", Soft(Star(400, 330, 30, 14), 5));
        p.R("Candle", Rect(215, 690, 52, 112, 6), "Candle").R("Candle flame", Leaf(241, 690, 74, 40, -90), "Candle").R("Candle dish", Rect(180, 786, 122, 26, 12), "Candle");
        p.R("Gift box", Rect(650, 700, 150, 102, 6), "Gift").R("Gift ribbon", Rect(710, 700, 30, 102), "Gift").R("Gift bow", Leaf(725, 702, 74, 44, -145), "Gift").R("Gift bow", Leaf(725, 702, 74, 44, -35), "Gift");
        return p;

        void House(double x, double y, double s, string name) => p
            .R($"{name} walls", Rect(x - (50 * s), y, 100 * s, 120 * s), name).R($"{name} roof", Poly(x - (70 * s), y + 6, x, y - (72 * s), x + (70 * s), y + 6), name)
            .R($"{name} window", Rect(x - (18 * s), y + (26 * s), 36 * s, 36 * s), name);

        void VillageTree(double x, double y, double s, string name)
        {
            p.R($"{name} lower", Poly(x - (60 * s), y, x, y - (120 * s), x + (60 * s), y), name).R($"{name} upper", Poly(x - (44 * s), y - (64 * s), x, y - (165 * s), x + (44 * s), y - (64 * s)), name);
        }

        void Ornament(double x, double y, double r, string name)
        {
            p.Ink(Line(x, y - r - 40, x, y - r)).R($"{name} cap", Rect(x - 13, y - r - 16, 26, 22, 4), name).R(name, Circle(x, y, r), name)
                .R($"{name} band", Rect(x - r - 5, y - 13, (r * 2) + 10, 26).And(Circle(x, y, r)), name);
        }
    }

    private static ColoringPage FlowerMosaic()
    {
        var p = New("flower-mosaic", "Flower Mosaic", "patterns", "A round mosaic of petals, leaves and tiles");
        p.Back("Corners").R("Rim", Circle(500, 500, 475));
        for (var i = 0; i < 24; i++)
        {
            p.R($"Rim tiles {(char)('A' + (i % 3))}", Sector(500, 500, 424, 462, i * 15 + 1.2, (i * 15) + 13.8), "Rim");
        }

        p.R("Petal ground", Circle(500, 500, 412));
        for (var i = 0; i < 12; i++)
        {
            p.R(i % 2 == 0 ? $"Large petal {(i / 2) + 1}" : "Small outer petals", Petal(500, 500, i % 2 == 0 ? 246 : 226, i % 2 == 0 ? 150 : 100, i * 30, 150), "Outer petals");
        }

        for (var i = 0; i < 6; i++)
        {
            var (x, y) = At(500, 500, 330, i * 60);
            p.R($"Petal jewel {i + 1}", Ellipse(x, y, 40, 25, i * 60), "Outer petals");
        }

        p.R("Leaf ground", Circle(500, 500, 236));
        for (var i = 0; i < 12; i++)
        {
            p.R(i % 2 == 0 ? $"Arched leaf {(i / 2) + 1}" : "Little arched leaves", Leaf(500, 500, 228, i % 2 == 0 ? 78 : 60, i * 30), "Leaves");
        }

        for (var i = 0; i < 12; i++)
        {
            p.R(i % 2 == 0 ? "First ring tiles" : "Second ring tiles", Sector(500, 500, 88, 128, i * 30, (i * 30) + 30), "Ring");
        }

        p.R("Middle ring", Circle(500, 500, 88), "Middle");
        for (var i = 0; i < 8; i++)
        {
            p.R(i % 2 == 0 ? "Middle straight petals" : "Middle slanted petals", Petal(500, 500, 80, 44, i * 45), "Middle");
        }

        return p.R("Middle disk", Circle(500, 500, 34), "Middle");
    }

    private static ColoringPage OldTownGarden()
    {
        var p = New("old-town-garden", "Old Town Garden", "everyday", "A sunny courtyard with arches, shutters and flower pots");
        p.Back("Sky").R("Cloud", Cloud(490, 110, 190));
        p.R("Left house", Rect(-20, 120, 400, 640), "Left house").R("Left roof", "M-20 60H360L420 150H-20Z", "Left house").R("Right house", Rect(620, 190, 400, 570), "Right house").R("Right roof", "M640 120H1020V220H580Z", "Right house");
        p.R("Garden wall", Rect(380, 380, 240, 380), "Archway").R("Wall top", Rect(365, 350, 270, 44, 6), "Archway").R("Arch stones", "M410 760V560C410 420 590 420 590 560V760Z", "Archway").R("Garden beyond", "M440 760V565C440 465 560 465 560 565V760Z", "Archway")
            .R("Far tree", Circle(500, 585, 52), "Archway").R("Far trunk", Rect(488, 634, 24, 126), "Archway");
        Window(110, 210, "First"); Window(270, 210, "Second"); Window(760, 280, "Third"); Window(920, 280, "Fourth");
        p.R("Left door arch", "M90 760V560C90 450 250 450 250 560V760Z", "Left house").R("Left door", "M112 760V565C112 480 228 480 228 565V760Z", "Left house").R("Left door panels", Rect(128, 580, 36, 80, 6), "Left house").R("Left door panels", Rect(176, 580, 36, 80, 6), "Left house").Dot(214, 690, 7);
        p.R("Awning wide stripes", "M690 510H980L1020 610H650Z", "Shop").R("Awning narrow stripes", "M748 510H806L798 610H724Z", "Shop").R("Awning narrow stripes", "M864 510H922L946 610H872Z", "Shop").R("Shop window", Rect(690, 610, 280, 110, 6), "Shop").Ink(Line(830, 612, 830, 718));
        p.Ink(Curve(352, 760, 345, 640, 358, 520, 346, 400, 355, 290), 7);
        for (var i = 0; i < 6; i++)
        {
            p.R(i % 2 == 0 ? "Vine light leaves" : "Vine dark leaves", Leaf(352, 700 - (i * 78), 74, 46, i % 2 == 0 ? -20 : -160), "Vine");
        }

        p.R("Courtyard", "M-20 756H1020V1020H-20Z");
        string[] tones = ["Light cobbles", "Middle cobbles", "Dark cobbles"];
        for (var r = 0; r < 3; r++)
        {
            for (var c = 0; c < 9; c++)
            {
                p.R(tones[((r * 2) + c) % 3], Rect((c * 122) - 60 - (r % 2 * 58), 774 + (r * 82), 106, 66, 26), "Cobblestones");
            }
        }

        Planter(330, 850, 1.1, "Left planter"); Planter(690, 860, 1.15, "Right planter"); Planter(80, 880, .9, "Corner planter"); Planter(920, 885, .95, "Shop planter");
        return p;

        void Window(double x, double y, string name)
        {
            p.R($"{name} window", Rect(x - 34, y, 68, 130, 6), "Windows").Ink(Line(x, y, x, y + 130), 6).Ink(Line(x - 34, y + 62, x + 34, y + 62), 6)
                .R($"{name} shutters", Rect(x - 66, y - 4, 32, 138, 4), "Windows").R($"{name} shutters", Rect(x + 34, y - 4, 32, 138, 4), "Windows");
            p.R($"{name} window box", Rect(x - 52, y + 138, 104, 36, 6), "Windows");
            for (var i = 0; i < 4; i++)
            {
                p.R($"{name} window flowers", Circle(x - 39 + (i * 26), y + 130, 17), "Windows");
            }
        }

        void Planter(double x, double y, double s, string name)
        {
            for (var i = 0; i < 5; i++)
            {
                p.R($"{name} leaves", Leaf(x, y - (40 * s), 130 * s, 50 * s, -160 + (i * 35)), name);
            }

            foreach (var (dx, dy) in new (double, double)[] { (-48, -92), (48, -92), (0, -130) })
            {
                PagesClassic.Daisy(p, x + (dx * s), y + (dy * s), 44 * s, $"{name} blooms", $"{name} bloom middles", 6);
            }

            var pot = P("M-76 -44H76L54 84H-54Z").Place(x, y, s);
            p.R(name, pot, name).R($"{name} band", Rect(x - (90 * s), y, 180 * s, 34 * s).And(pot), name).R($"{name} rim", Rect(x - (84 * s), y - (60 * s), 168 * s, 30 * s, 6), name);
        }
    }
}
