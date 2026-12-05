"""Personal effects, toys, and signs of an inhabited apartment."""
from math import cos, pi, sin


def library(Prop):
    items = []

    def make(name, purpose="Decorative"):
        mesh = Prop()
        items.append((name, purpose, mesh))
        return mesh

    return make, items


def wheel(m, x, y, z, r):
    outward = -.035 if x < 0 else .035
    m.rod((x, y, z), (x + outward, y, z), r, "Black", r * .9)
    m.rod((x + outward, y, z), (x + outward * 1.15, y, z), r * .43, "Rust")


def toys(Prop):
    make, items = library(Prop)

    m = make("ToyDumpTruck")
    for x in (-.11, .11):
        for z in (-.15, .16):
            wheel(m, x, .065, z, .065)
    m.box((0, .108, 0), (.23, .052, .37), "Black")
    m.box((0, .188, -.133), (.205, .147, .126), "YellowToy")
    m.box((0, .208, -.201), (.16, .054, .009), "Glass")
    m.box((0, .150, .075), (.238, .04, .23), "BlueToy")
    for x in (-.106, .106):
        m.box((x, .198, .070), (.029, .109, .244), "BlueToy")
    for z in (-.046, .194):
        m.box((0, .198, z), (.218, .109, .024), "BlueToy")

    m = make("WindupCar")
    for x in (-.074, .074):
        for z in (-.091, .093):
            wheel(m, x, .033, z, .034)
    m.box((0, .061, 0), (.15, .080, .27), "Maroon", .035)
    m.box((0, .113, .012), (.133, .063, .113), "BlueToy", .021)
    m.box((0, .118, -.045), (.104, .037, .008), "Glass")
    m.rod((0, .135, .037), (0, .161, .037), .007, "Brass")
    m.loop((0, .17, .037), (.027, .013), .005, "Brass")

    m = make("WoodToyTrain")
    for x in (-.07, .07):
        for z in (-.099, .004, .108):
            wheel(m, x, .049, z, .049)
    m.box((0, .088, .005), (.161, .039, .32), "Maroon")
    m.rod((0, .158, -.141), (0, .158, .081), .062, "GreenToy")
    m.box((0, .172, .122), (.143, .149, .104), "YellowToy")
    m.box((0, .246, .122), (.168, .024, .128), "DarkOak")
    m.rod((0, .191, -.087), (0, .264, -.087), .023, "Black", .036)

    m = make("ToySailboat")
    m.slab([(-.18, .046), (-.12, .005), (.129, .005), (.19, .066), (.15, .083), (-.19, .084)],
           0, .094, "BlueToy")
    m.rod((-.013, .058, 0), (-.013, .345, 0), .010, "Pine")
    m.slab([(-.007, .108), (-.007, .33), (.126, .108)], 0, .004, "Ivory")
    m.slab([(-.020, .114), (-.169, .114), (-.020, .286)], .01, .005, "Maroon")

    m = make("TinToyRobot")
    for x in (-.067, .067):
        m.box((x, .026, -.024), (.108, .052, .116), "BlueToy")
        m.rod((x, .036, 0), (x, .151, 0), .029, "Grate")
    m.box((0, .213, 0), (.196, .151, .099), "Sage", .018)
    m.box((0, .22, -.055), (.121, .084, .019), "Speaker")
    m.box((0, .326, 0), (.146, .107, .087), "Bakelite")
    for x in (-.035, .035):
        m.rod((x, .339, -.044), (x, .339, -.060), .014, "Maroon")
    for x in (-1, 1):
        m.rod((x * .10, .267, 0), (x * .147, .175, -.015), .018, "Grate")
        m.loop((x * .153, .15, -.015), (.025, .024), .007, "Rust", angle=(.12, 4.8))

    m = make("SockRabbit", "Narrative")
    m.ellipsoid((0, .13, 0), (.202, .231, .182), "BrownCloth")
    m.ellipsoid((0, .285, -.013), (.19, .168, .155), "Curtain")
    for sign in (-1, 1):
        m.rod((sign * .06, .321, .004), (sign * .104, .489, .028), .041, "Curtain", .023)
        m.ellipsoid((sign * .075, .047, -.047), (.094, .084, .153), "BrownCloth")
        m.ellipsoid((sign * .104, .159, -.01), (.08, .13, .091), "Curtain")
        m.ellipsoid((sign * .040, .306, -.079), (.026, .024, .018), "Black")
    m.ellipsoid((0, .272, -.090), (.038, .025, .029), "Maroon")

    m = make("PlushFox")
    m.ellipsoid((0, .115, -.01), (.15, .20, .158), "Rug")
    m.ellipsoid((0, .234, -.016), (.184, .128, .15), "Maroon")
    for sign in (-1, 1):
        m.rod((sign * .064, .248, 0), (sign * .09, .369, .006), .048, "Rug", .005, 6)
        m.ellipsoid((sign * .042, .239, -.079), (.02, .024, .018), "Black")
    m.rod((0, .208, -.029), (0, .192, -.112), .052, "Ivory", .019)
    m.ellipsoid((0, .193, -.115), (.039, .027, .033), "Black")
    m.rod((0, .072, .029), (.135, .089, .153), .049, "Maroon", .059)
    m.rod((.135, .089, .153), (.203, .133, .178), .059, "Ivory", .009)

    m = make("RagDoll")
    m.rod((0, .065, 0), (0, .264, 0), .090, "Bedspread", .054, 9)
    m.ellipsoid((0, .316, 0), (.128, .134, .108), "Pillow")
    m.ellipsoid((0, .354, .012), (.139, .078, .116), "BrownCloth")
    for x in (-.048, .048):
        m.rod((x, .075, 0), (x * 1.2, .024, -.03), .023, "Curtain")
        m.ellipsoid((x * 1.2, .025, -.035), (.053, .049, .072), "Maroon")
        m.rod((x, .242, 0), (x * 2.45, .174, -.018), .025, "Pillow", .018)

    m = make("RockingHorse")
    for x in (-.16, .16):
        m.loop((x, .32, 0), (.31, .46), .023, "Oak", "yz", (2.31, 3.97), 10)
        m.rod((x, .050, -.17), (x * .40, .245, -.13), .030, "Pine")
        m.rod((x, .050, .17), (x * .40, .245, .13), .030, "Pine")
    m.box((0, .254, .022), (.18, .105, .37), "Oak", .026)
    m.rod((0, .262, -.11), (0, .449, -.154), .071, "Pine", .047, 8)
    m.box((0, .445, -.175), (.122, .089, .172), "Pine", .027)
    m.rod((-.104, .393, -.154), (.104, .393, -.154), .018, "DarkOak")

    m = make("StackingRings")
    m.lathe(0, 0, [(0, .134), (.038, .142), (.068, .132)], "Pine", 14)
    m.rod((0, .038, 0), (0, .278, 0), .034, "Oak", .024)
    for i, tile in enumerate(("Maroon", "YellowToy", "BlueToy", "GreenToy")):
        y, radius = .069 + i * .046, .123 - i * .020
        m.lathe(0, 0, [(y, radius - .015), (y + .012, radius),
                      (y + .034, radius - .006), (y + .043, radius - .016)], tile)

    m = make("WoodBuildingBlocks")
    for x, y, z, color in ((-.122, .055, .061, "BlueToy"), (.125, .049, -.052, "YellowToy"),
                            (.015, .048, .091, "Maroon"), (-.075, .043, -.094, "GreenToy")):
        m.box((x, y, z), (.098, y * 2, .088), color, .008)
    m.slab([(-.166, .11), (-.122, .163), (-.078, .11)], .061, .080, "YellowToy")

    m = make("PullAlongDuck")
    m.ellipsoid((0, .100, .003), (.137, .123, .251), "YellowToy")
    m.ellipsoid((0, .183, -.074), (.107, .116, .115), "YellowToy")
    m.box((0, .174, -.142), (.056, .031, .060), "Maroon", .012)
    for x in (-.075, .075):
        for z in (-.077, .081):
            wheel(m, x, .039, z, .039)
    m.cable([(0, .077, -.117), (.051, .012, -.209), (.121, .009, -.234),
             (.164, .006, -.275)], .007, "BrownCloth")

    m = make("ToyDrum")
    m.lathe(0, 0, [(0, .142), (.016, .151), (.185, .151), (.201, .143)], "Maroon", 14)
    for y in (.017, .183):
        m.lathe(0, 0, [(y, .155), (y + .014, .155)], "Pine", 14)
    m.lathe(0, 0, [(.199, .136), (.204, .133)], "Pillow", 16)
    for i in range(12):
        a, b = i * 2 * pi / 12, (i + 1) * 2 * pi / 12
        m.rod((cos(a) * .153, .026, sin(a) * .153), (cos(b) * .154, .183, sin(b) * .154),
              .006, "Ivory", sides=5)

    m = make("ToyPiano")
    m.box((0, .058, 0), (.40, .116, .22), "BlueToy")
    m.box((0, .166, .062), (.41, .105, .118), "BlueToy")
    for i in range(12):
        x = -.169 + i * .031
        m.box((x, .122, -.052), (.027, .018, .095), "Ivory", .003)
        if i % 3 != 0:
            m.box((x + .011, .139, -.027), (.015, .017, .054), "Black", .002)

    m = make("JumpRope")
    m.loop((0, .010, 0), (.15, .103), .008, "Curtain", "xz", (.78, 5.84), 22)
    for x, z, direction in ((.108, .074, 1), (.139, -.041, -1)):
        m.rod((x, .016, z), (x + .097, .019, z + direction * .039), .016, "Pine", .019)

    m = make("SchoolGlobe", "Narrative")
    m.lathe(0, 0, [(0, .126), (.022, .135), (.064, .048)], "DarkOak")
    m.loop((0, .225, 0), (.153, .163), .013, "Brass", angle=(-1.5, 1.57), segments=13)
    m.ellipsoid((0, .224, 0), (.280, .281, .279), "BlueToy", 14, 8)
    m.slab([(-.101, .211), (-.069, .178), (-.030, .208), (-.050, .252), (-.101, .263)],
           -.094, .007, "GreenToy")
    m.slab([(.048, .179), (.087, .228), (.103, .271), (.045, .258), (.017, .225)],
           -.106, .004, "Sage")

    m = make("BoardGame")
    m.box((0, .016, 0), (.38, .031, .31), "DarkOak")
    for i in range(8):
        for j in range(8):
            m.box(((i - 3.5) * .044, .034, (j - 3.5) * .035), (.043, .004, .034),
                  "Pine" if (i + j) % 2 else "Maroon", 0)
    for x, z, tile in ((-.126, .08, "Ivory"), (-.036, -.08, "Black"), (.11, -.056, "Ivory")):
        m.lathe(x, z, [(.036, .015), (.056, .013), (.060, .007), (.089, .009)], tile, 8)

    m = make("InflatableBall")
    m.ellipsoid((0, .141, 0), (.28, .282, .281), "YellowToy", 12, 8)
    for i in range(0, len(m.tiles), 12):
        for j in range(i, min(i + 4, len(m.tiles))):
            m.tiles[j] = "Maroon" if i % 24 else "BlueToy"

    m = make("ToyTeaSet")
    m.lathe(-.057, .03, [(0, .038), (.026, .067), (.084, .064), (.101, .036)], "GreenToy")
    m.lathe(-.057, .03, [(.103, .042), (.115, .034), (.125, .012)], "Ivory")
    m.rod((-.012, .047, .03), (.031, .101, .028), .027, "GreenToy", .013)
    m.loop((-.119, .061, .03), (.028, .031), .006, "GreenToy")
    for x, z in ((.078, -.052), (-.040, -.084)):
        m.lathe(x, z, [(0, .039), (.008, .041), (.012, .035)], "Ivory")
        m.lathe(x, z, [(.013, .022), (.035, .031), (.053, .031), (.053, .025), (.021, .016)], "GreenToy")
    return items


