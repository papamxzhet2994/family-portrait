"""Quilts, hand-me-down toys and a little tent held up by chair legs."""
from atelier import *

patches = (sea, berry, linen, saffron, indigo, sea, linen, berry, sea, indigo, linen, saffron)


def stitches(fn, count, size=.006, col=linen):
    for i in range(count):
        rod(fn((i+.1)/count), fn((i+.64)/count), size, col, 4)


def quilt(width, depth, nx, ny, vertical=False):
    def at(u,v):
        x, y = (u-.5)*width, (v-.5)*depth
        edges = abs(2*u-1)**8 + abs(2*v-1)**8
        puff = (sin(pi*u*nx)*sin(pi*v*ny))**2
        rumple = .018*sin(8*x+2*y) + .008*cos(y*18+x+2*sin(7*x)) + .014*edges*sin(12*x-6*y)
        x += .017*cos(9*y+1) + .009*sin(18*y)
        y += .012*sin(8*x+1)-.012*sin(16*x+y)
        return V((x,y,.068+puff*.045+rumple))
    def dye(i,j):
        tile_x, tile_y = i//6, j//6
        col = patches[(tile_x+tile_y*5+(tile_y%2)*2) % len(patches)]
        if (tile_x+2*tile_y)%4 == 2 and (j%6==2 or i%6==3):
            col = tone(col, 1.16)
        if i%6 in (0,5) or j%6 in (0,5):
            col = tone(col,.89)
        return col
    fabric(at, nx*6, ny*6, dye)
    for k in (0,1):
        for fn, n in [(lambda t: at(k,t), ny), (lambda t: at(t,k), nx)]:
            tube(path(fn, n*5), .031, indigo)
            tube(path(lambda t: fn(t)+Z*.023, n*5), .011, saffron, 5)
    for i in range(1, nx):
        stitches(lambda t: at((i+.058)/nx,t)+Z*.008, ny*5, .0055)
    for j in range(1, ny):
        stitches(lambda t: at(t,(j+.058)/ny)+Z*.008, nx*5, .0055)
    if not vertical:
        for i in range(26):
            for side in (0,1):
                p = at((i+.5)/26,side)
                tip = p+V((rng.uniform(-.026,.026),(side*2-1)*rng.uniform(.056,.118),-.031))
                rod(p,tip,(.018,.012), linen if i%3 else saffron,5)


def bolster():
    def skin(u,v,side):
        s,t = u*2-1, v*2-1
        rim = (1-abs(s)**2.4)*(1-abs(t)**2.4)
        folds = (.014*sin(s*28+.8*sin(t*9)) + .007*sin(t*47)) * (1-rim)
        x = s*(.63-.052*t*t)
        y = t*(.47-.06*s*s)
        z = .269 + side*(.014 + .192*rim**.56 + folds) - .035*cos(s*3+t)
        return V((x,y,z))
    for side in (1,-1):
        fabric(lambda u,v: skin(u,v if side==1 else 1-v,side), 18, 15, linen if side==1 else sea)
    for i in (0,1):
        for fn in (lambda t: (t,i),lambda t: (i,t)):
            def seam(t):
                u,v = fn(t)
                return (skin(u,v,1)+skin(u,v,-1))*.5
            tube(path(seam, 22), .033, sea)
            tube(path(lambda t: seam(t)+.028*Z,22), .009, saffron,5)
    # A row of hand-worked pleats and two depressions where the item rests.
    for s in (-1,1):
        ell((.31*s,.16,.374),(.036,.036,.014),sepia,n=10,k=5)


def quilt_rest():
    quilt(2.56,2.1,6,5)
    with Pose((0,-.17,.026),(0,0,-.115)):
        bolster()


def fairylights(fn,count):
    tube(path(fn,count*3), .011, coal, 5)
    for j in range(count):
        p = V(fn((j+.5)/count))
        rod(p, p-Z*.054, .021, gold, 6)
        ell(p-Z*.079, (.035,.035,.048), lamp if j%4 else glass,n=8,k=5)


