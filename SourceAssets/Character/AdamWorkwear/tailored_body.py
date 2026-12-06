"""Fit anatomically shaped canvas workwear to the unchanged YoungMan skeleton."""
from collections import defaultdict
from math import cos,sin,pi
import numpy as np
from mathutils import Vector

def unit(p):
    p=np.asarray(p,dtype=float)
    return p/max(np.linalg.norm(p),1.e-9)
def ease(a,b,x):
    t=min(1.,max(0.,(x-a)/(b-a)))
    return t*t*(3-2*t)
def weights(a,b,t):
    t=min(1.,max(0.,t))
    return {a:1.-t,b:t}
def xyz(source):
    return np.array((source[0],-source[2],source[1]))

def islands(faces,n):
    parent=list(range(n))
    def root(i):
        while parent[i]!=i:
            parent[i]=parent[parent[i]];i=parent[i]
        return i
    for _,f,u in faces:
        for i in f[1:]: parent[root(i)]=root(f[0])
    out=defaultdict(set)
    for i in range(n):out[root(i)].add(i)
    return sorted(out.values(),key=len,reverse=True)

class Fit:
    def __init__(self,portrait):
        self.portrait=portrait
        self.src={}
        for s in (-1,1):
            side='l' if s>0 else 'r'
            self.src[s]={n:xyz(np.mean(portrait.v[sorted(portrait.grp['joint-'+side+'-'+n])],axis=0))
                         for n in ('shoulder','elbow','hand','upper-leg','knee','ankle')}
    @staticmethod
    def layout(tangent,fore=(0,-1,0)):
        d=unit(tangent)
        f=unit(np.array(fore)-d*np.dot(fore,d))
        cross=unit(np.cross(d,f))
        return d,f,cross
    def arm(self,s,p,upper):
        old=self.src[s]
        base=[old[k] for k in ('shoulder','elbow','hand')]
        new=np.array([(s*.176,.046,1.394),(s*.261,.045,1.078),(s*.314,-.004,.871)])
        f0=self.layout(base[1]-base[0]);f1=self.layout(base[2]-base[1])
        q0=self.layout(new[1]-new[0]);q1=self.layout(new[2]-new[1])
        off=p-base[0]
        u=np.dot(off,f0[0])/np.linalg.norm(base[1]-base[0])
        v=np.dot(p-base[1],f1[0])/np.linalg.norm(base[2]-base[1])
        # Blend both segment frames over the real elbow in source space.
        j=ease(-.24,.23,v)
        left=(p-base[0]);right=p-base[1]
        a=new[0]+(new[1]-new[0])*u+q0[1]*np.dot(left,f0[1])*.098+q0[2]*np.dot(left,f0[2])*.099
        b=new[1]+(new[2]-new[1])*v+q1[1]*np.dot(right,f1[1])*.089+q1[2]*np.dot(right,f1[2])*.091
        out=a*(1-j)+b*j
        # The garment sleeves cover hand proximal skin, but do not cover the fingers.
        if v>.79:
            grasp=ease(.79,1.20,v)
            out+=np.array((-.002*s,.003,.009))*grasp
        return out

    def coat(self,p):
        x,y,z=p
        s=1 if x>=0 else -1
        suf='_L' if s>0 else '_R'
        z0=float(np.interp(z,[.42,1.18,2.44,3.62,4.76,5.83,6.86,7.25],
                              [.903,.965,1.087,1.196,1.299,1.386,1.455,1.482]))
        z0 += min(0.,z-.42)*.045
        torso=np.array((x*.102+.004,.043+y*.100,z0))
        # At waist height the jacket back and hem have larger X than a shoulder's inside panel.
        # Only the actual sleeves cross the wide lower threshold, so the hem can never follow an elbow.
        sy=[.0,3.8,4.01,4.26,4.55,5.25,6.50]
        cutoff=float(np.interp(z,sy,[2.24,2.24,2.10,1.91,1.57,1.41,1.26]))
        width=float(np.interp(z,sy,[.30,.28,.27,.39,.91,1.03,1.24]))
        shoulder_mask=ease(cutoff,cutoff+width,abs(x))
        limb=self.arm(s,p,shoulder_mask)
        dst=torso*(1-shoulder_mask)+limb*shoulder_mask
        if limb[2]>1.014:
            sleeve=weights('UpperArm'+suf,'Forearm'+suf,ease(1.158,1.016,limb[2]))
        else:
            sleeve=weights('Forearm'+suf,'Hand'+suf,ease(.903,.848,limb[2])*.53)
        if torso[2]>1.092:
            core=weights('Spine','Chest',ease(1.092,1.245,torso[2]))
        else:
            core=weights('Pelvis','Spine',ease(.928,1.068,torso[2]))
        anchor=ease(.024,.957,shoulder_mask)
        w={k:v*(1-anchor) for k,v in core.items()}
        for k,v in sleeve.items(): w[k]=w.get(k,0)+v*anchor
        return dst,w

    def trousers(self,p):
        x,y,z=p
        s=1 if x>=0 else -1
        old=self.src[s]
        ankle,knee,hip=[old[k] for k in ('ankle','knee','upper-leg')]
        src=np.array([ankle[2],knee[2],hip[2]])
        zz=float(np.interp(z,[src[0]-.21,*src,1.94],[.087,.110,.513,.865,.946]))
        cx=float(np.interp(z,src,[.159,.126,.112]))
        src_x=float(np.interp(z,src,[abs(ankle[0]),abs(knee[0]),abs(hip[0])]))
        center_y=float(np.interp(z,src,[.060,-.010,.061]))
        src_y=float(np.interp(z,src,[ankle[1],knee[1],hip[1]]))
        local=s*(cx+(abs(x)-src_x)*.097)
        upper=ease(.32,1.23,z)
        xx=(1-upper)*local+upper*(x*.100)
        yy=center_y+.100*(y-src_y)
        # Keep the sewn waist under the jacket; straight drape from knee through cuff.
        if zz>.876:
            xx*=1-.14*ease(.876,.945,zz)
            yy=.053+(yy-.053)*(1-.18*ease(.876,.945,zz))
        zz+=(-.006 if s>0 else .004)*ease(.325,.11,zz)
        suffix='_L' if s>0 else '_R'
        if zz>.615:
            outer=ease(.739,.904,zz)
            inner=.79*ease(.638,.815,zz)*(1-ease(.012,.065,abs(xx)))
            w=weights('Thigh'+suffix,'Pelvis',max(outer,inner))
        elif zz>.330:
            w=weights('Shin'+suffix,'Thigh'+suffix,ease(.437,.598,zz))
        else:
            w=weights('Shin'+suffix,'Foot'+suffix,ease(.232,.105,zz)*.67)
        return (xx,yy,zz),w

    def shoes(self,p):
        x,y,z=p
        s=1 if x>=0 else -1
        ankle=self.src[s]['ankle']
        relx=abs(x)-abs(ankle[0])
        xx=s*(.159+relx*.088)
        yy=.060+.099*(y-ankle[1])
        zz=.008+(z+8.347)*.104
        return (xx,yy,zz),weights('Foot'+('_L' if s>0 else '_R'),'Shin'+('_L' if s>0 else '_R'),ease(.088,.169,zz)*.61)