def personal(Prop):
    make, items = library(Prop)

    def book(name, w, h, d, tile, cover, purpose="Narrative"):
        m = make(name, purpose)
        m.box((0, h * .49, 0), (w - .017, h * .73, d - .015), "Paper")
        for y in (.004, h - .005):
            m.box((0, y, 0), (w, .010, d), tile, .004, cover if y > .005 else tile)
        m.box((-w * .48, h * .48, 0), (.022, h, d), tile, .008)
        return m

    book("FamilyAlbum", .34, .054, .26, "BrownCloth", "FamilyB")
    book("SchoolExerciseBook", .19, .019, .255, "Sage", "DrawingB")
    book("AddressBook", .123, .033, .178, "Maroon", "Cardboard")

    m = make("OpenDiary", "Narrative")
    m.box((0, .011, 0), (.353, .022, .234), "Maroon", .004)
    for x, tile in ((-.083, "Paper"), (.083, "DrawingA")):
        m.cloth((x, .029, 0), .163, .217, tile, lambda u, v: .017 * sin(pi * u), (4, 3))
    m.rod((-.134, .045, -.06), (.079, .050, .037), .008, "YellowToy", .006)

    m = make("Satchel", "Narrative")
    m.box((0, .13, 0), (.331, .26, .136), "Lining", .048)
    m.box((0, .143, -.073), (.294, .160, .038), "Bedspread", .019)
    for x in (-.080, .080):
        m.box((x, .140, -.094), (.028, .148, .021), "BrownCloth")
        m.box((x, .089, -.106), (.036, .025, .013), "Brass")
    m.loop((0, .255, .029), (.066, .053), .014, "BrownCloth", angle=(0, pi))

    m = make("PencilCup")
    m.lathe(0, 0, [(0, .054), (.019, .059), (.123, .067), (.129, .063),
                  (.129, .057), (.025, .050)], "Sage")
    for x, z, length, tile in ((-.027, .021, .193, "Maroon"), (.025, .032, .212, "BlueToy"),
                                (.027, -.031, .167, "YellowToy"), (-.017, -.028, .189, "Pine")):
        m.rod((x, .026, z), (x * 1.9, length, z * 1.8), .009, tile, sides=6)
        m.rod((x * 1.9, length, z * 1.8), (x * 2, length + .023, z * 1.88), .009, "Pine", .001, 6)

    m = make("FountainPen")
    m.rod((-.09, .011, 0), (.073, .011, 0), .011, "Maroon", .010)
    m.rod((.085, .011, 0), (.114, .011, 0), .010, "Brass", .001)
    m.box((-.043, .026, 0), (.075, .008, .014), "Brass", .002)

    m = make("Eyeglasses")
    for x in (-.052, .052):
        m.loop((x, .018, -.03), (.042, .033), .004, "Rust", "xz", segments=14)
        m.cable([(x * 1.76, .02, -.041), (x * 1.67, .025, .056), (x * 1.49, .010, .077)], .004, "Black")
    m.cable([(-.011, .018, -.033), (0, .027, -.044), (.011, .018, -.033)], .004, "Brass")

    m = make("Hairbrush")
    m.ellipsoid((0, .027, .041), (.092, .039, .131), "Maroon")
    m.rod((0, .025, -.027), (0, .023, -.121), .018, "Maroon", .013)
    for x in range(-2, 3):
        for z in range(-2, 3):
            m.rod((x * .014, .039, .041 + z * .017), (x * .015, .063, .041 + z * .017),
                  .003, "Black", .002, 5)

    m = make("HandMirror")
    m.rod((0, .017, -.156), (0, .026, -.034), .017, "Brass", .022)
    m.ellipsoid((0, .023, .044), (.141, .041, .169), "Bakelite")
    m.ellipsoid((0, .043, .044), (.120, .014, .149), "Glass")

    m = make("PerfumeBottle")
    m.box((0, .048, 0), (.082, .095, .052), "Glass", .014)
    m.lathe(0, 0, [(.088, .023), (.119, .022), (.135, .024)], "Brass")
    m.box((0, .054, -.027), (.059, .041, .003), "Paper", .001)

    m = make("CanvasShoes")
    for x, offset in ((-.073, -.024), (.079, .036)):
        m.box((x, .021, offset), (.124, .041, .265), "Ivory", .019)
        m.box((x, .059, offset - .024), (.113, .067, .213), "Sage", .031)
        m.box((x, .091, offset + .055), (.107, .093, .113), "Lining", .031)
        m.box((x, .128, offset + .062), (.072, .028, .068), "Black", .015)
        for z in (-.055, -.031, -.007, .018):
            m.rod((x - .038, .107, offset + z), (x + .038, .111, offset + z + .009), .005, "Ivory")

    m = make("HairBow", "Narrative")
    outline = [(-.094, .016), (-.094, .080), (-.015, .058), (.012, .060),
               (.099, .089), (.086, .010), (.017, .036), (-.016, .038)]
    m.slab(outline, 0, .045, "Curtain")
    m.box((0, .047, -.015), (.035, .044, .045), "Maroon", .010)

    m = make("Umbrella")
    m.rod((0, .032, -.36), (0, .042, .257), .036, "Sage", .005, 10)
    m.rod((0, .033, -.371), (0, .035, -.421), .014, "Brass")
    m.loop((.045, .035, -.421), (.045, .057), .015, "DarkOak", "xz", (pi, 2 * pi))
    m.rod((0, .033, .25), (0, .03, .306), .007, "Rust", .004)

    m = make("HardshellSuitcase", "Obstacle")
    m.box((0, .244, 0), (.62, .486, .234), "BrownCloth", .048)
    m.box((0, .244, -.115), (.592, .456, .034), "Lining", .035)
    m.cable([(-.117, .481, 0), (-.105, .537, 0), (.105, .537, 0), (.117, .481, 0)], .017, "Black")
    for x in (-.166, .166):
        m.box((x, .462, -.12), (.048, .053, .041), "Brass", .006)

    m = make("WrappedGift", "Narrative")
    m.box((0, .135, 0), (.273, .270, .278), "Paper", .013)
    m.box((0, .273, 0), (.283, .022, .29), "Paper", .007)
    m.box((0, .140, 0), (.046, .280, .294), "Maroon", .004)
    m.box((0, .140, 0), (.290, .284, .044), "Maroon", .004)
    for x in (-.036, .036):
        m.loop((x, .297, 0), (.044, .024), .008, "Maroon")

    m = make("RecordSleeve", "Narrative")
    m.box((0, .010, 0), (.315, .019, .315), "Cardboard", .002, "Poster")
    m.lathe(.080, -.008, [(.006, .144), (.010, .143)], "Black", 20)
    m.lathe(.080, -.008, [(.010, .043), (.012, .043)], "Maroon")
    return items


