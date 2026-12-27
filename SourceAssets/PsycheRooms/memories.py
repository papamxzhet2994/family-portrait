"""Places where the photograph has worn through. The strips sit on unmodified room surfaces."""
from atelier import *
from fort import fairylights


def braid():
    # Wool coils interleaved with darker diamond bands.
    yarn = (indigo, sea, linen, berry, saffron)
    colours = (0,1,1,0,3,2,4,0,3,1,0,1,1,3,0,4,3,2,0,1,0,4,3,0)
    def loop(r, theta, level=0):
        k = 1 + .012*cos(theta*5) + .008*sin(theta*9+r*11)
        return (k*r*4.12*cos(theta), k*r*2.69*sin(theta), .008+.0019*sin(17*theta)*r+level)
    def ground(u, v):
        return loop(.012+.986*u,v*tau,.0018*sin(24*u*pi)**2)
    def pattern(i,j):
        row = i//2
        c = colours[row]
        if 19 <= row <= 22:
            c = 3 if abs(j%8-4) + abs(21-row)*2 in (3,4) else 0
        if row == 17 and j%4 == 2:
            c = 2
        return tone(yarn[c], .45 if i%2 else .53)
    fabric(ground,48,128,pattern)
    for i in range(5):
        n = 96
        coords = [loop(.918+i*.019,k*tau/n,.001) for k in range(n)]
        tube(coords,.011,tone((indigo,berry,saffron,berry,indigo)[i],.63),4,True)
    for i in range(144):
        a = i*tau/144
        rod(loop(.999,a),loop(1+rng.uniform(.016,.047),a+.008),(.014,.007),tone(linen,.55),4)


def exposure():
    for s in (-1,1):
        # A ribbon of 35 mm film, alternately showing blank exposures and a warped silhouette.
        def negative(u,v):
            angle = .76 + u * 3.46
            radius = .985 + (v-.5)*.117
            return (s*(2.92+1.385*radius*sin(angle)), .43+1.605*radius*cos(angle),
                    .024 + .092*(1+sin(u*17))**2*.25)
        def marks(i,j):
            if (j==1 or j==9) and i%3==0:
                return paint('896a48',.65)
            if j < 3 or j>7 or i%9==0:
                return paint('24171b',.58)
            return tone(paint('553938',.48),.7+.17*(i//9%4))
        fabric(negative,81,11,marks)
        ribbon(lambda t: (s*(2.45 + cos(t*15)*(.76+t)), 1.262+.783*sin(t*16),
                        .086+.043*cos(25*t)),.068,coal,89)
        ribbon(lambda t: (s*(2+sin(t*12)+.43*sin(25*t)), -.74-.92*t-.435*cos(t*12),
                        .063+.025*sin(34*t)),.05,walnut,68)
        for i in range(4):
            x=s*(2.76+i*.251)
            with Pose((x, .86+i*.25, .026+i*.011),(0,0,rng.uniform(-1,1))):
                box((0,0,0),(.461,.546,.009),tone(linen,.58))
                box((0,.042,.006),(.413,.391,.004),edge)
                ell((.022,.0,.008),(.094,.13,.004),coal,n=8,k=4)


def line(warm):
    for s in (-1,1):
        box((1.466*s,0,0),(.155,.123,.216),wood,.017)
        disc((1.466*s,-.067,0),.044,.031,gold if warm else copper,12,-Y)
    fn=lambda u:(2.922*u-1.461,-.114-.098*sin(u*pi),-.661*sin(pi*u)+.053*sin(6*pi*u))
    if warm:
        fairylights(fn,18)
    else:
        tube(path(fn,36), .019, rubber)
        ribbon(lambda u: (2.922*u-1.461, -.169-.081*cos(u*18),-.386*sin(pi*u)-.114*sin(20*u)),
               .074,paint('3b2831',.58),46)
    for k in range(5):
        x,y,z = fn((k+.5)/5)
        with Pose((x,y-.031,z-.236),(0,.22*sin(k*7.6+1),0)):
            box((0,0,0),(.33,.018,.427),linen,.008)
            box((0,-.013,.028),(.295,.01,.301),sea if warm else edge)
            for s in (-1,1):
                ell((.067*s,-.019,-.044),(.058,.006,.071),sepia if warm else coal,n=8,k=4)
                ell((.067*s,-.019,.05),(.051,.006,.055),straw if warm else coal,n=8,k=4)
            box((0,-.018,.214),(.052,.050,.13),straw if warm else steel,.012)
            if not warm:
                box((0,-.032,.056),(.249,.022,.054),coal)
                rod((-.132,-.03,-.182),(.091,-.03,.151),.009,rubber,4)


def garland(): line(True)
def darkroom(): line(False)
