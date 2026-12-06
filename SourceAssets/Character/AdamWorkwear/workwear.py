"""Tailored canvas jacket, layered hood, charcoal denim, worn canvas shoes."""
from math import sin,cos,pi,sqrt
from mathutils import Vector

def clothes(Mesh,blend,sm):
    m=Mesh()
    pelvis='Pelvis'; spine='Spine'; chest='Chest'
    tiers=[
        (.872,.146,.094,.053,pelvis),(.882,.155,.106,.051,pelvis),
        (.919,.160,.108,.052,blend(pelvis,spine,.37)),
        (.976,.151,.105,.055,blend(pelvis,spine,.73)),
        (1.041,.149,.106,.054,spine),(1.105,.161,.111,.050,blend(spine,chest,.30)),
        (1.183,.173,.110,.050,blend(spine,chest,.83)),(1.251,.182,.114,.048,chest),
        (1.334,.188,.113,.048,chest),(1.389,.184,.102,.049,chest),
        (1.431,.142,.085,.044,chest),(1.455,.066,.059,.038,chest)]
    n=48
    def jacket_point(i,t):
        z,a,b,y,w=tiers[i]
        # Fold directions follow gravity, then fan from armpit, pockets and hem.
        wv=.0035*sin(t*9+i*.56)*cos(i*.49)+.0027*sin(t*14-i*.88)*sin(i*.46)
        if i in (0,1,3,7): wv+=.0042*sin(t*5+.68)
        x=.004+(a+wv)*sin(t)
        y=y-(b+wv)*cos(t)
        z+=.005*sin(3*t-.2)*(1-sm(3,10,i))+.003*sin(4*t+i*.47)
        return (x,y,z),w
    openings=[.31,.31,.32,.32,.34,.36,.38,.40,.43,.47,.59,.79]
    # Inner hoodie shell has its own continuous profile and hangs below the jacket.
    shirt=[]
    for i,(z,a,b,y,w) in enumerate(tiers):
        zz=z-(.019 if i==0 else .015 if i<2 else 0)
        shirt.append(m.ring((.004,y+.006,zz),a*.84,b*.91,n,w,zfn=lambda t:.003*sin(t*5+i*.44)))
    m.loft(shirt,lambda i,j:'thickGrey' if i<2 or i==10 else ('hoodShade' if (j in range(13,36)) else 'hoodie'),True,caps=False)
    coat=[]
    for i,(z,a,b,y,w) in enumerate(tiers):
        oo=openings[i]
        coast=[m.v(*jacket_point(i,oo+(2*pi-2*oo)*j/n)) for j in range(n+1)]
        coat.append(coast)
    liner=[]
    for row in coat:
        liner.append([m.v((m.p[i].x*.973,m.p[i].y*.974+.0013,m.p[i].z),m.w[i]) for i in row])
    for i,(a,b) in enumerate(zip(coat,coat[1:])):
        ia,ib=liner[i:i+2]
        for j in range(n):
            col='canvasHem' if i==0 else 'canvasShadow' if i>=9 and (j<3 or j>44) else 'canvas'
            m.face((a[j],a[j+1],b[j+1],b[j]),col,True)
            m.face((ib[j],ib[j+1],ia[j+1],ia[j]),'canvasLining',True)
        m.face((a[0],b[0],ib[0],ia[0]),'canvasHem',True)
        m.face((b[-1],a[-1],ia[-1],ib[-1]),'canvasHem',True)
    for j in range(n):
        m.face((coat[0][j+1],coat[0][j],liner[0][j],liner[0][j+1]),'canvasHem',True)
        m.face((coat[-1][j],coat[-1][j+1],liner[-1][j+1],liner[-1][j]),'canvasHem',True)
    def path(points,radii,w,col, axis=(0,1,0)):
        m.tube(points,radii if isinstance(radii,list) else [radii]*len(points),7,w,col,axis,smooth=True)

    def w_at(t,z,depth=.0):
        i=next((i for i in range(len(tiers)-1) if tiers[i+1][0]>=z),len(tiers)-2)
        u=max(0.,min(1.,(z-tiers[i][0])/(tiers[i+1][0]-tiers[i][0])))
        a,wa=jacket_point(i,t); b,wb=jacket_point(i+1,t)
        p=Vector(a).lerp(Vector(b),u)+Vector((sin(t)*depth,-cos(t)*depth,0))
        weights={}
        for ww,mult in ((wa,1-u),(wb,u)):
            for k,wt in (ww if isinstance(ww,dict) else {ww:1}).items():weights[k]=weights.get(k,0)+wt*mult
        weights=dict(sorted(weights.items(),key=lambda z:z[1],reverse=True)[:2])
        total=sum(weights.values())
        return p,{k:w/total for k,w in weights.items()}

    def tab(coords,col,depth=.002):
        inds=[m.v(*w_at(t,z,depth)) for t,z in coords]
        p,q,r=[m.p[i] for i in inds[:3]]
        if (q-p).cross(r-p).dot(Vector((sin(coords[0][0]),-cos(coords[0][0]),0)))<0:inds.reverse()
        m.face(inds,col,True)

    def stitched(points,col='thread',thick=.00084,depth=.003):
        for (t1,z1),(t2,z2) in zip(points,points[1:]):
            ts=[(t1+(t2-t1)*i/8,z1+(z2-z1)*i/8) for i in range(9)]
            # Tube only if length is not degenerate; weight is sampled on the parent surface.
            co,ww=zip(*(w_at(t,z,depth) for t,z in ts))
            path(co,(thick,thick),list(ww),col)

    for side in (-1,1):
        pp=[m.p[row[0 if side>0 else -1]] for row in coat]
        path(pp,(.0038,.0055),[row[-1] for row in tiers],'canvasHem')
        if side>0:
            for z,t in [(1.116,.48),(1.020,.45),(.931,.43),(1.212,.55),(1.319,.58)]:
                p,w=w_at(t,z,.006)
                m.ell(p,(.0078,.0038,.0078),10,5,w,'button',smooth=True)
                m.ell((p.x,p.y-.0031,p.z),(.0044,.0010,.0044),9,4,w,'buttonRim')
        else:
            for z,t in [(1.116,-.48),(1.020,-.45),(.931,-.43),(1.212,-.55),(1.319,-.58)]:
                tab([(t-.038,z-.0015),(t+.038,z-.0015),(t+.036,z+.0015),(t-.037,z+.0015)],'canvasLining',.004)
        # Angled welt pockets.
        lower=[(side*.70,1.097),(side*.84,1.104),(side*1.04,.986),(side*.92,.977)]
        tab(lower,'canvasLining',.004)
        stitched([lower[0],lower[-1]],'canvasHem',.0028,.006)
        stitched([(side*.89,1.104),(side*1.08,.985)],'thread',.0008,.006)
        # Pointed workwear collar over the base opening.
        ref=[(side*.43,1.362),(side*.74,1.404),(side*1.29,1.454),(side*1.19,1.416),(side*.93,1.338)]
        tab(ref,'canvasCollar',.0115)
        stitched(ref+ref[:1],'canvasHem',.0012,.012)
        stitched([(side*1.72,1.394),(side*2.15,1.358),(side*2.58,1.349),(side*pi,1.345)],
                 'canvasHem',.00115,.0028)
    pocket=[(-.47,1.304),(-.49,1.201),(-.70,1.179),(-.91,1.205),(-.95,1.305)]
    tab(pocket,'canvasPocket',.007)
    # Discrete seams help the chest read without requiring close-up resolution.
    stitched(pocket+pocket[:1],'thread',.0010,.0087)
    stitched([(-.97,1.306),(-.46,1.306)],'canvasHem',.002,.0102)

    # Dropped hood: open folded fabric with an outer lip and soft sag between shoulder blades.
    hood=[]
    for i in range(7):
        row=[]
        f=i/6
        for j in range(33):
            t= -.33+(pi+.66)*j/32
            s=max(0.,sin(t))
            x=.004+.111*(1-.37*f)*cos(t)
            y=-.037+.202*s+.057*f*(s-.28)
            z=1.446+.046*sin(pi*f)-.104*f*s**1.6-.001*s+.004*cos(6*t+f*3)
            row.append(m.v((x,y,z),chest))
        hood.append(row)
    for i,(ra,rb) in enumerate(zip(hood,hood[1:])):
        for j in range(32):
            seq=(ra[j],ra[j+1],rb[j+1],rb[j])
            m.face(seq,'hoodShade' if i==0 else 'hoodie',True)

    path([m.p[q] for q in hood[0]],(.004,.004),chest,'thickGrey',axis=(0,0,1))
    path([m.p[q] for q in hood[-1]],(.003,.003),chest,'thickGrey',axis=(0,0,1))
    # Rib neckline, joining the hood at the sides without exposing the neck cut.
    ring=[]
    for j in range(26):
        t=2*pi*j/25
        rr=sin(t)
        ring.append((.012+.061*rr,.035-.065*cos(t),1.448-.018*max(0.,cos(t))+.006*abs(rr)))
    # Closed circumference as a profile rather than a duplicated zero-length tube.
    rn=[m.v(q,chest) for q in ring[:-1]]
    rim=[m.v((.012+(x-.012)*1.05,.035+(y-.035)*1.02,z-.014),chest) for x,y,z in ring[:-1]]
    m.loft([rim,rn],'thickGrey',True,caps=False)
    for side in (-1,1):
        pp=[(side*.032,-.039,1.433),(side*.037,-.052,1.400),(side*.034,-.064,1.368),
            (side*.034,-.063,1.335 if side>0 else 1.351)]
        path(pp,(.00165,.00165),chest,'hoodLace')
        p=pp[-1]
        m.ell(p,(.0022,.0023,.0045),8,5,chest,'thickGrey')
    for ss in (-1,1):
        suf='_L' if ss==1 else '_R'
        a,f,h=['UpperArm'+suf,'Forearm'+suf,'Hand'+suf]
        centers=[(.140*ss,.050,1.394),(.178*ss,.049,1.382),(.204*ss,.047,1.329),
                 (.225*ss,.041,1.272),(.246*ss,.041,1.179),(.258*ss,.043,1.111),
                 (.265*ss,.043,1.085),(.272*ss,.037,1.054),(.280*ss,.031,1.012),
                 (.290*ss,.019,.959),(.305*ss,.008,.913),(.312*ss,.000,.886),
                 (.314*ss,-.004,.866)]
        radii=[(.042,.045),(.061,.067),(.072,.070),(.070,.067),(.067,.064),(.060,.060),(.063,.058),
               (.057,.058),(.060,.053),(.051,.053),(.053,.046),(.047,.046),(.041,.040)]
        weights=[blend(chest,a,.51),blend(chest,a,.83),a,a,a,blend(a,f,.15),
                 blend(a,f,.43),blend(a,f,.81),f,f,f,blend(f,h,.18),blend(f,h,.40)]
        tors=[]
        for i,p in enumerate(centers):
            q=Vector(p)
            t=(Vector(centers[min(i+1,len(centers)-1)])-Vector(centers[max(0,i-1)])).normalized()
            b=t.cross(Vector((0,1,0))).normalized()
            k=t.cross(b).normalized()
            row=[]
            for j in range(24):
                u=2*pi*j/24
                amp=.0023*sin(6*u+i*.65)+.0023*cos(4*u-.33*i)+.0018*sin(9*u+i*.74)
                rr=q+b*(radii[i][0]+amp)*cos(u)+k*(radii[i][1]+amp)*sin(u)
                row.append(m.v(rr,weights[i]))
            tors.append(row)
        m.loft(tors,lambda i,j:'canvasHem' if i>=11 else 'canvasPocket' if j==11 and 2<i<11 else 'canvas',True)
        d,k,f=['Thigh'+suf,'Shin'+suf,'Foot'+suf]
        leg=[(.080,.050,.917,.097,.097,blend(pelvis,d,.24)),
             (.093,.051,.859,.103,.101,blend(pelvis,d,.48)),(.108,.047,.769,.092,.093,blend(pelvis,d,.86)),
             (.114,.031,.700,.089,.083,d),(.123,.003,.590,.081,.075,d),
             (.127,-.006,.545,.076,.073,blend(d,k,.14)),(.128,-.012,.516,.074,.070,blend(d,k,.51)),
             (.134,-.005,.483,.075,.073,blend(d,k,.84)),(.143,.015,.384,.070,.073,k),
             (.151,.037,.270,.067,.067,k),(.158,.055,.180,.066,.062,blend(k,f,.14)),
             (.160,.054,.124,.068,.063,blend(k,f,.40))]
        rr=[]
        for i,(x,y,z,dx,dy,w) in enumerate(reversed(leg)):
            rr.append([m.v((x*ss+(dx+.004*sin(j*pi/3+i*.88))*sin(j*pi/12),
                             y-(dy+.0023*cos(j*pi/4+i*.45))*cos(j*pi/12),
                             z+(.005*cos(j*pi/8+i*.77) if i<4 or i==6 else .002*sin(j*pi/7))),w)
                       for j in range(24)])
        m.loft(rr,lambda i,j:'denimSeam' if (j in (5,6) if ss==1 else j in (17,18)) else
               'denimShadow' if 9<=j<=15 else 'charcoalDenim',True)
        shoe=[(.009,-.038,.074,.149),(.019,-.040,.082,.162),(.041,-.039,.083,.162),
              (.056,-.037,.078,.152),(.083,-.028,.074,.139),(.127,.030,.067,.087),
              (.165,.040,.060,.074),(.179,.042,.058,.070)]
        rr=[m.ring((ss*.159,y,z),a,b,18,blend(f,k,sm(.10,.18,z)*.39)) for z,y,a,b in shoe]
        m.loft(rr,lambda i,j:'rubberDark' if i==0 else 'rubber' if i<3 or (i==3 and j in (0,1,16,17)) else
               'canvasHem' if i==6 else 'highTop',True)
        for t in range(6):
            y=-.118+t*.022
            z=.096+t*.0118
            px=ss*.16
            path([(px-.030,y+.003,z),(px-.016,y+.002,z+.004),(px+.016,y-.006,z+.004),
                  (px+.030,y-.009,z+.001)],(.00215,.0018),f,'laces')
    return m
