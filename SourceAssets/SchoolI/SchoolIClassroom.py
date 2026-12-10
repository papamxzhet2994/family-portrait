"""Original low-poly classroom fixtures. XZ-centered, Y-up, front faces -Z."""

import math

DIMENSIONS = {
    # nominal width, depth, height in metres; spans include feet/overhang
    "pupil-desk": (0.66, 0.53, 0.75),
    "double-desk": (1.22, 0.57, 0.76),
    "pupil-chair": (0.45, 0.45, 0.82),
    "teacher-desk": (1.34, 0.66, 0.78),
    "lectern": (0.55, 0.48, 1.16),
    "green-board": (2.18, 0.11, 0.98),
    "grid-board": (1.55, 0.1, 0.89),
    "glass-cupboard": (0.94, 0.39, 1.8),
    "tall-cupboard": (0.8, 0.41, 1.72),
    "library-shelf": (1.1, 0.32, 1.68),
    "library-cart": (0.75, 0.39, 0.96),
    "backpack": (0.32, 0.25, 0.43),
    "notebook": (0.198, 0.255, 0.021),
    "pencil-case": (0.198, 0.091, 0.055),
    "textbook": (0.186, 0.239, 0.037),
    "stacked-books": (0.25, 0.28, 0.124),
    "wall-map": (1.16, 0.062, 0.83),
    "globe": (0.37, 0.32, 0.48),
    "portrait": (0.39, 0.047, 0.49),
    "certificate": (0.35, 0.035, 0.454),
    "timetable": (0.57, 0.061, 0.63),
    "radiator": (0.85, 0.14, 0.63),
    "day-clock": (0.42, 0.067, 0.42),
    "extra-hand-clock": (0.42, 0.078, 0.42),
    "desk-lamp": (0.27, 0.35, 0.44),
}

def b(m, mat, pos, size):
    m.box(mat, *pos, *size)

def t(m, mat, start, end, r, sides=8, end_radius=None):
    m.tube(mat, start, end, r, sides=sides, end_radius=end_radius)

def bevel(m, mat, x, y, z, w, h, d, cut):
    """Octagonal extruded slab with clipped corners, not a Unity cube."""
    outline = [(-w/2+cut,-d/2), (w/2-cut,-d/2), (w/2,-d/2+cut),
               (w/2,d/2-cut), (w/2-cut,d/2), (-w/2+cut,d/2),
               (-w/2,d/2-cut), (-w/2,-d/2+cut)]
    low = [(x+u,y-h/2,z+v) for u,v in outline]
    high = [(x+u,y+h/2,z+v) for u,v in outline]
    for i in range(8):
        j = (i+1) % 8
        m.quad(mat, (low[i],high[i],high[j],low[j]))
        m.tri(mat, ((x,y+h/2,z),high[j],high[i]))
        m.tri(mat, ((x,y-h/2,z),low[i],low[j]))

def legs(m, xs, dz, h, mat, radius=.019, spread=.025, z_shift=0):
    for x in xs:
        for sign in (-1,1):
            t(m, mat, (x+math.copysign(spread,x),radius,dz*sign+z_shift),
              (x,h,dz*.82*sign), radius, 6)
            m.cylinder("ink",x+math.copysign(spread,x),.013,dz*sign+z_shift,radius*1.14,.026,count=7)

def desk(m, double):
    w,d,h,_ = (DIMENSIONS["double-desk"] if double else DIMENSIONS["pupil-desk"]) + (None,)
    bevel(m,"varnish",0,h-.021,0,w,.04,d,.033)
    bevel(m,"ink",0,h-.048,0,w-.017,.018,d-.017,.028)
    if double:
        # Welded U sections rather than four separate chair-like legs.
        for x in (-.49,.49):
            t(m,"mint",(x,.035,-.22),(x,.035,.23),.021,6)
            t(m,"mint",(x,.035,.23),(x,.695,.145),.024,6)
            t(m,"mint",(x,.695,.145),(x,.695,-.16),.024,6)
            for z in (-.22,.21):
                b(m,"ink",(x,.017,z),(.054,.034,.054))
        b(m,"wood",(0,.56,.165),(1.0,.22,.036))
        b(m,"mint",(0,.29,.12),(.98,.039,.037))
        for x in (-.31,.31):
            b(m,"ink",(x,.674,-.07),(.37,.02,.23))
    else:
        legs(m,(-.237,.237),.186,.727,"blue",spread=.035)
        b(m,"blue",(0,.604,.102),(.48,.025,.27))
        for x in (-.247,.247):
            t(m,"blue",(x,.32,-.12),(x,.32,.15),.012,6)
        b(m,"wood",(0,.614,.222),(.49,.15,.025))
        b(m,"ink",(.236,.751,.146),(.063,.002,.006))

