"""Modelled crown and tapered locks; no alpha cards, no floating loose ends."""
import math
from mathutils import Vector
from math import sin,cos,pi

C=Vector((.012,.025,1.681))

def g(x,s):
    return math.exp(-(x/s)**2)
def hair_point(t,p,push=0.):
    # A softer occiput and a flattened temple keep the locks fitted to the anatomy.
    front=max(0.,cos(t))
    corr=1.+.021*sin(3*t+.47)+.014*cos(5*t-.46)
    radial=Vector((.103*math.sin(p)*sin(t),-(.108+.028*front)*math.sin(p)*cos(t),
                   (.115+.004*sin(t+.7))*cos(p)))*corr
    offset=Vector((.010*max(0.,cos(p))**2,.007*max(0.,cos(p)),0))
    n=Vector((radial.x/.103,radial.y/.108,radial.z/.115)).normalized()
    return C+radial+offset+n*push,n

def hem(t):
    front=max(0.,cos(t))
    # Front hairline is high and irregular. Longer at left temple, short at right.
    return 2.29-.81*front**.85+.085*sin(3*t+.3)+.021*cos(11*t)-.078*sin(6*t+.36)+.105*g(t+.53,.42)

def append_hair(m):
    n=60; rows=22
    # Welded head cap under the individual sculpted ridges.
    cap=[]
    for i in range(rows):
        f=1-(i/(rows-1))*.960
        rr=[]
        for j in range(n):
            t=2*pi*j/n
            p=f*hem(t)
            q,_=hair_point(t,p,.002+.0013*cos(t*12-p*9)*sin(p)**2)
            rr.append(m.v(q,'Head'))
        cap.append(rr)
    m.loft(cap,lambda i,j:'scalpDeep' if i<4 and (j>13 and j<47) else 'scalp',True,caps=False)
    peak=m.v((.022,.032,1.8040),'Head')
    for j in range(n): m.face((cap[-1][j],cap[-1][(j+1)%n],peak),'scalp',True)

    def lock(t0,t1,p0,p1,width,rise,kind,sweep=0.,nudge=0.):
        # Elliptical spline section: buried root and bevel, rounded midrib, tapered flush at tip.
        r=[]; lim=20; steps=8
        path=[];normals=[]
        for i in range(lim+1):
            u=i/lim
            t=t0+(t1-t0)*u+sweep*sin(pi*u)+.021*sin(u*3*pi+nudge)
            pp=p0+(p1-p0)*u
            vol=sin(pi*u)**.8
            pt,nn=hair_point(t,pp,-.0021+rise*vol)
            if pp>hem(t):
                # Lay tapered ends in onto the temple rather than running away from the head.
                pt-=nn*.002*min(1.,(pp-hem(t))/.09)
            path.append(pt);normals.append(nn)
        for i in range(lim+1):
            u=i/lim
            v=path[i]
            tang=(path[min(i+1,lim)]-path[max(0,i-1)]).normalized()
            b=normals[i].cross(tang).normalized()
            nrm=tang.cross(b).normalized()
            belly=(.050+.95*sin(pi*u)**.72)
            thick=.0011+(.0039+rise*.14)*sin(pi*u)**.78
            r.append([m.v(v+b*(width*belly*cos(2*pi*j/steps))+nrm*(thick*sin(2*pi*j/steps)),'Head')
                      for j in range(steps)])
        for i,(a,b) in enumerate(zip(r,r[1:])):
            for j in range(steps):
                k=(j+1)%steps
                # Atlas follows the direction of the strand, not the world xyz plane.
                m.lock_strip((a[j],a[k],b[k],b[j]),kind,
                       ((j/steps,i/lim),(k/steps,i/lim),(k/steps,(i+1)/lim),(j/steps,(i+1)/lim)))
        m.face(tuple(reversed(r[0])),kind,True)
        m.face(r[-1],kind,True)

    # Broad swept crown from a right-biased part, then asymmetric fringe.
    for j, t in enumerate((-1.15,-.98,-.84,-.70,-.56,-.44,-.30,-.18,-.07,.08,.23,.39)):
        front=t
        end=hem(front)+(.082+.127*g(t+.47,.42)+.026*sin(j*2.35))
        lock(.67+.056*j,t,.20+.031*abs(j-4),end,.0115+.0033*cos(j*2.21),
             .0085+.0055*g(t+.4,.75)+.0025*sin(j*1.7),
             ['strandA','strandB','strandC','strandA'][j%4],-.27+.05*sin(j*2.1),j)
    for j,t in enumerate((.52,.68,.78,.92,1.04,1.18,1.35,1.52,1.73,1.93,2.14,2.38,2.65,2.89,3.10,
                          -2.96,-2.74,-2.54,-2.35,-2.16,-1.96,-1.78,-1.61,-1.41)):
        end=hem(t)+.028+.050*g(t+1.30,.72)+.011*sin(j*2.15)
        lock(t-.08+.27*sin(t),t,.33+.091*cos(j*1.9),end,.0097+.0031*sin(j*1.31),
             .0043+.0029*cos(j*1.7),['strandB','strandA','strandC'][j%3],.09+.057*sin(j*.8),j)
    # Free ends along the diagonal fringe, shorter on the exposed eyebrow side.
    for j,(t,end) in enumerate(((-.69,1.86),(-.49,1.89),(-.38,1.84),(-.19,1.76),(.15,1.69),(.40,1.67))):
        lock(.57+j*.028,t,.49-.027*j,end,.0068-.00035*j,.0104-.00035*j,'strandA',-.24,j)
    # Smaller layered pieces break the crown's repeated pattern.
    for j,t in enumerate((-.84,-.54,-.22,.15,.46,1.22,1.62,2.31,-2.74,-2.20,-1.52)):
        lock(t+.31,t,.27+.065*cos(j),min(hem(t)-.05,1.66+.23*sin(j*.84)),
             .0043+.0017*sin(j*1.27),.0089+.0025*cos(j*1.53),'strandFine',-.12,j)
