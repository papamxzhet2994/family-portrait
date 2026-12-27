"""Physical controls, repair marks, signal inlays. Local axes match each existing instrument."""
from math import radians
from atelier import *

nickel, warmbrass = paint('cab6a0',.73), paint('ba7940',.71)
bakelite, ebony = paint('423437',.49), paint('161721',.4)
oxide, cherry, plum = paint('853028',.56), paint('ce4a31',.48), paint('974871',.42)
ivory = paint('ede0b4',.48)
mint, peach, red = paint('72d4b8',.94), paint('ffb970',.93), paint('ff6032',.94)
blue, lilac, amber = paint('6eccec',.94), paint('e889b0',.94), paint('ef882e',.94)


def cubic(a,b,c,d,steps=12):
    a,b,c,d = [V(p) for p in (a,b,c,d)]
    return path(lambda t: a*(1-t)**3+3*b*t*(1-t)**2+3*c*t*t*(1-t)+d*t**3,steps)


def curve(pts, detail=4):
    p=[V(v) for v in pts]
    out=[]
    for i in range(len(p)-1):
        a,b,c,d=p[max(0,i-1)],p[i],p[i+1],p[min(len(p)-1,i+2)]
        for k in range(detail):
            t=k/detail
            out.append(.5*(2*b + (-a+c)*t + (2*a-5*b+4*c-d)*t*t + (-a+3*b-3*c+d)*t**3))
    return out+[p[-1]]


def pin(x,y,z,r=.007,metal=nickel):
    disc((x,y,z),r,.003,metal,10)
    box((x,y,z+.0032),(r*1.35,.002,.001),ebony,0,x*47+y*3)


def pulse(pts,h,r,color):
    tube([(x,y,h) for x,y in pts],r,color,8)
    for x,y in (pts[0],pts[-1]):
        ell((x,y,h),(r,r,r),color,n=7,k=4)


def socket(x,y,z,axis,casing,scale=1):
    p=V((x,y,z))
    for a,b,r,c in [(0,.032,.015,warmbrass),(.027,.083,.024,casing),(.078,.118,.016,bakelite)]:
        spin(p, [(r*.9*scale,a*scale),(r*scale,(a+.004)*scale),(r*scale,(b-.004)*scale),(r*.9*scale,b*scale)],c,12,axis)
    for h in (.036,.052,.075,.09,.102,.113):
        torus(p+axis*h*scale,(.024 if h<.08 else .016)*scale,.0028*scale,nickel if h<.08 else ebony,axis,12,4)


def dial(x,y,z,r,at,c):
    disc((x,y,z),r,.007,ebony,22)
    disc((x,y,z+.004),r*.87,.007,c,22)
    torus((x,y,z+.009),r*.85,.0028,nickel,Z,22,5)
    box((x+.48*r*cos(at),y+.48*r*sin(at),z+.012),(.85*r,.007,.003),ivory,.001,at)


def distortion():
    for x,a in [(-.139,2.46),(0,1.34),(.139,.58)]:
        dial(x,.214,.108,.042,a,oxide)
    # A cast, slightly sloped tread with a visibly squared-off transfer curve.
    with Pose((0,-.116,.107),(-.0848,0,0)):
        box((0,0,0),(.302,.163,.019),warmbrass,.009)
        box((0,0,.009),(.291,.15,.014),oxide,.006)
        box((0,0,.015),(.254,.128,.009),ebony,.004)
        pulse([(-.112,0),(-.096,0),(-.084,.038),(-.026,.038),(-.012,.03),
               (.009,-.03),(.021,-.038),(.081,-.038),(.098,0),(.112,0)],.020,.009,red)
        for x in (-.135,.135):pin(x,0,.016,.005)
    # Coax curves around the housing. The second jack hangs clear of the enclosure.
    socket(-.268,.11,-.029,-X,oxide)
    cord=curve([(-.38,.11,-.029),(-.421,.085,-.004),(-.432,-.024,.018),
                (-.388,-.151,.007),(-.333,-.12,-.024),(-.386,-.075,-.052),
                (-.427,-.122,-.036),(-.399,-.212,.013),(-.342,-.26,.024)])
    tube(cord,.013,ebony,8)
    axis=V((.66,-.75,0)).normalized()
    p=cord[-1]+axis*.108
    socket(*p,-axis,cherry)
    for start,length,r,col in ((-.014,.086,.011,nickel),(.053,.009,.012,rubber),(.07,.016,.013,warmbrass)):
        rod(p+axis*start,p+axis*(start+length),r,col,9)
    for y in (.057,.011,-.038,-.086):
        box((.219,y,.026+y*.075),(.018,.021,.014),cherry,.004)
    return Matrix.Translation((0,0,.006)) @ Matrix.Diagonal((1,1,.968,1)) @ Matrix.Rotation(radians(58),4,'X')


