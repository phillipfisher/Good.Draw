using static Good.Draw.Authoring.Shapes;

namespace Good.Draw.Authoring;

internal static class PagesSimple
{
    private const double Bold = 18;

    public static IEnumerable<ColoringPage> All() => [BusyBee(), HappyWhale(), AppleBasket(), LittleTurtle(), RainbowClouds(), CozyHouse(), BigSunflower(), SnowyFriend()];

    private static ColoringPage New(string id, string title, string category, string description) => new(id, title, "simple", category, description, Bold);

    private static ColoringPage BusyBee()
    {
        var p = New("busy-bee", "Busy Bee", "animals", "A big smiling bee above a flower");
        var body = Ellipse(470, 460, 255, 185, -8);
        p.Back("Sky")
            .R("Grass", "M-20 850Q180 800 400 846T800 846T1020 830V1020H-20Z")
            .Ink(Curve(845, 690, 845, 800, 838, 900))
            .R("Leaf", Leaf(840, 860, 130, 90, -150));
        for (var i = 0; i < 6; i++)
        {
            p.R("Flower petals", Petal(845, 660, 118, 84, -90 + (i * 60), 24));
        }

        p.R("Flower middle", Circle(845, 660, 42))
            .R("Left wing", Ellipse(385, 225, 105, 160, -24))
            .R("Right wing", Ellipse(575, 215, 105, 160, 20))
            .R("Body", body)
            .R("Stripes", Rect(300, 200, 82, 520).And(body))
            .R("Stripes", Rect(462, 200, 82, 520).And(body))
            .R("Face", Circle(700, 430, 138))
            .Ink(Curve(650, 305, 640, 240, 600, 195)).Dot(598, 192, 17)
            .Ink(Curve(745, 303, 775, 240, 830, 215)).Dot(832, 213, 17)
            .Face(712, 415, 96, 15)
            .Ink(Curve(212, 480, 180, 500, 150, 498));
        return p;
    }

    private static ColoringPage HappyWhale()
    {
        var p = New("happy-whale", "Happy Whale", "animals", "A friendly whale splashing in the sea");
        var whale = P("M110 570C110 400 270 315 450 318C630 322 690 440 770 470C820 488 838 450 842 400L925 410C945 640 800 805 530 808C270 810 110 730 110 570Z");
        p.Back("Sky")
            .R("Sun", Circle(870, 120, 82))
            .R("Left splash", Leaf(385, 300, 190, 120, -125))
            .R("Right splash", Leaf(400, 300, 190, 120, -55))
            .R("Sea", "M-20 650Q90 600 200 650T420 650T640 650T860 650T1020 640V1020H-20Z")
            .R("Whale", whale)
            .R("Left tail", Blob(890, 440, 800, 420, 715, 350, 730, 285, 830, 300, 893, 375))
            .R("Right tail", Blob(880, 440, 878, 370, 905, 280, 965, 255, 988, 330, 950, 415))
            .R("Tummy", P("M120 600C300 690 560 700 760 640C760 800 640 840 480 840C250 840 120 720 120 600Z").And(whale))
            .R("Flipper", Blob(500, 620, 590, 640, 640, 740, 610, 800, 540, 770, 490, 700))
            .Dot(270, 520, 20)
            .Ink(Curve(205, 600, 250, 640, 320, 635));
        return p;
    }

    private static ColoringPage AppleBasket()
    {
        var p = New("apple-basket", "Apple Basket", "everyday", "Three large apples in a woven basket");
        p.Back("Background")
            .R("Table", "M-20 800H1020V1020H-20Z")
            .R("Handle", P("M170 560C170 40 830 40 830 560L750 560C750 150 250 150 250 560Z"));
        Apple(305, 440, 1, "Left apple", "Left leaf");
        Apple(695, 440, 1, "Right apple", "Right leaf");
        Apple(500, 395, 1.12, "Middle apple", "Middle leaf");
        var basket = P("M130 545H870L800 880Q790 910 750 910H250Q210 910 200 880Z");
        p.R("Basket", basket)
            .R("Basket bands", Rect(100, 640, 800, 78).And(basket))
            .R("Basket bands", Rect(100, 790, 800, 70).And(basket))
            .R("Basket rim", Rect(100, 520, 800, 75, 36));
        return p;

        void Apple(double x, double y, double s, string apple, string leaf) => p
            .Ink(Curve(x, y - (105 * s), x + 8, y - (150 * s), x + 26, y - (182 * s)))
            .R(leaf, Leaf(x + 12, y - (118 * s), 128 * s, 92, -22))
            .R(apple, P("M0 -100C-50 -135 -140 -110 -140 0C-140 100 -70 150 0 135C70 150 140 100 140 0C140 -110 50 -135 0 -100Z").Place(x, y, s));
    }

