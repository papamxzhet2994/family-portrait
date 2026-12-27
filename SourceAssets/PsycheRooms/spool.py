"""An oversized home recorder pulled apart at the splice."""
from atelier import *

bakelite = paint('352c2c',.48)
oxblood = paint('771f1e',.48)
teal = paint('3a605c',.48)
tape = paint('352026',.65)
silver = paint('baaa8a',.67)


def screw(at, r=.025):
    disc(at,r,r*.44,steel,10)
    box(V(at)+.45*r*Z,(1.5*r,.31*r,.014),coal,angle=rng.uniform(-1.5,1.5))


def dial(x, y, z, r=.117):
    p = V((x,y,z))
    disc(p,r+.02,.05,rubber,24)
    disc(p+Z*.049,r,.096,silver,24)
    disc(p+Z*.145,r*.81,.017,bakelite,22)
    for i in range(16):
        d = V((cos(i*tau/16),sin(i*tau/16),0))
        rod(p+d*r+Z*.067,p+d*r+Z*.122, .007, edge,4)
    rod(p+Z*.163, p+Z*.163+V((r*.35,r*.61,0)),.011, linen,5)


def meter():
    box((0,0,.0),(.54,.37,.09),rubber,.044)
    box((0,0,.039),(.487,.287,.056),gold,.021)
    box((0,0,.066),(.454,.256,.024),lamp,.011)
    for i in range(15):
        d = V((sin(i*.125-.875),cos(i*.125-.875),0))
        c = V((0,-.17,.08))
        rod(c+.221*d,c+(.27 if i%2 else .25)*d, .007,coal if i < 10 else russet,4)
    box((0,-.099,.089),(.194,.055,.028),bakelite,.013)
    rod((0,-.097,.103),(.094,.104,.09),.009,rubber,6)


def deck():
    # Dark lacquer, split with an exposed bank of piano switches.
    box((0,0,.159),(2.14,1.99,.29),bakelite,.092)
    box((0,0,.269),(2.02,1.89,.163),walnut,.065)
    box((0,0,.37),(1.89,1.85,.092),teal,.036)
    for s in (-1,1):
        x = s*1.012
        box((x,0,.286),(.155,1.932,.332),wood,.047)
        box((x,0,.435),(.106,1.87,.044),straw,.021)
        for t in (-1,1):
            box((x,t*.877,.435),(.145,.161,.064),edge,.019)
            screw((x,t*.877,.468),.031)
            screw((s*.787,t*.54,.416),.021)
    deck_center = (0,.061,.42)
    disc(deck_center,.674,.036,rubber,48)
    torus((0,.061,.449),.674,.014,silver,steps=44)
    torus((0,.061,.456),.512,.058,tape,steps=40)
    for j in range(3):
        torus((0,.061,.483),.46-j*.025,.008,edge,steps=36,n=4)
    box((0,-.766,.433),(1.248,.361,.057),coal,.025)
    for i in range(6):
        x = (i-2.5)*.198
        with Pose((x,-.747,.509),(-.39 if i==4 else .18,0,0)):
            box((0,0,0),(.171,.304,.103),russet if i==4 else chalk,.022)
            box((0,-.072,.053),(.108,.032,.006),oxblood if i==4 else sepia)
            if i==4:
                disc((0,.022,.053),.041,.016,pilot,13)
    with Pose((0,.815,.436),(.11,0,0)):
        meter()
    for s in (-1,1):
        dial(s*.767,-.745,.413)
        for j in range(10):
            x=s*(.365+j*.054)
            box((x,.795,.418),(.034,.173,.024),coal,.009)
        for j in range(6):
            disc((.807*s,.43-j*.135,.419),.032,.024,pilot if s>0 and j<4 else gold if j==4 else rubber,10)
    # Thick braided carrying handle with a cracked red sleeve.
    tube(path(lambda t:(.69*cos(pi*t), 1.01+.194*sin(t*pi), .22),18), .041, rubber)
    rod((-.274,1.185,.22),(.274,1.185,.22),.082,oxblood,12)
    for j in (-1,1):
        torus((.255*j,1.185,.22),.081,.014,steel,axis=X,steps=14)
    for j in range(12):
        box((-.32+j*.055,-.999,.208),(.026,.01,.111),coal,.004)
    disc((-.75,-.995,.209),.075,.033,steel,16,-Y)
    disc((-.75,-1.03,.209),.057,.011,coal,16,-Y)


