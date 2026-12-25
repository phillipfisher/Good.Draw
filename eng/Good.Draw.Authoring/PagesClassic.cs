using SkiaSharp;
using static Good.Draw.Authoring.Shapes;

namespace Good.Draw.Authoring;

internal static class PagesClassic
{
    public static IEnumerable<ColoringPage> All() => [ButterflyMeadow(), GardenSnails(), SailboatBay(), WoodlandFox(), TeaInTheGarden(), OrchardPicnic(), AutumnPorch(), NightSky()];

    internal static void Daisy(ColoringPage p, double x, double y, double r, string petals, string middle, int count = 7)
    {
        for (var i = 0; i < count; i++)
        {
            p.R(petals, Petal(x, y, r, r * 4.4 / count, -90 + (i * 360.0 / count), r * .2));
        }

        p.R(middle, Circle(x, y, r * .36));
    }

    internal static void Mushroom(ColoringPage p, double x, double y, double s, string cap, string stem) => p
        .R(stem, P("M-24 0C-20 40 -34 80 -40 104Q0 124 40 104C34 80 20 40 24 0Z").Place(x, y, s))
        .R(cap, P("M-96 6C-96 -100 96 -100 96 6C50 34 -50 34 -96 6Z").Place(x, y, s))
        .Ink(Circle(x - (36 * s), y - (32 * s), 13 * s)).Ink(Circle(x + (24 * s), y - (40 * s), 17 * s));

    private static ColoringPage New(string id, string title, string category, string description) => new(id, title, "classic", category, description, 12);

    private static ColoringPage ButterflyMeadow()
    {
        var p = New("butterfly-meadow", "Butterfly Meadow", "animals", "A large butterfly over daisies and tall grass");
        p.Back("Sky").R("Hill", "M-20 740Q250 640 520 720T1020 680V1020H-20Z");
        var upper = P("M500 400C440 230 250 90 120 150C30 200 80 400 200 460C310 510 440 480 500 430Z");
        var lower = P("M500 440C400 470 230 480 210 590C200 700 330 750 410 680C470 625 495 530 500 470Z");
        p.R("Upper left wing", upper).R("Upper right wing", upper.Flip(500))
            .R("Lower left wing", lower).R("Lower right wing", lower.Flip(500))
            .R("Upper left spot", Ellipse(210, 280, 72, 92, -38)).R("Upper right spot", Ellipse(790, 280, 72, 92, 38))
            .R("Lower left spot", Ellipse(318, 610, 60, 52, -30)).R("Lower right spot", Ellipse(682, 610, 60, 52, 30))
            .R("Inner left panel", Blob(330, 300, 410, 380, 440, 430, 360, 420, 310, 360)).R("Inner right panel", Blob(330, 300, 410, 380, 440, 430, 360, 420, 310, 360).Flip(500))
            .R("Body", P("M500 330C540 330 545 420 535 520C528 610 515 660 500 670C485 660 472 610 465 520C455 420 460 330 500 330Z"))
            .R("Head", Circle(500, 310, 42))
            .Ink(Curve(482, 274, 460, 200, 400, 150)).Ink(Curve(518, 274, 540, 200, 600, 150)).Dot(398, 148, 11).Dot(602, 148, 11);
        for (var i = 0; i < 9; i++)
        {
            var x = 40 + (i * 118);
            p.R("Tall grass", P(FormattableString.Invariant($"M{x - 34} 1010Q{x - 20} 900 {x + (i % 2 == 0 ? 30 : -36)} {800 + (i * 37 % 60)}Q{x + 30} 920 {x + 34} 1010Z")));
        }

        (double X, double Y, string Name)[] flowers = [(170, 800, "Left"), (520, 860, "Middle"), (850, 790, "Right")];
        foreach (var f in flowers)
        {
            p.Ink(Curve(f.X, f.Y, f.X + 6, f.Y + 90, f.X, 1010));
            Daisy(p, f.X, f.Y, 92, $"{f.Name} daisy petals", $"{f.Name} daisy middle");
        }

        return p;
    }