def canopy():
    for s in (-1,1):
        # Turned beech chair backs.
        with Pose((s*1.04,.54,.07),(0,-s*.13,0)):
            for y in (-.11,.33):
                spin((0,y,0),[(.061,0),(.066,.06),(.04,.17),(.055,.54),(.047,.69),(.062,.71),
                              (.062,.75),(.044,.76),(.036,1.14),(.067,1.17),(.051,1.23)],wood,10)
                torus((0,y,.7),.059,.009,gold,steps=12,n=4)
            box((0,.13,.61),(.27,.64,.088),wood,.03)
            box((0,.12,1.12),(.076,.48,.21),walnut,.021)
            for i in range(3):
                rod((0,i*.108,.61),(0,i*.108,1.1),.027,wood)
        rod((s*1.095,.7,.56), (s*.054,.75,1.77), .034, walnut)
        # A sagged fabric slope. The open front leaves a clear sight line to the gift.
        def cloth(u, v):
            fold = sin(6*pi*v + .64*sin(8*u)) + .38*sin(12*pi*v-2*u)
            x = s*(.012+1.12*u+.047*fold)
            z = 1.83 - .87*u - .193*sin(pi*u) + .066*fold + .09*v
            return V((x, .33+.81*v-.09*sin(pi*u), z))
        def stripes(i,j):
            if j in (1, 21): return linen
            if j in (2, 20): return saffron
            return tone(sea,.82 if (i%10 in (1,2)) else 1)
        fabric(cloth, 20, 23, stripes)
        tube(path(lambda u:cloth(u,.01),30),.024,linen)
        def flap(u,v):
            x,y,z = cloth(1,v)
            return (x+s*(.042*sin(20*v+.8*u)+.043*u),y,z-u*(.83+.037*sin(v*13)))
        fabric(flap,11,23,lambda i,j: linen if i==9 else sea)
        tube(path(lambda t:flap(1,t),24), .023, saffron)
        fairylights(lambda t: cloth(t,0)+V((0,-.033,-.065*sin(t*pi))), 6)
    # Hung on a string, a ridged nightlight made from a folded paper shade.
    rod((0,.6,1.84),(0,.6,1.54), .017, walnut)
    disc((0,.6,1.53),.067,.073,copper,16)
    spin((0,.6,1.31),[(.084,0),(.136,.04),(.152,.11),(.132,.195),(.075,.23)],lamp,18)
    for j in range(3):
        torus((0,.6,1.365+j*.051),.149,.007,straw,steps=18,n=4)


def rabbit():
    # A plush rabbit repaired with two different buttons and one drooping ear.
    warm, patch = paint('b77953'), paint('774835')
    for s in (-1,1):
        with Pose((s*.128,.01,.58),(.04,-s*.34,.02)):
            ell((0,0,.24),(.088,.064,.23),warm,(0,s*.14,0))
            ell((.017*s,-.052,.24),(.048,.014,.163),berry,(0,s*.14,0),10)
        ell((s*.166,-.15,.122),(.12,.169,.1),warm,(.22,0,-s*.16))
        ell((s*.18,-.279,.13),(.082,.04,.061),linen)
        ell((s*.211,-.074,.34),(.077,.086,.165),warm,(-.37,s*.26,0))
    ell((0,0,.303),(.231,.188,.26),patch)
    ell((0,-.126,.31),(.146,.083,.15),linen)
    ell((0,-.024,.58),(.263,.22,.215),warm,(.09,0,-.09),20,12)
    ell((0,-.197,.535),(.133,.086,.1),linen)
    ell((0,-.276,.57),(.049,.026,.031),patch)
    for s in (-1,1):
        p = V((s*.105,-.229,.632))
        disc(p,.041,.018,coal if s==-1 else sea,16,-Y)
        for k in (-1,1):
            rod(p+V((k*.012,-.021,-.012)),p+V((-k*.012,-.021,.012)),.005,linen,4)
    for i in range(5):
        rod((-.018,-.22+i*.021,.68+i*.022),(.018,-.22+i*.021,.688+i*.022),.005,linen,4)
    torus((0,0,.451),.179,.045,sea)
    with Pose((.11,-.16,.35),(-.39,.22,.13)):
        box((0,0,0),(.091,.039,.34),sea,.016)