def wheel():
    # A rotating open reel. The pivot stays at the hub.
    torus((0,0,.0),.553,.043,edge,steps=48)
    torus((0,0,.022),.564,.016,silver,steps=52)
    disc((0,0,-.04),.27,.1,oxblood,32)
    for i in range(3):
        with Pose(angles=(0,0,tau*i/3+.26)):
            def blade(u,v):
                return .162+.384*u, (v-.5)*(.276-.094*u)+.094*sin(pi*u), .019+.027*cos((v-.5)*pi)
            fabric(blade,8,6,lambda x,y: gold if x==7 else silver)
            tube(path(lambda t:blade(t,1),10),.011,rubber,5)
            screw((.302,.086,.049),.022)
    disc((0,0,.024),.186,.042,edge,24)
    disc((0,0,.069),.12,.025,silver,22)
    torus((0,0,.093),.083,.022,coal,steps=22)
    spin((0,0,.09),[(.05,0),(.052,.049),(.034,.076)],copper,10)


def cassette():
    box((0,0,.081),(1.16,.736,.141),coal,.05)
    box((0,0,.154),(1.091,.627,.027),chalk,.011)
    box((0,.108,.174),(1.076,.22,.022),russet,.01)
    box((0,-.063,.193),(.925,.224,.037),rubber,.017)
    for j in range(3):
        box((-.12,.111+j*.042,.191),(.523,.017,.007),walnut,angle=.043-j*.019)
    box((0,-.067,.214),(.256,.123,.012),steel)
    for x in (-.283,.283):
        disc((x,-.059,.208),.116,.018,steel,18)
        torus((x,-.059,.235),.075,.024,chalk,steps=16)
        disc((x,-.059,.231),.051,.012,coal,14)
    for x in (-.493,.493):
        for y in (-.245,.245):
            screw((x,y,.17),.025)
    for j in range(4):
        disc((j*.184-.28,-.262,.174),.026,.018,bakelite,9)


def unwound():
    # Double-sided PET ribbon. Alternating coils touch the floor before curling back up.
    with Pose((.3,.21,0),(.0,.0,.36),.71):
        cassette()
    def stray(t):
        a = t*tau*2.7
        return (.36*cos(a)-.45*t, -.16+sin(a)*.37, .1+.075*sin(1.7*a))
    ribbon(stray,.065,tape,64)
    tube(path(stray,48),.007,copper,4)
    with Pose((-.6,.24,.02),(.0,.13,-.29)):
        disc((0,0,.08),.24,.043,tape,30)
        torus((0,0,.132),.083,.033,chalk,steps=16)
        torus((0,0,.124),.187,.009,bakelite,steps=24,n=4)


def snarl():
    def coil(t):
        a = t*tau*2.36
        return (.14+sin(a)*(.34-.15*t)+.21*t, .57+.4*t+.21*cos(a), .46+1.4*t-.27*sin(2*a))
    def edge_at(t):
        return V(coil(t))+V((0,.029*cos(t*16),.024*sin(t*16)))
    ribbon(coil,.107,tape,86)
    tube(path(edge_at,72),.007,copper,4)
    ribbon(lambda t: (-.3+.46*cos(t*11),.73+.24*sin(t*11),.49+.78*t+.25*sin(14*t)),.064,oxblood,64)


