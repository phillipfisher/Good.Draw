using SkiaSharp;
using static Good.Draw.Authoring.Shapes;

namespace Good.Draw.Authoring;

/// <summary>Forty original stickers, drawn on loose 400-unit squares.</summary>
internal static class Stickers
{
    private const string Dark = "#343548", White = "#FFFFFF", Cream = "#FFF3DC", Gold = "#F7C93F", Red = "#E84E4D", Coral = "#F47C6B", Pink = "#F59ABB", Purple = "#935AC1", Lavender = "#C3B2E7",
        Blue = "#4F7BE0", Sky = "#8FD5EE", Teal = "#2FB5AD", Mint = "#9ADFC2", Green = "#4FB06D", Lime = "#A5CF5B", Orange = "#F28A35", Brown = "#A9714B";

    public static IEnumerable<Sticker> All() => [.. Animals(), .. Nature(), .. Everyday(), .. Magic(), .. Celebrations()];

    private static Sticker N(string id, string title, string category, string description, bool tint = true) => new(id, title, category, description, tint);

    private static IEnumerable<Sticker> Animals()
    {
        const string c = "animals";
        var tail = P("M90 300C0 270 20 150 110 150C170 160 170 210 140 230C150 270 210 280 270 290C330 300 340 350 290 360C210 372 130 350 90 300Z");
        yield return N("fox", "Fox", c, "A curled up orange fox")
            .F(Blob(110, 260, 150, 170, 250, 130, 340, 170, 370, 270, 320, 345, 200, 355), Orange)
            .F(tail, Orange).F(P("M0 100H160Q150 190 130 235Q60 250 0 230Z").And(tail), Cream, 6)
            .F("M118 130L104 40Q160 62 180 100Z", Orange).F("M210 100Q232 60 286 42L272 130Z", Orange).F("M128 112L122 64Q150 80 160 100Z", Pink, 0).F("M232 100Q242 80 270 64L262 112Z", Pink, 0)
            .F("M106 150C106 84 284 84 284 150C284 200 230 246 195 250C160 246 106 200 106 150Z", Orange)
            .F(P("M100 160C140 150 170 190 195 250H100Z").And(P("M106 150C106 84 284 84 284 150C284 200 230 246 195 250C160 246 106 200 106 150Z")), Cream, 0).F(P("M290 160C250 150 220 190 195 250H290Z").And(P("M106 150C106 84 284 84 284 150C284 200 230 246 195 250C160 246 106 200 106 150Z")), Cream, 0)
            .L("M138 156Q152 170 166 157", Dark, 6).L("M224 157Q238 170 252 156", Dark, 6).F(Ellipse(195, 238, 14, 10), Dark, 0);

        var bee = Ellipse(180, 230, 125, 92, -8);
        yield return N("bee", "Bee", c, "A smiling striped bee")
            .F(Ellipse(150, 100, 52, 82, -22), Sky).F(Ellipse(245, 96, 52, 82, 20), Sky).L("M62 238Q34 244 22 236", Dark, 9)
            .F(bee, Gold).F(Rect(104, 100, 40, 260).And(bee), Dark, 0).F(Rect(184, 100, 40, 260).And(bee), Dark, 0)
            .L("M285 150Q284 112 262 92", Dark, 7).L("M325 150Q340 116 368 106", Dark, 7).F(Circle(260, 90, 10), Dark, 0).F(Circle(370, 105, 10), Dark, 0)
            .F(Circle(302, 218, 72), Gold).F(Circle(268, 240, 11), Pink, 0).F(Circle(342, 240, 11), Pink, 0).Eyes(306, 212, 46, 9);

        var shell = P("M60 270C60 120 150 70 215 70C280 70 350 130 350 270Z");
        yield return N("turtle", "Turtle", c, "A green turtle with a round shell")
            .F(Leaf(70, 262, 60, 40, 165), Lime).F(Rect(92, 250, 62, 92, 28), Lime).F(Rect(250, 250, 62, 92, 28), Lime)
            .F("M320 262C360 260 350 200 354 170C360 110 460 116 456 184C452 226 420 230 412 250C400 290 350 300 320 292Z", Lime)
            .F(shell, Green).F(P("M160 130L215 108L272 130L254 200H178Z"), Mint, 6).L("M160 130L112 122", "#2F7A48", 6).L("M272 130L318 124", "#2F7A48", 6).L("M178 200L150 262", "#2F7A48", 6).L("M254 200L284 262", "#2F7A48", 6)
            .F(Rect(44, 250, 322, 40, 20), Mint).F(Circle(414, 164, 9), Dark, 0).L("M414 196Q432 200 442 190", Dark, 6);

        yield return N("whale", "Whale", c, "A blue whale with a water spray")
            .F(Leaf(158, 120, 76, 46, -128), Sky).F(Leaf(162, 120, 76, 46, -52), Sky)
            .F("M40 240C40 160 110 122 190 124C270 126 300 180 340 194C362 200 368 180 368 158L408 164C416 270 350 340 224 342C110 342 40 310 40 240Z", Blue)
            .F(Blob(390, 172, 346, 164, 312, 130, 322, 102, 368, 108, 394, 144), Blue).F(Blob(386, 172, 386, 140, 398, 98, 426, 88, 436, 124, 418, 162), Blue)
            .F(P("M44 254C120 296 220 302 312 276C308 330 270 342 210 342C120 342 48 316 44 254Z"), "#DDF1FB", 5)
            .F(Blob(196, 262, 236, 270, 262, 312, 246, 338, 216, 322), Blue).F(Circle(108, 224, 11), Dark, 0).F(Circle(112, 220, 4), White, 0).L("M78 256Q98 274 128 270", Dark, 6);

        yield return N("owl", "Owl", c, "A little tawny owl", false)
            .F("M112 90L104 30L166 66Z", Brown).F("M288 90L296 30L234 66Z", Brown)
            .F("M200 48C310 48 326 140 320 230C314 320 270 362 200 362C130 362 86 320 80 230C74 140 90 48 200 48Z", Brown)
            .F("M200 190C260 190 278 240 270 290C262 334 234 350 200 350C166 350 138 334 130 290C122 240 140 190 200 190Z", "#F1D3A6", 5)
            .L("M170 250Q180 264 190 250", Brown, 6).L("M210 250Q220 264 230 250", Brown, 6).L("M190 286Q200 300 210 286", Brown, 6).L("M156 290Q166 304 176 290", Brown, 6).L("M224 290Q234 304 244 290", Brown, 6)
            .F(Leaf(98, 170, 170, 76, 78), "#8C5938").F(Leaf(302, 170, 170, 76, 102), "#8C5938")
            .F(Circle(152, 136, 50), Cream).F(Circle(248, 136, 50), Cream).F(Circle(156, 138, 24), Dark, 0).F(Circle(244, 138, 24), Dark, 0).F(Circle(164, 130, 8), White, 0).F(Circle(252, 130, 8), White, 0)
            .F("M184 160H216L200 190Z", Orange, 5).F(Rect(150, 348, 38, 20, 10), Orange, 5).F(Rect(212, 348, 38, 20, 10), Orange, 5);

        yield return N("cat", "Cat", c, "A cream tabby sitting down")
            .L("M286 330C380 330 380 230 330 220", "#C99A63", 38).L("M286 330C380 330 380 230 330 220", "#F6DDB2", 26)
            .F("M200 160C270 170 310 260 300 360H100C90 260 130 170 200 160Z", "#F6DDB2").F("M172 360V300Q172 276 200 276Q228 276 228 300V360Z", Cream, 5)
            .F("M112 100L104 26L170 62Z", "#F6DDB2").F("M288 100L296 26L230 62Z", "#F6DDB2").F("M122 78L118 46L148 62Z", Pink, 0).F("M278 78L282 46L252 62Z", Pink, 0)
            .F(Ellipse(200, 130, 104, 86), "#F6DDB2").L("M200 50V78", "#D9A25F", 9).L("M172 54L178 78", "#D9A25F", 9).L("M228 54L222 78", "#D9A25F", 9).L("M112 238L140 246", "#D9A25F", 9).L("M108 270L136 274", "#D9A25F", 9).L("M288 238L260 246", "#D9A25F", 9).L("M292 270L264 274", "#D9A25F", 9)
            .Eyes(200, 126, 88, 11, false).F("M190 148H210L200 160Z", Pink, 4).L("M200 160Q190 178 174 170", Dark, 5).L("M200 160Q210 178 226 170", Dark, 5);

        yield return N("rabbit", "Rabbit", c, "An upright gray rabbit", false)
            .F(Ellipse(156, 84, 30, 82, -8), "#B9BFCC").F(Ellipse(244, 84, 30, 82, 8), "#B9BFCC").F(Ellipse(156, 88, 14, 58, -8), Pink, 0).F(Ellipse(244, 88, 14, 58, 8), Pink, 0)
            .F(Circle(292, 330, 28), White).F("M200 220C274 226 296 300 286 372H114C104 300 126 226 200 220Z", "#B9BFCC").F(Ellipse(200, 316, 48, 54), White, 5)
            .F(Ellipse(200, 184, 86, 74), "#B9BFCC").F(Ellipse(146, 372, 42, 18), "#B9BFCC").F(Ellipse(254, 372, 42, 18), "#B9BFCC").F(Ellipse(152, 290, 20, 36, 24), "#B9BFCC", 6).F(Ellipse(248, 290, 20, 36, -24), "#B9BFCC", 6)
            .Eyes(200, 176, 74, 10, false).F(Ellipse(200, 198, 10, 7), Pink, 4).L("M200 206Q190 222 178 214", Dark, 5).L("M200 206Q210 222 222 214", Dark, 5);

        var wing = P("M200 180C180 80 90 20 44 56C10 90 30 180 90 206C140 226 180 214 200 200Z");
        var low = P("M200 200C150 214 84 220 78 276C74 330 134 348 168 312C192 282 200 240 200 210Z");
        yield return N("butterfly", "Butterfly", c, "A butterfly with coral and lavender wings")
            .F(low, Lavender).F(low.Flip(200), Lavender).F(wing, Coral).F(wing.Flip(200), Coral)
            .F(Ellipse(92, 116, 28, 36, -36), Gold, 5).F(Ellipse(308, 116, 28, 36, 36), Gold, 5).F(Circle(128, 274, 20), Pink, 5).F(Circle(272, 274, 20), Pink, 5)
            .L("M194 130Q180 80 150 66", Dark, 7).L("M206 130Q220 80 250 66", Dark, 7).F(Rect(186, 126, 28, 180, 14), Dark, 0);
    }

