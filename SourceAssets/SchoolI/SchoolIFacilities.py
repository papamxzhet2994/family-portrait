"""Facility props for SCHOOL I. Each builder is independent and uses metric coordinates."""
from math import cos, sin, pi
from random import Random


# World-aligned width X, depth Z, height Y; floor Y=0, front toward -Z.
DIMENSIONS = {
    "gym-basket-hoop": (1.56, 1.15, 2.92),
    "gym-wall-bars": (1.00, .25, 2.54),
    "gym-crash-mat": (1.75, .94, .13),
    "gym-vault-horse": (1.53, .58, 1.18),
    "gym-balance-bench": (1.94, .45, .40),
    "gym-ball-rack": (.94, .53, 1.04),
    "gym-rope-coil": (.71, .59, .15),
    "gym-scoreboard": (.76, .35, 1.18),
    "canteen-tray-stack": (.49, .36, .12),
    "canteen-enamel-dishes": (.51, .42, .18),
    "canteen-serving-hatch": (1.66, .64, 1.98),
    "canteen-stockpot": (.79, .61, .65),
    "canteen-drink-urn": (.47, .55, .69),
    "canteen-stove": (1.20, .84, .84),
    "canteen-bread-crate": (.62, .43, .28),
    "canteen-washbasin": (.77, .50, 1.08),
    "workshop-vice-bench": (1.69, .80, 1.02),
    "workshop-toolboard": (1.02, .22, 1.00),
    "workshop-plane": (.36, .12, .17),
    "workshop-hand-drill": (.44, .24, .30),
    "workshop-timber-rack": (1.55, .50, 1.63),
    "utility-mop-bucket": (.55, .53, 1.24),
    "utility-fusebox": (.46, .26, .63),
    "utility-radiator": (1.07, .27, .61),
}


def _box(m, mat, p, size, yaw=0):
    m.box(mat, *p, *size, yaw=yaw)


def _line(m, mat, points, radius, sides=5, closed=False):
    """Sweep one watertight low-poly mesh instead of capping intersecting cylinders."""
    def delta(a, b):
        return tuple(x-y for x, y in zip(a, b))

    def normal(v):
        length = sum(c*c for c in v)**.5
        if length < 1e-8:
            raise ValueError("Degenerate SCHOOL I detail path")
        return tuple(c/length for c in v)

    def cross(a, b):
        return (a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2], a[0]*b[1]-a[1]*b[0])

    n = len(points)
    forward = [normal(delta(points[(i+1) % n], points[i])) for i in range(n if closed else n-1)]
    rings = []
    u = None
    for i, p in enumerate(points):
        left = forward[(i-1) % n] if i or closed else forward[0]
        right = forward[i] if i < len(forward) else forward[-1]
        tangent = normal(tuple(a+b for a, b in zip(left, right)))
        if u is None:
            pivot = min(range(3), key=lambda k: abs(tangent[k]))
            u = normal(cross(tangent, tuple(1 if k == pivot else 0 for k in range(3))))
        else:
            projected = sum(a*b for a, b in zip(tangent, u))
            u = normal(tuple(a-b*projected for a, b in zip(u, tangent)))
        v = cross(tangent, u)
        rings.append([tuple(p[k]+radius*(u[k]*cos(t*2*pi/sides)+v[k]*sin(t*2*pi/sides))
                            for k in range(3)) for t in range(sides)])

    for k in range(n if closed else n-1):
        a,b = rings[k], rings[(k+1) % n]
        for i in range(sides):
            j = (i+1) % sides
            # The quad may be slightly nonplanar at a sharp joint. Store its
            # triangles separately so the low-poly facet normals remain correct.
            m.tri(mat, [a[i], a[j], b[j]], [(i/sides, 0), ((i+1)/sides, 0), ((i+1)/sides, 1)])
            m.tri(mat, [a[i], b[j], b[i]], [(i/sides, 0), ((i+1)/sides, 1), (i/sides, 1)])
    if not closed:
        for i in range(sides):
            j = (i+1) % sides
            m.tri(mat, [points[0], rings[0][j], rings[0][i]])
            m.tri(mat, [points[-1], rings[-1][i], rings[-1][j]])