def household(Prop):
    make, items = library(Prop)

    m = make("EnamelKettle")
    m.lathe(0, 0, [(0, .118), (.034, .145), (.136, .148), (.196, .097)], "Ivory")
    m.lathe(0, 0, [(.196, .092), (.209, .096), (.214, .060)], "Sage")
    m.lathe(0, 0, [(.209, .020), (.244, .028)], "Black")
    m.loop((0, .175, .02), (.126, .141), .013, "Black", angle=(.12, pi - .12))
    m.rod((.100, .092, -.007), (.219, .184, -.017), .048, "Ivory", .024)
    m.rod((.216, .184, -.017), (.232, .194, -.020), .025, "Rust")

    m = make("EnamelMug")
    m.lathe(0, 0, [(0, .043), (.010, .048), (.094, .053), (.101, .053),
                  (.101, .044), (.018, .041)], "Ivory")
    m.loop((.058, .057, 0), (.036, .037), .008, "Ivory")

    m = make("FlowerJar")
    m.lathe(0, 0, [(0, .048), (.020, .054), (.122, .052), (.135, .040), (.163, .039),
                  (.163, .032), (.030, .034)], "Glass")
    for x, y, z, color in ((-.047, .288, .030, "Maroon"), (.017, .329, -.022, "YellowToy"),
                           (.062, .260, .018, "Curtain")):
        m.rod((0, .055, 0), (x, y, z), .005, "GreenToy", .003)
        m.ellipsoid((x, y, z), (.047, .039, .048), color, 8, 4)

    m = make("PottedAloe")
    m.lathe(0, 0, [(0, .064), (.117, .096), (.131, .10), (.145, .099),
                  (.145, .087), (.115, .083)], "Rust")
    m.lathe(0, 0, [(.114, .078), (.117, .083)], "DarkOak")
    for i in range(9):
        a = i * 2.4
        reach = .080 + i * .008
        end = (cos(a) * reach, .31 - i * .008, sin(a) * reach)
        m.rod((0, .121, 0), end, .022, "Sage" if i % 2 else "GreenToy", .003, 5)

    m = make("LaundryHamper", "Obstacle")
    m.lathe(0, 0, [(0, .170), (.053, .193), (.46, .225), (.49, .215),
                  (.49, .192), (.31, .175)], "BrownCloth", 16)
    for y, r in ((.05, .194), (.177, .204), (.315, .213), (.466, .228)):
        m.loop((0, y, 0), (r, r), .010, "Pine", "xz", segments=16)
    m.box((.008, .444, 0), (.31, .048, .33), "Curtain", .034)

    m = make("EnamelBucket")
    m.lathe(0, 0, [(0, .090), (.018, .098), (.269, .133), (.283, .139),
                  (.288, .127), (.062, .095)], "Sage", 14)
    m.loop((0, .27, 0), (.134, .137), .007, "Rust", angle=(0, pi), segments=15)

    m = make("HouseBroom")
    m.rod((-.013, .12, 0), (.075, 1.17, .082), .022, "Pine", .019)
    m.box((-.022, .095, -.007), (.28, .10, .086), "DarkOak", .026)
    for i in range(11):
        x = -.16 + i * .027
        m.rod((x, .102, -.007), (x * 1.13, .004, -.021), .016, "BrownCloth", .011, 5)

    m = make("TinDustpan")
    m.box((0, .010, 0), (.277, .020, .217), "Sage", .004)
    for x in (-.130, .130):
        m.box((x, .034, .017), (.013, .052, .179), "Sage", .003)
    m.box((0, .051, .098), (.264, .077, .018), "Sage", .007)
    m.rod((0, .058, .102), (0, .103, .218), .023, "Black", .019)

    m = make("MetalToolbox", "Obstacle")
    m.box((0, .090, 0), (.445, .178, .207), "Sage", .026)
    m.box((0, .182, 0), (.461, .055, .218), "Grate", .023)
    m.cable([(-.095, .204, 0), (-.087, .246, 0), (.087, .246, 0), (.095, .204, 0)], .013, "Black")
    for x in (-.151, .151):
        m.box((x, .155, -.118), (.053, .070, .027), "Brass", .004)

    m = make("CanningJars")
    for x, z, h, tile in ((-.084, .016, .149, "Rug"), (.085, -.037, .192, "GreenToy")):
        m.lathe(x, z, [(0, .063), (.021, .073), (h - .032, .073), (h, .058)], "Glass")
        m.lathe(x, z, [(.028, .064), (h - .039, .068)], tile)
        m.lathe(x, z, [(h, .059), (h + .024, .061)], "Grate")

    m = make("SoupPot")
    m.lathe(0, 0, [(0, .139), (.031, .151), (.155, .157), (.177, .163), (.190, .150)], "Bakelite")
    m.lathe(0, 0, [(.191, .153), (.211, .131), (.227, .065)], "Grate")
    m.lathe(0, 0, [(.225, .021), (.258, .032)], "Black")
    for sign in (-1, 1):
        m.loop((sign * .161, .124, 0), (.046, .044), .011, "Black", "xz")

    m = make("Washboard")
    m.box((0, .238, 0), (.281, .472, .048), "Pine")
    m.box((0, .247, -.023), (.235, .329, .021), "Grate")
    for i in range(9):
        m.rod((-.109, .101 + i * .034, -.038), (.109, .101 + i * .034, -.038), .008, "Rust")
    m.box((0, .436, -.026), (.218, .054, .009), "Edge")

    m = make("MilkCrate", "Obstacle")
    m.box((0, .021, 0), (.406, .043, .31), "BlueToy", .004)
    for x in (-.191, .191):
        for z in (-.139, .139):
            m.box((x, .126, z), (.031, .25, .038), "BlueToy")
    for y in (.075, .129, .185, .241):
        for x in (-.193, .193):
            m.box((x, y, 0), (.024, .026, .283), "BlueToy", .003)
        for z in (-.145, .145):
            m.box((0, y, z), (.389, .026, .025), "BlueToy", .003)

    m = make("FoldedBlankets")
    for i, tile in enumerate(("BrownCloth", "Curtain", "Bedspread")):
        m.box((i * .014, .04 + i * .073, -.011 * i), (.421 - i * .026, .078, .311 - i * .022), tile, .029)
        m.rod((-.156, .046 + i * .073, -.159), (.161, .046 + i * .073, -.159), .009, "Pillow")

    m = make("SpoolAndThread")
    for y in (.008, .075):
        m.lathe(-.036, .011, [(y, .035), (y + .012, .038)], "Pine")
    m.lathe(-.036, .011, [(.022, .025), (.075, .026)], "Maroon")
    m.cable([(-.014, .043, .009), (.015, .012, -.02), (.043, .009, -.03),
             (.070, .006, -.012), (.087, .006, .014)], .003, "Maroon")
    m.rod((.025, .009, .032), (.091, .009, .054), .004, "Grate", .001)

    m = make("ScrewdriverSet")
    for offset, length, tile in ((-.035, .15, "Maroon"), (.028, .213, "Black"), (.080, .11, "BlueToy")):
        m.rod((offset, .017, -.05), (offset, .017, length * .35), .017, tile, .013)
        m.rod((offset, .017, length * .34), (offset, .017, length * .70), .005, "Grate", .003)

    m = make("Thermos")
    m.lathe(0, 0, [(0, .052), (.026, .058), (.268, .058), (.302, .046)], "Maroon")
    m.lathe(0, 0, [(.297, .047), (.346, .050)], "Grate")
    m.box((0, .168, -.054), (.077, .118, .008), "Cardboard", .003)
    return items