    private static IEnumerable<Sticker> Nature()
    {
        const string c = "nature";
        var daisy = N("daisy", "Daisy", c, "A white daisy").L("M200 180Q212 290 200 380", Green, 14).F(Leaf(204, 330, 100, 54, -30), Green).F(Leaf(204, 350, 100, 54, -150), Green);
        for (var i = 0; i < 10; i++)
        {
            daisy.F(Petal(200, 150, 122, 56, i * 36, 20), White, 6);
        }

        yield return daisy.F(Circle(200, 150, 42), Gold);

        var sunflower = N("sunflower", "Sunflower", c, "A golden sunflower head");
        for (var i = 0; i < 14; i++)
        {
            sunflower.F(Leaf(200, 200, 186, 66, (i * 360.0 / 14) + 12.8), "#F0A92E", 6);
        }

        for (var i = 0; i < 14; i++)
        {
            sunflower.F(Leaf(200, 200, 168, 62, i * 360.0 / 14), Gold, 6);
        }

        yield return sunflower.F(Circle(200, 200, 84), "#7A4B2E").L(Circle(200, 200, 58), "#A9714B", 8).L(Circle(200, 200, 30), "#A9714B", 8);

        var fern = N("fern", "Fern", c, "A broad green fern").L("M200 390Q196 200 214 50", "#2F7A48", 12);
        for (var i = 0; i < 7; i++)
        {
            var y = 340 - (i * 44);
            var l = 150 - (i * 15);
            fern.F(Leaf(200 + (i * 1.4), y, l, 42 - (i * 2), -24), Green, 6).F(Leaf(200 + (i * 1.4), y, l, 42 - (i * 2), -156), Green, 6);
        }

        yield return fern.F(Leaf(212, 62, 60, 30, -84), Green, 6);

        yield return N("oak-leaf", "Oak Leaf", c, "A lobed autumn leaf")
            .L("M200 390V330", Brown, 16)
            .F(Blob(200, 350, 150, 340, 130, 300, 156, 280, 100, 276, 70, 230, 100, 196, 138, 204, 90, 166, 96, 112, 140, 104, 168, 126, 164, 70, 200, 36, 236, 70, 232, 126, 260, 104, 304, 112, 310, 166, 262, 204, 300, 196, 330, 230, 300, 276, 244, 280, 270, 300, 250, 340), "#E2803A")
            .L("M200 350V90", "#A9531F", 8).L("M200 290L130 246", "#A9531F", 7).L("M200 290L270 246", "#A9531F", 7).L("M200 210L136 150", "#A9531F", 7).L("M200 210L264 150", "#A9531F", 7);

        yield return N("mushroom", "Mushroom", c, "A red woodland mushroom")
            .F("M156 200C160 270 144 320 130 356Q200 392 270 356C256 320 240 270 244 200Z", Cream)
            .F("M40 210C40 20 360 20 360 210C290 252 110 252 40 210Z", Red).F(Circle(130, 140, 26), Cream, 5).F(Circle(228, 104, 32), Cream, 5).F(Circle(296, 172, 22), Cream, 5).F(Circle(190, 196, 18), Cream, 5)
            .Eyes(200, 286, 52, 8);

        var pine = N("pine", "Pine Tree", c, "A layered green pine").F(Rect(176, 320, 48, 66, 8), Brown);
        pine.F("M200 160L330 326Q200 358 70 326Z", "#3C9A5B").F("M200 90L302 240Q200 268 98 240Z", Green).F("M200 20L272 150Q200 174 128 150Z", "#6CC486");
        yield return pine;

        yield return N("cloud", "Cloud", c, "A soft white cloud")
            .F(Cloud(200, 260, 340), White).F(P("M60 236Q200 270 340 236V270H60Z").And(Cloud(200, 260, 340)), "#CDE7F6", 0).L(Cloud(200, 260, 340), "#9FBCD0", 7);

        var rainbow = N("rainbow", "Rainbow", c, "Six colorful arcs between two clouds", false);
        string[] colors = [Red, Orange, Gold, Green, Blue, Purple];
        for (var i = 0; i < 6; i++)
        {
            rainbow.F(Sector(200, 250, 164 - (i * 22), 188 - (i * 22), 180, 360), colors[i], 0);
        }

        yield return rainbow.F(Cloud(70, 284, 130), White, 6).F(Cloud(340, 284, 130), White, 6);
    }