def _ring(m, mat, x, y, z, radius, gauge, count=12):
    pts = [(x + cos(i * 2 * pi / count) * radius, y,
            z + sin(i * 2 * pi / count) * radius) for i in range(count)]
    _line(m, mat, pts, gauge, sides=5, closed=True)


def _profile(m, mat, x, z, contours, sides=12, cap_bottom=True, cap_top=True):
    """Lathed (height, radius) rows, ordered bottom→top→rim interior→interior bottom."""
    rows = [[(x + cos(2 * pi * i / sides) * r, y,
              z + sin(2 * pi * i / sides) * r) for i in range(sides)]
            for y, r in contours]
    for low, high in zip(rows, rows[1:]):
        for i in range(sides):
            j = (i + 1) % sides
            m.quad(mat, [low[i], high[i], high[j], low[j]])
    for yes, row, reverse in [(cap_bottom, rows[0], False), (cap_top, rows[-1], True)]:
        if yes:
            for i in range(sides):
                j = (i + 1) % sides
                m.tri(mat, [(x, row[i][1], z), row[j] if reverse else row[i], row[i] if reverse else row[j]])


def _sphere(m, mat, x, y, z, r, sides=10):
    rows = [(y + r * sin(t * pi / 6), r * cos(t * pi / 6)) for t in range(-2, 3)]
    _profile(m, mat, x, z, rows, sides, cap_bottom=False, cap_top=False)
    for t, h in [(-1, rows[0][0]), (1, rows[-1][0])]:
        a = (x, y + t * r, z)
        rr = r / 2
        for i in range(sides):
            e, f = (2 * pi * j / sides for j in (i, i + 1))
            p = (x + cos(e) * rr, h, z + sin(e) * rr)
            q = (x + cos(f) * rr, h, z + sin(f) * rr)
            m.tri(mat, [a, q, p] if t > 0 else [a, p, q])


def _counterlegs(m, mat, w, d, h, gauge):
    for x in (-w / 2, w / 2):
        for z in (-d / 2, d / 2):
            _box(m, mat, (x, h / 2, z), (gauge, h, gauge))


def _gym_basket_hoop(m):
    # Wall-hung board with perimeter paint, shooting square and welded brackets.
    _box(m, "wood", (0, 2.47, .47), (1.54, .90, .10))
    _box(m, "paper", (0, 2.47, .412), (1.48, .85, .018))
    _box(m, "wood", (0, .05, .49), (.27, .10, .16))
    _box(m, "chrome", (0, 1.12, .51), (.14, 2.18, .10))
    for x in (-.706, .706):
        _box(m, "rustRed", (x, 2.47, .398), (.029, .82, .016))
    for y in (2.062, 2.878):
        _box(m, "rustRed", (0, y, .398), (1.44, .029, .016))
    for x in (-.232, .232):
        _box(m, "rustRed", (x, 2.34, .391), (.022, .31, .012))
        m.tube("chrome", (x, 1.88, .53), (x, 2.21, .29), .027, 6)
    for y in (2.194, 2.486):
        _box(m, "rustRed", (0, y, .391), (.47, .022, .012))
    _box(m, "rustRed", (0, 2.19, .29), (.16, .055, .23))
    _ring(m, "rustRed", 0, 2.19, -.096, .384, .02, 16)
    for j in range(12):
        a = j * pi / 6
        p = (.376 * cos(a), 2.17, -.096 + .376 * sin(a))
        for bend in (-1, 1):
            b = a + bend * pi / 12
            q = (.256 * cos(b), 2.025, -.096 + .256 * sin(b))
            e = (.173 * cos(a), 1.89, -.096 + .173 * sin(a))
            _line(m, "chalk", [p, q, e], .005, 4)
    _ring(m, "chalk", 0, 1.89, -.096, .174, .006, 12)