    private static ColoringPage LittleTurtle()
    {
        var p = New("little-turtle", "Little Turtle", "animals", "A turtle walking on the grass");
        var shell = P("M170 640C170 400 300 250 480 250C660 250 790 400 790 640Z");
        p.Back("Sky")
            .R("Grass", "M-20 800Q250 760 500 800T1020 790V1020H-20Z")
            .R("Tail", Leaf(200, 640, 140, 90, 160))
            .R("Feet", Rect(240, 600, 145, 230, 62))
            .R("Feet", Rect(570, 600, 145, 230, 62))
            .R("Head", P("M700 640C760 640 750 520 760 450C770 350 960 350 960 470C960 570 880 570 860 620C840 700 780 720 700 710Z"))
            .R("First shell patch", shell)
            .R("Second shell patch", P("M345 200H620V660H345Z").And(shell))
            .R("Third shell patch", P("M620 200H900V660H620Z").And(shell))
            .R("Top shell patch", P("M300 200H660V400Q480 470 300 400Z").And(shell))
            .R("Shell rim", Rect(130, 600, 700, 88, 44))
            .Dot(875, 440, 18)
            .Ink(Curve(880, 510, 915, 520, 940, 500));
        return p;
    }

    private static ColoringPage RainbowClouds()
    {
        var p = New("rainbow-clouds", "Rainbow Clouds", "nature", "A rainbow between two clouds under the sun");
        p.Back("Sky").R("Sun", Circle(500, 700, 112)).Face(500, 685, 84, 13);
        string[] bands = ["Outer band", "Second band", "Third band", "Fourth band", "Inner band"];
        for (var i = 0; i < 5; i++)
        {
            p.R(bands[i], Sector(500, 740, 410 - (i * 58), 468 - (i * 58), 180, 360));
        }

        return p.R("Left cloud", Cloud(215, 880, 430)).R("Right cloud", Cloud(805, 880, 430));
    }

    private static ColoringPage CozyHouse()
    {
        var p = New("cozy-house", "Cozy House", "everyday", "A small cottage beside a round tree");
        p.Back("Sky")
            .R("Lawn", "M-20 790Q300 740 600 785T1020 770V1020H-20Z")
            .R("Tree trunk", Rect(812, 560, 66, 260, 10))
            .R("Tree", Blob(845, 270, 940, 330, 965, 450, 920, 580, 845, 620, 770, 580, 725, 450, 750, 330))
            .R("Chimney", Rect(505, 170, 92, 230, 6))
            .R("Walls", Rect(130, 440, 520, 400, 6))
            .R("Roof", P("M60 460L390 170L720 460Z"))
            .R("Door", P("M320 838V640Q320 580 390 580Q460 580 460 640V838Z")).Dot(430, 725, 11)
            .R("Left window", Rect(172, 540, 112, 124, 6))
            .R("Right window", Rect(496, 540, 112, 124, 6))
            .Ink(Line(228, 546, 228, 658), 12).Ink(Line(552, 546, 552, 658), 12);
        return p;
    }

    private static ColoringPage BigSunflower()
    {
        var p = New("big-sunflower", "Big Sunflower", "nature", "One tall sunflower with two leaves");
        p.Back("Sky")
            .R("Stem", P("M472 520H528L534 1020H466Z"))
            .R("Left leaf", Leaf(480, 890, 330, 190, -160)).Ink(Vein(480, 890, 330, -160))
            .R("Right leaf", Leaf(520, 840, 330, 190, -22)).Ink(Vein(520, 840, 330, -22));
        string[] names = ["Top petal", "Upper right petal", "Lower right petal", "Bottom petal", "Lower left petal", "Upper left petal"];
        for (var i = 0; i < 6; i++)
        {
            p.R(names[i], Petal(500, 380, 330, 230, -90 + (i * 60), 40));
        }

        return p.R("Flower middle", Circle(500, 380, 135)).Face(500, 365, 96, 13);
    }

    private static ColoringPage SnowyFriend()
    {
        var p = New("snowy-friend", "Snowy Friend", "seasons", "A snow friend with a cap, scarf and mittens");
        p.Back("Sky")
            .R("Snow", "M-20 800Q200 720 480 790T1020 760V1020H-20Z")
            .Ink(Line(290, 600, 185, 500)).Ink(Line(710, 600, 815, 500))
            .R("Mittens", Blob(205, 520, 130, 510, 95, 440, 130, 390, 185, 400, 200, 440, 235, 430, 250, 470))
            .R("Mittens", Blob(795, 520, 870, 510, 905, 440, 870, 390, 815, 400, 800, 440, 765, 430, 750, 470))
            .R("Body", Ellipse(500, 710, 245, 220))
            .R("Head", Circle(500, 385, 172))
            .R("Scarf", P("M340 500Q500 590 660 500L684 566Q500 662 316 566Z"))
            .R("Scarf end", P("M560 590L650 570L684 760L590 775Z"))
            .R("Cap", P("M345 305C345 80 655 80 655 305Z"))
            .R("Cap edge", Rect(318, 262, 364, 78, 38))
            .R("Pompom", Circle(500, 110, 52))
            .Face(500, 392, 118, 15)
            .Dot(500, 720, 15).Dot(500, 800, 15);
        return p;
    }
}