def flash(y,z,scale):
    with Pose((0,y,z),scale=scale):
        pts = [(.151,0,.45),(-.18,0,-.031),(.202,0,.035),(-.16,0,-.46)]
        for p,q in zip(pts,pts[1:]):
            rod(p,q,.055,lamp,6)


def leaf():
    box((0,0,0),(1.524,.134,2.4),bakelite,.058)
    for s in (-1,1):
        for i in range(8):
            x = -.64+i*.183
            box((x,s*.074,0),(.176,.022,2.317),tone(wood if i%3 else walnut,.6),.009)
        for i in range(5):
            z = -.958 + i*.462
            with Pose((0,s*.12,z),(0, (.081 if i%2 else -.057),0)):
                box((0,0,0),(1.506,.059,.096),oxblood if i%2 else edge,.022)
                for x in (-.656,.656):
                    disc((x,s*.035,0),.037,.018,silver,10,s*Y)
        for j in range(5):
            ribbon(lambda t:(-.728+t*1.46, s*(.166+.039*sin(7*t)), .192*j-.54 + (.58 if j%2 else -.64)*(t-.5)),
                   .096, tape if j%2 else rubber, 24)
        with Pose((0,.217*s,.386),(0,pi/4,0)):
            box((0,0,0),(.682,.065,.682),russet,.026)
            box((0,.046*s,0),(.577,.037,.577),rubber,.016)
        flash(s*.29,.386,.74)
        for k in range(4):
            box((-.29+k*.2,.136*s,.988),(.159,.06,.044),pilot if k<2 else edge,.016)


def portal():
    # A splintered frame holds two salvaged tape heads with the ribbon caught between them.
    for s in (-1,1):
        with Pose((s*.948,-.166,.026),(0,.035*s,0)):
            box((0,0,1.24),(.222,.198,2.48),bakelite,.049)
            box((-.081*s,-.113,1.21),(.063,.048,2.407),oxblood,.023)
            for i in range(8):
                z = i*.28+.18
                with Pose((s*.084,-.116,z),(0,-s*.43,0)):
                    box((0,0,0),(.278,.093,.132),wood if i%4==0 else rubber,.018)
                    disc((0,-.043,0),.033,.01,steel,12,-Y)
                if i%2==0:
                    box((0,-.126,z+.119),(.138,.044,.052),pilot,.019)
            with Pose((0,-.18,2.405),(1.34,.0,s*.04),.618):
                disc((0,0,-.071),.538,.049,tape,28)
                wheel()
        tube([(s*1.171,-.17,2.337),(s*.53,-.193,2.755),(-s*.076,-.251,2.57)],
             [.08,.113,.045],walnut,7)
        ribbon(lambda t: (s*(1.02+.18*sin(16*t)),-.36+.127*cos(t*16),.176+2.28*t), .084, tape,54)
    with Pose((0,-.33,2.67),(1.23,-.196,0),.82):
        cassette()
    ribbon(lambda t:(-1.11+t*2.22, -.484+.103*cos(t*27),2.54+.226*sin(t*10)+.116*sin(20*t)),.068,oxblood,50)


def sill():
    box((0,0,.036),(1.52,1.55,.058),rubber,.026)
    box((0,0,.069),(1.402,1.43,.017),oxblood,.006)
    box((0,0,.086),(.91,.91,.023),coal,.011,pi/4)
    bolt = [(.128,.526),(-.249,-.074),(.044,-.035),(-.113,-.521),(.245,.128),(-.034,.063)]
    outline = [(.92*x,y,z) for z in (.097,.124) for x,y in bolt]
    part.mesh(outline, strip(2,6,True)+[(5,4,3,2,1,0),(6,7,8,9,10,11)],lamp,False)
    for s in (-1,1):
        for i in range(9):
            y=(i-4)*.154
            box((s*.649,y,.092),(.077,.086,.017),pilot if i%4==0 else edge,.007)
        for v in (-1,1):
            screw((.54*s,.594*v,.088),.037)