def chair(m):
    legs(m,(-.143,.143),.158,.44,"mint",radius=.017,spread=.024)
    bevel(m,"varnish",0,.451,-.01,.389,.036,.362,.044)
    for x in (-.16,.16):
        t(m,"mint",(x,.381,.123),(x,.761,.173),.018,6)
        t(m,"mint",(x,.15,-.106),(x,.151,.152),.011,6)
    b(m,"varnish",(0,.722,.168),(.333,.174,.035))
    b(m,"ink",(0,.736,.149),(.094,.012,.003))

def teacher(m):
    bevel(m,"varnish",0,.752,0,1.34,.056,.66,.022)
    for x in (-.585,.585):
        b(m,"wood",(x,.366,.016),(.042,.732,.545))
        b(m,"ink",(x,.015,.013),(.055,.03,.551))
    b(m,"wood",(0,.48,.246),(1.15,.42,.045))
    b(m,"wood",(.353,.356,-.02),(.407,.69,.403))
    for i in range(3):
        y=.147+i*.193
        b(m,"wood",(.353,y,-.235),(.372,.164,.035))
        b(m,"ink",(.353,y+.044,-.255),(.114,.015,.018))
        b(m,"metal",(.353,y+.05,-.265),(.071,.011,.014))
    b(m,"paper",(-.463,.782,.175),(.19,.004,.094))

def lectern(m):
    bevel(m,"wood",0,.052,0,.47,.104,.42,.035)
    b(m,"wood",(0,.543,.019),(.43,.976,.34))
    b(m,"ink",(0,.512,-.155),(.35,.91,.022))
    b(m,"wood",(0,.523,-.172),(.27,.75,.019))
    top=[(-.275,1.01,-.24),(-.275,1.16,.228),(.275,1.16,.228),(.275,1.01,-.24)]
    m.quad("wood",top)
    low=[(x,y-.046,z) for x,y,z in top]
    m.quad("ink",tuple(reversed(low)))
    for i in range(4):
        j=(i+1)%4
        m.quad("wood",(top[j],top[i],low[i],low[j]))
    b(m,"ink",(0,1.017,-.212),(.439,.024,.021))

def frame(m,w,h,zh=.034,mat="wood",thick=.03):
    for x in (-(w-thick)*.5,(w-thick)*.5):
        b(m,mat,(x,h*.5,0),(thick,h,zh))
    for y in (thick*.5,h-thick*.5):
        b(m,mat,(0,y,0),(w-thick*2,thick,zh))

def board(m,grid):
    w,_,h=DIMENSIONS["grid-board" if grid else "green-board"]
    frame(m,w,h,.043,"wood")
    b(m,"chalkboard",(0,h/2,.006),(w-.06,h-.06,.029))
    b(m,"ink",(0,.038,-.038),(w-.15,.023,.078))
    for i in range(3):
        b(m,"chalk",(-w*.26+i*.047,.057,-.054-i*.004),(.033,.014,.011))
    b(m,"wood",(w*.298,.076,-.049),(.099,.046,.039))
    if grid:
        for i in range(9):
            b(m,"mint",(-.566+i*.14,h*.5,-.011),(.005,.62,.002))
        for i in range(5):
            b(m,"mint",(0,.166+i*.138,-.012),(1.17,.005,.002))
        t(m,"chalk",(-.55,.29,-.014),(0,.48,-.014),.006,5)
        t(m,"chalk",(0,.48,-.014),(.54,.65,-.014),.006,5)
    else:
        # Sparse half-erased exercise strokes. Readable silhouette, no lettering texture.
        for pair in [((-.50,.65),(-.15,.65)),((-.49,.69),(-.49,.52)),
                     ((.06,.54),(.16,.71)),((.16,.71),(.28,.54)),
                     ((.1,.61),(.24,.61)),((.44,.63),(.54,.63)),
                     ((.49,.69),(.49,.58)),((.63,.65),(.76,.65)),
                     ((-.51,.36),(-.27,.36)),((-.17,.36),(.01,.36))]:
            a,c=pair
            t(m,"chalk",(*a,-.012),(*c,-.012),.007,5)

def book(m,x,y,z,w,h,d,mat):
    b(m,mat,(x,y+h*.5,z),(w,h,d))
    b(m,"paper",(x,y+h*.5,z-.002),(w-.014,h*.70,d+.005))
    b(m,mat,(x-w*.5+.011,y+h*.5,z),(.023,h,d+.009))