def append_fitted(m,portrait):
    sys=portrait.system
    fit=Fit(portrait)
    name='male_casualsuit05'
    v,uv,f,_,_=portrait.fitting(sys/'clothes'/name/(name+'.mhclo'))
    group=islands(f,len(v))
    # This source contains a jacket, continuous jeans, and two shirt pieces.
    # The shirts are removed; the gray hoodie is authored for this character.
    for ind,kind,transform in ((0,'coatmap',fit.coat),(1,'pantsmap',fit.trousers)):
        used=group[ind]
        ix={i:m.v(*transform(xyz(v[i]))) for i in sorted(used)}
        for _,fs,u in f:
            if fs[0] in used:
                m.atlas_face([ix[i] for i in fs],kind,uv[u],True)

    name='shoes05'
    v,uv,f,_,_=portrait.fitting(sys/'clothes'/name/(name+'.mhclo'))
    group=islands(f,len(v))
    visible=group[0]|group[1]
    # The source mesh includes tall contrasting ribbed socks, separate islands.
    # Just the shoes, with the trousers overlapping the shoe collar.
    ix={i:m.v(*fit.shoes(xyz(v[i]))) for i in sorted(visible)}
    for _,fs,u in f:
        if fs[0] in visible:
            m.atlas_face([ix[i] for i in fs],'shoemap',uv[u],True)
    hoodie(m)