def _gym_wall_bars(m):
    for x in (-.446, .446):
        _box(m, "varnish", (x, 1.26, .035), (.098, 2.52, .11))
        for y in (.16, 1.36, 2.36):
            _box(m, "metal", (x, y, .096), (.094, .057, .045))
    for i in range(12):
        y = .199 + i * .200
        m.tube("varnish", (-.41, y, -.022), (.41, y, -.022), .035, 8)
        m.tube("paper", (-.32, y + .026, -.034), (.32, y + .026, -.034), .005, 4)
    for x in (-.402, .402):
        m.tube("metal", (x, 2.31, .006), (x, 2.40, -.079), .022, 6)


def _gym_crash_mat(m):
    _box(m, "fabric", (0, .055, 0), (1.75, .11, .90))
    _box(m, "mint", (0, .116, 0), (1.67, .012, .83))
    for z in (-.436, .436):
        m.tube("rubber", (-.82, .07, z), (.82, .07, z), .008, 5)
    for x in (-.862, .862):
        m.tube("rubber", (x, .07, -.416), (x, .07, .416), .008, 5)
    for x in (-.56, .56):
        _line(m, "metal", [(x - .1, .049, -.446), (x - .074, .043, -.461),
                          (x + .074, .043, -.461), (x + .1, .049, -.446)], .009)
        for i in range(6):
            _box(m, "paper", (x + i * .021, .124, .37), (.008, .002, .013))


def _gym_vault_horse(m):
    for side in (-1, 1):
        for forward in (-1, 1):
            foot = (side * .68, .035, forward * .237)
            shoulder = (side * .54, .99, forward * .15)
            m.tube("varnish", foot, shoulder, .044, 8, .03)
            _box(m, "rubber", foot, (.105, .07, .101))
            m.tube("metal", (side * .66, .18, forward * .222),
                   (side * .62, .47, forward * .193), .047, 8, .045)
        m.tube("metal", (side * .62, .42, -.208), (side * .62, .42, .208), .02, 6)
    # Octagonal upholstered cross section and leather seam, not a rectangular block.
    outline = [(-.22, .96), (-.249, 1.02), (-.192, 1.139), (-.095, 1.173),
               (.095, 1.173), (.192, 1.139), (.249, 1.02), (.22, .96)]
    for i, (z, y) in enumerate(outline):
        q, h = outline[(i + 1) % len(outline)]
        m.quad("varnish", [(-.751, y, z), (-.751, h, q), (.751, h, q), (.751, y, z)])
    for side in (-1, 1):
        x = side * .751
        for i, (z, y) in enumerate(outline):
            q, h = outline[(i + 1) % len(outline)]
            tri = [(x, 1.057, 0), (x, y, z), (x, h, q)]
            m.tri("rubber", tri if side > 0 else tri[::-1])
        _line(m, "paper", [(x * .91, y, z) for z, y in outline], .007, 4, closed=True)


def _gym_balance_bench(m):
    _box(m, "varnish", (0, .361, 0), (1.94, .077, .38))
    _box(m, "paper", (0, .397, -.17), (1.88, .005, .019))
    _box(m, "varnish", (0, .11, 0), (1.79, .075, .12))
    for x in (-.72, .72):
        for z in (-1, 1):
            m.tube("mint", (x, .028, z * .166), (x, .326, z * .104), .03, 6)
            _box(m, "rubber", (x, .018, z * .165), (.12, .036, .107))
        for z in (-.115, .115):
            m.cylinder("metal", x, .399, z, .013, .002, 8)


def _gym_ball_rack(m):
    _counterlegs(m, "metal", .827, .42, 1.035, .04)
    for y in (.29, .60, .885):
        for z in (-.195, .195):
            _box(m, "mint", (0, y, z), (.91, .044, .044))
        for x in (-.39, .39):
            _box(m, "metal", (x, y, 0), (.037, .033, .39))
    for i, (x, y, z, r, c) in enumerate([
        (-.255, .398, .023, .133, "rustRed"), (.054, .408, .02, .123, "paper"),
        (.294, .401, -.01, .111, "blue"), (-.181, .719, .019, .137, "paper"),
        (.153, .712, .008, .128, "rustRed"), (.23, .958, .034, .078, "mint")]):
        _sphere(m, c, x, y, z, r, 10)
        _ring(m, "rubber", x, y, z, r * 1.004, .0055, 10)
        if i % 2:
            yy = y + .39 * r
            _ring(m, "metal", x, yy, z, r * .926, .006, 10)


