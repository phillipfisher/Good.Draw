using System.Globalization;
using Good.Draw.Core;

namespace Good.Draw.Authoring;

/// <summary>Twelve lessons on a 1536-unit square. Every step only adds shapes.</summary>
internal static class Lessons
{
    public static IEnumerable<(Lesson Lesson, string Tier, string Description)> All() =>
    [
        L("round-sun", "Sunny Day", 0, "A smiling sun with rays",
            S("Draw one big circle near the middle.", C(768, 768, 270, "#F7CF42")),
            S("Add eight short rays around it.", [.. Enumerable.Range(0, 8).Select(i => Ray(768, 768, 350, 480, i * 45))]),
            S("Add two dot eyes and a smiling curve.", Dot(675, 720, 24), Dot(861, 720, 24), P("M640 840Q768 970 896 840")),
            S("Add color and a little cloud if you like.", P("M1080 1310C1000 1310 1000 1200 1085 1195C1090 1110 1210 1095 1245 1160C1320 1130 1390 1200 1355 1255C1390 1290 1360 1310 1320 1310Z", "#E7F4FB"))),
        L("little-fish", "Little Fish", 0, "A fish with bubbles",
            S("Draw a wide oval for the body.", E(700, 800, 400, 260, "#F28A35")),
            S("Add a triangle tail at one end.", P("M1085 800L1370 600V1000Z", "#F7CF42")),
            S("Draw a small eye and curving gill.", Dot(480, 730, 30), P("M620 620Q730 800 620 980")),
            S("Add a fin and a few bubbles.", P("M760 800Q900 720 960 830Q880 910 760 850Z", "#F7CF42"), C(250, 520, 46), C(190, 380, 34), C(290, 270, 24))),
        L("flower-bloom", "Flower Bloom", 0, "A flower with six petals and two leaves",
            S("Draw a small circle near the top.", C(768, 520, 110, "#F7CF42")),
            S("Draw six round petals around it.", [.. Enumerable.Range(0, 6).Select(i => Round(768, 520, 230, 118, i * 60 + 30, "#F184AD"))]),
            S("Add a long stem and two leaves.", P("M768 872Q790 1100 768 1400"), P("M775 1180Q960 1000 1130 1060Q1010 1230 775 1180Z", "#38A65D"), P("M770 1290Q600 1110 420 1170Q540 1340 770 1290Z", "#38A65D")),
            S("Color your flower any way you like.", P("M170 1400H1366"))),
        L("tiny-rocket", "Tiny Rocket", 0, "A rocket with a flame and a star",
            S("Draw a tall oval with a pointed top.", P("M768 170C980 370 1000 760 920 1080H616C536 760 556 370 768 170Z", "#F4E7CB")),
            S("Add two simple fins near the base.", P("M590 830L390 1080V1200L616 1080Z", "#E84E4D"), P("M946 830L1146 1080V1200L920 1080Z", "#E84E4D")),
            S("Draw a round window and base line.", C(768, 560, 104, "#63C5E8"), P("M590 940H946")),
            S("Add a flame and a star.", P("M660 1090Q640 1260 768 1430Q896 1260 876 1090Z", "#F28A35"), Star(300, 420, 110, 48, "#F7CF42"))),

        L("sleepy-cat", "Sleepy Cat", 1, "A cat curled up asleep",
            S("Draw a round face.", E(500, 660, 270, 240, "#F7B28F")),
            S("Add two triangle ears with inner triangles.", P("M275 525L270 290L445 430", "#F7B28F"), P("M555 430L730 290L725 525", "#F7B28F"), P("M320 455L316 365L390 425Z", "#F184AD"), P("M610 425L684 365L680 455Z", "#F184AD")),
            S("Draw closed curved eyes and a little nose.", P("M350 650Q400 705 450 650"), P("M550 650Q600 705 650 650"), P("M475 730H525L500 762Z", "#F184AD"), P("M500 762Q470 815 430 790"), P("M500 762Q530 815 570 790")),
            S("Add a big curled body and two paws.", P("M740 560C1050 420 1400 620 1400 900C1400 1160 1120 1240 800 1220H420C300 1220 300 1090 420 1090Q440 1000 400 880", "#F7B28F") with { Behind = true }, P("M420 1090H600"), P("M640 1220C520 1220 530 1110 640 1110H760")),
            S("Add a curled tail and a few whiskers.", P("M1390 960C1500 1240 1200 1370 900 1330C800 1310 810 1220 900 1225C1100 1250 1290 1200 1320 1080", "#F4E7CB"), P("M300 720L130 690"), P("M300 770L140 800"), P("M700 720L870 690"), P("M700 770L860 800"))),
        L("garden-turtle", "Garden Turtle", 1, "A turtle walking through grass",
            S("Draw a wide shell dome and curved base.", P("M280 920C280 560 480 400 720 400C960 400 1160 560 1160 920Q720 1000 280 920Z", "#38A65D")),
            S("Add a round head and neck.", P("M1150 850Q1190 780 1180 720C1150 560 1410 540 1420 700C1425 810 1350 830 1310 840Q1270 950 1150 930", "#A5C94B")),
            S("Draw four little feet and a short tail.", P("M360 938V1080Q360 1130 420 1130Q480 1130 480 1080V955", "#A5C94B"), P("M530 960V1080Q530 1130 590 1130Q650 1130 650 1080V966", "#A5C94B"), P("M800 966V1080Q800 1130 860 1130Q920 1130 920 1080V958", "#A5C94B"), P("M980 952V1080Q980 1130 1040 1130Q1100 1130 1100 1080V932", "#A5C94B"), P("M284 890L160 950L290 922", "#A5C94B")),
            S("Divide the shell into five broad shapes.", P("M560 570L720 510L880 570L840 760H600Z", "#A5C94B"), P("M560 570L430 520"), P("M880 570L1010 520"), P("M600 760L500 950"), P("M840 760L940 950")),
            S("Add eyes, a smile and grass.", Dot(1310, 680, 22), P("M1330 770Q1370 780 1395 745"), P("M90 1130H1446"), P("M200 1130L170 1040"), P("M220 1130L240 1030"), P("M1240 1130L1220 1040"), P("M1262 1130L1290 1030"))),
        L("sail-the-sea", "Sail the Sea", 1, "A sailboat on curvy waves",
            S("Draw a broad boat hull.", P("M320 960H1216Q1180 1200 1020 1200H520Q360 1200 320 960Z", "#365CC4")),
            S("Draw a straight mast above the center.", P("M768 960V240")),
            S("Add two triangular sails and a small pennant.", P("M735 320V890H390Q640 640 735 320Z", "#F7CF42"), P("M805 420Q1000 620 1100 890H805Z", "#F184AD"), P("M768 240L930 290L768 340Z", "#E84E4D")),
            S("Add a hull stripe and curvy waves.", P("M336 1040H1200"), P("M100 1250Q220 1170 340 1250T580 1250T820 1250T1060 1250T1300 1250"), P("M200 1360Q320 1280 440 1360T680 1360T920 1360T1160 1360")),
            S("Draw a cloud and color the sails.", P("M190 560C110 560 110 450 195 445C200 360 320 345 355 410C430 380 500 450 465 505C500 540 470 560 430 560Z", "#E7F4FB"))),
        L("hot-air-balloon", "Hot Air Balloon", 1, "A balloon with a basket",
            S("Draw a large rounded balloon tapering toward the bottom.", P("M768 160C1060 160 1210 380 1170 610C1130 790 960 880 900 1000H636C576 880 406 790 366 610C326 380 476 160 768 160Z", "#E84E4D")),
            S("Add two curved vertical panel lines.", P("M768 160C560 330 560 720 710 1000"), P("M768 160C976 330 976 720 826 1000")),
            S("Draw a small basket below.", P("M640 1180H896L870 1360Q865 1390 830 1390H706Q671 1390 666 1360Z", "#A46B47")),
            S("Connect basket and balloon with four ropes.", P("M650 1000L655 1180"), P("M730 1000L728 1180"), P("M806 1000L808 1180"), P("M886 1000L881 1180")),
            S("Add a distant cloud and playful hanging pennant.", P("M1130 1200C1060 1200 1060 1105 1133 1100C1138 1028 1240 1015 1270 1070C1334 1045 1394 1105 1364 1152C1394 1182 1368 1200 1334 1200Z", "#E7F4FB"), P("M640 1240L470 1270L640 1310", "#F7CF42"))),

        L("songbird-branch", "Songbird on a Branch", 2, "A songbird among leaves and a blossom",
            S("Draw an oval body tilted slightly upward.", P("M430 900C420 700 640 520 860 560C1040 600 1060 800 940 920C800 1060 450 1070 430 900Z", "#63C5E8")),
            S("Add a small round head and pointed beak.", C(960, 480, 170, "#63C5E8"), P("M1118 430L1290 480L1122 530Z", "#F28A35")),
            S("Draw a sweeping wing and tapered tail.", P("M800 690C640 640 480 760 380 960C560 980 780 920 800 690Z", "#365CC4"), P("M450 960L150 1130L230 1190L560 1025", "#365CC4")),
            S("Add three feather arcs and a round eye.", P("M720 750Q650 850 520 890"), P("M660 720Q590 800 470 850"), P("M760 800Q700 900 600 930"), Dot(1010, 450, 25)),
            S("Draw a curved branch and two claw shapes.", P("M90 1290Q500 1130 900 1180T1450 1080"), P("M700 1030V1160"), P("M640 1180Q700 1130 760 1172"), P("M830 1005V1165"), P("M770 1176Q830 1125 890 1178")),
            S("Add leaves and a blossom beside the bird.", P("M1130 1160Q1160 1010 1310 990Q1290 1140 1130 1160Z", "#38A65D"), P("M1100 1175Q1210 1230 1220 1360Q1090 1330 1100 1175Z", "#38A65D"), P("M330 1200Q300 1330 400 1400Q470 1290 330 1200Z", "#38A65D"), Round(250, 760, 72, 44, 0, "#F184AD"), Round(250, 760, 72, 44, 72, "#F184AD"), Round(250, 760, 72, 44, 144, "#F184AD"), Round(250, 760, 72, 44, 216, "#F184AD"), Round(250, 760, 72, 44, 288, "#F184AD"), C(250, 760, 34, "#F7CF42"), P("M250 880Q230 1050 280 1215"))),
        L("woodland-cottage", "Woodland Cottage", 2, "A cottage with a path and a tree",
            S("Draw a wide rectangle and angled roof.", P("M240 760H900V1160H240Z", "#F4E7CB"), P("M300 480H840L960 760H180Z", "#E84E4D")),
            S("Add roof overhang, door and two windows.", P("M160 760H980V800H160Z", "#A46B47"), P("M500 1160V960Q500 890 570 890Q640 890 640 960V1160Z", "#38A65D"), P("M310 890H430V1030H310Z", "#63C5E8"), P("M710 890H830V1030H710Z", "#63C5E8")),
            S("Draw a chimney and broad roof tiles.", P("M690 480V350H790V480", "#A46B47"), P("M262 570H878"), P("M222 665H920"), P("M420 480V570"), P("M570 480V570"), P("M720 480V570"), P("M350 570V665"), P("M500 570V665"), P("M650 570V665"), P("M800 570V665")),
            S("Add a path and two rounded shrubs.", P("M500 1160Q470 1280 330 1400"), P("M640 1160Q680 1290 640 1400"), P("M250 1160C130 1160 120 1040 210 1030C250 960 380 980 390 1060C460 1090 440 1160 390 1160Z", "#A5C94B"), P("M760 1160C690 1160 690 1070 760 1060C790 990 920 1000 930 1070C1000 1090 990 1160 930 1160Z", "#A5C94B")),
            S("Draw a tree with layered boughs beside the house.", P("M1170 1160V1050H1240V1160", "#A46B47"), P("M1205 760L1420 1060Q1205 1110 990 1060Z", "#38A65D"), P("M1205 560L1380 830Q1205 880 1030 830Z", "#38A65D"), P("M1205 350L1335 600Q1205 645 1075 600Z", "#38A65D")),
            S("Add individual flowers and window details.", P("M370 890V1030"), P("M310 960H430"), P("M770 890V1030"), P("M710 960H830"), Dot(612, 1040, 13), Bud(800, 1290), Bud(920, 1340), Bud(1050, 1280), Bud(190, 1290))),
        L("desert-cactus", "Desert Cactus", 2, "Cacti before hills and a low sun",
            S("Draw a tall rounded cactus trunk.", P("M660 1240V420Q660 300 768 300Q876 300 876 420V1240", "#38A65D")),
            S("Add an upward curving arm on each side.", P("M660 900H560Q430 900 430 770V640Q430 570 490 570Q550 570 550 640V750Q550 780 580 780H660", "#38A65D"), P("M876 800H960Q990 800 990 770V560Q990 490 1050 490Q1110 490 1110 560V800Q1110 920 990 920H876", "#38A65D")),
            S("Draw two shorter cacti behind it.", P("M200 1240V960Q200 880 270 880Q340 880 340 960V1240", "#A5C94B"), P("M1200 1240V1010Q1200 930 1270 930Q1340 930 1340 1010V1240", "#A5C94B")),
            S("Add broad rib lines and sparse tiny ink spines.", P("M735 390V1220"), P("M801 390V1220"), P("M490 650V790"), P("M1050 570V800"), P("M270 960V1220"), P("M1270 1010V1220"), P("M690 560H650"), P("M690 1040H650"), P("M846 640H886"), P("M846 1080H886")),
            S("Draw a little flower on the tallest arm.", Round(1050, 440, 62, 38, 180, "#F184AD"), Round(1050, 440, 62, 38, 240, "#F184AD"), Round(1050, 440, 62, 38, 300, "#F184AD"), Round(1050, 440, 62, 38, 0, "#F184AD"), C(1050, 440, 32, "#F7CF42")),
            S("Add layered hills and a low sun.", P("M80 1240H1456"), P("M80 1130Q140 1080 200 1100"), P("M340 1050Q500 960 660 1060"), P("M876 1060Q1040 980 1200 1080"), P("M1340 1080Q1400 1060 1456 1100"), C(250, 480, 110, "#F28A35"))),
        L("butterfly-study", "Butterfly Study", 2, "A patterned butterfly with open wings",
            S("Draw a slim oval body at the center.", E(768, 800, 58, 300, "#A46B47")),
            Pair("Add two high broad symmetrical wing lobes.", "M712 740C640 460 340 230 190 330C60 430 180 760 400 830C540 870 680 850 712 800Z", "#935AC1"),
            Pair("Add two smaller lower wings.", "M715 850C560 850 330 900 320 1060C310 1230 520 1290 630 1180C700 1100 730 990 720 900Z", "#F184AD"),
            Pair("Split each wing with sweeping internal arcs.", ["M705 770C560 700 400 560 330 350", "M690 880C580 960 500 1060 480 1228"]),
            S("Add broad oval spots inside the lobes.", E(285, 500, 62, 88, "#F7CF42"), E(1251, 500, 62, 88, "#F7CF42"), E(500, 740, 82, 40, "#63C5E8"), E(1036, 740, 82, 40, "#63C5E8"), E(420, 1070, 48, 58, "#F7CF42"), E(1116, 1070, 48, 58, "#F7CF42")),
            Pair("Add antennae and gentle edge scallops.", ["M745 520Q700 340 560 230", "M560 230Q520 200 500 240Q510 275 545 255", "M205 420Q165 500 205 570Q190 650 260 700", "M370 1040Q335 1100 385 1160Q400 1215 465 1215"])),
    ];