def architecture(Prop):
    make, items = library(Prop)

    m = make("SashWindow", "WallDecoration")
    m.box((0, .62, -.020), (1.34, 1.24, .061), "DarkOak", .015)
    m.box((0, .62, -.058), (1.21, 1.10, .029), "Glass", .009)
    for x in (-.59, 0, .59):
        m.box((x, .62, -.083), (.064, 1.14, .050), "Pillow")
    for y in (.06, .62, 1.17):
        m.box((0, y, -.084), (1.26, .060, .052), "Pillow")
    m.box((0, -.006, -.11), (1.44, .072, .243), "Pine")

    m = make("WallRadiator", "WallDecoration")
    for i in range(12):
        m.box(((i - 5.5) * .083, .26, -.095), (.066, .49, .16), "Ivory", .021)
    for y in (.088, .437):
        m.rod((-.53, y, -.087), (.515, y, -.087), .038, "Rust")
    m.cable([(.49, .44, -.09), (.62, .44, -.09), (.62, .32, -.09), (.62, .32, .022)], .023, "Rust")

    m = make("FuseBox", "WallDecoration")
    m.box((0, .22, -.040), (.29, .44, .11), "Sage", .014)
    m.box((0, .263, -.103), (.246, .279, .039), "Grate")
    for x in (-.087, -.029, .028, .085):
        m.box((x, .251, -.125), (.034, .118, .026), "Bakelite")
        m.box((x, .279, -.146), (.029, .035, .025), "Black")
        m.rod((x, .432, -.046), (x * 1.16, .645, -.023), .012, "Black")

    m = make("AirVent", "WallDecoration")
    m.box((0, .162, -.016), (.39, .324, .060), "Rust")
    m.box((0, .162, -.049), (.304, .249, .012), "Black", .005)
    for i in range(7):
        m.box((0, .053 + i * .037, -.064), (.311, .016, .024), "Grate", .004)

    m = make("SwitchPair", "WallDecoration")
    m.box((0, .073, -.025), (.188, .145, .058), "Ivory", .016)
    for x in (-.043, .043):
        m.box((x, .075, -.056), (.065, .088, .024), "Bakelite", .013)
        m.box((x, .090, -.073), (.039, .035, .017), "Ivory", .003)

    m = make("ConduitElbow", "WallDecoration")
    m.cable([(-.36, .06, -.036), (-.12, .06, -.036), (-.052, .11, -.036),
             (-.052, .60, -.036), (-.005, .665, -.036), (.18, .665, -.036)], .027, "Rust")
    for x, y in ((-.24, .06), (-.052, .24), (-.052, .485), (.11, .665)):
        m.box((x, y, -.015), (.089, .054, .050), "Grate", .004)

    m = make("HallSconce", "Atmospheric")
    m.box((0, .149, -.025), (.148, .296, .056), "DarkOak", .022)
    m.cable([(0, .083, -.046), (0, .071, -.197), (0, .18, -.21)], .024, "Brass")
    m.lathe(0, -.211, [(.131, .090), (.17, .127), (.331, .148)], "Lamp", 10)

    m = make("BulkheadLight", "Atmospheric")
    m.box((0, .124, -.063), (.333, .248, .126), "Grate", .050)
    m.ellipsoid((0, .123, -.122), (.256, .175, .107), "Lamp")
    for x in (-.085, 0, .085):
        m.loop((x, .12, -.124), (.103, .064), .008, "Rust", "yz", (0, pi))

    m = make("TarredThreshold", "WallDecoration")
    m.box((0, .031, 0), (1.63, .064, .304), "DarkOak", .013)
    m.box((0, .066, -.005), (1.56, .010, .192), "Grate", .004)
    for x in (-.69, .69):
        m.lathe(x, -.01, [(.071, .018), (.075, .017)], "Rust", 8)

    m = make("WindowCurtain", "WallDecoration")
    m.rod((-.73, 1.48, -.063), (.73, 1.48, -.063), .020, "Rust")
    for sign in (-1, 1):
        m.cloth((sign * .487, .018, -.067), .449, 1.46, "Curtain",
                lambda u, v: -.048 + .049 * sin(u * pi * 8 + .6 * v), (16, 8), True)
        m.cloth((sign * .487, .014, -.069), .449, 1.46, "Curtain",
                lambda u, v: -.050 + .049 * sin(u * pi * 8 + .6 * v), (16, 8), True)
    return items