    private static ColoringPage GardenSnails()
    {
        var p = New("garden-snails", "Garden Snails", "animals", "Two snails among mushrooms and leaves");
        p.Back("Sky").R("Ground", "M-20 640Q240 590 520 640T1020 620V1020H-20Z");
        p.R("Big leaf", Leaf(985, 640, 330, 200, -128)).Ink(Vein(985, 640, 330, -128));
        p.R("Small leaf", Leaf(700, 650, 220, 130, -70)).Ink(Vein(700, 650, 220, -70));
        Mushroom(p, 130, 520, 1.25, "Tall mushroom cap", "Tall mushroom stem");
        Snail(400, 600, 1.25, false, "Big");
        Mushroom(p, 905, 700, .9, "Small mushroom cap", "Small mushroom stem");
        Snail(640, 885, .8, true, "Little");
        p.R("Stones", Blob(80, 900, 130, 850, 210, 860, 250, 910, 200, 950, 110, 950))
            .R("Stones", Blob(235, 930, 280, 895, 340, 910, 350, 955, 290, 975, 240, 965))
            .R("Stones", Blob(880, 930, 920, 890, 980, 905, 990, 950, 930, 965));
        return p;

        void Snail(double x, double y, double s, bool flip, string name)
        {
            SKPath T(SKPath path) => path.Place(x, y, s, 0, flip);
            p.Ink(T(Curve(196, -50, 205, -110, 190, -160))).Ink(T(Curve(226, -50, 250, -100, 262, -150)));
            var (ex, ey) = flip ? (x - (190 * s), y - (164 * s)) : (x + (190 * s), y - (164 * s));
            var (fx, fy) = flip ? (x - (264 * s), y - (154 * s)) : (x + (264 * s), y - (154 * s));
            p.Dot(ex, ey, 13 * s).Dot(fx, fy, 13 * s);
            p.R($"{name} snail body", T(P("M-190 104C-150 40 60 60 130 30C160 10 150 -60 200 -66C250 -72 268 -20 240 20C200 90 150 104 60 104Z")));
            p.R($"{name} snail outer shell", T(Circle(-20, -30, 128)));
            p.R($"{name} snail middle shell", T(Circle(-6, -14, 84)));
            p.R($"{name} snail inner shell", T(Circle(-16, -20, 42)));
            p.Ink(T(Curve(212, 2, 226, 10, 240, 0)), 9);
        }
    }

    private static ColoringPage SailboatBay()
    {
        var p = New("sailboat-bay", "Sailboat Bay", "everyday", "A sailboat on rolling waves");
        var main = P("M470 130C520 300 520 480 505 610H180C300 480 400 320 470 130Z");
        var jib = P("M545 200C680 320 760 470 800 610H550C560 470 560 330 545 200Z");
        p.Back("Sky")
            .R("Sun", Circle(840, 140, 78))
            .R("Left cloud", Cloud(180, 190, 260)).R("Right cloud", Cloud(905, 330, 200))
            .R("Island", "M640 640Q700 520 800 540Q880 480 960 560Q1000 590 1020 640Z")
            .R("Far sea", "M-20 628H1020V1020H-20Z")
            .R("Main sail", main)
            .R("Main sail stripe", Rect(100, 380, 460, 86).And(main))
            .R("Main sail stripe", Rect(100, 530, 460, 40).And(main))
            .R("Front sail", jib)
            .R("Front sail panel", P("M530 470L820 430V640H530Z").And(jib))
            .R("Mast", Rect(508, 90, 26, 580, 10))
            .R("Flag", "M521 60L640 96L521 134Z")
            .R("Hull", "M130 660H860Q830 830 720 850H270Q160 830 130 660Z")
            .R("Hull stripe", P("M130 700H860V752H130Z").And(P("M130 660H860Q830 830 720 850H270Q160 830 130 660Z")))
            .R("Back wave", Wave(810, 34)).R("Middle wave", Wave(870, -34)).R("Front wave", Wave(935, 34));
        return p;

        static SKPath Wave(double y, double h) => P(FormattableString.Invariant($"M-40 {y}Q40 {y - h} 130 {y}T300 {y}T470 {y}T640 {y}T810 {y}T1040 {y}V1040H-40Z"));
    }

