"""Frock with a raised facing, watch chain, tattered lining and a lace ruff."""
def frill(at,r0,r1,dy,flutes,m,drop=.04):
    # The folded surface is continuous between the pleats. A row of holes
    # follows its outer scalloped edge. Both sides are visible in motion.
    n=flutes*9
    def point(a,f):
        h=a*flutes+1.02*sin(5*a)+.38*sin(9*a+f)+.28*cos(11*a-4*f)
        r=(r0+f*(r1-r0))*(1+.067*sin(a*7+1.6*f)+.068*cos(3*a)+f*.041*sin(h))
        return at+V((sin(a)*r,dy*f+drop*f**1.25*(sin(h)+.62*cos(a*3)-.81*cos(a)+.21*cos(a*8+3*f)),cos(a)*r*.9))
    rows=[[point(a*tau/n,t) for a in range(n)] for t in (0,.29,.72,1)]
    grid(rows,m)
    grid([list(reversed([p-Y*.007 for p in row])) for row in rows],m)
    for i in [0,-1]:
        tube(rows[i]+[rows[i][0]],.006,8,4)
    # Crossed rows follow the edge like the threaded loops of a lace bobbin.
    for j in [0,1]:
        stitches=[point(tau*i/n,.82+.12*sin(2*tau*i/9+j*pi))-Y*.007 for i in range(n+1)]
        tube(stitches,.0023,13,4)
    for i in range(flutes*3):
        a,b=i*tau/(flutes*3),(i+1)*tau/(flutes*3)
        p,q=point(a,1),point(b,1)
        tip=point((a+b)*.5,1.08+.085*rng.random())-Y*.008
        tube([p,(tip+p)*.5-Y*.008,tip,(tip+q)*.5-Y*.008,q],.0035,8,4)
        if i%7==0:
            tube([tip,tip-Y*.016+X*.003,tip-Y*.042+Z*.013], [.0035,.002,.0005],8,4)
def cord_loop(p,x,y,r,m,n=24):
    pts=[]
    for i in range(n+1):
        a=tau*i/n
        pts.append(p+x*math.copysign(abs(cos(a))**.61,cos(a))+y*math.copysign(abs(sin(a))**.61,sin(a)))
    tube(pts,r,m,6)
def chain(a,b,c,links):
    a,b,c=V(a),V(b),V(c)
    for j in range(links):
        t=(j+.5)/links
        p=a.lerp(b,t).lerp(b.lerp(c,t),t)
        d=((b-a)*(1-t)+(c-b)*t)*2/links
        normal=d.cross(Z).normalized()
        hoop(p,d*.68,(normal+Z*(.69 if j%2 else -.69))*.009,.0036,3,8,4)
part('Belt',(0,1.24,-.06))
shape([(-.18,.06,.09,0),(-.132,.27,.15,0),(-.05,.355,.193,0),(.072,.351,.2,0),(.14,.28,.18,0),(.15,.01,.01,0)],5,32,.045)
shape([(.004,.29,.207,0),(.012,.341,.233,0),(.033,.345,.241,0),(.119,.337,.239,0),(.134,.33,.216,0)],1,40)
for h in [.024,.112]:
    hoop((0,h,0),X*.344,Z*.241,.006,11,38,5)
cord_loop(V((-.009,.061,.247)),X*.099,Y*.056,.015,3)
rod((-.1,.061,.254),(.022,.061,.259),.008,3,7)
for s in [-1,1]:
    for j in range(3):rivet((s*(.146+.046*j),.063,.225-.024*j),.011)
    # A long skirt cut open at the front. The hem is torn in two steps.
    rows=[];n=36
    for i in range(14):
        t=1-i/13
        row=[]
        for j in range(n+1):
            u=j/n;a=1.027+2.127*u-.35*(1-t)**3
            k=1+(.043+.064*t)*sin(a*14+s*1.1+t*1.68)+.037*cos(a*23)
            hem=.815+.25*sin(u*pi)+.067*sin(18*u+s)+.032*sin(69*u)+.088*rng.random()
            if j in [7,15,32]:hem-=.14
            f=(.86+.25*sin(u*pi)+.07*s if i else hem)+.34*(1-u)**3
            row.append(V((s*(.329+.443*t**.82)*sin(a)*k,.162-t*f,
                (.244+.251*t)*cos(a)*k-.124*t*t+.029*sin(u*8))))
        rows.append(row)
    if s<0:rows=[row[::-1] for row in rows]
    grid(rows,4,False)
    grid([list(reversed([p-V((s*.009,0,-.006)) for p in row])) for row in rows],14,False)
    front=0 if s==1 else -1
    tube([row[front] for row in rows],.009,3,6)
    tube([row[front+s]+X*s*.003 for row in rows],.0045,15,5)
    for j,p in enumerate(rows[0]):
        if j%2==0:
            end=p-Y*(.038+rng.random()*.15)+X*rng.uniform(-.041,.041)
            tube([p,p.lerp(end,.39)+X*.013,end-X*.007,end-Y*.021], [.008,.006,.003,.0004],4 if j%6 else 8,4)