def _gym_rope_coil(m):
    points = []
    for i in range(61):
        a = .44 * i
        r = .11 + i * .0035
        points.append((cos(a) * r, .0175 + i * .00118, sin(a) * r * .82))
    points += [(.265, .105, .225), (.319, .101, .211), (.333, .082, .156)]
    _line(m, "wood", points, .018, 6)
    for i in range(2, 62, 4):
        x, y, z = points[i]
        m.tube("paper", (x - .011, y + .010, z), (x + .010, y + .013, z), .006, 4)


_DIGITS = {
    "0": "abcedf", "1": "bc", "2": "abged", "3": "abgcd", "4": "fgbc",
    "5": "afgcd", "6": "afgecd", "7": "abc", "8": "abcdefg", "9": "abfgcd",
}


def _digit(m, char, x, y, z, size, mat):
    unit = {"a": (0, 1, .80, .11), "b": (.44, .55, .11, .77),
            "c": (.44, -.55, .11, .77), "d": (0, -1, .80, .11),
            "e": (-.44, -.55, .11, .77), "f": (-.44, .55, .11, .77),
            "g": (0, 0, .80, .11)}
    for code in _DIGITS[char]:
        dx, dy, w, h = unit[code]
        _box(m, mat, (x + size * dx, y + size * dy, z), (w * size, h * size, .008))


def _gym_scoreboard(m):
    for x in (-.288, .288):
        _box(m, "metal", (x, .032, 0), (.108, .064, .348))
        _box(m, "metal", (x, .465, .046), (.05, .87, .044))
    _box(m, "wood", (0, .919, .045), (.76, .49, .11))
    _box(m, "chalkboard", (0, .921, -.018), (.699, .428, .019))
    for i, g in enumerate("0307"):
        x = (-.234, -.099, .099, .234)[i]
        _box(m, "paper", (x, .909, -.032), (.112, .231, .012))
        _box(m, "metal", (x, 1.045, -.039), (.044, .027, .015))
        _digit(m, g, x, .90, -.041, .073, "ink")
    for y in (.821, .916):
        _box(m, "paper", (0, y, -.032), (.022, .02, .009))


def _canteen_tray_stack(m):
    for i in range(5):
        y = .0085 + i * .022
        x = (-1) ** i * .012
        z = (i % 3 - 1) * .007
        c = ("mint", "chrome", "blue", "chrome", "mint")[i]
        _box(m, c, (x, y, z), (.438, .017, .306))
        for dz in (-.158, .158):
            _box(m, c, (x, y + .010, z + dz), (.446, .018, .013))
        for dx in (-.220, .220):
            _box(m, c, (x + dx, y + .010, z), (.014, .018, .316))
    for x in (-.073, .038):
        _box(m, "chrome", (x, .103, .077), (.008, .004, .149))
    _box(m, "chrome", (-.021, .103, .006), (.108, .004, .006))


def _canteen_enamel_dishes(m):
    for i in range(4):
        z = -.033 + i * .007
        y = .011 + i * .023
        _profile(m, "enamel", -.104, z, [(y - .008, .133), (y + .012, .146),
            (y + .017, .147), (y + .016, .137), (y + .007, .112)], 14)
        _ring(m, "blue", -.104, y + .017, z, .143, .003, 14)
    for x, z, f in ((.143, .059, 1), (.111, -.091, -1)):
        _profile(m, "enamel", x, z, [(0, .051), (.107, .058), (.114, .057),
            (.110, .051), (.014, .046)], 10)
        _ring(m, "blue", x, .111, z, .055, .003, 10)
        _line(m, "enamel", [(x + .042*f, .084, z), (x + .077*f, .094, z),
                          (x + .094*f, .081, z), (x + .092*f, .057, z),
                          (x + .045*f, .042, z)], .009, 5)
    m.tube("metal", (-.13, .108, .059), (.123, .111, .155), .007, 5, .012)


