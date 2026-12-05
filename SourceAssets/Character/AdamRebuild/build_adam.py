"""Original PS2-style Adam. Blender background mode; see README.md."""
import argparse
import bpy
import math
import random
import sys
from pathlib import Path
from mathutils import Vector
from math import sin, cos, pi

P = {
    'skin': 'bc8e70', 'warm': 'a7745c', 'light': 'd7ad8a', 'shadow': '8f5d4c',
    'lip': '80524d', 'lip2': 'a87364', 'inside': '2c1b22', 'teeth': 'ded2ad', 'tongue':'935755',
    'hair': '332621', 'hairlight': '4f392e', 'hairshade': '241d1c', 'iris': '5e6753',
    'black': '201c20', 'eye': 'd7cdb1', 'eyeShadow': 'a6947d',
    'coat': '444d4b', 'coatLight': '5b635b', 'coatShade': '373f40', 'rib': '303635',
    'shirt': '4c3938', 'lining': '634b43', 'tape': '877556', 'zip': 'aaa18c',
    'jeans': '3e4955', 'jeansLight': '4f5c69', 'jeansDark': '303944', 'stitch': '777262',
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
    im = bpy.data.images.new('Adam hand-dyed atlas', N*TILE, N*TILE, alpha=False)
    pixels=[]
    for y in range(N*TILE):
        for x in range(N*TILE):
            ix=x//TILE + N*(y//TILE)
            k=list(P)[ix] if ix<len(P) else 'black'
            q=P[k]
            grain=(random.random()-.5)*.064
            stripe=(sin(x*.45+y*.47)+cos(y*.31+x*.051))*.008
            weave=(.009 if (x+y)%3==0 else -.006)
            rgb=tuple(sat(int(q[j:j+2],16)/255 + grain + stripe + weave) for j in (0,2,4))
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
        self.p=[]; self.w=[]; self.tag={}; self.f=[]; self.c=[]; self.s=[]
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
    def tube(self, centers, radii, n, weights, colors, tilt_axis=(0,1,0)):
        rings=[]
        for i,(p,(rx,ry)) in enumerate(zip(centers,radii)):
            p=Vector(p)
            t=(Vector(centers[min(i+1,len(centers)-1)])-Vector(centers[max(0,i-1)])).normalized()
            x=t.cross(Vector(tilt_axis)).normalized()
            y=t.cross(x).normalized()
            w=weights[i] if isinstance(weights,list) else weights
            rings.append([self.v(p+x*(rx*cos(2*pi*j/n))+y*(ry*sin(2*pi*j/n)),w) for j in range(n)])
        self.loft(rings,colors)
    def ell(self,center,dims,n,bands,w,colors,rot=None,tag=None):
        out=[]
        for i in range(1,bands):
            a=pi*i/bands-pi/2
            row=[]
            for j in range(n):
                t=2*pi*j/n
                local=Vector((dims[0]*cos(a)*sin(t),-dims[1]*cos(a)*cos(t),dims[2]*sin(a)))
                row.append(self.v(Vector(center)+(rot@local if rot else local),w,tag))
            out.append(row)
        self.loft(out,colors, caps=False)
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
            i=P_IDX[c]; x,y=i%N,i//N
            coords=[self.p[d.loops[li].vertex_index] for li in po.loop_indices]
            axis=sorted(range(3),key=lambda j:max(v[j] for v in coords)-min(v[j] for v in coords),reverse=True)[0:2]
            for li,p in zip(po.loop_indices,coords):
                u=.5+p[axis[0]]*.41; v=.5+(p[axis[1]]-.8)*.41
                uv.data[li].uv=((x+.08+sat(u)*.84)/N,(y+.08+sat(v)*.84)/N)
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
    jacket = [(.840,.154,.102,.049,'Pelvis'),(.872,.163,.109,.047,'Pelvis'),
              (.930,.150,.100,.046,blend('Pelvis','Spine',.42)),(1.025,.146,.094,.044,'Spine'),
              (1.120,.158,.096,.043,blend('Spine','Chest',.43)),(1.230,.177,.105,.044,'Chest'),
              (1.345,.194,.114,.046,'Chest'),(1.407,.176,.093,.045,'Chest'),
              (1.455,.088,.072,.036,'Chest'),(1.459,.056,.056,.035,'Chest')]
    rs=[m.ring((.004,y,z),rx,ry,16,w) for z,rx,ry,y,w in jacket]
    def coat_color(i,j):
        if i==0: return 'rib'
        if j in (0,15): return 'shirt' if i!=1 else 'lining'
        if i>=7 and j in (1,14,2,13): return 'lining'
        if j in (4,5,11,12): return 'coatShade'
        return 'coatLight' if (i,j) in ((4,2),(5,13),(6,3),(6,12),(7,6),(7,10)) else 'coat'
    m.loft(rs,coat_color)
    for side in (-1,1):
        col = 1 if side==1 else 15
        for a,b in zip(rs[1:],rs[2:]):
            p,q=m.p[a[col]].copy(),m.p[b[col]].copy()
            wa,wb=m.w[a[col]],m.w[b[col]]
            p.y-=.0015;q.y-=.0015
            m.face((m.v(p+Vector((-.006,0,0)),wa),m.v(p+Vector((.006,0,0)),wa),m.v(q+Vector((.007,0,0)),wb),m.v(q+Vector((-.007,0,0)),wb)),'tape')
        ctr=.110*side
        m.strip([(ctr-.032,-.049,1.176),(ctr+.029,-.047,1.168),
                 (ctr+.027,-.054,1.155),(ctr-.033,-.056,1.162)],'Chest','rib')
        m.strip([(ctr-.035,-.054,1.176),(ctr+.031,-.052,1.169),
                 (ctr+.030,-.056,1.165),(ctr-.035,-.057,1.172)],'Chest','coatLight')
    for px,py,pz,size,weight,color in [(-.094,-.046,1.325,.020,'Chest','tape'),(-.094,-.049,1.322,.011,'Chest','lining')]:
        m.strip([(px-size,py,pz),(px,py-.006,pz+size*.7),(px+size,py,pz),(px,py-.006,pz-size*.68)],weight,color)
    # High waist/belt under the jacket bridges the two trouser legs.
    m.loft([m.ring((0,.048,z),a,b,16,'Pelvis') for z,a,b in
            ((.783,.127,.080),(.829,.155,.095),(.891,.163,.095),(.915,.142,.085))],
           lambda i,j:'jeansDark' if i<2 else 'rib')
    for ss in (-1,1):
        suff='_L' if ss==1 else '_R'
        a,f,h=['UpperArm'+suff,'Forearm'+suff,'Hand'+suff]
        centers=[(.140*ss,.050,1.391),(.196*ss,.049,1.365),(.225*ss,.045,1.272),
                 (.251*ss,.046,1.156),(.258*ss,.046,1.113),(.264*ss,.047,1.076),
                 (.272*ss,.040,1.045),(.286*ss,.023,.980),(.304*ss,.008,.910),
                 (.312*ss,.000,.882),(.314*ss,-.004,.867)]
        rad=[(.061,.060),(.075,.070),(.073,.067),(.064,.061),(.060,.054),
             (.059,.051),(.057,.053),(.054,.049),(.048,.045),(.045,.044),(.044,.043)]
        weights=[blend('Chest',a,.48),blend('Chest',a,.87),a,a,blend(a,f,.15),
                 blend(a,f,.5),blend(a,f,.85),f,f,blend(f,h,.18),blend(f,h,.35)]
        m.tube(centers,rad,12,weights,
               lambda i,j:'rib' if i>=9 else ('coatShade' if (j in (2,3,4) and ss==1) or (j in (8,9,10) and ss==-1) else 'coatLight' if i in (0,1) and j in (0,5,6,11) else 'coat'))
        m.tube([(.313*ss,-.006,.880),(.316*ss,-.011,.854),(.321*ss,-.017,.819),
                (.320*ss,-.023,.792),(.314*ss,-.029,.777),(.306*ss,-.032,.775)],
               [(.035,.035),(.036,.031),(.039,.029),(.035,.026),(.025,.023),(.014,.019)],
               10,[blend(f,h,.38),blend(f,h,.78),h,h,h,h],
               lambda i,j:'warm' if j in (2,3,4,5,6) else 'skin')
        m.ell((.286*ss,-.036,.819),(.018,.021,.036),8,5,h, 'warm')
        a,k,f=['Thigh'+suff,'Shin'+suff,'Foot'+suff]
        pants=[(.080,.050,.917,.097,.097,blend('Pelvis',a,.24)),
               (.093,.051,.859,.104,.102,blend('Pelvis',a,.48)),(.108,.047,.769,.100,.097,blend('Pelvis',a,.86)),
               (.114,.031,.700,.090,.089,a),(.123,.003,.590,.081,.077,a),
               (.127,-.006,.545,.076,.073,blend(a,k,.14)),(.128,-.012,.516,.074,.070,blend(a,k,.51)),
               (.134,-.005,.483,.075,.073,blend(a,k,.84)),(.143,.015,.384,.070,.073,k),
               (.151,.037,.270,.067,.067,k),(.158,.055,.180,.066,.059,blend(k,f,.14)),
               (.160,.054,.124,.068,.063,blend(k,f,.40))]
        rr=[m.ring((x*ss,y,z),dx,dy,12,w) for x,y,z,dx,dy,w in reversed(pants)]
        m.loft(rr,lambda i,j:'jeansDark' if j in (4,5,6,7,8) else 'jeansLight' if (i,j) in ((4,1),(4,11),(5,0),(6,0),(8,1),(8,11)) else 'jeans')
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
        m.loft(rr,lambda i,j:'rubberDark' if i==0 else 'rubber' if i<3 else 'rubber' if i==3 and j in (0,1,10,11) else 'shoe')
        for x in range(4):
            y=-.110+.028*x
            z=.090+x*.012
            m.strip([(ss*.160-.030,y,z),(ss*.160+.031,y+.003,z+.001),
                     (ss*.160+.029,y+.009,z+.004),(ss*.160-.032,y+.006,z+.003)],f,'laces')
    neck=[(1.407,.061,.055,.035,'Chest'),(1.457,.054,.051,.029,blend('Chest','Neck',.64)),
          (1.503,.049,.048,.023,'Neck'),(1.545,.057,.055,.017,blend('Neck','Head',.88))]
    m.loft([m.ring((.011,y,z),a,b,14,w) for z,a,b,y,w in neck], 'warm', True)
    for i,p in enumerate(m.p):
        if 1.445<p.z<1.519 and abs(p.x-.011)<.075 and -.058<p.y<.021:
            m.tag[i]=('throat',sm(1.438,1.472,p.z)*(1-sm(1.49,1.523,p.z)))
    return m

def head_geometry(m):
    n=32
    # Mouth is an opening in this mesh, not a second face over a closed head.
    cx=.012
    rows=[
        (1.511,.043,.063,.014),(1.528,.063,.085,.015),(1.545,.084,.094,.016),
        (1.558,.094,.100,.015),(1.568,.099,.103,.015),(1.580,.103,.104,.014),
        (1.594,.106,.106,.014),(1.613,.109,.107,.016),(1.634,.112,.105,.017),
        (1.652,.114,.102,.017),(1.676,.114,.099,.019),(1.706,.109,.096,.022),
        (1.739,.089,.084,.023),(1.763,.067,.061,.024),(1.777,.037,.038,.025)]
    rings=[]
    for ir,(z,rx,ry,y) in enumerate(rows):
        rr=[]
        for j in range(n):
            if ir in (4,5) and j in (3,4,5):
                rr.append(-1)
                continue
            t=2*pi*(j-4)/n
            x=cx+rx*sin(t)
            cheek=math.exp(-((abs(x-cx)-.068)/.024)**2-((z-1.621)/.031)**2) if cos(t)>0 else 0
            eye=math.exp(-((abs(x-cx)-.045)/.030)**2-((z-1.650)/.022)**2) if cos(t)>0 else 0
            yy=y-ry*cos(t)-.007*cheek+.006*eye
            rr.append(m.v((x,yy,z),'Head'))
        rings.append(rr)
    m.loft(rings,lambda r,j:'warm' if j in range(11,28) else 'shadow' if r==0 else
        'skin', True,
        skip=lambda r,j:r in (3,4,5) and 2<=j<6)
    outline=[rings[3][j] for j in range(2,7)]+[rings[r][6] for r in (4,5,6)]+[rings[6][j] for j in (5,4,3,2)]+[rings[r][2] for r in (5,4)]
    for i in outline:
        m.tag[i]=('cheek',)
    count=len(outline)
    lip=[]
    for band in range(4):
        rr=[]
        for i,b in enumerate(outline):
            x,y,z=m.p[b]
            s=(x-cx)/.0395
            v=1 if z>1.579 else -1
            if i in (6,12): v=0
            wave=max(0.,1-min(1,abs(s))**2)**.64
            width=[.034,.030,.028,.022][band]
            delta=[.008,.003,.001,.004][band]
            ly=[-.093,-.098,-.095,-.070][band]+.011*abs(s)
            lz=1.575+v*delta*wave+(.001 if v>0 and abs(s)<.6 else 0.)
            rr.append(m.v((cx+s*width,ly,lz),'Head',('lip',band,s,v,wave)))
        lip.append(rr)
    for b,(a,bb) in enumerate(zip([outline]+lip,lip)):
        for j in range(count):
            k=(j+1)%count
            m.face((a[j],a[k],bb[k],bb[j]),['skin','lip2','lip','inside'][b], True)
    back=m.v((cx,-.051,1.573),'Head',('oral',.7))
    for j in range(count): m.face((lip[-1][j],lip[-1][(j+1)%count],back),'inside')
    for side in (-1,1):
        for i in range(4):
            x=cx+side*(.004+.0052*i)
            y=-.074+.002*i
            m.ell((x,y,1.575),(.0028,.0038,.0035),6,4,'Head','teeth',tag=('tooth',False))
            m.ell((x,y+.004,1.569),(.0025,.0031,.0026),6,4,'Head','teeth',tag=('tooth',True))
    m.ell((cx,-.068,1.566),(.016,.017,.0048),10,5,'Head','tongue',tag=('oral',1.))
    # Nose bridge, cheeks, ears and almond eyes, all rigid to head.
    nose=[
        m.v((cx-.009,-.092,1.649),'Head'),m.v((cx+.009,-.092,1.649),'Head'),
        m.v((cx-.013,-.092,1.619),'Head'),m.v((cx+.013,-.092,1.619),'Head'),
        m.v((cx,-.120,1.615),'Head'),m.v((cx-.014,-.094,1.605),'Head'),
        m.v((cx+.014,-.094,1.605),'Head'),m.v((cx,-.106,1.605),'Head')]
    for seq,col in [((0,2,4),'skin'),((0,4,1),'light'),((1,4,3),'skin'),((2,5,7,4),'warm'),((3,4,7,6),'warm'),((5,6,7),'shadow')]:
        m.face(tuple(nose[i] for i in seq),col)
    for side in (-1,1):
        ex=cx+side*.048
        m.ell((cx+side*.105,.017,1.632),(.018,.025,.037),10,6,'Head','skin')
        m.ell((cx+side*.117,.007,1.632),(.006,.014,.024),8,5,'Head','shadow')
        xz=[(-.024,.001),(-.016,.008),(-.002,.013),(.014,.010),(.023,.002),
            (.013,-.005),(.002,-.008),(-.013,-.006)]
        eye=[]; outer=[]
        for dx,dz in xz:
            dz *= .83
            y=-.086+side*dx*.24
            eye.append(m.v((ex+dx,y,1.645+dz),'Head',('eye',dz)))
            outer.append(m.v((ex+1.15*dx,y+.006,1.645+1.40*dz),'Head',('rim',dz)))
        g=m.v((ex-side*.002,-.090,1.647),'Head',('eye',.002))
        for j in range(8):
            k=(j+1)%8
            m.face((eye[k],eye[j],g),'eye' if j<4 else 'eyeShadow')
            m.face((outer[k],outer[j],eye[j],eye[k]),'hairshade' if j<4 else 'warm')
        m.ell((ex-side*.002,-.0893,1.648),(.008,.0037,.0084),12,5,'Head','iris',tag=('pupil',))
        m.ell((ex-side*.002,-.0928,1.648),(.0038,.0011,.0055),10,4,'Head','black',tag=('pupil',))
        m.ell((ex-.003,-.0940,1.652),(.0012,.0006,.0012),8,4,'Head','eye',tag=('pupil',))
        brow=[(-.026,.000),(-.014,.011),(.005,.010),(.024,.005),(.026,.000),
              (.007,.003),(-.011,.004),(-.024,-.004)]
        bits=[m.v((ex+dx,-.083+side*dx*.26,1.664+dz),'Head',('brow',side,dx)) for dx,dz in brow]
        m.face(bits[::-1],'hair')
        for dx,dz in ((.060,1.610),(.067,1.615),(.071,1.606)):
            x=cx+side*dx
            y=-.071+(dx-.061)*.63
            m.strip([(x-.0013,y,dz),(x+.0020,y,dz+.0003),(x+.001,y,dz+.0016)],'Head','warm')
    # Three swept bands, using one closed hair cap with uneven fringe silhouette.
    hair=[]
    for k in range(5):
        row=[]
        for j in range(24):
            t=2*pi*j/24
            front=max(0.,cos(t))
            edge=1.595+.101*front**.76 + .008*sin(3*t+.4) + .008*sin(7*t)
            if j in (22,23,0,1): edge-= [.008,.015,.018,.009][j-22 if j>=22 else j+2]
            zz=[edge, max(edge+.020,1.710),1.751,1.779,1.791][k]+.004*sin(3*t-k*.55)
            rxs=[.115,.121,.108,.073,.035]; rys=[.105,.111,.098,.070,.033]
            row.append(m.v((cx+.004*k/4+rxs[k]*sin(t+k*.09),.024-rys[k]*cos(t+k*.09),zz),'Head'))
        hair.append(row)
    m.loft(hair,lambda k,j:'hairshade' if 4<j<19 and k<2 else 'hairlight' if (j-2*k)%9 in (0,1) and 1<=k<=3 else 'hair')
    for side in (-1,1):
        m.ell((cx+side*.099,.018,1.663),(.014,.044,.037),10,6,'Head','hairshade')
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
                    p.x=(p.x-.012)*1.12+.012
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
                factor=1-abs(p.x-.012)/.053
                p.z+=max(0,factor)*(.009 if p.z>1.58 else -.019 if p.z<1.567 else -.004)
            elif kind in ('eye','rim','pupil'):
                if name=='Blink' or name=='Hurt':
                    q=1.643 if kind!='rim' else 1.645
                    p.z=q+(p.z-q)*(.12 if name=='Blink' else .43)
                    if kind=='pupil': p.y+=.003 if name=='Blink' else .0012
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