def train():
    blue = paint('386365', .49)
    for i in range(2):
        with Pose((.43-i*.91,0,0),(0,0,.08-i*.18)):
            box((0,0,.2),(.84,.43,.105),straw,.023)
            for k in (-1,1):
                for s in (-1,1):
                    p = V((k*.255,.193*s,.152))
                    disc(p,.124,.065,russet,18,s*Y)
                    disc(p+.066*s*Y,.049,.016,chalk,12,s*Y)
            if i==0:
                box((-.216,0,.39),(.26,.32,.32),blue,.03)
                box((-.216,0,.58),(.37,.45,.071),russet,.022)
                for s in (-1,1):
                    box((-.228,s*.163,.426),(.142,.017,.127),gold,.007)
                disc((-.092,0,.356),.147,.448,blue,22,X)
                disc((.35,0,.356),.108,.044,gold,20,X)
                spin((.216,0,.46),[(.062,0),(.063,.13),(.091,.157),(.09,.18)],rubber,14)
            else:
                for j in range(3):
                    box((j*.248-.254,0,.386),(.24,.274,.25),[blue,chalk,russet][j],.023,.035*j)
                for s in (-1,1):
                    box((0,s*.162,.301),(.806,.062,.105),wood,.017)
    tube([(-.24,0,.22),(0,-.064,.1),(.26,0,.22)], .014, walnut)


def portal():
    # Wool curtains pulled back with cord, a peaked pelmet and a strand of nursery bulbs.
    for s in (-1,1):
        def curtain(u,v):
            fold = sin(7*pi*u+.56*cos(v*5))+.17*sin(17*pi*u+v)
            tie = abs(v-.415)**.73
            x = s*(.92 + (u-.5)*(.17+.5*tie) + .067*sin(pi*v))
            z = .056 + 2.45*v + .018*fold
            return x, -.255-.12*tie-.072*fold, z
        fabric(curtain,24,24,lambda i,j: linen if i in (1,2) or j==1 else saffron if j==2 else sea)
        tube(path(lambda t: curtain(.025,t),26), .025, linen)
        p = V((s*.98,-.28,1.07))
        for j in range(3): torus(p+Z*j*.026,.126,.023,saffron,steps=16)
        tube([p-Y*.105,p+V((s*.14,-.16,-.1)),p+V((s*.125,-.154,-.36))],.018,linen)
        spin(p+V((s*.125,-.154,-.51)),[(.071,0),(.041,.1),(.017,.173)],saffron,10)
        rod((s*1.226,-.204,2.436),(0,-.204,2.958), .09, wood)
        def valance(u,v):
            return s*u*1.19, -.19-.36*v, 2.98-.48*u-.08*sin(4*pi*u)*v-.12*v
        fabric(valance,22,6,lambda i,j: linen if j==4 else berry if i%7<3 else saffron)
        tube(path(lambda t:valance(t,1),30),.039,linen)
    fairylights(lambda t:(2.16*t-1.08,-.473,2.46+.33*sin(t*pi)**2),12)


def quilt_door():
    with Pose((0,-.046,0),(pi/2,0,0)):
        quilt(1.502,2.39,4,6,True)
    with Pose((0,.046,0),(-pi/2,0,0)):
        quilt(1.502,2.39,4,6,True)
    for s in (-1,1):
        disc((0,s*.18,.35),.278,.012,indigo,28,s*Y)
        tube([(-.194,s*.2,.208),(0,s*.2,.537),(.194,s*.2,.208)],.024,lamp)
        disc((0,s*.2,.265),.04,.018,lamp,10,s*Y)


def quilt_sill():
    box((0,0,.04),(1.54,1.39,.042),sepia,.019)
    box((0,0,.067),(1.49,1.31,.026),sea,.012)
    for s in (-1,1):
        for d in (.55,.599):
            rod((-.71,d*s,.08),(.71,d*s,.08),.013,linen,5)
        for i in range(18):
            x = (i-8.5)*.078
            rod((x,s*.657,.063),(x+rng.uniform(-.028,.028),s*.78,.041),.021,linen,5)
        rod((s*.455,-.38,.096),(0,.42,.096),.067,lamp)
        stitches(lambda t: (s*.62,t-.5,.089),12,.012)
    box((0,-.227,.093),(.164,.175,.026),lamp,.012)