    private static ColoringPage WoodlandFox()
    {
        var p = New("woodland-fox", "Woodland Fox", "animals", "A fox curled up in the woods");
        p.Back("Sky");
        Pine(140, 520, 1.1, "Left pine");
        Pine(850, 520, 1.2, "Right pine");
        p.R("Forest floor", "M-20 600Q260 540 520 590T1020 570V1020H-20Z");
        for (var i = 0; i < 5; i++)
        {
            p.R("Left fern", Leaf(90, 830, 190 - (Math.Abs(i - 2) * 22), 62, -150 + (i * 32)));
            p.R("Right fern", Leaf(930, 800, 190 - (Math.Abs(i - 2) * 22), 62, -158 + (i * 32)));
        }

        var tail = P("M250 800C140 760 130 620 250 570C330 540 400 590 370 660C350 720 420 760 560 770C700 780 760 840 700 880C560 940 340 900 250 800Z");
        p.R("Body", Blob(260, 760, 300, 560, 450, 470, 640, 480, 770, 590, 800, 740, 720, 860, 500, 890, 330, 860))
            .R("Haunch", Blob(560, 640, 680, 610, 770, 690, 770, 800, 680, 850, 570, 830, 520, 740))
            .R("Tail", tail)
            .R("Tail tip", P("M100 540H330Q300 650 390 700Q250 740 130 740Z").And(tail))
            .R("Left ear", "M292 440L270 270Q360 300 420 390Z").R("Right ear", "M470 390Q530 290 620 270L600 440Z")
            .Ink("M315 390L310 320Q350 340 378 376", 9).Ink("M512 376Q540 340 582 320L576 390", 9)
            .R("Face", "M280 470C280 360 610 360 610 470C610 570 520 660 445 670C370 660 280 570 280 470Z")
            .R("Left cheek", P("M270 500C330 480 400 530 445 640V690H270Z").And(P("M280 470C280 360 610 360 610 470C610 570 520 660 445 670C370 660 280 570 280 470Z")))
            .R("Right cheek", P("M620 500C560 480 490 530 445 640V690H620Z").And(P("M280 470C280 360 610 360 610 470C610 570 520 660 445 670C370 660 280 570 280 470Z")))
            .Ink(Curve(340, 470, 365, 490, 392, 474)).Ink(Curve(498, 474, 525, 490, 550, 470)).Dot(445, 632, 22);
        PagesClassic.Mushroom(p, 180, 880, .75, "Left mushroom cap", "Left mushroom stem");
        PagesClassic.Mushroom(p, 850, 890, .8, "Right mushroom cap", "Right mushroom stem");
        return p;

        void Pine(double x, double y, double s, string name)
        {
            p.R("Pine trunks", Rect(x - (20 * s), y - 60, 40 * s, 110));
            for (var i = 2; i >= 0; i--)
            {
                var w = (75 + (i * 32)) * s;
                var top = y - ((410 - (i * 105)) * s);
                p.R(name, P(FormattableString.Invariant($"M{x} {top}Q{x + (w * .45)} {top + (110 * s)} {x + w} {top + (165 * s)}Q{x} {top + (205 * s)} {x - w} {top + (165 * s)}Q{x - (w * .45)} {top + (110 * s)} {x} {top}Z")));
            }
        }
    }

    private static ColoringPage TeaInTheGarden()
    {
        var p = New("tea-in-the-garden", "Tea in the Garden", "everyday", "A teapot, two cups and biscuits on a checked cloth");
        p.Back("Garden").R("Hedge", "M-20 330Q60 250 150 310Q240 220 340 300Q440 230 540 300Q640 220 740 300Q840 230 930 310Q980 270 1020 310V560H-20Z");
        var cloth = Rect(-20, 540, 1040, 480);
        p.R("Tablecloth", cloth);
        for (var r = 0; r < 3; r++)
        {
            for (var c = 0; c < 6; c++)
            {
                if ((r + c) % 2 == 0)
                {
                    p.R("Cloth checks", Rect((c * 170) - 10, 540 + (r * 155), 170, 155));
                }
            }
        }

        p.Ink(Curve(845, 420, 850, 330, 835, 250)).Ink(Curve(850, 420, 880, 340, 915, 300)).Ink(Curve(842, 420, 800, 360, 765, 320));
        Daisy(p, 835, 215, 70, "Tall flower petals", "Tall flower middle", 6);
        Daisy(p, 925, 285, 58, "Right flower petals", "Right flower middle", 6);
        Daisy(p, 752, 305, 58, "Left flower petals", "Left flower middle", 6);
        p.R("Vase", "M790 410H900C880 470 930 510 925 580Q920 650 845 650Q770 650 765 580C760 510 810 470 790 410Z");
        p.R("Teapot handle", P("M250 430C90 380 60 620 260 620L262 565C150 570 160 450 252 482Z"))
            .R("Teapot spout", "M560 580C640 560 620 430 700 400L740 440C690 480 700 640 560 660Z")
            .R("Teapot", "M230 520C230 360 590 360 590 520C590 650 520 710 410 710C300 710 230 650 230 520Z")
            .R("Teapot band", P("M200 500Q410 570 620 500V576Q410 646 200 576Z").And(P("M230 520C230 360 590 360 590 520C590 650 520 710 410 710C300 710 230 650 230 520Z")))
            .R("Teapot lid", "M320 412C320 330 500 330 500 412Q410 440 320 412Z").R("Teapot knob", Circle(410, 325, 32));
        Cup(230, 850, "Left"); Cup(735, 850, "Right");
        p.R("Plate", Ellipse(485, 905, 128, 46));
        (double X, double Y)[] biscuits = [(430, 880), (538, 880), (485, 850)];
        foreach (var (x, y) in biscuits)
        {
            p.R("Biscuits", Circle(x, y, 48)).Dot(x - 15, y - 10, 6).Dot(x + 14, y - 6, 6).Dot(x, y + 14, 6);
        }

        return p;

        void Cup(double x, double y, string name) => p
            .R($"{name} saucer", Ellipse(x, y + 74, 165, 40))
            .R($"{name} cup", P(FormattableString.Invariant($"M{x + 88} {y - 40}C{x + 180} {y - 60} {x + 170} {y + 50} {x + 62} {y + 40}L{x + 70} {y + 6}C{x + 120} {y + 10} {x + 130} {y - 20} {x + 84} {y - 12}Z")))
            .R($"{name} cup", P(FormattableString.Invariant($"M{x - 104} {y - 66}H{x + 104}C{x + 104} {y + 30} {x + 60} {y + 76} {x} {y + 76}C{x - 60} {y + 76} {x - 104} {y + 30} {x - 104} {y - 66}Z")))
            .R($"{name} tea", Ellipse(x, y - 66, 104, 28));
    }

