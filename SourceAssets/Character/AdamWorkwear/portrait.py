"""Anatomical portrait, CC0 fittings, pose shapes and atlas projection for Adam."""
from pathlib import Path
from collections import defaultdict
import math
import bpy
import numpy as np
from mathutils import Vector

def obj(path):
    v=[];uv=[];fs=[];groups=defaultdict(set);g=''
    for line in path.read_text().splitlines():
        p=line.split()
        if not p: continue
        if p[0]=='v': v.append(tuple(map(float,p[1:4])))
        if p[0]=='vt': uv.append(tuple(map(float,p[1:3])))
        if p[0]=='g' and len(p)>1: g=p[1]
        if p[0]=='f':
            f=[];u=[]
            for tok in p[1:]:
                t=tok.split('/');f.append(int(t[0])-1);u.append(int(t[1])-1)
            fs.append((g,f,u));groups[g].update(f)
    return np.array(v),np.array(uv),fs,groups

def smooth(a,b,x):
    u=np.clip((x-a)/(b-a),0,1)
    return u*u*(3-2*u)

def gaussian(v,d): return np.exp(-np.square(v/d))

class Portrait:
    def __init__(self,data,system,messy):
        self.data=data;self.system=system;self.messy=messy
        self.v,self.uv,self.faces,self.grp=obj(data/'3dobjs/base.obj')
        self.targets={p.stem:p for p in (data/'targets').rglob('*.target')}
        v=self.v
        recipes={'caucasian-male-young':1.,'head-diamond':.36,'head-fat-decr':.28,
                 'chin-bones-incr':.22,'chin-width-decr':.19,'head-scale-vert-incr':.12,
                 'nose-scale-depth-incr':.08,'head-age-decr':.08,'mouth-scale-horiz-incr':.10,
                 'l-eye-bag-incr':.31,'r-eye-bag-incr':.34}
        for name,w in recipes.items(): v+=w*self.target(name)
        # One cheek slightly lower, nasal bridge subtly deflected.
        nose=gaussian(v[:,0],.22)*gaussian(v[:,1]-8.05,.40)*smooth(.92,1.52,v[:,2])
        v[:,0]+=.019*nose
        cheek=gaussian(v[:,0]+.43,.22)*gaussian(v[:,1]-7.90,.3)*smooth(.76,1.42,v[:,2])
        v[:,1]-=.027*cheek
        self.shape={}
        blink=self.target('eye-left-closure')+self.target('eye-right-closure')
        slit=self.target('eye-left-slit')+self.target('eye-right-slit')
        brows=self.target('eyebrows-left-down')+self.target('eyebrows-right-down')
        open_mouth=self.target('mouth-open')
        smile=self.target('mouth-corner-puller')
        fear=self.target('eyebrows-left-inner-up')+self.target('eyebrows-right-inner-up')
        masks=smooth(7.21,7.50,v[:,1])*smooth(.35,1.03,v[:,2])
        self.shape={
            'Blink':blink*.94, 'Scream':open_mouth*.58*masks[:,None]+brows*.24+slit*.44,
            'Fear':.62*fear+open_mouth*.13*masks[:,None],
            'Hurt':.42*slit+.25*brows+open_mouth*.17*masks[:,None],
            'Anger':.74*brows+.33*slit, 'Phone Smile':.38*smile,
        }

    def target(self,name):
        arr=np.zeros_like(self.v)
        p=self.targets.get(name)
        if p is None: return arr
        for line in p.read_text().splitlines():
            t=line.split()
            if len(t)==4 and t[0].isdigit():arr[int(t[0])]=tuple(map(float,t[1:]))
        return arr

    @staticmethod
    def coords(v):
        x=v[:,0]*.115+.012
        y=.070-v[:,2]*.110
        z=1.650+(v[:,1]-8.2185)*.117
        return np.stack((x,y,z),axis=-1)

    @staticmethod
    def dis(v):
        return np.stack((v[0]*.115,-v[2]*.110,v[1]*.117))

    def fitting(self,path):
        params={}; mapping=[];started=False
        for line in path.read_text().splitlines():
            t=line.split()
            if not t or t[0].startswith('#'): continue
            if t[0]=='verts':started=True;continue
            if t[0]=='delete_verts':break
            if t[0][0].isalpha():
                params[t[0]]=t[1:]
                continue
            if started:
                mapping.append((int(t[0]),0,0,1,0,0,0,0,0) if len(t)==1 else tuple(map(float,t[:9])))
        o,uv,faces,_=obj(path.parent/params['obj_file'][0])
        m=np.asarray(mapping)
        assert len(o)==len(m),(path,len(o),len(m))
        a=np.ones(3)
        for j,s in enumerate('xyz'):
            if s+'_scale' in params:
                n,k,z=params[s+'_scale']
                a[j]=abs(self.v[int(n),j]-self.v[int(k),j])/float(z)
        ids=m[:,:3].astype(int)
        fit=(self.v[ids]*m[:,3:6,None]).sum(axis=1)+a*m[:,6:]
        return fit,uv,faces,ids,m[:,3:6]

    def head_faces(self):
        coords=self.coords(self.v)
        return [(f,u) for g,f,u in self.faces if g=='body' and min(coords[i,2] for i in f)>1.413]

    def fitted_skin(self):
        pos=self.coords(self.v)
        x,y,z=pos.T
        fitter=1-smooth(1.452,1.510,z)
        along=x-.012
        cap=.061+.022*smooth(1.425,1.493,z)
        extra=np.maximum(0.,np.abs(along)-cap)
        x-=np.sign(along)*extra*smooth(0.,.019,extra)*fitter*.93
        behind=np.maximum(0.,y-.090)
        y-=behind*fitter*.86
        return pos

    def paint_skin(self,tex):
        # UV-space bake of soft under-eye, nose and cheek tones. No flat image glued to the face.
        h,w=tex.shape[:2]
        co=self.fitted_skin()
        for f, u in self.head_faces():
            for j in range(1,len(f)-1):
                ids=[0,j,j+1]
                uv=self.uv[[u[k] for k in ids],:]*np.array((w-1,h-1))
                vs=co[[f[k] for k in ids],:]
                (x0,y0),(x1,y1),(x2,y2)=uv
                area=(y1-y2)*(x0-x2)+(x2-x1)*(y0-y2)
                if abs(area)<1.e-6:continue
                lx=max(0,int(np.floor(min(x0,x1,x2)))); hx=min(w,int(np.ceil(max(x0,x1,x2)))+1)
                ly=max(0,int(np.floor(min(y0,y1,y2)))); hy=min(h,int(np.ceil(max(y0,y1,y2)))+1)
                Y,X=np.mgrid[ly:hy,lx:hx]
                a=((y1-y2)*(X-x2)+(x2-x1)*(Y-y2))/area
                b=((y2-y0)*(X-x2)+(x0-x2)*(Y-y2))/area
                c=1-a-b
                q=(a>=-.017)&(b>=-.017)&(c>=-.017)
                p=a[q,None]*vs[0]+b[q,None]*vs[1]+c[q,None]*vs[2]
                dx=np.abs(p[:,0]-.012); zz=p[:,2]; front=smooth(-.018,-.071,p[:,1])
                bag=front*gaussian(dx-.038,.025)*gaussian(zz-(1.635+.082*(dx-.036)),.014)
                brow=front*gaussian(dx-.035,.027)*gaussian(zz-(1.672+.10*(dx-.045)),.0068)
                cheek=front*gaussian(dx-.059,.018)*gaussian(zz-1.620,.017)
                nose=front*gaussian(dx,.022)*gaussian(zz-1.610,.017)
                shadow=brow*.112+bag*.083
                freckles=np.maximum(0.,np.sin(X[q]*1.19+Y[q]*2.4)*np.cos(Y[q]*1.1-X[q]*.54)-.73)*.22
                fre=freckles*gaussian(dx-.038,.024)*gaussian(zz-1.625,.016)
                tint=np.array([.002,.003,.008])+cheek[:,None]*np.array([.047,-.018,-.024])+nose[:,None]*np.array([.043,-.015,-.017])
                patch=tex[ly:hy,lx:hx,:3]
                patch[q]=np.clip(patch[q]+tint-shadow[:,None]-fre[:,None],.045,.95)
        return tex

    def append(self,m):
        pos=self.fitted_skin()
        fs=self.head_faces()
        used=sorted({i for f,u in fs for i in f})
        ix={}
        for i in used:
            x,y,z=pos[i]
            w=min(1.,max(0.,(z-1.446)/.094)); w=w*w*(3-2*w)
            bone={'Neck':1-w,'Head':w} if z<1.540 else 'Head'
            idx=ix[i]=m.v(pos[i],bone)
            for name,delta in self.shape.items(): self.shape_vertex(m,idx,name,self.dis(delta[i]))
            # Additive physical variants with soft masks; eyelids, lips and throat remain usable.
            front=smooth(.03,-.078,y)
            jaw=front*gaussian(z-1.542,.033)
            lateral=float(np.sign(x-.012))*smooth(.015,.096,abs(x-.012))
            self.shape_vertex(m,idx,'Mutation_JawDistention',(.009*jaw*lateral,.0012*jaw,-.012*jaw))
            inner=front*gaussian(z-1.622,.019)*gaussian(abs(x-.012)-.052,.028)*(1-smooth(1.628,1.648,z))
            self.shape_vertex(m,idx,'Mutation_SunkenCheeks',(-.005*inner*lateral,.010*inner,-.0031*inner))
            tight=float(gaussian(z-1.491,.024)*smooth(.012,-.072,y))
            self.shape_vertex(m,idx,'Mutation_ThroatTension',(0.,-.018*tight,.0035*tight))
        for f,u in fs:
            m.atlas_face([ix[i] for i in f],'skinmap',self.uv[u],True)

        # Continuous undercut fills the roots beneath the moving-looking hair cards.
        roots={}
        def above(i):
            x,y,z=pos[i]
            angle=np.arctan2(x-.012,.019-y)
            front=max(0.,float(np.cos(angle)))
            ear_zone=(abs(x-.012)>.079 and y<.064)
            return z>max(1.678 if ear_zone else 1.600,1.614+.094*front**.76+.006*np.sin(3*angle))
        for f,u in fs:
            if not all(above(i) for i in f): continue
            for i in f:
                if i not in roots:
                    x,y,z=pos[i]
                    roots[i]=m.v((.012+(x-.012)*1.018,.021+(y-.021)*1.029,z+.0024),'Head')
            m.face([roots[i] for i in f],'hairshade',True)

        hair,uv,faces,_,_=self.fitting(self.messy/'cortu_short_messy_hair.mhclo')
        hd=self.coords(hair)
        alt=np.clip((hd[:,2]-1.71)/.082,0,1)
        hd[:,0]=.012+(hd[:,0]-.012)*.93+.015*alt + .002*np.sin(hd[:,2]*42)
        hd[:,1]+=.005*alt
        hd[:,2]+=.0015*alt+.014*gaussian(hd[:,2]-1.666,.034)*smooth(.005,-.065,hd[:,1])
        iv=[m.v(p,'Head') for p in hd]
        for _,f,u in faces: m.atlas_face([iv[i] for i in f],'hairmap',uv[u],True)

        brow=self.system/'eyebrows/eyebrow003/eyebrow003.mhclo'
        values,tex,faces,ids,mix=self.fitting(brow)
        loc=self.coords(values)
        loc[:,1]-=.0007
        ix=[m.v(q,'Head') for q in loc]
        for _,f,u in faces: m.atlas_face([ix[i] for i in f],'browmap',tex[u],True)
        for j,index in enumerate(ix):
            for name,delta in self.shape.items():
                self.shape_vertex(m,index,name,self.dis((delta[ids[j]]*mix[j,:,None]).sum(axis=0)))

        self.hands(m)

        # Eyeballs and teeth are separate geometric islands: neither stretches with the lids.
        for side in ('l','r'):
            rr=pos[sorted(self.grp['helper-'+side+'-eye'])]
            eye=(rr.min(axis=0)+rr.max(axis=0))*.5
            eye[1]+=.0012
            cx,y,z=eye
            rx,ry,rz=(rr.max(axis=0)-rr.min(axis=0))*.515
            m.ell(tuple(eye),(rx,ry,rz),16,10,'Head','eyeShadow',smooth=True)
            m.ell((cx+.0008,y-ry+.0008,z+.0005),(.0061,.0024,.00645),15,7,'Head','iris',smooth=True)
            m.ell((cx+.0008,y-ry-.0012,z+.0005),(.0028,.0007,.0035),12,6,'Head','black',smooth=True)
            m.ell((cx-.0011,y-ry-.0020,z+.0024),(.00086,.00030,.00084),8,4,'Head','eye',smooth=True)

        for g in ('helper-upper-teeth','helper-lower-teeth','helper-tongue'):
            vset=sorted(self.grp[g])
            x,y,z=np.mean(pos[vset],axis=0)
            if 'tongue' in g:
                start=len(m.p)
                m.ell((x,y+.004,z+.008),(.023,.026,.008),12,6,'Head','tongue',smooth=True)
                for j in range(start,len(m.p)):
                    self.shape_vertex(m,j,'Scream',(0,.008,-.022))
                continue
            islow='lower' in g
            for k in range(-4,5):
                yo=y-.017+.0011*k*k
                xx=x+k*.0052
                zz=z-.0018*(abs(k)/4)+(-.003 if islow else .002)
                start=len(m.p)
                m.ell((xx,yo,zz),(.0028,.0038,.0038),8,5,'Head','teeth',smooth=True)
                if islow:
                    for j in range(start,len(m.p)):
                        self.shape_vertex(m,j,'Scream',(0,.003,-.022))
                        self.shape_vertex(m,j,'Mutation_JawDistention',(0.,.001,-.010))
        return m

    def hands(self,m):
        for side,sign in (('l',1),('r',-1)):
            def center(name):return np.mean(self.v[sorted(self.grp['joint-'+side+'-'+name])],axis=0)
            wrist=center('hand')
            fore=(wrist-center('elbow'))
            fore/=np.linalg.norm(fore)
            along=center('finger-3-4')-wrist
            along/=np.linalg.norm(along)
            across=center('finger-2-1')-center('finger-5-1')
            across-=along*np.dot(across,along)
            across/=np.linalg.norm(across)
            thick=np.cross(along,across)*sign
            delta=self.v-wrist
            reach=delta@along
            take=(delta@fore > -.24)&(self.v[:,0]*sign>4.45)
            faces=[(f,u) for g,f,u in self.faces if g=='body' and all(take[i] for i in f)]
            vertices={i for f,u in faces for i in f}
            down=np.array((sign*.025,-.103,-.994))
            width=np.array((0.,-.994,.103))
            norm=np.cross(down,width)*sign
            loc=np.array((sign*.314,-.004,.873))
            suffix='_L' if sign>0 else '_R'
            vx={}
            for i in vertices:
                p=loc+down*reach[i]*.063+width*np.dot(delta[i],across)*.081+norm*np.dot(delta[i],thick)*.078
                # Cuff moves with forearm. Finger surfaces are rigid with the original wrist.
                q=float(smooth(-.23,.25,reach[i]))
                vx[i]=m.v(p,{'Forearm'+suffix:1-q,'Hand'+suffix:q})
            for f,u in faces:
                m.atlas_face([vx[i] for i in f],'skinmap',self.uv[u],True)

    @staticmethod
    def shape_vertex(m,index,name,d):
        v=Vector(d)
        if v.length>1e-5:m.deltas.setdefault(name,{})[index]=v
