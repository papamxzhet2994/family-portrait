"""Load-bearing furniture and familiar household electronics."""
from math import cos, pi, sin


def furnishings(Prop):
    items = []

    def make(name, purpose="Furniture"):
        mesh = Prop()
        items.append((name, purpose, mesh))
        return mesh

    m = make("IronChildBed")
    for x in (-.43, .43):
        for z in (-.91, .91):
            m.rod((x, 0, z), (x, .88 if z > 0 else .60, z), .034, "Rust")
            m.ellipsoid((x, .88 if z > 0 else .60, z), (.10, .09, .10), "Ivory")
    for z, h in ((-.91, .55), (.91, .81)):
        m.rod((-.43, h, z), (.43, h, z), .031, "Rust")
        for i in range(-3, 4):
            m.rod((i * .104, .28, z), (i * .104, h, z), .012, "Ivory")
    m.box((0, .30, 0), (.91, .16, 1.80), "Rust")
    m.box((0, .43, 0), (.89, .14, 1.76), "Mattress", .045)
    m.box((0, .52, -.24), (.90, .10, 1.23), "Bedspread", .036)
    m.box((.02, .54, .62), (.65, .16, .34), "Pillow", .070)

    m = make("LowDivan")
    m.pegs(1.40, .64, .22)
    m.box((0, .27, 0), (1.66, .22, .82), "DarkOak", .026)
    m.box((0, .45, -.04), (1.57, .18, .72), "Sage", .065)
    m.box((0, .54, .31), (1.66, .63, .22), "BrownCloth", .067)
    for x in (-.76, .76):
        m.box((x, .48, .01), (.14, .21, .77), "Oak", .038)

    m = make("DeepArmchair")
    m.pegs(.60, .54, .16)
    m.box((0, .30, 0), (.80, .36, .76), "Maroon", .082)
    m.box((0, .49, -.05), (.56, .13, .57), "BrownCloth", .043)
    m.box((0, .64, .25), (.75, .62, .29), "Maroon", .13)
    for x in (-.33, .33):
        m.box((x, .54, -.02), (.18, .32, .67), "Maroon", .059)

    m = make("KitchenSpindleChair")
    m.pegs(.34, .33, .45, "Oak", .030)
    m.box((0, .46, 0), (.43, .062, .42), "Pine", .023)
    for x in (-.18, -.09, 0, .09, .18):
        m.rod((x, .43, .15), (x, .91 - .21 * abs(x), .19), .020, "DarkOak", .015)
    m.rod((-.19, .87, .19), (.19, .87, .19), .035, "Pine")

    m = make("DeskSwivelChair")
    m.rod((0, .075, 0), (0, .46, 0), .044, "Grate")
    for i in range(5):
        a = i * 2 * pi / 5
        x, z = cos(a) * .28, sin(a) * .28
        m.rod((0, .11, 0), (x, .065, z), .031, "Black")
        m.ellipsoid((x, .036, z), (.072, .072, .072), "Black")
    m.box((0, .46, 0), (.52, .12, .48), "Sage", .047)
    m.box((0, .68, .20), (.08, .39, .07), "Grate")
    m.box((0, .79, .24), (.46, .30, .14), "Sage", .052)

    m = make("StepStool")
    for side in (-1, 1):
        m.box((side * .19, .225, 0), (.045, .45, .33), "Pine")
    m.box((0, .445, .065), (.42, .065, .29), "Edge")
    m.box((0, .215, -.14), (.42, .065, .24), "DarkOak")
    m.box((0, .24, .12), (.36, .08, .08), "Oak")

    m = make("WritingDesk")
    m.box((0, .75, 0), (1.42, .09, .65), "Oak", .020)
    m.box((-.61, .36, 0), (.085, .72, .57), "DarkOak")
    m.box((.46, .37, .015), (.39, .72, .57), "Oak")
    for y in (.22, .43, .64):
        m.box((.46, y, -.282), (.36, .184, .042), "Edge")
        m.handle((.46, y, -.31), .135)
    m.box((0, .55, .243), (1.20, .29, .052), "DarkOak")

    m = make("KitchenRoundTable")
    m.lathe(0, 0, [(0, .31), (.06, .34), (.13, .21), (.66, .084), (.75, .22)], "DarkOak")
    m.lathe(0, 0, [(.723, .57), (.75, .62), (.79, .61)], "Pine", 18)

    m = make("GlassCoffeeTable", "Obstacle")
    m.pegs(.93, .40, .40, "DarkOak", .038)
    m.box((0, .16, 0), (1.01, .055, .39), "DarkOak")
    m.box((0, .40, 0), (1.18, .075, .58), "Oak", .028)
    m.box((0, .442, 0), (.88, .019, .40), "Glass", .007)

    m = make("TallWardrobe")
    m.box((0, 1.03, 0), (1.45, 2.06, .59), "DarkOak", .024)
    m.box((0, 2.075, 0), (1.50, .070, .64), "Edge")
    for x in (-.347, .347):
        m.box((x, 1.09, -.309), (.675, 1.78, .063), "Oak")
        m.box((x, 1.10, -.341), (.53, 1.59, .018), "Pine")
    for x in (-.074, .074):
        m.handle((x, 1.10, -.359), .077)

    m = make("DrawerChest")
    m.pegs(.96, .33, .11)
    m.box((0, .50, 0), (1.14, .80, .47), "Oak")
    m.box((0, .925, 0), (1.25, .055, .55), "DarkOak")
    for y in (.22, .41, .60, .79):
        m.box((0, y, -.245), (1.07, .165, .047), "Pine")
        for x in (-.32, .32):
            m.handle((x, y, -.271), .105)

    m = make("OpenBookcase")
    for x in (-.475, .475):
        m.box((x, .90, 0), (.057, 1.80, .31), "DarkOak")
    for y in (.075, .46, .87, 1.31, 1.78):
        m.box((0, y, 0), (.98, .048, .32), "Pine")
    m.box((0, .90, .151), (.96, 1.76, .025), "Oak")

    m = make("CornerDisplayCabinet")
    outline = [(-.45, -.16), (.23, -.16), (.45, .21), (-.45, .21)]
    for y in (.10, .80, 1.20, 1.56, 1.89):
        m.face([(x, y, z) for x, z in outline[::-1]], "Edge")
        m.face([(x, y - .034, z) for x, z in outline], "DarkOak")
    m.box((-.428, .98, .03), (.045, 1.90, .36), "DarkOak")
    m.box((0, .98, .19), (.87, 1.90, .04), "Oak")
    m.box((-.10, .41, -.162), (.65, .66, .04), "Pine")
    m.handle((.07, .42, -.185), .09)

    m = make("ShoeBench")
    m.pegs(.87, .27, .43)
    m.box((0, .45, 0), (1.02, .055, .42), "Pine")
    for z in (-.15, -.05, .05, .15):
        m.box((0, .14, z), (.91, .039, .065), "Oak")

    m = make("BedsideCabinet")
    m.pegs(.41, .29, .13)
    m.box((0, .40, 0), (.54, .55, .44), "DarkOak")
    m.box((0, .694, 0), (.58, .048, .49), "Pine")
    m.box((0, .58, -.227), (.48, .15, .043), "Oak")
    m.box((0, .36, -.23), (.48, .26, .05), "Oak")
    m.handle((0, .58, -.255), .17)
    m.handle((.145, .37, -.26), .09)

    m = make("ToyTrunk", "Obstacle")
    m.box((0, .226, 0), (.86, .442, .49), "Sage", .035)
    m.box((0, .454, 0), (.89, .077, .52), "Pine", .031)
    for x in (-.30, .30):
        m.box((x, .26, -.25), (.068, .43, .022), "Edge")
    m.handle((0, .395, -.273), .14, "Rust")

    m = make("VanityTable")
    m.pegs(.88, .35, .72, "Oak", .034, .065)
    m.box((0, .72, 0), (.98, .13, .47), "Oak")
    m.handle((0, .708, -.25), .17)
    m.box((0, 1.12, .19), (.49, .62, .085), "DarkOak", .15)
    m.box((0, 1.12, .143), (.43, .54, .021), "Glass", .13)

    m = make("WallCoatRack", "WallDecoration")
    m.box((0, .1, 0), (.98, .18, .066), "Oak")
    for i in range(-2, 3):
        x = i * .193
        m.cable([(x, .06, -.037), (x, .045, -.095), (x, .10, -.13), (x, .14, -.13)], .014, "Rust")
    m.box((0, .215, -.082), (1.03, .043, .235), "Pine")

    m = make("TelevisionStand")
    m.pegs(.69, .37, .23, "Oak", .036)
    m.box((0, .48, .01), (.86, .096, .53), "Pine")
    m.box((0, .242, .01), (.84, .068, .50), "Edge")
    for x in (-.391, .391):
        m.box((x, .367, .01), (.05, .30, .47), "DarkOak")

    m = make("SchoolLocker")
    m.box((0, .93, 0), (.62, 1.86, .45), "Sage", .026)
    m.box((0, .953, -.236), (.56, 1.72, .028), "Lining")
    for y in (1.54, 1.60, 1.66):
        m.box((0, y, -.252), (.30, .018, .013), "Grate")
    m.handle((.192, 1.0, -.252), .071, "Rust")

    m = make("FoldingCampChair")
    for x in (-.215, .215):
        m.rod((x, .023, -.21), (x, .84, .24), .023, "Rust")
        m.rod((x, .023, .245), (x, .445, -.22), .023, "Rust")
    m.box((0, .438, -.018), (.47, .034, .41), "Lining", .013)
    m.box((0, .728, .172), (.49, .21, .058), "Sage", .023)

    m = make("Sideboard")
    m.pegs(1.29, .39, .215, "Oak", .035, .063)
    m.box((0, .56, 0), (1.48, .72, .49), "DarkOak")
    m.box((0, .938, 0), (1.54, .055, .54), "Oak")
    m.box((-.38, .56, -.256), (.64, .62, .035), "Pine")
    m.handle((-.15, .56, -.276), .11)
    for y in (.36, .56, .774):
        m.box((.32, y, -.259), (.68, .176, .038), "Oak")
        m.handle((.32, y, -.281), .22)
    return items


