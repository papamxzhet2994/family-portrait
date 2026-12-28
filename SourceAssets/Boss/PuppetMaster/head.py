"""Hand-shaped mask surface, split mouth, carved hair and enamel optics."""
part('Mask',(.01,.73,.045),'Chest')
def bell(x,y,cx,cy,dx,dy):
    return exp(-((x-cx)/dx)**2-((y-cy)/dy)**2)
def skull_profile(y):
    f=sqrt(max(.000001,1-((y-.046)/.357)**2))
    return f*(.397-.056*exp(-((y+.227)/.122)**2)),.346*f
def sculpt_depth(x,y):
    # The surface rolls from the temples over the brow ridge, into the
    # sockets, then rises again at the folded edges of the smile.
    u=abs(x);a=.155 if x<0 else .163
    return (.045*bell(u,y,.204,-.064,.108,.060)
        -.087*bell(u,y,a,.025,.113,.101)
        +.038*bell(u,y,a,.150-.17*u,.153,.042)
        +.044*bell(u,y,.007,.063,.043,.125)
        -.082*bell(u,y,.007,-.222,.3,.082)
        +.027*bell(u,y,.051,-.113,.125,.060)
        +.024*bell(u,y,.255,-.065,.044,.040)
        -.026*bell(u,y,.265,-.123,.041,.046))
def mask_z(x,y):
    w,d=skull_profile(y)
    return (d+sculpt_depth(x,y))*sqrt(max(.0001,1-(x/max(.0001,w))**2))
def cover(x,y,z=0):return V((x,y,mask_z(x,y)+z))
def mask_level(y):
    w,d=skull_profile(y)
    def face(a):
        u=w*sin(a)
        return V((u,y,cos(a)*(d+(sculpt_depth(u,y) if cos(a)>0 else .018))))
    return [face(tau*(i/76-.5)) for i in range(76)]
grid([mask_level(-.31097+i*.71394/56) for i in range(57)],2)
# Recessed mouth. Separate teeth follow the crescent-shaped gum.
def mouth(u):
    return V((u*.254,-.131+.071*abs(u)**2.32+.006*u,.359-.116*u*u))
def lip(u):return mouth(u)+V((0,-.099*(1-abs(u)**2.2),-.031*(1-abs(u))))
opening=[]
for j in range(7):
    f=1-j/6
    row=[]
    for i in range(41):
        u=i/20-1
        row.append(mouth(u).lerp(lip(u),f)-Z*(.009+.019*sin(f*pi))*(1-u*u))
    opening.append(row)
grid(opening,12,False)
for j in range(3):
    path=[mouth(i/20-1)+Y*(j*.011)-Z*(j*.007) for i in range(41)]
    tube(path,[.005+(.012-.004*j)*sin(pi*i/40)**.7 for i in range(41)],[7,1,13][j],7)
for i in range(-5,6):
    if i==3:continue
    u=i*.167
    p=mouth(u)-Y*.022-Z*.013
    q=Quaternion(Y,u*.68)@Quaternion(Z,rng.uniform(-.135,.135))
    banded(p,q@X*(.017+rng.random()*.003),q@Y*(.022+(1-u**2)*.012+rng.random()*.004),q@Z*.021,13)
for s in [-1,1]:
    def eye(x,y,z=0):
        return V((s*(.158+x),.024+y+(.005 if s<0 else -.006),.296+z-.41*x))
    # Revolved oxide bezel, eyeball, eyelid and rim of discoloured porcelain.
    ex=V((.113,0,-s*.046)); ey=Y*.11
    hoop(eye(0,0,.002),ex*1.14,ey*1.11,.02,11,32)
    hoop(eye(0,0,.014),ex*1.06,ey*1.04,.012,3,32)
    hoop(eye(0,0,.017),ex,ey,.013,12,32)
    oval(eye(0,0,.003),(.105,.103,.096),6,28,15)
    pupil=eye(-.006,-.003,.094)
    pad(pupil,.014,.014,.006,15,12)
    pad(pupil+Z*.005,.01,.01,.005,13,10)
    for lower in [False,True]:
        path=[]
        for i in range(21):
            t=i/20;u=2*t-1
            r=sin(pi*t)**.66
            path.append(eye(.113*u,(-.103 if lower else (.076+s*.012))*r-.015*u,
                            .013+(.009 if lower else .036)*r))
        tube(path,[.004+(.011 if lower else .022)*sin(pi*i/20) for i in range(21)],11 if lower else 1,9)
        tube([p+Y*(-.012 if lower else .017)-Z*.007 for p in path],.006,3,5)
    brow=[(.032,.128),(.093,.113-s*.027),(.169,.243),(.316,.084)]
    a,b,c,d=[(s*x,y,0) for x,y in brow]
    path=[cover(p.x,p.y,.018) for p in path4(a,b,c,d,20)]
    tube(path,[.003+.024*sin((i/20)**.7*pi)**.66 for i in range(21)],9,10)
    for j in range(3):
        tube([p+Z*(.025*sin(i*pi/20)**.65)+Y*(.008*(j-1)) for i,p in enumerate(path)],.0026,0 if j%2 else 1,5)
    for j in range(2):
        pts=[cover(s*(.087+i*.012),-.045-.022*j-.032*sin(pi*i/14),.003) for i in range(15)]
        tube(pts,[.0007+.004*sin(i/14*pi) for i in range(15)],11,5)
    for j in range(2):
        p=[cover(s*(.259+t*.024+j*.016),-.03-t*.092,.002) for t in (i/8 for i in range(9))]
        tube(p,.003,1,5)
    # Flush enamel disk over the cheekbone. One comes loose in phase three.
    center=cover(s*.257,-.061,.012)
    pivot=V((.167,.025,.284))
    if s==1:
        part('Cheek',pivot,'Mask')
        center-=pivot
    grid([[center+V((sin(tau*i/20)*.048*r,cos(tau*i/20)*.045*r,
         z-s*sin(tau*i/20)*.049*r)) for i in range(20)] for r,z in [(.01,.021),(.73,.014),(1,0),(.92,-.016),(.01,-.032)]],7)
    current='Mask'
    # Chiselled roots and hinged corners of the grin.
    sculpt((s*.253,-.06,.249),(s*.296,-.061,.217),(s*.162,-.20,.266),(s*.131,-.252,.264),.021,13)
    tube([(s*.254,-.065,.255),(s*.216,-.151,.27),(s*.148,-.224,.29)],.008,11)
    sculpt((s*.251,-.069,.26),(s*.219,-.101,.29),(s*.199,-.184,.281),(s*.137,-.221,.301),.012,7)