def shelves(m,name):
    w,d,h=DIMENSIONS[name]
    if name=="library-cart":
        for x in (-.277,.277):
            for z in (-.133,.133):
                t(m,"rubber",(x-.016,.055,z),(x+.016,.055,z),.055,12)
                t(m,"metal",(x,.088,z),(x,.83,z),.016,6)
        for y in (.22,.55,.81):
            b(m,"blue",(0,y,0),(.68,.03,.33))
            b(m,"blue",(0,y+.031,.144),(.68,.038,.036))
        t(m,"metal",(.28,.925,-.15),(.28,.925,.15),.016,8)
        for i in range(4):
            book(m,-.18+i*.102,.829,.01,.089,.034-i*.003,.13,("wood","mint","ink","paper")[i])
        return
    mat="mint" if name=="glass-cupboard" else "wood"
    z0=d/2-.022
    b(m,"ink",(0,.04,0),(w-.035,.08,d-.04))
    for x in (-w/2+.019,w/2-.019):
        b(m,mat,(x,(h+.08)*.5,0),(.038,h-.08,d))
    b(m,mat,(0,h-.022,0),(w,.044,d))
    b(m,"ink",(0,h*.5,z0),(w-.025,h-.035,.029))
    if name=="tall-cupboard":
        for x in (-w*.244,w*.244):
            b(m,"wood",(x,h*.514,-d/2+.026),(w*.465,h*.848,.034))
            b(m,"ink",(x,h*.823,-d/2+.008),(.18,.065,.008))
            hx=x*.23
            b(m,"metal",(hx,h*.517,-d/2+.004),(.017,.107,.019))
        return
    for i,y in enumerate((.145,.455,.782,1.10,1.428)):
        b(m,mat,(0,y,.001),(w-.057,.023,d-.057))
        x=-w*.427
        for j in range((5,7,4,8,3)[i]):
            ww=.034+((i*3+j*5)%4)*.009
            bh=.13+((i*7+j*3)%8)*.015
            zz=.006+(j%3)*.008
            b(m,("mint","wood","blue","ink")[j%4],(x,y+.012+bh/2,zz),(ww,bh,d*.61))
            b(m,"paper",(x,y+.042,-d*.28+zz),(.012,.036,.003))
            x+=ww+.011
    if name=="glass-cupboard":
        # Inset and reflected highlights on the rails; no opaque panes hiding contents.
        for x in (-w*.235,w*.235):
            for y in (.22,h-.13):
                b(m,"chrome",(x,y,-d*.48),(w*.456,.024,.019))
        for x in (-w*.463,0,w*.463):
            b(m,"metal",(x,h*.536,-d*.48),(.015,h*.859,.019))
        for side in (-1,1):
            x=side*.035
            b(m,"ink",(x,.894,-d*.52),(.021,.071,.02))
            for y in (.74,.77):
                t(m,"glassGreen",(side*.28,y,-d*.456),(side*.168,y+.066,-d*.456),.003,5)

def backpack(m):
    bevel(m,"fabric",0,.218,.019,.283,.36,.19,.038)
    bevel(m,"ink",0,.054,.017,.302,.108,.207,.04)
    bevel(m,"fabric",0,.147,-.041,.261,.181,.144,.034)
    bevel(m,"fabric",0,.319,.002,.275,.14,.205,.048)
    for x in (-.089,.089):
        t(m,"ink",(x,.105,.114),(x*.87,.244,.124),.014,6)
        t(m,"ink",(x*.87,.244,.124),(x,.365,.105),.014,6)
    for a,c in [((-.116,.225,-.115),(.116,.225,-.115)),((-.122,.333,-.091),(.122,.333,-.091)),
                ((-.056,.402,.02),(.059,.402,.02))]:
        t(m,"ink",a,c,.011,7)
    b(m,"metal",(.077,.196,-.118),(.014,.045,.009))
    b(m,"paper",(-.021,.17,-.118),(.052,.031,.003))

def stationery(m,name):
    if name=="pencil-case":
        bevel(m,"felt",0,.0245,0,.197,.049,.091,.022)
        t(m,"ink",(-.076,.05,-.006),(.074,.05,-.006),.004,6)
        b(m,"metal",(.063,.051,-.005),(.027,.008,.01))
    elif name=="notebook":
        book(m,0,0,0,.192,.019,.245,"mint")
        b(m,"paper",(.029,.0201,.010),(.085,.002,.153))
        for i in range(5):
            b(m,"blue",(.03,.022,-.042+i*.025),(.074,.001,.005))
    elif name=="textbook":
        book(m,0,0,0,.186,.035,.229,"wood")
        b(m,"ink",(.021,.036,.03),(.097,.002,.099))
        b(m,"paper",(.031,.037,.032),(.058,.002,.009))
        b(m,"paper",(.031,.037,.013),(.064,.002,.006))
    else:
        for w,h,d,mat,x,y,z in [(.229,.042,.25,"wood",0,0,0),(.186,.034,.231,"blue",-.022,.042,.016),
                                 (.213,.028,.204,"ink",.016,.076,-.027),(.131,.02,.171,"mint",.049,.104,-.041)]:
            book(m,x,y,z,w,h,d,mat)