def apparatus(Prop):
    items = []

    def make(name, purpose="Decorative"):
        mesh = Prop()
        items.append((name, purpose, mesh))
        return mesh

    def button_row(m, n, x, y, z, step, tile="Ivory"):
        for i in range(n):
            m.box((x + i * step, y, z), (step * .60, .019, .018), tile, .003)

    def knob(m, x, y, z, r=.036, tile="Ivory"):
        m.rod((x, y, z), (x, y, z - .026), r, tile, r * .79)

    def screen(m, w, h, y, z, color):
        m.box((0, y, z), (w, h, .09), "ScreenRim", .045)
        m.box((0, y, z - .049), (w - .064, h - .059, .037), color, .034)
        if color == "Television":
            m.panel((0, y, z - .070), (w - .103, h - .096), color)

    m = make("WoodTelevision", "Atmospheric")
    m.box((0, .38, .02), (.83, .67, .56), "DarkOak", .067)
    m.box((0, .057, .025), (.66, .114, .46), "Black")
    screen(m, .605, .49, .41, -.27, "Television")
    m.box((.351, .407, -.278), (.101, .42, .025), "Speaker")
    for y in (.32, .47):
        knob(m, .351, y, -.312, .031)
    for x in (-.071, .071):
        m.rod((x, .714, .13), (x * 4, .978, .04), .012, "Grate", .004)

    m = make("PortableTelevision", "Atmospheric")
    m.box((0, .247, 0), (.56, .45, .38), "Ivory", .064)
    screen(m, .424, .316, .268, -.187, "Television")
    m.box((.225, .265, -.205), (.07, .28, .024), "Speaker")
    knob(m, .214, .105, -.218, .026, "Bakelite")
    m.cable([(-.15, .463, .02), (-.15, .525, .02), (.15, .525, .02), (.15, .463, .02)], .023, "Black")

    m = make("DesktopMonitor", "Atmospheric")
    m.box((0, .049, .03), (.42, .098, .35), "Bakelite", .040)
    m.box((0, .129, .025), (.21, .12, .24), "Ivory", .039)
    m.box((0, .374, .022), (.52, .444, .47), "Ivory", .057)
    m.box((0, .37, .235), (.38, .36, .128), "Bakelite", .069)
    screen(m, .425, .338, .39, -.22, "Glass")
    button_row(m, 4, -.109, .192, -.218, .047, "Bakelite")

    m = make("DesktopTower")
    m.box((0, .275, 0), (.213, .550, .46), "Ivory")
    m.box((0, .437, -.237), (.191, .157, .044), "Bakelite")
    for y in (.399, .447, .483):
        m.box((0, y, -.265), (.151, .015, .009), "Black")
    m.box((0, .14, -.235), (.16, .124, .040), "Grate")
    knob(m, -.055, .286, -.239, .018, "Bakelite")

    m = make("TypewriterKeyboard")
    m.box((0, .023, 0), (.49, .044, .17), "Ivory")
    for row in range(5):
        for col in range(17):
            if row == 4 and 3 < col < 10:
                continue
            m.box((-.22 + col * .027, .048 + row * .0014, -.053 + row * .028),
                  (.019, .010, .020), "Bakelite", 0)
    m.box((-.047, .057, .061), (.179, .009, .021), "Bakelite", .002)

    m = make("BallMouse")
    m.ellipsoid((0, .029, .008), (.066, .052, .111), "Ivory")
    for x in (-.017, .017):
        m.box((x, .048, -.02), (.029, .020, .036), "Bakelite", .010)
    m.cable([(0, .019, .06), (.02, .013, .106), (.047, .007, .138), (.086, .006, .13)], .004)

    m = make("TapeBoombox")
    m.box((0, .167, 0), (.63, .31, .178), "Bakelite", .025)
    for x in (-.203, .203):
        m.rod((x, .165, -.085), (x, .165, -.113), .092, "Speaker", .084, 14)
    m.box((0, .16, -.110), (.18, .143, .024), "DarkOak")
    m.box((0, .165, -.125), (.122, .06, .010), "Glass")
    button_row(m, 8, -.145, .321, .017, .038)
    m.cable([(-.22, .32, 0), (-.22, .43, 0), (.22, .43, 0), (.22, .32, 0)], .018)

    m = make("Turntable")
    m.box((0, .082, 0), (.48, .164, .37), "DarkOak")
    m.lathe(-.037, 0, [(.166, .153), (.19, .151), (.201, .145)], "Black", 20)
    m.lathe(-.037, 0, [(.201, .040), (.203, .038)], "Maroon", 14)
    m.lathe(.181, .12, [(.165, .045), (.216, .038)], "Brass")
    m.cable([(.181, .216, .12), (.172, .224, -.060), (.142, .222, -.108)], .008, "Rust")
    m.box((.131, .211, -.125), (.035, .025, .049), "Ivory", .003)

    m = make("PocketRadio")
    m.box((0, .075, 0), (.23, .15, .079), "Pine", .026)
    m.box((-.047, .075, -.045), (.102, .105, .011), "Speaker")
    m.box((.055, .083, -.046), (.066, .040, .012), "Glass")
    knob(m, .056, .038, -.053, .020, "Bakelite")
    m.rod((.086, .14, .007), (.159, .355, .035), .008, "Grate", .004)

    m = make("StereoSpeaker")
    m.box((0, .263, 0), (.293, .526, .25), "DarkOak", .015)
    for y, r in ((.172, .116), (.383, .064)):
        m.rod((0, y, -.123), (0, y, -.148), r, "Grate", r, 14)
        m.rod((0, y, -.149), (0, y, -.172), r * .79, "Speaker", r * .65, 14)
        m.ellipsoid((0, y, -.169), (r * .62, r * .62, .036), "Black")

    m = make("PianoSynth")
    m.box((0, .057, 0), (.89, .114, .298), "Black")
    m.box((0, .122, .079), (.87, .023, .123), "Bakelite")
    for i in range(24):
        x = -.407 + i * .0354
        m.box((x, .122, -.071), (.031, .022, .142), "Ivory", .002)
        if i % 7 in (0, 1, 3, 4, 5) and i != 23:
            m.box((x + .016, .141, -.037), (.019, .021, .073), "Black", .003)
    button_row(m, 7, .103, .14, .084, .046)

    m = make("RotaryTelephone")
    m.box((0, .064, 0), (.255, .13, .219), "Maroon", .035)
    m.lathe(0, -.031, [(.133, .075), (.155, .067)], "Brass")
    for i in range(10):
        a = i * 2 * pi / 10
        x, z = cos(a) * .051, -.031 + sin(a) * .051
        m.lathe(x, z, [(.156, .010), (.157, .010)], "Black", 6)
    m.box((0, .181, .064), (.272, .049, .058), "Maroon", .019)
    for x in (-.112, .112):
        m.ellipsoid((x, .162, .064), (.082, .086, .076), "Maroon")
    m.loop((-.147, .015, .028), (.030, .058), .007, "Black", "xz")

    m = make("CordlessHandset")
    m.box((0, .022, .007), (.088, .045, .19), "Black", .018)
    m.box((0, .059, 0), (.060, .040, .17), "Ivory", .013)
    m.box((0, .080, .050), (.040, .009, .040), "Glass", .002)
    for row in range(4):
        for col in range(-1, 2):
            m.box((col * .014, .080, -.013 - row * .012), (.010, .010, .008), "Bakelite", .001)
    m.rod((.016, .052, .074), (.018, .052, .13), .007, "Black", .005)

    m = make("AngleDeskLamp", "Atmospheric")
    m.lathe(0, 0, [(0, .135), (.031, .146), (.055, .128)], "Sage")
    elbow, tip = (.01, .226, .113), (.01, .46, -.002)
    m.cable([(0, .042, 0), elbow, tip], .023, "Grate")
    m.rod(tip, (.01, .328, -.057), .035, "Sage", .113, 12)
    m.rod((.01, .329, -.057), (.01, .325, -.058), .103, "Lamp", .102, 12)

    m = make("PleatedFloorLamp", "Atmospheric")
    m.lathe(0, 0, [(0, .235), (.054, .235), (.093, .10)], "DarkOak")
    m.rod((0, .08, 0), (0, 1.52, 0), .029, "Brass")
    m.lathe(0, 0, [(1.37, .33), (1.411, .337), (1.76, .179), (1.78, .172)], "Lamp", 14)
    m.lathe(0, 0, [(1.372, .280), (1.38, .280)], "Ivory")

    m = make("DeskFan", "Atmospheric")
    m.lathe(0, 0, [(0, .16), (.039, .163), (.078, .126)], "Sage")
    m.rod((0, .050, 0), (0, .304, 0), .038, "Grate")
    m.rod((0, .312, .086), (0, .312, -.065), .073, "Sage")
    m.loop((0, .312, -.106), (.215, .215), .012, "Grate", segments=18)
    m.loop((0, .312, -.142), (.141, .141), .009, "Grate", segments=15)
    for i in range(9):
        a = i * 2 * pi / 9
        m.rod((0, .312, -.142), (cos(a) * .212, .312 + sin(a) * .212, -.103), .005, "Grate")
    for i in range(3):
        a = i * 2 * pi / 3
        m.rod((0, .312, -.065), (cos(a) * .16, .312 + sin(a) * .16, -.067), .039, "Ivory", .022)

    m = make("CanisterVacuum", "Obstacle")
    m.ellipsoid((0, .17, .095), (.40, .31, .45), "Maroon")
    for x in (-.19, .19):
        m.rod((x, .134, .151), (x * 1.09, .134, .151), .112, "Black", .108, 12)
    m.cable([(0, .15, -.066), (.07, .14, -.212), (.29, .25, -.31), (.43, .45, -.35),
             (.42, .75, -.27), (.36, .79, -.20), (.33, .71, -.16)], .034)
    m.rod((.33, .71, -.16), (.27, .068, -.59), .022, "Grate")
    m.box((.27, .035, -.62), (.32, .065, .19), "Black")

    m = make("BreadToaster")
    m.box((0, .105, 0), (.30, .205, .18), "Grate", .039)
    for z in (-.051, .051):
        m.box((0, .208, z), (.206, .008, .034), "Black", .007)
    m.box((.141, .121, 0), (.035, .026, .055), "Bakelite")
    m = make("WallIntercom", "WallDecoration")
    m.box((0, .146, -.045), (.179, .293, .103), "Ivory", .024)
    m.box((-.037, .158, -.108), (.064, .251, .044), "Bakelite", .013)
    for y in (.100, .120, .140, .160, .180, .200):
        m.box((.050, y, -.101), (.041, .005, .006), "Black", .001)
    m.cable([(-.039, .035, -.122), (-.044, -.032, -.121), (.012, -.063, -.118),
             (.072, -.041, -.101), (.075, .02, -.09)], .006, "Black")

    m = make("FilmCamera", "Narrative")
    m.box((0, .050, 0), (.146, .100, .044), "Black", .009)
    m.box((0, .096, .001), (.143, .024, .044), "Grate", .004)
    m.rod((0, .054, -.02), (0, .054, -.058), .034, "Grate", .027, 12)
    m.rod((0, .054, -.060), (0, .054, -.063), .022, "Glass", .022, 12)
    m.box((.050, .088, -.026), (.028, .018, .008), "Glass", .002)
    m.lathe(-.049, 0, [(.107, .015), (.113, .014)], "Black")

    m = make("Flashlight", "Atmospheric")
    m.rod((0, .026, .111), (0, .027, -.069), .024, "Maroon", .026, 10)
    m.rod((0, .027, -.068), (0, .042, -.116), .026, "Maroon", .043, 10)
    m.rod((0, .042, -.116), (0, .042, -.119), .035, "Glass", .035, 12)
    m.box((0, .054, -.027), (.028, .014, .039), "Black", .005)

    m = make("PowerStrip")
    m.box((0, .019, 0), (.080, .038, .289), "Ivory", .015)
    for z in (-.086, -.026, .034, .094):
        m.lathe(0, z, [(.036, .026), (.040, .024)], "Bakelite", 10)
        for x in (-.008, .008):
            m.lathe(x, z, [(.041, .004), (.042, .004)], "Black", 6)
    m.cable([(0, .015, .141), (.026, .012, .201), (.099, .010, .225),
             (.153, .010, .203), (.169, .009, .155), (.211, .008, .139)], .007, "Black")

    m = make("CassetteRecorder")
    m.box((0, .042, 0), (.155, .084, .231), "Bakelite", .020)
    m.box((0, .087, -.037), (.118, .018, .116), "Black", .006)
    m.box((0, .097, -.032), (.075, .009, .045), "Glass", .005)
    m.box((0, .086, .066), (.117, .011, .070), "Speaker", .003)
    for x in (-.049, -.024, 0, .024, .049):
        m.box((x, .051, -.122), (.018, .024, .023), "Maroon" if x < -.04 else "Ivory", .004)
    return items
