"""Family Portrait: archived Adam model. Main visual reference: Little Nightmares. Run in Blender background mode."""
import argparse
import bpy
import math
import random
import sys
from pathlib import Path
from mathutils import Vector
from math import sin, cos, pi

P = {
    'skin': 'ab846e', 'warm': '997565', 'light': 'ba9479', 'shadow': '75544e',
    'lip': '79534e', 'lip2': '9b7164', 'inside': '2c1b22', 'teeth': 'ded2ad', 'tongue':'935755',
    'hair': '322925', 'hairlight': '41312a', 'hairshade': '221d1e', 'iris': '514f43',
    'black': '201c20', 'eye': 'bfb1a0', 'eyeShadow': '9e8c82',
    'coat': '4d5148', 'coatLight': '626458', 'coatShade': '3e433f', 'rib': '343734',
    'shirt': '413236', 'lining': '574747', 'tape': '575448', 'zip': 'a29983',
    'jeans': '424b57', 'jeansLight': '4c5560', 'jeansDark': '353d48', 'stitch': '777262',
    'shoe': '393433', 'rubber': '777266', 'rubberDark': '5a5550', 'laces': 'aaa08c',
    'red': 'a33835', 'redDark': '832a2b', 'redLight': 'bf5044', 'foam': '28282c',
    'plastic': '3d3a3b', 'metal': '88807c', 'wire': '392831'
}
P_IDX = {k:i for i,k in enumerate(P)}
N = 8
TILE = 64
random.seed(40263)

def sat(x): return min(1.,max(0.,x))
def sm(a,b,x):
    t = sat((x-a)/(b-a))
    return t*t*(3-2*t)
def srgb(x): return x/12.92 if x<.04045 else ((x+.055)/1.055)**2.4

def palette(dest):
    # Left half: cloth/leather/plastic swatches. Lower-right: continuous face paint.
    res=1024
    im = bpy.data.images.new('Adam hand-dyed atlas', res, res, alpha=False)
    pixels=[]
    names=list(P)
    for y in range(res):
        for x in range(res):
            if x<512 and y<512:
                ix=x//TILE + N*(y//TILE)
                k=names[ix] if ix<len(names) else 'black'
                q=P[k]
                px,py=x%TILE,y%TILE
                cloth=k.startswith(('coat','jeans')) or k in ('rib','shirt','lining','tape')
                grain=(random.random()-.5)*(.105 if cloth else .048)
                stain=.054*(sin(px*.186+1.6*sin(py*.097))*cos(py*.111+px*.106)) if cloth else .012*cos(py*.15+px*.07)
                thread=(.015 if (x+y)%3==0 else -.010) if cloth else 0
                wear=.029*(cos(px*.31+1.12*py)-1.) if cloth and k!='shirt' else 0.
                rgb=tuple(sat(int(q[j:j+2],16)/255+grain+stain+thread+wear) for j in (0,2,4))
            elif x>=512 and y<512:
                t=((x-512)/511-.5)*2*pi
                z=1.500+(y/511)*.285
                v=abs(t)
                def ga(x,s): return math.exp(-(x/s)**2)
                front=ga(v,.91)
                pale=.044*front-.041*(1-front)-.043*ga(z-1.520,.020)
                blush=.085*ga(v-.63,.25)*ga(z-1.615,.023)
                eye=.124*ga(v-.44,.24)*ga(z-1.638,.012)
                brow=.069*ga(v-.43,.25)*ga(z-1.664,.012)
                jaw=.065*ga(v-.95,.44)*ga(z-1.546,.024)
                flush=.058*ga(v,.17)*ga(z-1.614,.014)
                freckles=max(0.,sin(x*1.72+y*1.03)*cos(x*1.22-y*.81)-.79)*.53*ga(v-.51,.33)*ga(z-1.622,.017)
                snow=(random.random()-.5)*.045+.015*sin(x*.13+y*.28)*sin(y*.19)
                diff=pale-eye-brow-jaw-freckles+snow
                shade=(blush*.72+flush, -blush*.38-flush*.26, -blush*.29-flush*.34)
                rgb=tuple(sat(base+diff+ch) for base,ch in zip((.654,.498,.421),shade))
            else:
                rgb=(.21,.17,.16)
            pixels.extend((*rgb,1))
    im.pixels.foreach_set(pixels)
    im.filepath_raw=str(dest)
    im.file_format='PNG'
    im.save()
    im.pack()
    mat = bpy.data.materials.new('Adam_Rebuild_Surface')
    mat.use_nodes=True
    nd=mat.node_tree.nodes
    pr=nd.get('Principled BSDF')
    pr.inputs['Roughness'].default_value=.82
    tex=nd.new('ShaderNodeTexImage'); tex.image=im
    mat.node_tree.links.new(tex.outputs['Color'],pr.inputs['Base Color'])
    return mat