# Watch fob draped twice with a tiny winding key.
chain((.054,.092,.259),(.15,-.433,.339),(.292,.108,.197),26)
chain((.126,.115,.248),(.216,-.254,.306),(.278,.09,.187),20)
chain((.29,.108,.197),(.375,-.036,.217),(.391,-.209,.21),13)
hoop((.391,-.229,.21),X*.026,Y*.026,.008,3,12,5)
rod((.391,-.251,.21),(.391,-.329,.21),.009,3,7)
rod((.391,-.317,.21),(.419,-.317,.21),.011,3,6)

part('Chest',(0,.44,.036),'Belt')
shape([(-.39,.24,.14,0),(-.34,.31,.187,0),(-.22,.33,.222,0),(.046,.45,.254,0),
       (.218,.526,.247,0),(.31,.44,.225,0),(.388,.24,.178,0),(.394,.025,.02,0)],5,48,.018)
rod((0,.316,0),(0,.609,0),.152,0,20,.115)
# Cut each side of the jacket around the movement. Inner and outer edges
# of the turned-back lapel follow two different contours.
for s in [-1,1]:
    rows=[]
    for i in range(19):
        t=i/18;y=-.432+t*.798
        start=.68+.25*cos(t*5.64)+.22*t
        row=[]
        for j in range(19):
            u=j/18;a=start+u*(pi-start)
            w=.303+.209*t+.037*cos(6.6*t+.7)+.066*exp(-t*14)
            d=.219+.05*sin(pi*t)
            r=1+.031*sin(11*a+3*t)+.021*cos(5.2*t+3*a)+.028*sin(35*t+11*a)*sin(pi*t)
            row.append(V((s*sin(a)*w*r,y-.176*(1-u)**4*(1-t)**7,cos(a)*d*r+.094*(1-u)**3)))
        rows.append(row)
    grid(rows if s==1 else [row[::-1] for row in rows],4,False)
    tube([row[0] for row in rows],.012,3,6)
    for i in [3,6,9,12]:
        p=rows[i][1]+Z*.014
        oval(p,(.031,.031,.018),11,10,5)
        rivet(p+Z*.012,.025)
    far=[(.22,-.244,.236),(.262,-.109,.26),(.365,.044,.231),(.442,.12,.199),
         (.349,.148,.209),(.454,.186,.173),(.306,.332,.193)]
    near=[(.22,-.244,.236),(.211,-.119,.277),(.225,.053,.296),(.225,.121,.289),
          (.205,.157,.29),(.166,.205,.277),(.103,.322,.24)]
    rows=[]
    for a,b in zip(near,far):
        rows.append([V((s*p.x,p.y,p.z+.022*sin(j*pi/5))) for j in range(6) for p in [V(a).lerp(V(b),j/5)]])
    grid(rows if s>0 else [row[::-1] for row in rows],5,False)
    for j in [0,5]:tube([row[j]+Z*.004 for row in rows],.008,3,5)
    for i in range(6):
        a=rows[i][5];b=rows[i+1][5]
        for j in range(4):
            p=a.lerp(b,(j+.36)/4)
            tube([p+Z*.011,p+Z*.012-X*s*.014+Y*.006],.0029,8,4)
    # Folded back panels and epaulette edge.
    bez((s*.242,-.35,-.131),(s*.289,.03,-.256),(s*.348,.25,-.188),.008,11)
frill(V((0,.458,0)),.151,.506,-.154,18,8,.056)
frill(V((0,.483,0)),.164,.468,-.097,16,8,.055)
part('Rosette',(-.36,.31,.216),'Chest')
for i in range(7):
    a=tau*i/7
    oval((.056*sin(a),.056*cos(a),.015),(.034,.06,.025),4,8,5,-a)
rivet((0,0,.05),.033)
part('Clock',(-.014,-.019,.199),'Chest')
lathe((0,0,.008),(0,0,.098),[(0,.001),(.1,.197),(.55,.224),(.78,.207),(.81,.184),(.53,.169),(.51,.001)],11,44)
rod((0,0,.047),(0,0,.066),.18,12,34)
for r,z,w,m in [(.218,.087,.013,3),(.206,.079,.006,15),(.179,.092,.011,3),(.162,.091,.005,15)]:
    hoop((0,0,z),X*r,Y*r,w,m,44,6)
def gear(p,r,count,m,phase):
    hoop(p,X*r*.84,Y*r*.84,.074*r,m,24,5)
    for j in range(count):
        a=phase+tau*j/count;d=X*sin(a)+Y*cos(a)
        tube([p+d*r*.84,p+d*r*1.015,p+d*r*1.048],[.113*r,.096*r,.012*r],m,5)
    for j in range(5):
        d=X*sin(j*tau/5)+Y*cos(j*tau/5)
        tube([p,p+d*r*.84],r*.073,m,5)
    rivet(p,r*.19,15)
for i in range(12):
    a=tau*i/12;d=X*sin(a)+Y*cos(a)
    tube([d*.179+Z*.094,d*.202+Z*.094],.006 if i%3 else .011,15,6)
for a,b,r in [(-.086,.034,.064),(.053,.081,.054),(.077,-.055,.066),(-.064,-.09,.042)]:
    gear(V((a,b,.081)),r,12,3,0)
gear(Z*.107,.086,16,15,.15)
for a,l in [(.9,.139),(-1.04,.111)]:
    d=X*sin(a)+Y*cos(a)
    tube([Z*.119-d*.032,Z*.121+d*l*.68,Z*.12+d*l],[.012,.013,.001],15,7)
rivet(Z*.125,.039)
rivet(Z*.15,.023,7)