def fuzz():
    # A run of stamped saw teeth fitted around the existing stomp switch.
    with Pose((0,-.111,.010),(.18,0,0)):
        box((-.106,0,.002),(.13,.092,.012),plum,.006)
        box((-.106,0,.007),(.12,.081,.009),ebony,.004)
        pulse([(-.16,0),(-.135,.024),(-.135,-.024),(-.106,.024),(-.106,-.024),
               (-.076,.024),(-.076,-.024),(-.05,0)],.014,.0068,lilac)
    for s in (-1,1):
        dial(s*.118,.108,.114,.05,(pi-.68 if s<0 else .68),plum)
        for j in range(5):
            angle=.39+j*.55
            xx=s*.118+.076*cos(angle)
            yy=.108+.076*sin(angle)
            box((xx,yy,.038+yy*.183),(.013,.005,.006),ivory,.002,angle)
    torus((.015,-.132,.022),.045,.006,nickel)
    disc((.015,-.132,.062),.025,.006,plum)
    # A small hand-wound pickup, secured in a bent side cradle by two nylon bands.
    for y in (-.07,.116):
        box((-.245,y,-.021),(.091,.027,.049),edge,.008)
    with Pose((-.301,.027,.003),(-pi/2,0,0)):
        for t in (0,1):
            z=-.122+t*.221
            disc((0,0,z),.066,.022,bakelite)
            torus((0,0,z+.009),.063,.004,warmbrass)
        rod((0,0,-.10),(0,0,.100),.045,copper,16)
        tube(path(lambda t:(.046*cos(t*26*pi),.046*sin(t*26*pi),-.093+.184*t),166),.0068,warmbrass)
        for z in (-.074,.042):
            disc((0,0,z),.053,.023,ebony)
    for i in range(3):
        cord=curve([(-.3,.14,.006),(-.312,.206,.029),(-.257+i*.016,.24,.062),
                    (-.201+i*.011,.209,.081),(-.185+i*.014,.17,.057)])
        tube(cord,.0038,(cherry,ivory,plum)[i],6)
    return Matrix.Translation((-.040,0,.005)) @ Matrix.Rotation(radians(54),4,'X')


def delay():
    # Bicolour hub clamps, tape guides, physical speed indicators on the two spools.
    for i,x in enumerate((-.139,.139)):
        torus((x,.06,.124),.094,.005,oxide if i==0 else warmbrass,Z,36,6)
        disc((x,.06,.128),.022,.010,ebony)
        disc((x,.06,.135),.015,.009,cherry if i==0 else ivory)
        for j in range(3):
            a=j*2*pi/3+(.25 if not i else -.44)
            box((x+.091*cos(a),.06+.091*sin(a),.129),(.016,.01,.004),ivory,.002,a)
    for s in (-1,1):
        for y in (-.183,.186):pin(s*.291,y,.137,.011)
    # Three decreasing pulses in a raised insert along the top edge.
    with Pose((.115,.203,.141)):
        box((0,0,0),(.25,.063,.015),ebony,.007)
        for j in range(3):
            height=.024-.005*j
            tube([(-.099+.066*j,-height,.007),(-.069+.066*j,0,.009),
                  (-.099+.066*j,height,.007)],.007,(peach,amber,cherry)[j])
        box((.092,0,.009),(.013,.042,.006),ivory,.003)
    # Twisted off the left reel, threaded back behind the tape head.
    tape=curve([(-.224,.073,.098),(-.254,.149,.153),(-.361,.215,.206),(-.443,.132,.209),
                (-.412,.041,.201),(-.381,.11,.119),(-.438,.145,.062),(-.502,.076,.112),
                (-.475,-.025,.141),(-.326,-.078,.177),(-.253,-.048,.141),(-.170,-.035,.10)],6)
    rails=[[],[]]
    for i,p in enumerate(tape):
        t=i/len(tape)
        norm=(tape[min(i+1,len(tape)-1)]-tape[max(0,i-1)]).normalized()
        ortho=norm.cross(V((.68*cos(4*pi*t),.78*sin(4*pi*t),.39))).normalized()
        for j in (0,1):
            rails[j].append(p+ortho*(.019 if j==0 else -.019))
    part.mesh([v for pair in zip(*rails) for v in pair],strip(len(tape),2),paint('6c2724',.64))
    for rail in rails:tube(rail,.002,warmbrass,5)
    return Matrix.Rotation(radians(52),4,'X')