class Mesh:
    def __init__(self):
        self.p=[]; self.w=[]; self.tag={}; self.f=[]; self.c=[]; self.s=[]; self.face_uv={}
    def v(self,p,w,tag=None):
        i=len(self.p)
        self.p.append(Vector(p)); self.w.append(w if isinstance(w,dict) else {w:1.} if w else {})
        if tag: self.tag[i]=tag
        return i
    def face(self,ids,c,smooth=False):
        self.f.append(tuple(ids)); self.c.append(c); self.s.append(smooth)
    def ring(self,center,rx,ry,n,w, offset=0., zfn=None):
        return [self.v((center[0]+rx*sin(t),center[1]-ry*cos(t),center[2]+(zfn(t) if zfn else 0.)),w)
                for t in (2*pi*j/n+offset for j in range(n))]
    def loft(self, rings, colors, smooth=False, skip=None, caps=True):
        n=len(rings[0])
        for r,(a,b) in enumerate(zip(rings,rings[1:])):
            for j in range(n):
                b1=(j+1)%n
                if skip and skip(r,j): continue
                self.face((a[j],a[b1],b[b1],b[j]),colors(r,j) if callable(colors) else colors,smooth)
        if caps:
            self.face(rings[0][::-1],colors(0,0) if callable(colors) else colors)
            self.face(rings[-1],colors(len(rings)-2,0) if callable(colors) else colors)
    def tube(self, centers, radii, n, weights, colors, tilt_axis=(0,1,0), smooth=False):
        rings=[]
        for i,(p,(rx,ry)) in enumerate(zip(centers,radii)):
            p=Vector(p)
            t=(Vector(centers[min(i+1,len(centers)-1)])-Vector(centers[max(0,i-1)])).normalized()
            x=t.cross(Vector(tilt_axis)).normalized()
            y=t.cross(x).normalized()
            w=weights[i] if isinstance(weights,list) else weights
            rings.append([self.v(p+x*(rx*cos(2*pi*j/n))+y*(ry*sin(2*pi*j/n)),w) for j in range(n)])
        self.loft(rings,colors,smooth)
    def ell(self,center,dims,n,bands,w,colors,rot=None,tag=None,smooth=False):
        out=[]
        for i in range(1,bands):
            a=pi*i/bands-pi/2
            row=[]
            for j in range(n):
                t=2*pi*j/n
                local=Vector((dims[0]*cos(a)*sin(t),-dims[1]*cos(a)*cos(t),dims[2]*sin(a)))
                row.append(self.v(Vector(center)+(rot@local if rot else local),w,tag))
            out.append(row)
        self.loft(out,colors,smooth,caps=False)
        for k,r,zz,rr in [(0,out[0],-dims[2],0),(1,out[-1],dims[2],len(out)-1)]:
            p=Vector((0,0,zz)); at=self.v(Vector(center)+(rot@p if rot else p),w,tag)
            for j in range(n):
                a,b=r[j],r[(j+1)%n]
                self.face((b,a,at) if k==0 else (a,b,at),colors(rr,j) if callable(colors) else colors)
    def strip(self, pts, w, color):
        v=[self.v(p,w) for p in pts]
        self.face(v,color)
        self.face(v[::-1],color)
    def make(self,name,mat,rig=None):
        d=bpy.data.meshes.new(name); d.from_pydata(self.p,[],self.f); d.update()
        uv=d.uv_layers.new(name='UVMap')
        for po,c,s in zip(d.polygons,self.c,self.s):
            po.use_smooth=s
            i=P_IDX.get(c,0); x,y=i%N,i//N
            coords=[self.p[d.loops[li].vertex_index] for li in po.loop_indices]
            axis=sorted(range(3),key=lambda j:max(v[j] for v in coords)-min(v[j] for v in coords),reverse=True)[0:2]
            for li,p in zip(po.loop_indices,coords):
                if c=='portrait':
                    a, b=self.face_uv[d.loops[li].vertex_index]
                    # The branch cut lies on the scalp under dark hair.
                    uv.data[li].uv=(.5+(.005+.49*a),.004+.487*b)
                else:
                    u=.5+p[axis[0]]*1.31; v=.5+(p[axis[1]]-.8)*.66
                    uv.data[li].uv=((x+.085+sat(u)*.83)/(N*2),(y+.085+sat(v)*.83)/(N*2))
        ob=bpy.data.objects.new(name,d); bpy.context.scene.collection.objects.link(ob)
        d.materials.append(mat)
        if rig:
            ob.parent=rig
            bones={key for entry in self.w for key in entry}
            groups={b:ob.vertex_groups.new(name=b) for b in sorted(bones)}
            for i,mp in enumerate(self.w):
                assert mp and all(rig.data.bones.get(k) for k in mp)
                for b,w in mp.items():
                    if w>0.00001: groups[b].add([i],w,'REPLACE')
            md=ob.modifiers.new('Skin','ARMATURE'); md.object=rig
        return ob

def blend(a,b,t):
    t=sat(t)
    return {a:1-t,b:t} if a!=b else {a:1.}