def _canteen_serving_hatch(m):
    for x in (-.739, .739):
        _box(m, "mint", (x, .954, .141), (.157, 1.908, .285))
    _box(m, "mint", (0, 1.88, .141), (1.65, .192, .285))
    _box(m, "mint", (0, .438, .141), (1.65, .876, .285))
    _box(m, "varnish", (0, .875, -.021), (1.65, .073, .59))
    for x in (-.55, -.27, .01, .29, .572):
        _box(m, "enamel", (x, .42, -.009), (.266, .778, .019))
    for x in (-.617, .617):
        _box(m, "metal", (x, 1.285, -.013), (.045, .747, .031))
    # Retracted rolling shutter and two opening rails.
    _box(m, "chalkboard", (0, 1.738, .012), (1.26, .093, .074))
    for j in range(6):
        _box(m, "metal", (0, 1.627 + .017*j, .021), (1.24, .011, .031))
    _box(m, "enamel", (0, 1.899, -.014), (.62, .089, .014))
    for i, w in enumerate((.266, .188, .244)):
        _box(m, "ink", (0, 1.871+i*.021, -.022), (w, .005, .002))


def _canteen_stockpot(m):
    _profile(m, "chrome", 0, 0, [(0, .238), (.043, .277), (.485, .279),
        (.514, .294), (.517, .273), (.025, .242)], 16)
    _profile(m, "chrome", 0, 0, [(.517, .292), (.542, .297), (.570, .235), (.576, .108)], 16)
    _ring(m, "rubber", 0, .529, 0, .290, .006, 16)
    for side in (-1, 1):
        _line(m, "chrome", [(side*.272, .428, -.055), (side*.364, .428, -.051),
                          (side*.383, .413, -.033), (side*.383, .413, .033),
                          (side*.364, .428, .051), (side*.272, .428, .055)], .011, 6)
        for z in (-.055, .055):
            _box(m, "rubber", (side*.274, .421, z), (.014, .041, .027))
    m.cylinder("chrome", 0, .604, 0, .037, .056, 10)
    m.cylinder("rubber", 0, .628, 0, .068, .038, 10)


def _canteen_drink_urn(m):
    _profile(m, "chrome", 0, .048, [(0, .188), (.037, .216), (.067, .209),
        (.091, .197), (.514, .204), (.584, .188), (.618, .171)], 12)
    _profile(m, "mint", 0, .048, [(.617, .177), (.636, .177), (.66, .138)], 12)
    _ring(m, "rubber", 0, .439, .048, .205, .006, 12)
    _box(m, "enamel", (0, .381, -.151), (.17, .086, .011))
    for i in range(2):
        _box(m, "blue", (-.013, .367+.025*i, -.157), (.103-.03*i, .009, .004))
    _line(m, "chrome", [(0, .211, -.153), (0, .211, -.239), (0, .174, -.246)], .027, 8)
    _box(m, "rubber", (0, .259, -.235), (.107, .028, .035))
    m.cylinder("rubber", 0, .673, .048, .027, .025, 8)


def _canteen_stove(m):
    _counterlegs(m, "chrome", 1.079, .664, .144, .075)
    _box(m, "mint", (0, .405, .022), (1.18, .591, .733))
    _box(m, "enamel", (0, .733, .020), (1.20, .068, .744))
    _box(m, "chrome", (0, .793, .372), (1.20, .081, .025))
    for x in (-.304, .304):
        for z in (-.147, .185):
            m.cylinder("ink", x, .777, z, .113, .026, 12)
            _ring(m, "chrome", x, .793, z, .103, .005, 12)
            _ring(m, "chrome", x, .793, z, .071, .003, 12)
    for x in (-.292, .292):
        _box(m, "ink", (x, .373, -.351), (.542, .334, .035))
        _box(m, "chrome", (x, .372, -.371), (.516, .304, .019))
        _box(m, "mint", (x, .508, -.392), (.324, .038, .046))
    for x in (-.42, -.25, -.08, .08, .25, .42):
        m.tube("ink", (x, .631, -.346), (x, .631, -.378), .024, 8)
        _box(m, "enamel", (x, .641, -.380), (.013, .010, .004))