# Pinched bridge and long, beaked porcelain nose.
shape([(-.189,.002,.003,.472),(-.183,.013,.028,.477),(-.159,.022,.043,.481),(-.115,.034,.062,.454),
       (-.056,.046,.078,.426),(.024,.043,.066,.379),(.093,.037,.042,.355),(.152,.028,.035,.337),(.17,.002,.003,.329)],13,24)
for s in [-1,1]:
    oval((s*.039,-.062,.397),(.032,.037,.045),13,14,9)
    oval((s*.037,-.085,.432),(.013,.009,.006),11,9,5)
# Follow the exact forehead curvature with a branching fracture.
def fracture(points,r):
    path=[]
    for a,b in zip(points,points[1:]):
        for i in range(4):
            t=i/4
            path.append(cover(a[0]+(b[0]-a[0])*t+rng.uniform(-.002,.002),a[1]+(b[1]-a[1])*t,.002))
    tube(path,[r*(.69+.41*rng.random()) for p in path],12,5)
fracture([(.001,.397),(.011,.368),(-.009,.343),(-.006,.317),(-.027,.294),(-.014,.263),(-.033,.237),(-.012,.202),(-.021,.17),(-.008,.144),(-.041,.103)],.0046)
fracture([(-.021,.24),(-.056,.236),(-.082,.212),(-.118,.22),(-.142,.19)],.002)
fracture([(-.009,.34),(.059,.323),(.084,.299),(.105,.31),(.133,.29)],.0018)
# Combed locks, hollow spiral ear caps, and a carved backing to the mask.
oval((0,.086,-.14),(.386,.337,.287),9,34,17)
for s in [-1,1]:
    rod((s*.345,-.045,.04),(s*.429,-.045,.04),.091,11,18)
    hoop((s*.379,-.048,.135),X*.068,Y*.073,.018,3,22)
    curl=[V((s*(.379+.059*(1-t)*cos(tau*t*1.4)),-.048+.059*(1-t)*sin(tau*t*1.4),.139)) for t in (i/25 for i in range(26))]
    tube(curl,.011,3,6)
    for j in range(6):
        a=V((s*(.147+.016*j),.296-j*.016,.15-.084*j))
        b=V((s*.347,.422-j*.037,.211-.079*j))
        c=V((s*.51,.222-j*.047,.096-.071*j))
        d=V((s*.327,-.006-j*.028,.024-.048*j))
        path=path4(a,b,c,d,16)
        def lock(t):return .006+.092*sin(t*pi)**.67
        tube(path,[lock(i/16) for i in range(17)],9,11)
        for k in range(5):
            offset=(k-2)*.27
            line=[]
            for i,p in enumerate(path):
                t=i/16
                angle=offset+.29*sin(t*4+j*.44)
                n=V((s*sin(angle)*sin(t*pi),sin(angle)*cos(t*pi),cos(angle)))
                line.append(p+n*lock(t))
            tube(line,[.0006+.007*sin(pi*i/16) for i in range(17)],[1,0,9,1,9,1][k],5)
# A high, side-parted fringe follows the curve of the forehead.
for j in range(11):
    t=j/10
    sculpt((-.352,.084+.04*t,.163),(-.39,.265+.08*t,.225),
        (-.205,.431-.069*t,.172+.058*t),(-.117-.036*t,.309+.025*t,.17+.034*t),
        .034 if j<9 else .012,9 if j%3 else 1,7,13)
for s in [-1,1]:
    for j in range(3):
        sculpt((s*.302,.241,.179-j*.051),(s*.505,.309,.074-j*.03),
            (s*.532,.107,.04),(s*.381,-.002-j*.032,.004),.003,1,4,11)
hoop((-.052,.389,-.046),X*.067,Y*.082,.025,3)
rod((-.052,.298,-.046),(-.052,.381,-.046),.049,3)
part('Jaw',(.022,-.19,.247),'Mask')
shape([(-.123,.01,.01,.018),(-.108,.099,.063,.015),(-.081,.167,.096,.014),(-.049,.177,.104,.018),(-.02,.158,.095,.013),(-.009,.122,.084,.013),(-.009,.001,.001,.015)],13,28)
for p in parts['Jaw'][2]:p.x-=.022
sculpt((-.193,-.015,.026),(-.126,-.028,.137),(.074,-.028,.137),(.153,-.014,.024),.014,7)
for s in [-1,1]:
    rivet((s*.144-.022,-.044,.076),.017)
for i in range(-3,4):
    p=V((-.022+i*.033,-.012+.004*(i%2),.086-.0045*i*i))
    banded(p,X*.015,Y*.013,Z*.014,13)