def body_geometry():
    m=Mesh()
    jacket = [(.855,.150,.096,.049,'Pelvis'),(.878,.158,.104,.047,'Pelvis'),
              (.930,.150,.100,.046,blend('Pelvis','Spine',.42)),(1.025,.146,.094,.044,'Spine'),
              (1.120,.158,.096,.043,blend('Spine','Chest',.43)),(1.230,.177,.105,.044,'Chest'),
              (1.345,.194,.114,.046,'Chest'),(1.407,.176,.093,.045,'Chest'),
              (1.455,.088,.072,.036,'Chest'),(1.459,.056,.056,.035,'Chest')]
    rs=[m.ring((.004,y,z),rx,ry,24,w) for z,rx,ry,y,w in jacket]
    def coat_color(i,j):
        if i==0: return 'rib'
        if j in (0,23): return 'shirt'
        if i>=7 and j in (1,22,2,21,3,20): return 'lining'
        if j in (6,7,8,15,16,17): return 'coatShade'
        return 'coatLight' if (i,j) in ((4,2),(5,13),(6,3),(6,12),(7,6),(7,10)) else 'coat'
    m.loft(rs,coat_color,True)
    def panels(x,z,back=False):
        for i in range(len(jacket)-1):
            if jacket[i][0]<=z<=jacket[i+1][0]:
                a, b=jacket[i],jacket[i+1]
                u=(z-a[0])/(b[0]-a[0])
                radius,depth,y=(a[k]*(1-u)+b[k]*u for k in (1,2,3))
                w={}
                for row,s in ((a,1-u),(b,u)):
                    for k,v in (row[4] if isinstance(row[4],dict) else {row[4]:1.}).items():
                        w[k]=w.get(k,0)+v*s
                weight=dict(sorted(w.items(),key=lambda kv:kv[1],reverse=True)[:2])
                tot=sum(weight.values())
                weight={k:v/tot for k,v in weight.items()}
                angle=math.asin(max(-.98,min(.98,(x-.004)/radius)))
                return y+depth*cos(angle)*(1 if back else -1),weight
        raise ValueError(z)

    def cloth_patch(xz, col, depth=.002, back=False):
        points=[]
        for x,z in xz:
            y,w=panels(x,z,back)
            points.append(m.v((x,y+depth*(1 if back else -1),z),w))
        signed=sum(x*z1-x1*z for (x,z),(x1,z1) in zip(xz,xz[1:]+xz[:1]))
        m.face(points if (signed>0)!=back else points[::-1],col,True)

    def strip(xz,col,width,depth=.002,back=False):
        for (x,z),(q,k) in zip(xz,xz[1:]):
            norm=max(.001,math.hypot(q-x,k-z))
            ox,oz=width*(k-z)/norm,-width*(q-x)/norm
            cloth_patch([(x-ox,z-oz),(q-ox,k-oz),(q+ox,k+oz),(x+ox,z+oz)],col,depth,back)

    for side in (-1,1):
        # Curved opening, unzipped high collar and narrow rows of hardware.
        x=.043*side+.004
        strip([(x,.859),(x,.910),(x,1.015),(x,1.107),(x+side*.004,1.220),
               (x+side*.008,1.327),(x+side*.018,1.402),(x+side*.011,1.441)],
              'tape',.0053,.0025)
        for i in range(28):
            z=.875+i*.0188
            x2=x+side*(.004*sm(1.11,1.22,z)+.006*sm(1.24,1.34,z)+.009*sm(1.34,1.40,z))
            cloth_patch([(x2-.0028,z),(x2+.0028,z),(x2+.0027,z+.0028),(x2-.0026,z+.0028)],
                        'zip' if i%7 not in (0,1) else 'stitch',.0043)
        # Intersecting zip flaps and stitched patch pockets sit on the cloth, not in midair.
        xp=.122*side
        verts=[(xp-side*.027,1.127),(xp+side*.031,1.146),(xp+side*.023,1.028),
               (xp+side*.003,1.018),(xp-side*.039,1.035)]
        cloth_patch(verts,'coatShade',.006)
        strip(verts+[verts[0]],'stitch',.00095,.0073)
        strip([(xp-side*.029,1.127),(xp,1.135),(xp+side*.032,1.146)],'tape',.0050,.009)
        strip([(xp-side*.030,1.127),(xp,1.135),(xp+side*.030,1.145)],'zip',.0012,.010)
        # Shoulder yoke and raglan seam bend with the same weights as the panel.
        strip([(side*.047,1.391),(side*.097,1.369),(side*.158,1.339)],'stitch',.0019,.0022,True)
        strip([(side*.158,1.339),(side*.126,1.238),(side*.112,1.140),(side*.108,1.044),(side*.106,.927)],
              'tape',.0017,.0024,True)
    cloth_patch([(-.047,1.296),(-.036,1.289),(-.037,1.273),(-.048,1.272)],'zip',.006)
    cloth_patch([(-.043,1.284),(-.038,1.282),(-.040,1.274),(-.045,1.276)],'rib',.007)
    # Faded stitched repair rather than a logo.
    repair=[(-.132,1.293),(-.101,1.299),(-.097,1.267),(-.129,1.259)]
    cloth_patch(repair,'tape',.004)
    strip(repair+[repair[0]],'stitch',.0011,.005)
    strip([(-.128,1.263),(-.102,1.293)],'stitch',.0014,.0055)
    strip([(-.128,1.290),(-.101,1.267)],'lining',.0013,.0055)
    # Covered by the hem except between the upper thighs.
    m.loft([m.ring((0,.050,z),a,b,20,'Pelvis') for z,a,b in
            ((.809,.098,.064),(.846,.137,.084),(.891,.155,.091),(.915,.138,.085))],
           'jeansDark',True)
    for ss in (-1,1):
        suff='_L' if ss==1 else '_R'
        a,f,h=['UpperArm'+suff,'Forearm'+suff,'Hand'+suff]
        centers=[(.147*ss,.050,1.380),(.185*ss,.049,1.378),(.215*ss,.045,1.295),
                 (.251*ss,.046,1.156),(.258*ss,.046,1.113),(.264*ss,.047,1.076),
                 (.272*ss,.040,1.045),(.286*ss,.023,.980),(.304*ss,.008,.910),
                 (.312*ss,.000,.882),(.314*ss,-.004,.867)]
        rad=[(.049,.053),(.062,.065),(.066,.065),(.064,.061),(.060,.054),
             (.059,.051),(.057,.053),(.054,.049),(.048,.045),(.045,.044),(.044,.043)]
        weights=[blend('Chest',a,.48),blend('Chest',a,.87),a,a,blend(a,f,.15),
                 blend(a,f,.5),blend(a,f,.85),f,f,blend(f,h,.18),blend(f,h,.35)]
        m.tube(centers,rad,16,weights,
               lambda i,j:'rib' if i>=9 else ('coatShade' if (j in (2,3,4) and ss==1) or (j in (8,9,10) and ss==-1) else 'coatLight' if i in (0,1) and j in (0,5,6,11) else 'coat'), smooth=True)
        m.tube([(.313*ss,-.006,.880),(.316*ss,-.011,.854),(.321*ss,-.017,.819),
                (.320*ss,-.023,.792),(.314*ss,-.029,.777),(.306*ss,-.032,.775)],
               [(.035,.035),(.036,.031),(.039,.029),(.035,.026),(.025,.023),(.014,.019)],
               12,[blend(f,h,.38),blend(f,h,.78),h,h,h,h],
               lambda i,j:'warm' if j in (2,3,4,5,6) else 'skin',smooth=True)
        m.ell((.286*ss,-.036,.819),(.017,.020,.034),10,7,h,'warm',smooth=True)
        a,k,f=['Thigh'+suff,'Shin'+suff,'Foot'+suff]
        pants=[(.080,.050,.917,.097,.097,blend('Pelvis',a,.24)),
               (.093,.051,.859,.104,.102,blend('Pelvis',a,.48)),(.108,.047,.769,.100,.097,blend('Pelvis',a,.86)),
               (.114,.031,.700,.090,.089,a),(.123,.003,.590,.081,.077,a),
               (.127,-.006,.545,.076,.073,blend(a,k,.14)),(.128,-.012,.516,.074,.070,blend(a,k,.51)),
               (.134,-.005,.483,.075,.073,blend(a,k,.84)),(.143,.015,.384,.070,.073,k),
               (.151,.037,.270,.067,.067,k),(.158,.055,.180,.066,.059,blend(k,f,.14)),
               (.160,.054,.124,.068,.063,blend(k,f,.40))]
        rr=[m.ring((x*ss,y,z),dx,dy,12,w) for x,y,z,dx,dy,w in reversed(pants)]
        m.loft(rr,lambda i,j:'jeansDark' if j in (5,6,7) else 'jeans',True)
        seam = 3 if ss==1 else 9
        for r,q in zip(rr[1:-1],rr[2:]):
            p,b=m.p[r[seam]],m.p[q[seam]]
            po=Vector((.002*ss,0,0))
            go=Vector((0,.00135,0))
            m.face((m.v(p+po-go,m.w[r[seam]]),m.v(p+po+go,m.w[r[seam]]),
                    m.v(b+po+go,m.w[q[seam]]),m.v(b+po-go,m.w[q[seam]])),'stitch')
        outsole=[(.011,-.037,.078,.152),(.020,-.039,.084,.162),(.046,-.038,.085,.161),
                 (.064,-.037,.081,.154),(.083,-.028,.076,.140),(.133,.037,.070,.082),(.159,.047,.063,.071)]
        rr=[m.ring((ss*(.159+(.004 if z<.06 else 0)),y,z),rx,ry,12,
                    blend(f,k,sm(.10,.18,z)*.39)) for z,y,rx,ry in outsole]
        m.loft(rr,lambda i,j:'rubberDark' if i==0 else 'rubber' if i<3 else 'rubber' if i==3 and j in (0,1,10,11) else 'shoe',True)
        for row_id, y in enumerate((-.117,-.092,-.069,-.046,-.024)):
            z=.092+row_id*.0105
            px=ss*.161
            ends=((px-.034,y+.006,z-.001),(px-.017,y+.003,z+.003),(px+.016,y-.006,z+.005),
                  (px+.034,y-.010,z+.002))
            m.tube(ends,[(.0027,.0020)]*4,5,f,'laces')
            for px2,py,pz in (ends[0],ends[-1]):
                m.ell((px2,py,pz-.0018),(.005,.0046,.002),7,4,f,'rubberDark')
        # Slightly raised heel tab.
        m.strip([(ss*.162-.016,.160,.072),(ss*.162+.016,.160,.072),
                 (ss*.162+.014,.132,.125),(ss*.162-.014,.132,.125)],f,'rubberDark')
    neck=[(1.407,.061,.055,.035,'Chest'),(1.457,.054,.051,.029,blend('Chest','Neck',.64)),
          (1.503,.049,.048,.023,'Neck'),(1.545,.057,.055,.017,blend('Neck','Head',.88))]
    m.loft([m.ring((.011,y,z),a,b,14,w) for z,a,b,y,w in neck], 'warm', True)
    for i,p in enumerate(m.p):
        if 1.445<p.z<1.519 and abs(p.x-.011)<.075 and -.058<p.y<.021:
            m.tag[i]=('throat',sm(1.438,1.472,p.z)*(1-sm(1.49,1.523,p.z)))
    return m