def hoodie(m):
    # Soft gray inset behind the coat lapels. Lower rib sits above the waist of the fitted jeans.
    n=48; centre=.012
    rows=[
        (.924,.122,.079,.049,'Pelvis'),(.941,.132,.093,.047,'Pelvis'),
        (.979,.130,.087,.047,weights('Pelvis','Spine',.37)),(1.038,.132,.085,.047,'Spine'),
        (1.112,.138,.089,.045,weights('Spine','Chest',.43)),(1.196,.145,.096,.041,'Chest'),
        (1.282,.154,.095,.040,'Chest'),(1.343,.140,.085,.038,'Chest'),
        (1.390,.112,.071,.036,'Chest'),(1.433,.061,.058,.033,'Chest'),
        (1.442,.053,.055,.034,'Chest')]
    rs=[]
    for i,(z,rx,ry,y,w) in enumerate(rows):
        rr=[]
        for j in range(n):
            t=2*pi*j/n
            rib=1+.016*sin(7*t+i*.52)+.014*cos(11*t-i*.81)
            yy=y-ry*rib*cos(t)-.031*max(0.,cos(t))**4*ease(1.424,1.292,z)
            # Back and sides are hidden under the jacket, not laid at the same depth.
            yy-=.026*max(0.,-cos(t))
            rr.append(m.v((centre+rx*rib*sin(t),yy,z+.002*sin(4*t+i*.75)),w))
        rs.append(rr)
    m.loft(rs,lambda i,j:'thickGrey' if i in (0,9) else 'hoodShade' if 11<j<37 else 'hoodie',True,caps=False)
    tube=lambda pp,r,c:m.tube(pp,[r]*len(pp),8,'Chest',c,smooth=True)
    for side in (-1,1):
        pp=[(centre+side*.025,-.025,1.432),(centre+side*.028,-.039,1.397),
            (centre+side*.031,-.047,1.373),(centre+side*.031,-.052,1.338),
            (centre+side*.030,-.056,1.318+(.011 if side>0 else 0))]
        tube(pp,(.0018,.0018),'hoodLace')
    rings=[]
    # Double-lapped fabric curves around the nape and settles onto the back with irregular folds.
    profile=[(.060,.068,1.458,.012),(.073,.086,1.470,.018),(.086,.112,1.453,.024),
             (.103,.136,1.435,.031),(.110,.153,1.412,.041),(.101,.151,1.385,.047),
             (.086,.126,1.368,.034),(.068,.095,1.383,.020)]
    for k,(w,deep,z,tip) in enumerate(profile):
        ring=[]
        for j in range(37):
            t=-.135+(pi+.270)*j/36
            q=max(0.,sin(t))
            x=centre+w*cos(t)+.0031*sin(4*t+k*.47)
            y=.030+deep*sin(t)+.018*q-.010*cos(t)**2
            zz=z-tip*(1-q)**.97-.011*q*ease(2,7,k)+.0038*cos(7*t+k*.53)
            ring.append(m.v((x,y,zz),'Chest'))
        rings.append(ring)
    for a,b in zip(rings,rings[1:]):
        for j in range(36):m.face((a[j],a[j+1],b[j+1],b[j]),'hoodie',True)
    tube([m.p[q] for q in rings[1]],(.0022,.0027),'thickGrey')
    tube([m.p[q] for q in rings[5]],(.0018,.0019),'hoodShade')