    private static IEnumerable<Sticker> Everyday()
    {
        const string c = "everyday";
        yield return N("teapot", "Teapot", c, "A round mint teapot")
            .L("M110 170C20 140 10 290 116 280", "#6B4394", 34).L("M110 170C20 140 10 290 116 280", Purple, 20)
            .F("M288 260C340 250 320 160 372 140L396 172C360 190 366 290 288 304Z", Mint)
            .F("M90 230C90 120 310 120 310 230C310 300 270 336 200 336C130 336 90 300 90 230Z", Mint).F("M142 144C142 88 258 88 258 144Q200 162 142 144Z", Purple).F(Circle(200, 86, 20), Purple)
            .F(Circle(150, 236, 13), White, 0).F(Circle(200, 254, 13), White, 0).F(Circle(250, 236, 13), White, 0).F(Rect(140, 326, 120, 22, 11), Purple);

        var cupcake = N("cupcake", "Cupcake", c, "A cupcake with pink frosting", false)
            .F("M96 220H304L276 370H124Z", Sky).L("M146 226L158 364", "#5CA9C8", 7).L("M200 226V364", "#5CA9C8", 7).L("M254 226L242 364", "#5CA9C8", 7)
            .F("M76 220C50 180 86 150 116 158C100 110 150 86 178 104C186 56 244 60 238 108C280 92 306 130 288 160C326 156 346 196 322 222Q200 262 76 220Z", Pink).F(Circle(206, 64, 24), Red);
        (double X, double Y, double A, string C)[] bits = [(130, 190, 30, White), (180, 150, -20, Gold), (226, 180, 40, Teal), (270, 150, 10, White), (170, 214, -40, Blue), (284, 200, -20, Gold)];
        foreach (var b in bits)
        {
            cupcake.F(Rect(-12, -5, 24, 10, 5).Place(b.X, b.Y, 1, b.A), b.C, 0);
        }

        yield return cupcake;

        yield return N("kite", "Kite", c, "A bright diamond kite")
            .L("M150 262C110 300 180 320 130 356S90 380 110 410", Blue, 8).F("M134 326L96 306L100 346Z", Pink, 5).F("M134 326L172 310L166 350Z", Pink, 5)
            .F("M262 20L350 130L150 262L120 110Z", Gold).F("M262 20L232 126L120 110Z", Red, 6).F("M350 130L232 126L150 262Z", Teal, 6).L("M262 20L232 126L150 262", Dark, 6);

        yield return N("book", "Book", c, "An open book with a red cover")
            .F("M20 100H380V320Q290 306 200 334Q110 306 20 320Z", Red).F("M40 84Q130 70 200 104V310Q130 280 40 296Z", Cream).F("M360 84Q270 70 200 104V310Q270 280 360 296Z", Cream)
            .L("M70 130Q120 122 168 140", "#D9B98A", 7).L("M70 170Q120 162 168 180", "#D9B98A", 7).L("M70 210Q120 202 168 220", "#D9B98A", 7).L("M232 140Q280 122 330 130", "#D9B98A", 7).L("M232 180Q280 162 330 170", "#D9B98A", 7).L("M232 220Q280 202 330 210", "#D9B98A", 7);

        yield return N("sailboat", "Sailboat", c, "A little sailboat")
            .L("M200 270V30", Brown, 14).F("M184 60V250H50Q150 170 184 60Z", Coral).F("M218 90Q310 160 346 250H218Z", Cream).F("M206 28L262 46L206 64Z", Gold, 5)
            .F("M36 276H364Q346 366 290 370H110Q54 366 36 276Z", Blue).L("M52 312H348", White, 12);

        var canopy = P("M200 50C320 50 384 140 384 216Q354 190 323 216Q292 190 261 216Q230 190 200 216Q170 190 139 216Q108 190 77 216Q46 190 16 216C16 140 80 50 200 50Z");
        yield return N("umbrella", "Umbrella", c, "A golden and pink umbrella")
            .L("M200 200V340C200 392 130 392 130 344", "#6B4394", 16).L("M200 60V30", "#6B4394", 14).F(canopy, Gold)
            .F(P("M200 50C160 80 140 150 139 216H77C84 150 130 80 200 50Z").And(canopy), Pink, 6).F(P("M200 50C240 80 260 150 261 216H323C316 150 270 80 200 50Z").And(canopy), Pink, 6).L("M200 50V205", "#B98A1B", 6);

        yield return N("house", "House", c, "A cream cottage with a teal roof")
            .F(Rect(262, 60, 44, 110, 20), Brown).F(Rect(80, 180, 240, 180, 6), Cream).F("M40 200L200 50L360 200Z", Teal).F("M172 360V288Q172 260 200 260Q228 260 228 288V360Z", Red).F(Circle(216, 316, 5), Gold, 0)
            .F(Rect(104, 230, 50, 54, 6), Sky, 6).F(Rect(246, 230, 50, 54, 6), Sky, 6).F(Circle(200, 146, 22), Sky, 6);

        yield return N("watering-can", "Watering Can", c, "A blue watering can")
            .L("M130 150C140 50 270 50 280 150", "#B98A1B", 26).L("M130 150C140 50 270 50 280 150", Gold, 13).L("M296 180C390 170 380 300 300 300", "#B98A1B", 26).L("M296 180C390 170 380 300 300 300", Gold, 13)
            .F("M120 290L44 130L14 146L4 118L82 78L92 104L68 118L140 230Z", Blue).F("M110 150H300L312 330Q312 350 290 350H120Q98 350 98 330Z", Blue).F(P("M100 220H306V256H100Z"), Sky, 6);
    }