    private static (Lesson, string, string) L(string id, string title, int tier, string description, params LessonStep[] steps)
    {
        var key = "Lesson_" + id.Replace('-', '_');
        return (new Lesson(1, id, 1, key, title, 1536, [.. steps.Select((s, i) => s with { PromptKey = $"{key}_{i + 1}" })]), Catalog.LessonTiers[tier], description);
    }

    private static LessonStep S(string prompt, params GuideShape[] shapes) => new(string.Empty, prompt, [.. shapes.Where(s => s.Numbers.Count > 0)]);

    /// <summary>The same shapes on both sides of the middle.</summary>
    private static LessonStep Pair(string prompt, string svg, string color) => S(prompt, P(svg, color), Mirror(P(svg, color)));

    private static LessonStep Pair(string prompt, string[] svg) => S(prompt, [.. svg.SelectMany(s => new[] { P(s), Mirror(P(s)) })]);

    private static GuideShape Mirror(GuideShape s) => s with { Numbers = [.. s.Numbers.Select((n, i) => i % 2 == 0 ? 1536 - n : n)] };

    private static GuideShape C(double x, double y, double r, string? color = null) => new("circle", null, [x, y, r], color);

    private static GuideShape Dot(double x, double y, double r) => new("circle", null, [x, y, r], null, true);