def wall_map(m):
    w,d,h=DIMENSIONS["wall-map"]
    b(m,"paper",(0,.382,0),(w-.058,.721,.016))
    for y in (.024,.755):
        t(m,"wood",(-w*.5,y,-.014),(w*.5,y,-.014),.024,12)
    t(m,"ink",(-w*.415,.762,-.007),(0,.826,-.007),.004,6)
    t(m,"ink",(0,.826,-.007),(w*.415,.762,-.007),.004,6)
    for i in range(7):
        x=-.407+i*.134
        b(m,"blue",(x,.402,-.010),(.003,.628,.002))
    for i in range(4):
        b(m,"blue",(0,.172+i*.153,-.011),(.981,.003,.002))
    # Hand-cut atlas strips: broad coastline silhouettes separated by channels.
    contours=[
        (-.444,.478,-.33,.595,-.22,.56,-.277,.302,-.387,.363),
        (-.211,.325,-.147,.315,-.10,.244,-.145,.163,-.230,.22),
        (-.048,.487,.061,.571,.135,.548,.21,.65,.424,.57,.45,.465,.26,.45,.16,.34,.02,.38),
        (.046,.408,.144,.44,.213,.382,.183,.263,.102,.198,.053,.29),
        (.312,.281,.408,.29,.46,.198,.365,.171,.302,.226),
    ]
    for j,c in enumerate(contours):
        coords=list(zip(c[::2],c[1::2]))
        pts=[(x,y,-.014) for x,y in coords]
        cx=sum(x for x,y in coords)/len(coords)
        cy=sum(y for x,y in coords)/len(coords)
        for i in range(len(pts)):
            m.tri("mint" if j%2==0 else "blue",((cx,cy,-.014),pts[i],pts[(i+1)%len(pts)]))

def globe(m):
    m.cylinder("ink",0,.035,0,.130,.07,count=12)
    t(m,"metal",(0,.06,0),(-.056,.244,.001),.016,8)
    center=(0,.312,0)
    bands=[]
    for i in range(6):
        a=-math.pi/2+math.pi*i/5
        bands.append([(math.cos(j*math.tau/12)*math.cos(a)*.143,
                       center[1]+math.sin(a)*.143,
                       math.sin(j*math.tau/12)*math.cos(a)*.143) for j in range(12)])
    for i in range(5):
        for j in range(12):
            k=(j+1)%12
            mat="mint" if ((i*11+j*7+3)%13 in (1,2,3,7,11) and i not in (0,4)) else "blue"
            lo,hi=bands[i],bands[i+1]
            if i==0: m.tri(mat,(lo[j],hi[j],hi[k]))
            elif i==4: m.tri(mat,(lo[j],hi[j],lo[k]))
            else: m.quad(mat,(lo[j],hi[j],hi[k],lo[k]))
    arc=[]
    for i in range(13):
        a=-1.24+(math.pi+.52)*i/12
        arc.append((math.cos(a)*.177,.301+math.sin(a)*.177,.026+math.cos(a)*.035))
    for left,right in zip(arc,arc[1:]):
        t(m,"wood",left,right,.008,6)
    t(m,"metal",(.068,.459,0),(-.067,.167,0),.006,6)