def head_geometry(m):
    n=48
    # Mouth is an opening in this mesh, not a second face over a closed head.
    cx=.012
    rows=[
        (1.508,.040,.060,.018),(1.525,.064,.082,.018),(1.543,.080,.097,.019),
        (1.558,.087,.104,.017),(1.568,.091,.105,.016),(1.580,.095,.105,.015),
        (1.594,.099,.105,.015),(1.603,.102,.105,.016),(1.611,.104,.105,.016),
        (1.619,.105,.104,.017),(1.629,.105,.102,.018),(1.639,.106,.100,.018),
        (1.649,.108,.100,.018),(1.662,.109,.102,.018),(1.679,.110,.102,.019),
        (1.703,.107,.099,.021),(1.730,.094,.090,.023),(1.753,.073,.073,.024),
        (1.771,.040,.042,.026)]
    def facex(x,y,z,t):
        if cos(t)<=0: return y
        dx=x-cx
        G=lambda u,r: math.exp(-(u/r)**2)
        bridge=G(dx,.014)*G(z-1.638,.024)*.015
        tip=G(dx-.0015,.012)*G(z-1.614,.009)*.025
        ala=G(abs(dx)-.012,.0065)*G(z-1.608,.0065)*.012
        cheek=G(abs(dx)-.067,.023)*G(z-1.621,.022)*.010
        sockets=G(abs(dx)-.046,.026)*G(z-1.647,.016)*.009
        orbital=G(abs(dx)-.048,.030)*G(z-1.670,.012)*.004
        chin=G(dx,.043)*G(z-1.535,.016)*.010
        philtrum=G(dx,.006)*G(z-1.591,.008)*.003
        return y-bridge-tip-ala-cheek+sockets-orbital-chin+philtrum

    rings=[]
    for ir,(z,rx,ry,y) in enumerate(rows):
        rr=[]
        for j in range(n):
            if ir in (4,5) and 3<j<9:
                rr.append(-1)
                continue
            t=2*pi*(j-6)/n
            x=cx+rx*sin(t)
            v=m.v((x,facex(x,y-ry*cos(t),z,t),z),'Head')
            m.face_uv[v]=(((t+pi)%(2*pi))/(2*pi), (z-1.500)/.285)
            rr.append(v)
        rings.append(rr)
    m.loft(rings,'portrait',True,skip=lambda r,j:r in (3,4,5) and 3<=j<9)
    outline=[rings[3][j] for j in range(3,10)]+[rings[r][9] for r in (4,5,6)]+[rings[6][j] for j in range(8,2,-1)]+[rings[r][3] for r in (5,4)]
    for i in outline:
        m.tag[i]=('cheek',)
    count=len(outline)
    lip=[]
    for band in range(4):
        rr=[]
        for i,b in enumerate(outline):
            x,y,z=m.p[b]
            s=(x-cx)/.0377
            v=1 if z>1.579 else -1
            if i in (8,16): v=0
            wave=max(0.,1-min(1,abs(s))**2)**.64
            width=[.035,.030,.028,.022][band]
            delta=[.008,.003,.001,.004][band]
            ly=[-.091,-.097,-.094,-.070][band]+.010*abs(s)
            lz=1.575+v*delta*wave+(.001 if v>0 and abs(s)<.6 else 0.)
            q=m.v((cx+s*width,ly,lz),'Head',('lip',band,s,v,wave))
            m.face_uv[q]=(.5+math.asin(s*width/.094)/(2*pi),(lz-1.500)/.285)
            rr.append(q)
        lip.append(rr)
    for b,(a,bb) in enumerate(zip([outline]+lip,lip)):
        for j in range(count):
            k=(j+1)%count
            m.face((a[j],a[k],bb[k],bb[j]),['portrait','lip2','lip','inside'][b], True)
    back=m.v((cx,-.051,1.573),'Head',('oral',.7))
    for j in range(count): m.face((lip[-1][j],lip[-1][(j+1)%count],back),'inside')
    for side in (-1,1):
        for i in range(4):
            x=cx+side*(.004+.0052*i)
            y=-.074+.002*i
            m.ell((x,y,1.575),(.0028,.0038,.0035),6,4,'Head','teeth',tag=('tooth',False))
            m.ell((x,y+.004,1.569),(.0025,.0031,.0026),6,4,'Head','teeth',tag=('tooth',True))
    m.ell((cx,-.068,1.566),(.016,.017,.0048),10,5,'Head','tongue',tag=('oral',1.))
    # The profile is part of the continuous head mesh. Pin nostril shadows to the alae.
    def surface(x,z):
        for i in range(len(rows)-1):
            if rows[i][0]<=z<=rows[i+1][0]:
                u=(z-rows[i][0])/(rows[i+1][0]-rows[i][0])
                rx,ry,y=(rows[i][k]*(1-u)+rows[i+1][k]*u for k in (1,2,3))
                t=math.asin(max(-.999,min(.999,(x-cx)/rx)))
                return facex(x,y-ry*cos(t),z,t)
        raise ValueError(z)
    def patch(xz,color,depth=.0016,tag=None):
        ids=[m.v((x,surface(x,z)-depth,z),'Head',tag(x,z) if tag else None) for x,z in xz]
        m.face(ids,color,True)
    for side in (-1,1):
        xa=cx+side*.013
        patch([(xa-.004,1.605),(xa+.004,1.607),(xa+.003,1.610),(xa-.002,1.609)],
              'shadow',.0018)
        m.ell((cx+side*.101,.023,1.633),(.016,.023,.032),12,8,'Head',
              lambda k,j:'skin' if j in (1,2,3,4) else 'warm',smooth=True)
        m.ell((cx+side*.110,.011,1.633),(.007,.013,.021),10,7,'Head','shadow',smooth=True)
        m.ell((cx+side*.114,.002,1.624),(.004,.006,.010),9,5,'Head','warm',smooth=True)
        ex=cx+side*.045; ez=1.647+(.0012 if side<0 else -.0005)
        xz=[(-.020,.000),(-.015,.005),(-.007,.0070),(.002,.0076),(.011,.0059),(.019,.000),
            (.013,-.0031),(.005,-.0046),(-.005,-.0052),(-.014,-.0032)]
        eyes=[]; rims=[]
        for dx,dz in xz:
            dz+=dx*side*.088
            x,z=ex+dx,ez+dz
            eyes.append(m.v((x,surface(x,z)-.0037,z),'Head',('eye',z-ez)))
            ex2,ez2=ex+1.09*dx,ez+1.42*dz
            rims.append(m.v((ex2,surface(ex2,ez2)-.0007,ez2),'Head',('rim',z-ez)))
        g=m.v((ex-.001,surface(ex,ez)-.0077,ez+.001),'Head',('eye',.001))
        for j in range(10):
            k=(j+1)%10
            m.face((eyes[k],eyes[j],g),'eye' if j in (1,2,3) else 'eyeShadow',True)
            m.face((rims[k],rims[j],eyes[j],eyes[k]),'lip' if j in (1,2,3) else 'warm',True)
        y=surface(ex,ez)-.0072
        m.ell((ex-.0005,y,ez+.0005),(.0065,.0029,.0069),12,6,'Head','iris',tag=('pupil',),smooth=True)
        m.ell((ex-.0005,y-.0028,ez+.0005),(.0032,.0007,.0038),10,5,'Head','black',tag=('pupil',),smooth=True)
        m.ell((ex-.0027,y-.00355,ez+.0029),(.00105,.00035,.00102),8,4,'Head','eye',tag=('pupil',),smooth=True)
        brow=[(-.021,.001),(-.016,.005),(-.004,.008),(.008,.007),(.018,.004),(.024,.002),
              (.019,.001),(.008,.003),(-.005,.004),(-.016,.002)]
        patch([(ex+side*x,1.664+z+(1 if side<0 else 0)*.001) for x,z in (brow[::-1] if side==1 else brow)],
              'hair', .0017,lambda x,z:('brow',side,x-ex))

    # Off-center part: a closer undercut with sculpted locks combed across the forehead.
    hair=[]
    for k in range(8):
        row=[]
        for j in range(40):
            t=2*pi*j/40
            front=max(0.,cos(t))
            edge=1.595+.109*front**.63+.007*sin(5*t+.65)+.0045*cos(13*t)
            edge-=.031*math.exp(-((math.atan2(sin(t),cos(t))+.31)/.36)**2)
            zz=[edge,max(edge+.011,1.682),max(edge+.022,1.718),1.743,1.764,1.782,1.795,1.798][k]
            zz+=(.005*sin(4*t-k*.5)+.003*cos(9*t+k*.58))*(1-k/9)
            rx=[.117,.117,.113,.104,.091,.069,.043,.020][k]
            ry=[.111,.111,.108,.098,.089,.071,.044,.023][k]
            tilt=[.006,.042,.082,.17,.30,.48,.63,.79][k]
            ripple=1+.033*sin(t*11-k*.72)+.016*cos(t*17+k*.44)
            row.append(m.v((cx+.018*k/7+rx*ripple*sin(t+tilt),.024-ry*ripple*cos(t+tilt)-.015*front*(1-sm(0,4,k)),zz),'Head'))
        hair.append(row)
    m.loft(hair,lambda k,j:'hairshade' if 8<j<29 and k<2 else
           'hairlight' if (j-(1 if k<5 else 0))%11 in (2,3) and k in (3,4,5) else 'hair',True)
    # Tapered ridges follow the side part rather than adding a second round shell.
    for j in (1,5,35,38):
        path=[m.p[hair[k][(j-k//3)%40]] for k in (0,1,2,3,4,5,6)]
        path=[(p.x+(p.x-cx)*.009,p.y+(p.y-.024)*.010,p.z+.0005+.0001*i)
              for i,p in enumerate(path)]
        widths=[(.0016,.0007),(.0041,.0010),(.0056,.0012),(.0050,.0009),
                (.0044,.0008),(.0033,.0008),(.0013,.0007)]
        m.tube(path,widths,6,'Head','hair',smooth=True)
    for side in (-1,1):
        m.ell((cx+side*.099,.018,1.666),(.014,.036,.023),10,6,'Head','hairshade',smooth=True)
    return m

def expressions(m,ob):
    ob.shape_key_add(name='Basis')
    for name in ('Blink','Fear','Anger','Scream','Hurt','Phone Smile','Mutation_ThroatTension'):
        key=ob.shape_key_add(name=name)
        for i,tag in m.tag.items():
            kind,*t=tag; p=key.data[i].co
            if kind=='lip':
                b,s,v,w=t
                if name=='Scream':
                    p.z+=w*(.012 if v>0 else -.027 if v<0 else -.006)
                    p.x=(p.x-.012)*(1+.055*sm(0,3,b)*w)+.012
                    if v<0: p.y+=.004*w
                elif name in ('Fear','Hurt'):
                    p.z+=w*(.004 if v>0 else -.008 if v<0 else -.002)
                elif name=='Phone Smile': p.z+=(abs(s)**3)*.008; p.x=(p.x-.012)*1.08+.012
                elif name=='Anger': p.z-=abs(s)**2*.003
            elif kind in ('oral','tooth'):
                if name=='Scream':
                    p.z+=.011 if kind=='tooth' and not t[0] else -.019*t[0]
                    if kind=='tooth': p.y-=.010
                elif name in ('Hurt','Fear') and (kind!='tooth' or t[0]): p.z-=.006
            elif kind=='cheek' and name=='Scream':
                factor=1-sm(.010,.041,abs(p.x-.012))
                p.z+=factor*(.009*sm(1.578,1.595,p.z)-.019*(1-sm(1.558,1.580,p.z)))
            elif kind in ('eye','rim','pupil'):
                if name=='Blink' or name=='Hurt':
                    q=1.647
                    p.z=q+(p.z-q)*(.12 if name=='Blink' else .43)
                    if kind=='pupil': p.y+=.009 if name=='Blink' else .003
                elif name=='Fear': p.z=1.645+(p.z-1.645)*1.21
                elif name=='Scream' and kind!='pupil': p.z-=max(0.,p.z-1.645)*.32
                elif name=='Anger' and kind!='pupil': p.z-=max(0.,p.z-1.647)*.64
            elif kind=='brow':
                side,dx=t
                if name=='Anger': p.z+=dx*side*.17-.004
                if name=='Fear': p.z+=.008-dx*side*.13
                if name=='Scream': p.z+=dx*side*.105-.002
                if name=='Hurt': p.z+=.002+dx*side*.12
            elif kind=='throat' and name=='Mutation_ThroatTension': p.y-=.022*t[0]

def headphones(worn):
    m=Mesh()
    bone=None if worn else 'Chest'
    if worn:
        c=(0,0,-.013)
    else:
        c=(.010,-.026,1.434)
    cx,cy,cz=c
    rx,rz=(.131,.148) if worn else (.113,.106)
    pts=[(cx+rx*cos(a), cy+.009*sin(a),cz+rz*sin(a)) for a in
         (pi*j/16 * (1 if worn else -1) for j in range(17))]
    if not worn:
        pts=[(x,cy+.119*(1-(abs(x-cx)/rx)**2),cz+.060*(1-(abs(x-cx)/rx)**2)) for x,_,_ in pts]
    m.tube(pts,[(.008,.022)]*len(pts),8,bone,lambda i,j:'redDark' if j in (0,1,2,7) else 'redLight' if j==4 else 'red')
    padding=[(x*.976+cx*.024,y,z-.009 if worn else z-.003) for x,y,z in pts[2:-2]]
    m.tube(padding,[(.006,.021)]*len(padding),8,bone,'foam')
    for side in (-1,1):
        x=cx+side*(.130 if worn else .109); y=cy if worn else cy-.022; z=cz-.022 if worn else cz-.043
        if worn:
            rings_x=[(-.021,.031,.039,'foam'),(-.015,.034,.041,'foam'),(-.009,.033,.039,'redDark'),
                     (.002,.034,.039,'red'),(.010,.033,.038,'redLight'),(.016,.027,.031,'redDark'),
                     (.019,.020,.023,'plastic'),(.020,.016,.018,'metal')]
            rr=[]
            for dx,ry,rz2,col in rings_x:
                rr.append([m.v((x+side*dx,y+ry*cos(2*pi*j*side/14),z+rz2*sin(2*pi*j*side/14)),bone) for j in range(14)])
            m.loft(rr,lambda i,j:rings_x[i][3])
            m.tube([(x,y,cz+.026),(x+side*.006,y,cz+.002),(x+side*.012,y,z+.016)],
                   [(.009,.011),(.010,.012),(.011,.013)],8,bone,'plastic', tilt_axis=(0,1,0))
        else:
            m.ell((x,y,z),(.031,.040,.035),14,8,bone,lambda i,j:'redDark' if i<2 else 'red' if i<5 else 'redLight')
            m.ell((x-side*.012,y-.020,z+.010),(.024,.028,.028),12,6,bone,'foam')
            m.ell((x+side*.026,y,z),(.007,.018,.019),12,6,bone,'plastic')
        if not worn:
            m.tube([(x+side*.004,cy-.005,cz+.005),(x+side*.012,y+.004,z+.023),(x+side*.014,y+.001,z+.016)],
                   [(.008,.010),(.009,.010),(.010,.008)],8,bone,'plastic',smooth=True)
            m.ell((x+side*.030,y,z+.004),(.0024,.010,.011),10,5,bone,'metal',smooth=True)
    if worn:
        cable=[(-.131,-.011,-.058),(-.126,-.002,-.082),(-.115,.003,-.106),
               (-.105,.004,-.129),(-.102,.003,-.168),(-.089,-.001,-.203)]
    else:
        cable=[(-.091,-.063,1.361),(-.075,-.065,1.300),(-.039,-.069,1.234),(-.021,-.078,1.181),
               (-.026,-.074,1.124),(-.043,-.071,1.062),(-.024,-.069,1.010),(-.008,-.064,1.002)]
    cable_weights=None if worn else [blend('Chest','Spine',1-sm(1.02,1.25,z)) for x,y,z in cable]
    m.tube(cable,[(.0029,.0029)]*len(cable),8,cable_weights,'wire',tilt_axis=(0,1,0))
    return m

def export(path,objects):
    bpy.ops.object.select_all(action='DESELECT')
    for ob in objects: ob.select_set(True)
    bpy.context.view_layer.objects.active=objects[0]
    bpy.ops.export_scene.fbx(filepath=str(path),use_selection=True,object_types={'ARMATURE','MESH'},
                             axis_forward='-Z',axis_up='Y',apply_unit_scale=True,
                             apply_scale_options='FBX_SCALE_UNITS',add_leaf_bones=False,
                             use_armature_deform_only=False,use_mesh_modifiers=False,mesh_smooth_type='OFF',
                             bake_anim=False)

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--rig-fbx',required=True,type=Path)
    parser.add_argument('--output',required=True,type=Path)
    args=parser.parse_args(sys.argv[sys.argv.index('--')+1:])
    args.output.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps=30
    bpy.context.scene.unit_settings.system='METRIC'
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.import_scene.fbx(filepath=str(args.rig_fbx.resolve()),use_anim=True)
    rig=next(ob for ob in bpy.data.objects if ob.type=='ARMATURE')
    for ob in list(bpy.data.objects):
        if ob.type=='MESH':
            old = ob.data
            bpy.data.objects.remove(ob,do_unlink=True)
            if old.users == 0: bpy.data.meshes.remove(old)
    # Source motion stays available for edit and review, not baked into the mesh donor.
    for action in bpy.data.actions: action.use_fake_user=True
    rig.animation_data_clear()
    for b in rig.pose.bones: b.matrix_basis.identity()
    bpy.context.view_layer.update()
    # The current game FBX already uses this material name. Remove the imported
    # visual-only datablocks so Blender never exports a material named .001.
    for block in list(bpy.data.materials):
        if block.users==0: bpy.data.materials.remove(block)
    for block in list(bpy.data.images):
        if block.users==0: bpy.data.images.remove(block)
    mat=palette(args.output.resolve()/'Adam_Rebuild_Atlas.png')
    mesh=head_geometry(body_geometry())
    body=mesh.make('Body',mat,rig)
    expressions(mesh,body)
    neck=headphones(False).make('Neck_Headphones',mat,rig)
    worn=headphones(True).make('Adam_Headphones_Worn',mat)
    export(args.output.resolve()/'AdamMeshDonor.fbx',[rig,body,neck])
    export(args.output.resolve()/'AdamHeadphonesWorn.fbx',[worn])
    worn.hide_render=True
    worn.hide_set(True)
    bpy.ops.object.select_all(action='DESELECT')
    body.select_set(True)
    bpy.context.view_layer.objects.active=body
    for data in list(bpy.data.meshes):
        if data.users==0: bpy.data.meshes.remove(data)
    for surf in list(bpy.data.materials):
        if surf.users==0: bpy.data.materials.remove(surf)
    for im in list(bpy.data.images):
        if im.users==0: bpy.data.images.remove(im)
    bpy.ops.wm.save_as_mainfile(filepath=str(args.output.resolve()/'AdamRebuild.blend'),compress=True)

if __name__=='__main__': main()