def _canteen_bread_crate(m):
    for y in (.055, .126, .197):
        for z in (-.196, .196):
            _box(m, "wood", (0, y, z), (.61, .051, .027))
        for x in (-.287, .287):
            _box(m, "wood", (x, y, 0), (.026, .051, .36))
    for x in (-.277, .277):
        for z in (-.181, .181):
            _box(m, "metal", (x, .123, z), (.029, .246, .029))
    for z in (-.128, 0, .128):
        _box(m, "wood", (0, .014, z), (.58, .028, .102))
    for x, y, z in ((-.173,.192,-.032), (.012,.181,.036), (.174,.195, -.061)):
        _profile(m, "paper", x, z, [(y-.042,.079), (y+.018,.081), (y+.045,.069),
            (y+.059,.040)], 9)
        for dex in (-.022, .021):
            m.tube("wood", (x+dex, y+.059, z-.026), (x+dex-.008, y+.06, z+.023), .0036, 4)


def _canteen_washbasin(m):
    _counterlegs(m, "chrome", .598, .302, .71, .045)
    _box(m, "chrome", (0, .446, .169), (.615, .029, .034))
    _box(m, "chrome", (0, .757, .005), (.767, .088, .462))
    _box(m, "ink", (0, .803, .005), (.535, .007, .274))
    for x in (-.317, .317):
        _box(m, "enamel", (x, .817, -.005), (.127, .029, .46))
    for z in (-.201, .166):
        _box(m, "enamel", (0, .817, z), (.505, .029, .086))
    _box(m, "enamel", (0, .869, .212), (.757, .109, .053))
    for x in (-.159, .159):
        _line(m, "chrome", [(x, .832, .163), (x, 1.041, .163),
                          (x, 1.056, .112), (x, 1.035, .065), (x, 1.009, .055)], .016, 7)
        _box(m, "blue", (x, .973, .165), (.061, .016, .042))
    _line(m, "chrome", [(0, .709, .065), (0, .483, .065), (0, .421, .112),
                      (0, .421, .21), (0, .49, .224)], .023, 7)


def _workshop_vice_bench(m):
    _counterlegs(m, "varnish", 1.49, .565, .797, .095)
    for x in (-.744, .744):
        _box(m, "varnish", (x, .364, -.008), (.079, .063, .565))
    _box(m, "varnish", (0, .364, .28), (1.488, .081, .06))
    _box(m, "varnish", (0, .809, .029), (1.68, .105, .733))
    _box(m, "ink", (.14, .756, -.348), (.28, .073, .031))
    for x in (-.55, -.46, -.37, -.28):
        m.cylinder("ink", x, .862, -.18, .015, .003, 7)
    for x, c in ((-.588, "rustRed"), (-.396, "metal")):
        _box(m, c, (x, .930, -.25), (.122, .138, .262))
        _box(m, "ink", (x, .998, -.272), (.124, .039, .213))
    _line(m, "metal", [(-.719, .907, -.302), (-.568, .907, -.302), (-.399, .907, -.302)], .016, 7)
    m.tube("metal", (-.725, .833, -.301), (-.725, .979, -.301), .012, 6)
    for y in (.838, .974):
        _sphere(m, "ink", -.725, y, -.301, .017, 8)