def surfaces(Prop):
    make, items = library(Prop)

    def picture(name, w, h, tile, border, purpose="WallDecoration"):
        m = make(name, purpose)
        m.box((0, h * .5, -.029), (w, h, .054), border, .011)
        m.box((0, h * .5, -.060), (w - .042, h - .042, .014), "Paper", .004)
        face = [(w * -.43, h * .11, -.070), (w * -.43, h * .89, -.070),
                (w * .43, h * .89, -.070), (w * .43, h * .11, -.070)]
        m.face(face, tile, ((0, 0), (0, 1), (1, 1), (1, 0)))
        return m

    picture("MountedFamilyPhoto", .53, .300, "Stage04FamilyPrint", "DarkOak", "Narrative")
    picture("ChildrensDrawing", .38, .31, "DrawingA", "Pine", "Narrative")
    picture("MusicPoster", .568, .752, "Poster", "BrownCloth", "Narrative")

    m = make("EmptyPictureFrame", "Narrative")
    for x in (-.211, .211):
        m.box((x, .258, -.032), (.056, .516, .067), "DarkOak", .010)
    for y in (.025, .491):
        m.box((0, y, -.034), (.391, .052, .068), "DarkOak", .010)

    m = make("PendulumClock", "WallDecoration")
    m.box((0, .283, -.073), (.232, .562, .145), "DarkOak", .025)
    m.rod((0, .404, -.151), (0, .404, -.171), .089, "Clock", .087, 15)
    m.box((0, .158, -.15), (.136, .222, .019), "Glass")
    m.rod((0, .249, -.166), (.019, .096, -.166), .007, "Brass")
    m.rod((.018, .092, -.166), (.018, .092, -.179), .035, "Brass", .034)

    m = make("WallCalendar", "Narrative")
    m.box((0, .197, -.025), (.254, .393, .022), "Cardboard", .003)
    m.panel((0, .267, -.039), (.230, .198), "FamilyB")
    m.panel((0, .080, -.040), (.232, .145), "Paper")
    for row in range(4):
        for col in range(7):
            m.box(((col - 3) * .030, .035 + row * .027, -.043), (.018, .010, .004),
                  "Maroon" if (col + 2 * row) % 8 == 3 else "Lining", 0)

    m = make("SchoolPinboard", "Narrative")
    m.box((0, .364, -.026), (.967, .725, .062), "Oak", .012)
    m.box((0, .364, -.059), (.881, .647, .011), "Cardboard", .002)
    for x, y, w, h, slant, tile in ((-.235, .389, .241, .260, .017, "DrawingA"),
                                   (.097, .502, .202, .228, -.010, "DrawingB"),
                                   (.230, .258, .249, .142, .013, "Paper")):
        m.panel((x, y, -.069), (w, h), tile, slant)
        m.box((x, y + h * .49, -.072), (.045, .023, .009), "Tape", .002)

    m = make("EntryRunner")
    m.rug((.74, 3.15), "Maroon", "BrownCloth", True)
    for x in (-.261, .261):
        m.box((x, .026, 0), (.027, .004, 2.63), "Brass", .001)

    m = make("LivingRoomRug")
    m.rug((3.22, 2.28), "Rug", "BrownCloth", True)
    m.box((0, .024, 0), (2.31, .004, 1.55), "Bedspread", .001, "Rug")

    m = make("FoamPlayMat")
    for x in range(-1, 2):
        for z in range(-1, 2):
            color = ("Sage", "BlueToy", "YellowToy", "Maroon")[(x - z * 2) % 4]
            m.box((x * .44, .018, z * .44), (.437, .035, .437), color, .006)
            for xsign in (-1, 1):
                m.box((x * .44 + xsign * .218, .011, z * .44 + .072), (.038, .020, .069), color, .003)

    m = make("BraidedRoundMat")
    m.lathe(0, 0, [(0, .620), (.017, .645), (.024, .613)], "BrownCloth", 22)
    for index in range(14):
        radius = .045 + index * .042
        color = ("Curtain", "Sage", "BrownCloth", "Rug")[index % 4]
        m.loop((0, .024, 0), (radius, radius), .019, color, "xz", segments=22)

    m = make("NewspaperSheets")
    for x, z, y, tile in ((-.061, -.029, .012, "Paper"), (.117, .058, .018, "Cardboard"),
                           (-.182, .096, .022, "Paper")):
        m.cloth((x, y, z), .283, .271, tile, lambda u, v: .014 * sin(pi * v) * cos(8 * u), (4, 4))
        for i in range(6):
            m.box((x, y + .021, z + .021 * i - .071), (.166 - .023 * (i % 3), .003, .005), "Lining", 0)

    m = make("RecordWallPocket", "WallDecoration")
    m.box((0, .175, -.03), (.437, .351, .064), "DarkOak")
    m.box((0, .093, -.099), (.451, .180, .052), "Pine")
    for x, y, z, tile in ((-.049, .286, -.071, "Poster"), (.027, .239, -.083, "Paper")):
        m.box((x, y, z), (.304, .303, .015), "Cardboard", .003)
        m.panel((x, y + .019, z - .011), (.283, .238), tile, .011)
    return items