    private static GuideShape E(double x, double y, double rx, double ry, string? color = null) => new("ellipse", null, [x, y, rx, ry], color);

    private static GuideShape Ray(double x, double y, double from, double to, double angle)
    {
        var (ax, ay) = Shapes.At(x, y, from, angle);
        var (bx, by) = Shapes.At(x, y, to, angle);
        return new GuideShape("path", "ML", R(ax, ay, bx, by));
    }

    /// <summary>A round petal at a distance from a center.</summary>
    private static GuideShape Round(double x, double y, double distance, double radius, double angle, string? color)
    {
        if (radius == 0)
        {
            return new GuideShape("circle", null, []);
        }

        var (cx, cy) = Shapes.At(x, y, distance, angle);
        return new GuideShape("circle", null, R(cx, cy, radius), color);
    }

    private static GuideShape Bud(double x, double y) => new("path", "MLMQQZ", R(x, y + 90, x, y, x, y, x - 62, y - 40, x, y - 70, x + 62, y - 40, x, y));

    private static GuideShape Star(double x, double y, double outer, double inner, string color)
    {
        var numbers = new List<double>();
        for (var i = 0; i < 10; i++)
        {
            var (px, py) = Shapes.At(x, y, i % 2 == 0 ? outer : inner, -90 + (i * 36));
            numbers.AddRange([px, py]);
        }

        return new GuideShape("path", "MLLLLLLLLLZ", R([.. numbers]), color);
    }