    private static IEnumerable<Sticker> Magic()
    {
        const string c = "space-magic";
        yield return N("star", "Star", c, "A golden star").F(Soft(Star(200, 200, 190, 96), 34), Gold, 9).F(Ellipse(150, 150, 14, 26, 40), "#FFF0B8", 0).Eyes(200, 196, 70, 10);
        yield return N("moon", "Moon", c, "A pale crescent moon").F(Crescent(200, 200, 180, -18), "#FFEFC2", 9).F(Circle(80, 210, 16), "#F1D896", 0).F(Circle(120, 290, 22), "#F1D896", 0).F(Circle(104, 130, 12), "#F1D896", 0);
        var ring = Ellipse(200, 200, 190, 54, -20);
        var hole = Ellipse(200, 200, 138, 26, -20);
        yield return N("planet", "Ringed Planet", c, "A peach planet with a lavender ring")
            .F(ring.Minus(hole), Lavender).F(Circle(200, 200, 112), "#F9B48C").F(P("M80 190Q200 230 320 150V180Q200 270 80 230Z").And(Circle(200, 200, 112)), "#F38E6B", 0).F(Circle(160, 140, 16), "#FCD2B8", 0)
            .F(ring.Minus(hole).And(P("M-60 292L460 104V460H-60Z")), Lavender);
        yield return N("rocket", "Rocket", c, "A toy rocket with a blue window")
            .F("M160 320Q150 372 200 400Q250 372 240 320Z", Orange).F("M182 322Q178 350 200 368Q222 350 218 322Z", Gold, 0)
            .F("M130 220L64 300V342L142 320Z", Red).F("M270 220L336 300V342L258 320Z", Red).F("M200 14C270 80 286 210 260 326H140C114 210 130 80 200 14Z", White).F("M200 14C228 40 246 76 256 112H144C154 76 172 40 200 14Z", Red)
            .F(Circle(200, 178, 36), Sky, 9).L("M146 288H254", Red, 12);
        yield return N("comet", "Comet", c, "A blue star with a curved tail")
            .F("M270 90C160 90 60 190 24 372C90 280 160 230 220 226Z", "#BCE8F6").F("M250 130C160 160 90 250 50 340C120 260 190 220 240 206Z", Sky, 0).F(Soft(Star(280, 130, 116, 62, 5, -70), 18), Blue).Eyes(280, 128, 48, 8);
        yield return N("sparkles", "Sparkles", c, "Three golden sparkles").F(Spark(160, 220, 160), Gold, 8).F(Spark(316, 96, 84), Gold, 7).F(Spark(320, 320, 64), Gold, 7);
        yield return N("magic-wand", "Magic Wand", c, "A purple wand with a star")
            .L("M60 370L240 170", "#6B4394", 34).L("M60 370L240 170", Purple, 22).L("M60 370L82 346", Gold, 22).F(Soft(Star(270, 130, 112, 56, 5, -70), 16), Gold, 8).F(Spark(120, 130, 40), Pink, 5).F(Spark(350, 290, 40), Sky, 5);
        yield return Crystal(N("crystal", "Crystal", c, "Three sparkling crystals"));
    }