    private static ColoringPage OrchardPicnic()
    {
        var p = New("orchard-picnic", "Orchard Picnic", "nature", "An apple tree beside a picnic blanket");
        p.Back("Sky")
            .R("Sun", Circle(885, 130, 72)).R("Clouds", Cloud(660, 200, 220)).R("Clouds", Cloud(900, 320, 160))
            .R("Far hill", "M-20 560Q200 420 480 520Q760 400 1020 500V1020H-20Z")
            .R("Middle hill", "M-20 640Q300 560 560 620T1020 590V1020H-20Z")
            .R("Orchard grass", "M-20 740Q300 690 600 730T1020 710V1020H-20Z")
            .R("Tree trunk", "M250 520C262 640 250 730 190 800H400C350 730 338 640 350 520Z")
            .R("Tree top", Blob(300, 60, 430, 90, 500, 180, 560, 290, 520, 430, 420, 510, 300, 540, 170, 510, 70, 430, 40, 290, 95, 170, 180, 85));
        (double X, double Y)[] apples = [(180, 230), (320, 160), (440, 260), (290, 330), (150, 390), (420, 410)];
        for (var i = 0; i < apples.Length; i++)
        {
            var (x, y) = apples[i];
            p.Ink(Line(x, y - 40, x + 8, y - 66)).R("Tree apples", Circle(x, y, 44));
        }

        p.R("Blanket", "M430 790L900 760L980 940L470 975Z")
            .R("Blanket stripes", "M520 784L614 778L660 962L560 969Z").R("Blanket stripes", "M720 771L812 766L868 948L770 955Z")
            .R("Basket handle", P("M620 740C620 560 850 560 850 740L815 740C815 610 655 610 655 740Z"))
            .R("Basket", "M590 730H880L855 880Q850 900 830 900H640Q620 900 615 880Z")
            .R("Basket band", "M602 790H869L862 838H609Z")
            .R("Basket cloth", "M600 730Q660 690 735 720Q810 690 872 730L830 780L735 748L650 785Z")
            .R("Picnic apple", Circle(530, 880, 46)).Ink(Line(530, 836, 540, 808));
        return p;
    }