def distortions(Prop):
    make, items = library(Prop)

    m = make("SaggingTelevision", "Atmospheric")
    m.slab([(-.439, .041), (-.440, .604), (-.169, .655), (.039, .595),
            (.403, .669), (.434, .066)], .03, .57, "DarkOak")
    m.slab([(-.373, .158), (-.347, .509), (-.122, .538), (.044, .476),
            (.307, .548), (.349, .187), (.06, .127)], -.265, .051, "ScreenRim")
    m.slab([(-.333, .189), (-.318, .480), (-.123, .497), (.039, .445),
            (.278, .511), (.307, .211), (.052, .168)], -.298, .022, "Glass")
    m.rod((.279, .651, .12), (.363, .818, .046), .018, "Rust", .007)
    m.cable([(.375, .667, .045), (.446, .694, .075), (.461, .631, .121)], .014, "Black")

    m = make("LeaningWardrobe", "Furniture")
    for x, lean in ((-.62, -.17), (.62, .039)):
        m.slab([(x - .062, .043), (x + .062, .043), (x + lean + .066, 1.98),
                (x + lean - .066, 1.98)], 0, .572, "DarkOak")
    m.slab([(-.774, 1.905), (-.814, 2.042), (.744, 1.987), (.696, 1.871)], 0, .652, "Pine")
    m.box((0, .061, 0), (1.33, .122, .583), "Oak")
    m.slab([(-.590, .167), (-.727, 1.849), (-.163, 1.825), (-.052, .170)], -.29, .062, "Oak")
    m.slab([(.118, .178), (.058, 1.818), (.572, 1.842), (.553, .124)], -.35, .080, "Pine")
    m.handle((-.145, .98, -.326), .085)
    m.handle((.196, 1.035, -.402), .118)

    m = make("TwistedChildBed", "Furniture")
    m.box((0, .302, 0), (.871, .188, 1.86), "DarkOak")
    m.box((0, .429, 0), (.84, .126, 1.81), "Mattress", .036)
    m.cloth((0, .504, -.05), .831, 1.38, "Bedspread",
            lambda u, v: .042 * sin(v * 11 + u * 7) + .038 * sin(v * pi), (10, 12))
    for x, y, z in ((-.43, .85, .91), (.43, .64, .89), (-.41, .47, -.91), (.43, .74, -.88)):
        m.cable([(x, .013, z), (x * 1.15, .41, z * 1.03), (x * .84, y, z)], .033, "Rust")
    m.cable([(-.36, .85, .91), (-.087, .91, .871), (.095, .72, .892), (.36, .64, .89)], .024, "Rust")
    m.cable([(-.34, .47, -.91), (-.12, .54, -.996), (.15, .68, -.94), (.36, .74, -.88)], .026, "Rust")

    m = make("OpenSeamRabbit", "Narrative")
    m.ellipsoid((0, .106, 0), (.198, .204, .164), "BrownCloth")
    m.ellipsoid((.032, .259, -.05), (.182, .179, .145), "Curtain")
    m.rod((-.016, .29, -.022), (-.139, .386, .033), .041, "Curtain", .025)
    m.rod((.073, .29, -.022), (.104, .444, -.024), .039, "Curtain", .023)
    for i in range(6):
        x, y = -.067 + i * .021, .082 + i * .011
        m.rod((x, y, -.081), (x + .009, y + .020, -.087), .004, "Ivory")
    m.ellipsoid((.079, .294, -.109), (.026, .026, .017), "Black")
    m.ellipsoid((.048, .242, -.121), (.036, .024, .023), "Maroon")

    m = make("SplitPhotoFrame", "Narrative")
    m.slab([(-.238, .01), (-.231, .396), (-.179, .389), (-.184, .067),
            (.201, .038), (.215, 0)], -.029, .058, "DarkOak")
    m.slab([(-.217, .388), (.209, .387), (.211, .045), (.162, .080),
            (.168, .335), (-.201, .342)], -.035, .068, "Oak")
    m.panel((-.012, .198, -.053), (.331, .293), "FamilyB", .013)
    m.cable([(-.167, .170, -.057), (-.056, .213, -.057), (.037, .185, -.057),
             (.142, .296, -.057)], .004, "Black")

    m = make("BentSconce", "Atmospheric")
    m.box((0, .199, -.025), (.123, .333, .056), "Rust")
    m.cable([(0, .229, -.046), (-.017, .163, -.149), (.043, .111, -.205), (.098, .165, -.215)],
            .019, "Brass")
    m.rod((.098, .159, -.215), (.164, .071, -.219), .036, "Rust", .107)
    m.ellipsoid((.131, .093, -.215), (.077, .099, .069), "Lamp")
    return items