    private static SKPath Spark(double x, double y, double r) => P("M0 -100Q14 -14 100 0Q14 14 0 100Q-14 14 -100 0Q-14 -14 0 -100Z").Place(x, y, r / 100);

    private static IEnumerable<Sticker> Celebrations()
    {
        const string c = "celebrations";
        yield return N("balloon", "Balloon", c, "A coral balloon on a string")
            .L("M200 270C160 310 240 340 200 400", Dark, 6).F("M200 20C290 20 320 90 304 160C290 220 240 262 200 262C160 262 110 220 96 160C80 90 110 20 200 20Z", Coral, 8).F("M184 258H216L228 284H172Z", Coral).F(Ellipse(148, 92, 16, 36, 24), "#FBC0B5", 0);
        yield return N("present", "Present", c, "A purple present with a mint bow")
            .F(Blob(200, 120, 130, 40, 70, 60, 90, 112), Mint).F(Blob(200, 120, 270, 40, 330, 60, 310, 112), Mint).F(Rect(66, 170, 268, 200, 8), Purple).F(Rect(174, 170, 52, 200), Mint, 6).F(Rect(44, 116, 312, 66, 10), Purple).F(Rect(174, 116, 52, 66), Mint, 6).F(Circle(200, 112, 24), Mint);
        var cone = P("M200 60L320 350Q200 392 80 350Z");
        yield return N("party-hat", "Party Hat", c, "A striped blue party hat")
            .F(cone, Blue).F(P("M60 210L330 150V200L60 270Z").And(cone), Orange, 6).F(P("M40 310L350 240V296L40 372Z").And(cone), Orange, 6).F(Star(200, 58, 48, 28, 9), Gold);
        yield return N("heart", "Heart", c, "A rosy heart").F(Heart(200, 200, 360), "#EE6C93", 9).F(Ellipse(110, 116, 20, 38, 38), "#F9BED0", 0);
        yield return N("bow", "Bow", c, "A red ribbon bow")
            .F("M180 210L96 372L150 352L176 396L216 224Z", Red).F("M220 210L304 372L250 352L224 396L184 224Z", Red)
            .F("M200 170C140 60 30 60 20 120C14 180 16 240 40 262C80 290 160 230 200 190Z", Red).F("M200 170C260 60 370 60 380 120C386 180 384 240 360 262C320 290 240 230 200 190Z", Red)
            .L("M176 174Q120 140 74 150", "#9E2C33", 7).L("M224 174Q280 140 326 150", "#9E2C33", 7).F(Rect(164, 140, 72, 84, 24), Red);

        var confetti = N("confetti", "Confetti", c, "Colorful paper confetti", false);
        (double X, double Y, double A, int Shape, string C)[] bits =
        [
            (110, 100, 20, 0, Red), (200, 70, -30, 1, Gold), (290, 110, 40, 0, Teal), (150, 180, -10, 2, Blue), (250, 190, 10, 0, Pink), (80, 220, 50, 1, Purple), (330, 220, -40, 2, Orange),
            (200, 270, 30, 0, Green), (120, 310, -30, 0, Gold), (290, 310, 15, 1, Red), (205, 150, 60, 1, Lavender),
        ];
        foreach (var b in bits)
        {
            confetti.F((b.Shape switch { 0 => Rect(-26, -14, 52, 28, 5), 1 => Circle(0, 0, 20), _ => Star(0, 0, 34, 16) }).Place(b.X, b.Y, 1, b.A), b.C, 5);
        }

        yield return confetti;

        var flake = N("snowflake", "Snowflake", c, "An icy blue snowflake");
        foreach (var (color, width) in new[] { ("#4E9CC4", 34f), ("#A9E0F5", 20f) })
        {
            for (var i = 0; i < 6; i++)
            {
                var a = i * 60;
                var (ex, ey) = At(200, 200, 176, a);
                flake.L(Line(200, 200, ex, ey), color, width);
                foreach (var r in new[] { 88, 136 })
                {
                    var (mx, my) = At(200, 200, r, a);
                    var (px, py) = At(mx, my, r == 88 ? 50 : 34, a - 50);
                    var (qx, qy) = At(mx, my, r == 88 ? 50 : 34, a + 50);
                    flake.L(Line(px, py, mx, my, qx, qy), color, width);
                }
            }
        }

        yield return flake;

        yield return N("ornament", "Ornament", c, "A round teal ornament")
            .L(Circle(200, 40, 20), "#B98A1B", 9).F(Rect(166, 58, 68, 46, 8), Gold).F(Circle(200, 232, 144), Teal, 8).F(P("M40 200Q200 250 360 200V262Q200 312 40 262Z").And(Circle(200, 232, 144)), Gold, 6)
            .F(Star(200, 256, 24, 12), White, 0).F(Star(120, 246, 18, 9), White, 0).F(Star(280, 246, 18, 9), White, 0).F(Ellipse(136, 146, 18, 34, 42), "#9BE3DD", 0);
    }

    /// <summary>One faceted crystal standing on its base point.</summary>
    internal static Sticker Crystal(Sticker s)
    {
        foreach (var (x, y, k, turn, main, light) in new[] { (120.0, 360.0, .72, -24.0, Lavender, "#E3DAF7"), (285.0, 360.0, .72, 24.0, Sky, "#D3F0FA"), (200.0, 380.0, 1.0, 0.0, "#B08BE0", "#DCC8F6") })
        {
            s.F(P("M-60 0L-70 -230L0 -340L70 -230L60 0Z").Place(x, y, k, turn), main).F(P("M-60 0L-70 -230L-14 -216L-10 0Z").Place(x, y, k, turn), light, 5).F(P("M-70 -230L0 -340L-14 -216Z").Place(x, y, k, turn), "#FFFFFF", 5);
        }

        return s;
    }
}