def notices(m,name):
    w,d,h=DIMENSIONS[name]
    frame(m,w,h,d*.64,"ink" if name=="portrait" else "wood",thick=.023)
    b(m,"paper",(0,h*.5,.003),(w-.038,h-.04,.013))
    z=-.009
    if name=="timetable":
        b(m,"blue",(0,h*.83,z),(.448,.083,.01))
        for i in range(4):
            b(m,"mint",(-.173+i*.115,h*.451,z),(.106,.35,.006))
            for j in range(5):
                b(m,"ink",(-.174+i*.114,.147+j*.069,z-.005),(.068-.011*((i*j+1)%3),.007,.003))
        b(m,"chalk",(.086,h*.82,z-.009),(.174,.012,.005))
    elif name=="certificate":
        b(m,"wood",(0,h*.829,z),(.193,.015,.005))
        for i,w0 in enumerate((.213,.16,.205,.152)):
            b(m,"ink",(0,h*.686-i*.036,z),(w0,.005,.003))
        t(m,"blue",(.058,.13,z),(.058,.13,z-.004),.032,12)
        for x in (-.077,.067):
            t(m,"ink",(x-.033,.075,z),(x+.033,.098,z),.003,6)
    else:
        b(m,"blue",(0,h*.55,z),(.231,.303,.006))
        # Flat low-relief anonymous school portrait, silhouetted collar/jacket.
        body=[(-.089,.151,z-.005),(-.077,.217,z-.005),(-.024,.244,z-.005),
              (.023,.244,z-.005),(.076,.211,z-.005),(.087,.151,z-.005)]
        for i in range(1,len(body)-1):
            m.tri("ink",(body[0],body[i],body[i+1]))
        t(m,"wood",(0,.286,z-.008),(0,.286,z-.017),.053,10,end_radius=.043)
        m.tri("chalk",((-.021,.246,z-.012),(.021,.247,z-.012),(0,.208,z-.012)))
        for x in (-.019,.016):
            b(m,"ink",(x,.295,z-.019),(.01,.005,.003))
        b(m,"ink",(0,.097,z),(.123,.007,.004))

def radiator(m):
    for i in range(10):
        x=-.33+i*.073
        bevel(m,"enamel",x,.294,0,.055,.5,.105,.012)
        for y in (.112,.481):
            t(m,"enamel",(x-.031,y,0),(x+.031,y,0),.035,7)
    for x in (-.278,.278):
        b(m,"ink",(x,.044,.014),(.045,.088,.093))
    t(m,"metal",(-.36,.452,0),(-.413,.452,0),.024,8)
    t(m,"metal",(-.413,.451,0),(-.413,.579,0),.018,8)
    m.cylinder("rustRed",-.413,.598,0,.022,.035,count=8)

def clock(m,strange):
    r=.21
    center=(0,r,.001)
    t(m,"ink",center,(0,r,-.044),r,16)
    t(m,"paper",(0,r,-.044),(0,r,-.049),r-.019,16)
    for i in range(12):
        a=i*math.tau/12
        direction=(math.sin(a),math.cos(a))
        start= r-.047 if i%3==0 else r-.039
        end=r-.027
        t(m,"ink",(direction[0]*start,r+direction[1]*start,-.051),
          (direction[0]*end,r+direction[1]*end,-.051),.004 if i%3==0 else .0026,5)
    hands=[(-2.01,.087,"ink",.007),(.612,.132,"ink",.004)]
    if strange:
        hands.extend([(-.43,.154,"blue",.004),(2.21,.117,"mint",.004),
                      (3.17,.164,"blue",.0035),(1.56,.102,"wood",.004)])
    for i,(angle,length,mat,rad) in enumerate(hands):
        z=-.056-i*.0021
        t(m,mat,(0,r,z),(math.sin(angle)*length,r+math.cos(angle)*length,z),rad,5,end_radius=rad*.42)
    t(m,"metal",(0,r,-.055),(0,r,-.076 if strange else -.062),.013,10)

def lamp(m):
    m.cylinder("ink",0,.02,.049,.103,.04,count=11)
    t(m,"metal",(0,.04,.055),(-.041,.278,.058),.015,7)
    t(m,"metal",(-.041,.278,.058),(.013,.382,-.041),.014,7)
    t(m,"enamel",(.016,.416,-.062),(.027,.343,-.085),.044,10,end_radius=.091)
    m.cylinder("paper",.027,.342,-.086,.072,.012,count=9)
    b(m,"mint",(0,.043,-.004),(.022,.008,.025))

def build(name,m):
    """Append one named original fixture to the shared mesh accumulator."""
    if name not in DIMENSIONS:
        raise KeyError(name)
    if name in ("pupil-desk","double-desk"): desk(m,name=="double-desk")
    elif name=="pupil-chair": chair(m)
    elif name=="teacher-desk": teacher(m)
    elif name=="lectern": lectern(m)
    elif name in ("green-board","grid-board"): board(m,name=="grid-board")
    elif name in ("glass-cupboard","tall-cupboard","library-shelf","library-cart"): shelves(m,name)
    elif name=="backpack": backpack(m)
    elif name in ("notebook","pencil-case","textbook","stacked-books"): stationery(m,name)
    elif name=="wall-map": wall_map(m)
    elif name=="globe": globe(m)
    elif name in ("portrait","certificate","timetable"): notices(m,name)
    elif name=="radiator": radiator(m)
    elif name in ("day-clock","extra-hand-clock"): clock(m,name=="extra-hand-clock")
    elif name=="desk-lamp": lamp(m)