    /// <summary>Absolute SVG path data converted to the guide's own commands.</summary>
    private static GuideShape P(string svg, string? color = null)
    {
        var commands = new System.Text.StringBuilder();
        var n = new List<double>();
        double x = 0, y = 0, qx = 0, qy = 0;
        foreach (System.Text.RegularExpressions.Match part in System.Text.RegularExpressions.Regex.Matches(svg, "([MLHVQTCAZ])([^MLHVQTCAZ]*)"))
        {
            var v = part.Groups[2].Value.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries).Select(t => double.Parse(t, CultureInfo.InvariantCulture)).ToArray();
            switch (part.Groups[1].Value[0])
            {
                case 'M': Add('M', v); break;
                case 'L': Add('L', v); break;
                case 'H': Add('L', v[0], y); break;
                case 'V': Add('L', x, v[0]); break;
                case 'Q': (qx, qy) = (v[0], v[1]); Add('Q', v); break;
                case 'T': (qx, qy) = ((2 * x) - qx, (2 * y) - qy); Add('Q', qx, qy, v[0], v[1]); break;
                case 'C': Add('C', v); break;
                case 'Z': commands.Append('Z'); break;
                default: throw new FormatException(svg);
            }
        }

        return new GuideShape("path", commands.ToString(), R([.. n]), color);

        void Add(char c, params double[] v)
        {
            commands.Append(c);
            n.AddRange(v);
            (x, y) = (v[^2], v[^1]);
        }
    }

    private static double[] R(params double[] v) => [.. v.Select(d => Math.Round(d, 1))];
}