def _workshop_toolboard(m):
    _box(m, "wood", (0, .498, .068), (1.015, .996, .052))
    for i in range(8):
        for j in range(7):
            y = .118 + .102*j
            _box(m, "ink", (-.418 + .119*i, y, .039), (.013, .014, .007))
    _box(m, "wood", (0, .154, -.023), (.97, .038, .167))
    # Saw, hammer, open-ended spanner, and hand file hanging at distinct angles.
    m.quad("metal", [(-.395, .620, .016), (-.360, .801, .016), (-.094, .760, .016), (-.104, .638, .016)])
    m.quad("metal", [(-.104, .638, .022), (-.094, .760, .022), (-.360, .801, .022), (-.395, .620, .022)])
    for j in range(12):
        x = -.386 + .023*j
        y = .621 + .0013*j
        m.tri("metal", [(x, y, .015), (x + .011, y - .022, .015), (x + .019, y, .015)])
        m.tri("metal", [(x, y, .023), (x + .019, y, .023), (x + .011, y - .022, .023)])
    _line(m, "blue", [(-.107, .746, .012), (.001, .729, .012), (.023, .665, .012),
                      (-.023, .619, .012), (-.106, .653, .012)], .017, 6)
    _box(m, "metal", (.210, .827, .008), (.163, .054, .05))
    m.tube("wood", (.207, .812, .005), (.176, .517, .012), .018, 6, .024)
    _line(m, "metal", [(.373, .690, .006), (.349, .744, .006),
                       (.381, .792, .006)], .017, 6)
    _line(m, "metal", [(.373, .690, .006), (.413, .720, .006), (.417, .777, .006)], .017, 6)
    m.tube("metal", (.373, .694, .007), (.319, .453, .005), .019, 6, .015)
    m.tube("metal", (-.321, .29, .007), (-.080, .441, .009), .015, 6, .011)
    m.tube("blue", (-.427, .218, .008), (-.319, .292, .008), .021, 7, .019)


def _workshop_plane(m):
    _box(m, "wood", (0, .036, 0), (.359, .071, .120))
    _box(m, "metal", (0, .006, 0), (.354, .012, .118))
    m.quad("metal", [(-.053, .074, -.042), (.013, .133, -.042),
                    (.013, .133, .042), (-.053, .074, .042)])
    m.quad("metal", [(-.053, .074, .040), (.013, .133, .040),
                    (.013, .133, -.040), (-.053, .074, -.040)])
    _line(m, "ink", [(-.121, .064, 0), (-.130, .109, 0), (-.113, .151, 0),
                      (-.083, .147, 0), (-.072, .110, 0), (-.086, .070, 0)], .014, 6)
    m.cylinder("metal", .118, .096, 0, .024, .053, 8)
    m.cylinder("wood", .118, .129, 0, .032, .027, 10)
    for x in (-.148, .155):
        m.cylinder("metal", x, .075, 0, .009, .006, 7)


def _workshop_hand_drill(m):
    # Side-cut crank and chuck of an eggbeater-style workshop hand drill.
    m.tube("metal", (-.177, .079, 0), (.131, .079, 0), .017, 8)
    m.tube("wood", (.097, .079, 0), (.215, .079, 0), .033, 8, .037)
    m.tube("ink", (-.161, .079, 0), (-.207, .079, 0), .030, 8, .012)
    m.tube("metal", (-.202, .079, 0), (-.22, .079, 0), .006, 6)
    y0 = .102
    r = .087
    wheel = [(-.024 + r*cos(i*pi/6), y0 + r*sin(i*pi/6), -.026) for i in range(12)]
    _line(m, "metal", wheel, .009, 5, closed=True)
    for i, a in enumerate(range(0, 12, 2)):
        m.tube("metal", (-.024, y0, -.026), wheel[a], .008, 5)
        if i < 5:
            l, h, _ = wheel[2*i+1]
            _box(m, "metal", (l, h, -.026), (.017, .017, .016))
    _line(m, "metal", [(-.024, .101, -.033), (-.024, .101, -.069),
                       (.059, .132, -.093), (.059, .132, -.104)], .010, 6)
    m.tube("wood", (.052, .132, -.101), (.100, .132, -.101), .015, 6, .012)
    _line(m, "metal", [(.041, .082, .004), (.031, .166, .013),
                       (-.015, .204, .012)], .013, 6)
    m.tube("wood", (-.016, .197, .011), (-.016, .275, .011), .022, 8, .028)