    private static ColoringPage AutumnPorch()
    {
        var p = New("autumn-porch", "Autumn Porch", "seasons", "Pumpkins and flower pots by a front door");
        p.Back("Wall").Ink(Line(-10, 130, 1010, 130), 9).Ink(Line(-10, 270, 1010, 270), 9).Ink(Line(-10, 410, 1010, 410), 9).Ink(Line(-10, 550, 1010, 550), 9)
            .R("Door frame", Rect(310, 40, 380, 690, 10)).R("Door", Rect(350, 82, 300, 650, 6))
            .R("Upper door panels", Rect(385, 330, 104, 150, 8)).R("Upper door panels", Rect(511, 330, 104, 150, 8))
            .R("Lower door panels", Rect(385, 520, 104, 150, 8)).R("Lower door panels", Rect(511, 520, 104, 150, 8))
            .R("Door window", "M385 280V200Q385 120 500 120Q615 120 615 200V280Z").Dot(628, 500, 11)
            .R("Porch lamp", Rect(205, 200, 72, 120, 20)).Ink(Line(241, 200, 241, 160))
            .R("Porch step", Rect(-20, 715, 1040, 70)).R("Outer floorboards", Rect(-20, 785, 1040, 80)).R("Middle floorboard", Rect(-20, 865, 1040, 80)).R("Outer floorboards", Rect(-20, 945, 1040, 80));
        Pot(120, 560, "Left"); Pot(880, 560, "Right");
        Pumpkin(300, 850, 1.15, "Big"); Pumpkin(720, 870, .95, "Round"); Pumpkin(500, 905, .7, "Little");
        for (var i = 0; i < 5; i++)
        {
            p.R("Leaf pile", Leaf(900, 960, 135, 78, -172 + (i * 40)));
            p.R("Fallen leaves", Leaf(85, 965, 110, 64, -172 + (i * 40)));
        }

        return p;

        void Pot(double x, double y, string name)
        {
            for (var i = 0; i < 7; i++)
            {
                p.R($"{name} pot leaves", Leaf(x, y + 60, 160, 74, -170 + (i * 26.7)));
            }

            foreach (var (dx, dy) in new (double, double)[] { (-68, 0), (66, -6), (0, -62) })
            {
                Daisy(p, x + dx, y + dy, 54, $"{name} pot blooms", "Bloom middles", 8);
            }

            p.R($"{name} pot", FormattableString.Invariant($"M{x - 92} {y + 74}H{x + 92}L{x + 68} {y + 232}H{x - 68}Z")).R($"{name} pot rim", Rect(x - 108, y + 48, 216, 50, 12));
        }

        void Pumpkin(double x, double y, double s, string name)
        {
            p.R("Pumpkin stems", P("M-16 -84Q-26 -130 14 -146L34 -118Q14 -112 18 -84Z").Place(x, y, s))
                .R($"{name} pumpkin sides", Ellipse(x - (74 * s), y, 72 * s, 88 * s)).R($"{name} pumpkin sides", Ellipse(x + (74 * s), y, 72 * s, 88 * s))
                .R($"{name} pumpkin middle", Ellipse(x, y, 66 * s, 98 * s));
        }
    }

    private static ColoringPage NightSky()
    {
        var p = New("night-sky", "Night Sky", "nature", "Moon, ringed planet and stars over the hills");
        p.Back("Night")
            .R("Moon", Crescent(240, 240, 165, -20));
        p.R("Planet ring", Ellipse(720, 300, 230, 62, -18))
            .R("Ring gap", Ellipse(720, 300, 168, 32, -18))
            .R("Planet", Circle(720, 300, 122))
            .R("Planet stripe", P("M560 300Q720 370 880 250V310Q720 440 560 360Z").And(Circle(720, 300, 122)))
            .R("Planet ring", Ellipse(720, 300, 230, 62, -18).Minus(Ellipse(720, 300, 168, 32, -18)).And(P("M480 385L960 230V460H480Z")));
        (double X, double Y, double R, string Name)[] stars = [(480, 130, 62, "Top star"), (130, 520, 58, "Left star"), (420, 460, 74, "Big star"), (900, 520, 62, "Right star"), (905, 90, 46, "Corner star"), (620, 560, 44, "Small star")];
        foreach (var s in stars)
        {
            p.R(s.Name, Soft(Star(s.X, s.Y, s.R, s.R * .5), 10));
        }

        p.Ink(Line(175, 512, 352, 478), 7).Ink(Line(492, 485, 582, 545), 7);
        p.R("Left cloud", Cloud(250, 690, 300)).R("Right cloud", Cloud(800, 700, 260))
            .R("Far hills", "M-20 760Q150 640 330 730Q520 620 700 730Q860 650 1020 730V1020H-20Z")
            .R("Middle hills", "M-20 850Q220 750 480 840T1020 820V1020H-20Z")
            .R("Near hills", "M-20 940Q300 860 560 930T1020 910V1020H-20Z");
        return p;
    }
}