def _workshop_timber_rack(m):
    _counterlegs(m, "metal", 1.453, .407, 1.625, .048)
    for y in (.16, .639, 1.119):
        for z in (-.204, .204):
            _box(m, "mint", (0, y, z), (1.50, .045, .044))
        for x in (-.54, -.18, .18, .54):
            _box(m, "metal", (x, y, 0), (.045, .039, .431))
    rng = Random(606)
    for y in (.203, .682, 1.161):
        for i in range(4):
            x = rng.uniform(-.09, .09)
            z = -.141 + i * .091
            ln = rng.uniform(.98, 1.33)
            _box(m, "wood" if i % 2 == 0 else "paper", (x, y, z), (ln, .042, rng.uniform(.055, .080)))
            _box(m, "metal", (x - .33, y+.022, z), (.033, .003, .079))
    for x in (-.511, -.293, .389, .564):
        top = rng.uniform(1.33, 1.59)
        m.tube("wood", (x, .041, -.206), (x + .042, top, .104), .043, 4, .041)


def _utility_mop_bucket(m):
    _profile(m, "mint", -.046, -.039, [(0, .141), (.041, .159), (.255, .213),
        (.265, .222), (.269, .211), (.251, .202), (.029, .147)], 12)
    _ring(m, "metal", -.046, .264, -.039, .215, .008, 12)
    pts = [(-.046 + .214*cos(i*pi/12), .237 + sin(i*pi/12)*.192, -.038-.038*sin(i*pi/12)) for i in range(13)]
    _line(m, "metal", pts, .008, 6)
    m.tube("rubber", (-.084, .432, -.076), (-.008, .432, -.076), .018, 7)
    m.tube("wood", (.116, .106, .030), (.218, 1.21, .199), .019, 8, .017)
    _box(m, "mint", (.109, .107, .031), (.111, .062, .063))
    for i in range(11):
        a = i * 2*pi / 11
        x = .109 + .066*cos(a)
        z = .031 + .065*sin(a)
        _line(m, "fabric", [(.109+.023*cos(a), .113, .031+.024*sin(a)), (x, .059, z),
                           (x + .019*cos(a), .073, z + .018*sin(a))], .009, 5)


def _utility_fusebox(m):
    # Open breaker case with porcelain blocks, exposed painted pipes and hinged door.
    _box(m, "mint", (-.076, .312, .068), (.298, .624, .078))
    _box(m, "ink", (-.076, .335, .024), (.252, .496, .029))
    for x in (-.211, .059):
        _box(m, "mint", (x, .312, .007), (.031, .623, .053))
    for y in (.026, .599):
        _box(m, "mint", (-.076, y, .007), (.286, .043, .053))
    for x in (-.163, -.077, .009):
        for y in (.216, .443):
            _box(m, "ceramic", (x, y, -.010), (.064, .092, .039))
            _box(m, "ink", (x, y-.011, -.037), (.024, .033, .024))
        _line(m, "metal", [(x,.488,-.020), (x,.525,-.010), (x+.014,.548,.008),
                          (x+.014,.568,.010)], .007, 5)
        _line(m, "metal", [(x,.172,-.017), (x,.136,-.010), (x-.012,.116,.008),
                          (x-.012,.087,.010)], .007, 5)
    _box(m, "metal", (.145, .302, -.042), (.154, .576, .025), yaw=-28)
    for y in (.131, .486):
        m.tube("metal", (.065, y, -.013), (.065, y+.069, -.013), .013, 6)
    m.tri("ceramic", [(.106, .461, -.074), (.154, .544, -.101), (.207, .461, -.127)])


def _utility_radiator(m):
    for i in range(9):
        x = -.448 + i*.112
        _box(m, "enamel", (x, .333, .026), (.064, .512, .158))
        _box(m, "metal", (x, .326, -.066), (.037, .467, .058))
        for y in (.116, .536):
            m.tube("enamel", (x, y, -.072), (x, y, .102), .038, 8)
    for y in (.117, .536):
        m.tube("metal", (-.532, y, .044), (.532, y, .044), .025, 8)
    for x in (-.395, .395):
        _box(m, "metal", (x, .047, .027), (.095, .094, .140))
    m.tube("metal", (.47, .537, .045), (.497, .596, .045), .016, 6)
    _box(m, "mint", (.497,.595,.046), (.065, .030, .085))


def build(name, m):
    """Append the independent mesh of a named facility prop to m."""
    if name not in DIMENSIONS:
        raise KeyError(name)
    globals()["_" + name.replace("-", "_")](m)
