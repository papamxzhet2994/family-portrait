"""FAMILY PORTRAIT / Broken Jaw. Original model, no stock geometry or photography.
Build with Blender 4.3.2: blender -b -P carve_denture.py.
Two asymmetric fracture faces, seven individually sculpted crowns, one missing tooth,
an original broken toy-denture hinge and a scuffed wire repair.
"""
import math
from pathlib import Path
import bpy
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter
from mathutils import Vector
OUT=Path(__file__).resolve().parents[3]/'Assets/_Game/Resources/RewardModels/broken_jaw'
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
rng=np.random.default_rng(9987); pi=math.pi; T=pi*2; A0=-1.87; A1=1.77
def point(a):
    # Flatter front and tapering rear; one bent side is deliberately higher.
    return Vector((.239*math.sin(a)+.008*math.sin(2*a),
                   .026-.184*math.cos(a)+.012*math.sin(a),
                   -.027+.027*abs(a)**1.68+.010*math.sin(1.7*a)))
def frame(a):
    t=(point(a+.0001)-point(a-.0001)).normalized()
    n=Vector((t.y,-t.x,0)).normalized(); b=n.cross(t).normalized()
    if b.z<0:b=-b
    return t,n,b
# One atlas: burgundy-acrylic surface, individually stained porcelain, aged hardware.
# All colors are stored in sRGB with no baked scene illumination.
W=1024
u,v=np.meshgrid((np.arange(W)+.5)/W,(np.arange(W)+.5)/W)
def f(s):
    a=gaussian_filter(rng.normal(0,1,(W,W)),s,mode='wrap'); return a/(a.std()+1.e-6)
coarse=f(14); fine=f(3); dust=f(.66)
mottle=coarse*.7+fine*.3
# Gum color shows smoothed dark wear and pale rubbed-through molded acrylic on ridges.
angle=(v-.03)/.392*T
marble=np.sin(27*u+6*np.sin(angle*2+u*5)+.55*coarse)
fold=.5+.5*np.cos(angle+.12*np.sin(29*u))
gum=np.array([112,63,59])+mottle[:,:,None]*[9,7,6]+marble[:,:,None]*[10,7,6]+dust[:,:,None]*[2,1.8,1.6]
gum+=fold[:,:,None]*[13,10,8]
socket=np.exp(-(((u-(.195-A0)/(A1-A0))/.028)**2+((angle-pi/2)/.39)**2))
gum-=socket[:,:,None]*[56,38,32]
# Old hairline fractures run down across the molded edge. Fine enough to remain natural close up.
for a,b,c in [(0.235,.06,.021),(.417,.085,-.037),(.728,-.035,.035),(.804,.019,-.017),(.933,.024,.021)]:
    path=a+b*(v-.25)+c*np.sin(26*v)+.0025*np.sin(291*v)
    z=np.exp(-((u-path)/.0019)**2)*np.exp(-((v-.207)/.16)**8)
    gum-=z[:,:,None]*[36,27,23]
# Face material at actual split, warm dusty tan-pink broken acrylic.
fract=np.array([159,95,80])+coarse[:,:,None]*[8,6,6]+fine[:,:,None]*[8,7,6]+dust[:,:,None]*[3,3,2]
# Porcelain columns separated spatially so each tooth gets unique weathering.
local=u*8-(u*8).astype(int); h=np.clip((v-.51)/.46,0,1)
stain=np.exp(-((h-.15)/.155)**2)*(.61+.16*np.sin(local*34+u*120)+.15*coarse)
streak=(.5+.5*np.sin(123*local+2*np.sin(37*h)+.7*coarse))**10
calc=np.array([215,202,166])+mottle[:,:,None]*[8,8,6]+dust[:,:,None]*[2,2,2]
aging=np.take(np.array([1.0,1.35,.67,1.18,1.,1.4,.75,1.12]),np.clip((u*8).astype(int),0,7))
calc-=stain[:,:,None]*[62,68,57]+streak[:,:,None]*[11,14,12]
calc-=aging[:,:,None]*[11,9,10]+np.exp(-((h-.94)/.09)**2)[:,:,None]*(fine*.5+mottle*.5)[:,:,None]*[5,7,5]
# Slender, discontinuous enamel crazing; does not look like painted black lines.
hair=.42+.025*np.sin(23*h+3*u)+.009*np.sin(115*h)
craze=np.exp(-((local-hair)/.014)**2)*np.exp(-((h-.59)/.32)**8)
calc-=craze[:,:,None]*[33,30,22]*(.50+.5*np.sin(55*u))[:,:,None]
metal=np.array([91,85,72])+mottle[:,:,None]*[16,13,9]+dust[:,:,None]*[3,3,2]
pitting=np.clip((fine-.6)*.8,0,1); metal+=pitting[:,:,None]*[32,-3,-9]
atlas=np.where((v<.435)[:,:,None],gum,np.where((v<.468)[:,:,None],fract,np.where((v<.495)[:,:,None],metal,calc)))
png=OUT/'DentureAlbedo.png'; Image.fromarray(np.uint8(np.clip(atlas[::-1],0,255))).save(png,optimize=True)
mats=[]
for name,rough,metallic in [('FP_Jaw_Acrylic',.69,0),('FP_Jaw_Porcelain',.49,0),('FP_Jaw_Steel',.63,.65)]:
    mat=bpy.data.materials.new(name); mat.use_nodes=True; sh=mat.node_tree.nodes.get('Principled BSDF')
    sh.inputs['Roughness'].default_value=rough; sh.inputs['Metallic'].default_value=metallic
    tx=mat.node_tree.nodes.new('ShaderNodeTexImage'); tx.image=bpy.data.images.load(str(png),check_existing=True)
    mat.node_tree.links.new(tx.outputs['Color'],sh.inputs['Base Color'])
    mats.append(mat)
vs=[]; fs=[]; uv=[]; mids=[]; smooth=[]
def V(p):vs.append(tuple(float(x) for x in p));return len(vs)-1
def face(ids,coords,mat=0,sm=True):
    fs.append(ids);uv.append(coords);mids.append(mat);smooth.append(sm)
def band(ring0,ring1,u0,u1,s0,s1,mat=0):
    # This generalized tube helper uses a consistent outward winding.
    n=len(ring0)
    for k in range(n):
        nk=(k+1)%n;ids=[ring0[k],ring0[nk],ring1[nk],ring1[k]]
        face(ids,[(u0,s0+(s1-s0)*k/n),(u0,s0+(s1-s0)*(k+1)/n),
                  (u1,s0+(s1-s0)*(k+1)/n),(u1,s0+(s1-s0)*k/n)],mat)
tooth_angles=[-1.67,-1.23,-.81,-.37,.055,.40,.92,1.42]
def gum(lo,hi,nseg,side):
    N=18; segments=[]
    for i in range(nseg+1):
        a=lo+(hi-lo)*i/nseg; ctr=point(a); t,n,b=frame(a)
        z=.033+.005*math.sin(6*a-.6)+.003*math.sin(15*a)
        w=.047+.006*math.cos(3*a+.7)+.004*math.sin(9*a)
        # Molded alveolar ridges under the seated teeth; shallow missing-tooth depression.
        ridge=sum(.0065*math.exp(-((a-ta)/.112)**2) for j,ta in enumerate(tooth_angles) if j!=4)
        width=(1-.38*math.exp(-((a-(lo if side==0 else hi))/.070)**2))
        ring=[]
        for k in range(N):
            p=k*T/N; cp,sp=math.cos(p), math.sin(p)
            top=max(0.,sp)
            # Uneven cross section: broad raised collar, narrower underside.
            x=cp*w*width*(1+.10*sp+.05*math.sin(3*p+5*a))
            dz=z*(math.copysign(abs(sp)**.86,sp))+ridge*top-.022*math.exp(-((a-.195)/.099)**2)*math.exp(-((p-pi/2)/.49)**2)
            pos=ctr+n*x+b*dz
            pos+=n*(.0011*math.sin(37*a+9*k)+.0016*math.cos(17*a+2*p))
            pos+=b*(.0012*math.cos(39*a+3*p))
            # Broken surface stops at uneven torn teeth along the fracture.
            if (i==nseg and side==0) or (i==0 and side==1):
                pos+=t*(.0075*math.sin(3*p+.35)+.0032*math.sin(7*p+.7*side))
                pos+=n*.003*math.sin(9*p)
            ring.append(V(pos))
        U=(a-A0)/(A1-A0)
        if segments:
            band(segments[-1][1],ring,segments[-1][0],U,.031,.414)
        segments.append((U,ring))
    # Close both rear ends and fracture surfaces. Radial internal ring gives genuine bevel and rough broken rim.
    for e in [0,-1]:
        a=lo if e==0 else hi;ctr=point(a); t,n,b=frame(a)
        R=segments[e][1]
        cut=(e==-1 and side==0) or (e==0 and side==1)
        if cut:
            C=ctr + t*(.008 if side==0 else -.006)-b*.003
            inner=[]
            for k,idx in enumerate(R):
                p=Vector(vs[idx]);inner.append(V(C+(p-C)*.49+t*(.004*math.sin(k*2+side))))
            for k,ii in enumerate(R):
                nk=(k+1)%N
                inds=[ii,inner[k],inner[nk],R[nk]] if e==0 else [ii,R[nk],inner[nk],inner[k]]
                coords=[(.10+.8*math.cos(k*T/N)**2,.440+.022*((k%5)/5)),
                       (.29,.455),(.53,.452),(.91-.8*math.sin(nk*T/N)**2,.448)]
                face(inds,coords,0,False)
            cc=V(C)
            for k in range(N):
                nk=(k+1)%N;inds=[inner[k],cc,inner[nk]] if e==0 else [inner[k],inner[nk],cc]
                face(inds,[(.24,.442),(.52,.463),(.75,.445)],0,False)
        else:
            c=V(ctr);U=segments[e][0]
            for k,i in enumerate(R):
                nk=(k+1)%N;inds=[i,c,R[nk]] if e==0 else [i,R[nk],c]
                face(inds,[(U,.032+.38*k/N),(U,.222),(U,.032+.38*nk/N)])
# An offset crack with two sculpted fracture faces, not a row of disconnected gum cubes.
gum(A0,-.071,34,0)
gum(.080,A1,32,1)
def tooth(j,a):
    Tn,N,B=frame(a); base=point(a)+B*.020
    posterior=abs(a)>1.05; canine=.69<abs(a)<1.02
    width=[.042,.035,.035,.034,0,.032,.039,.045][j]
    depth=[.047,.042,.031,.023,0,.022,.035,.045][j]
    height=[.069,.079,.084,.085,0,.071,.091,.068][j]
    m=20; rings=[];shift=rng.uniform(-.10,.10)
    # Leaning malformed crowns: individual heavy molars, pointy canine lips, broad spatulate incisors.
    leanT= [-.002,.002,-.006,-.008,0,.005,-.001,.008][j]
    leanN= [-.005,.003,.006,.003,0,-.003,.009,-.002][j]
    for k,(h,sx,sy) in enumerate([(0,.73,.68),(.18,.92,.88),(.42,1.04,1.01),(.69,1.0,1.0),(.86,.91,.86),(.97,.70,.67)]):
        row=[]
        for i in range(m):
            p=i*T/m; ca,sa=math.cos(p),math.sin(p); ex=3.0 if posterior else 3.35
            x=math.copysign(abs(ca)**(2/ex),ca)*width*sx*(1+.07*math.sin(3*p+j))
            y=math.copysign(abs(sa)**(2/ex),sa)*depth*sy*(1+.08*math.cos(5*p+j))
            z=h*height; z+=.0023*math.sin(4*p+j)*h
            if posterior: z+=.010*math.cos(4*p+j*.3)*h**2
            elif canine: z+=.015*h**3*(.5+.5*math.cos(p+.45))
            # Chipped incisor corner in front right, physically lower crown lip.
            if j==5:z-=.024*max(0.,math.cos(p+.5))**8*h**1.5
            if j==2:z-=.012*max(0.,math.cos(p-2.4))**12*h**2
            P=base+Tn*(x+leanT*h)+N*(y+leanN*h)+B*z
            row.append(V(P))
        if rings:
            def coords(i,h):return ((j+.045+.91*i/m)/8,.514+.430*h)
            last,h0=rings[-1]
            for i in range(m):
                n=(i+1)%m
                face([last[i],last[n],row[n],row[i]],[coords(i,h0),coords(i+1,h0),coords(i+1,h),coords(i,h)],1)
        rings.append((row,h))
    R=rings[-1][0]; C=base+Tn*leanT+N*leanN+B*(height*(.98 if posterior else 1.01)-(.014 if j==5 else 0))
    # Four occlusal cusps separated by a carved cross fissure, rather than a flat cap.
    inner=[]
    for k,i in enumerate(R):
        p=k*T/m;a0=Vector(vs[i]);p2=C+(a0-C)*.62
        if posterior:p2+=B*(.009*math.cos(4*p+j*.3)-.004)
        elif canine:p2+=B*(.010*max(0.,math.cos(p))-.004)
        inner.append(V(p2))
    def capuv(i,h):return ((j+.045+.91*i/m)/8,.514+.430*h)
    for k,i in enumerate(R):
        n=(k+1)%m
        face([i,R[n],inner[n],inner[k]],[capuv(k,.97),capuv(k+1,.97),capuv(k+1,.995),capuv(k,.995)],1)
    c=V(C-B*(.013 if posterior else .001))
    for k,i in enumerate(inner):
        n=(k+1)%m;face([i,inner[n],c],[capuv(k,.995),capuv(k+1,.995),capuv(k,.999)],1)
    bottom=rings[0][0];d=V(base)
    for k,i in enumerate(bottom):
        n=(k+1)%m;face([i,d,bottom[n]],[capuv(k,.01),capuv(k,.02),capuv(k+1,.01)],1)
for j,a in enumerate(tooth_angles):
    if j!=4:tooth(j,a)
# One snapped wire spring and hinge pins remain part of the original pickup story.
# Curved wire with a beveled section is closed, no scattered hardware props.
def wire(path,r=.008,mat=2):
    K=10; seq=[]
    for i,p in enumerate(path):
        t=(path[min(len(path)-1,i+1)]-path[max(0,i-1)]).normalized()
        n=t.cross(Vector((0,0,1))).normalized()
        if n.length<.05:n=t.cross(Vector((0,1,0))).normalized()
        b=t.cross(n).normalized()
        ids=[V(p+(n*math.cos(k*T/K)+b*math.sin(k*T/K))*r) for k in range(K)]
        if seq:band(seq[-1],ids,.1+.8*(i-1)/len(path),.1+.8*i/len(path),.470,.492,mat)
        seq.append(ids)
    for e in (0,-1):
        c=V(path[e]);row=seq[e]
        for k,j in enumerate(row):
            nk=(k+1)%K
            face([j,c,row[nk]] if e==0 else [j,row[nk],c],[(.2,.475),(.5,.485),(.8,.489)],mat)
for side,ang in [(-1,-1.67),(1,1.53)]:
    p=point(ang);t,n,b=frame(ang)
    # Tighter loop in back; one exposed broken end.
    C=p+n*.026+b*.011
    path=[C+n*(.024*math.cos(a/18*T))+b*(.023*math.sin(a/18*T))+t*(.004+a*.0012*side) for a in range(19)]
    if side==1:path=path[:13]+[path[12]+n*.012+t*.016, path[12]+n*.024+t*.036]
    wire(path,.0055)
# A single narrow U-shaped repair staple lies against the cracked cheek.
t,n,b=frame(-.31);P=point(-.31)+n*.049-b*.010
wire([P-t*.032+n*(-.006),P-t*.028+n*.009,P-t*.018+n*.013,P+t*.016+n*.013,P+t*.029+n*.006,P+t*.032-n*.013],.005)
# Broken jaw is still held by a thin twisted wire passing behind the front fracture.
P0=point(-.125);P1=point(.137)
wire([P0+Vector((0,.026,-.003)),P0+Vector((.008,.049,-.015)),
      Vector((-.019,-.098,-.047)),Vector((.012,-.087,-.044)),
      P1+Vector((-.006,.036,-.007)),P1+Vector((.007,.014,.006))],.006)
mesh=bpy.data.meshes.new('DentureMesh');mesh.from_pydata(vs,[],fs);mesh.update()
obj=bpy.data.objects.new('Broken jaw',mesh);bpy.context.collection.objects.link(obj)
for mat in mats:mesh.materials.append(mat)
uvl=mesh.uv_layers.new(name='Surface')
for p,us,mi,sm in zip(mesh.polygons,uv,mids,smooth):
    p.material_index=mi;p.use_smooth=sm
    for i,u0 in zip(p.loop_indices,us):uvl.data[i].uv=u0
# Correct winding and split disconnected crowns for reliable culling across the atlas.
import bmesh
bm=bmesh.new();bm.from_mesh(mesh)
bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free()
bpy.context.view_layer.objects.active=obj;obj.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,object_types={'MESH'},
    axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',
    use_mesh_modifiers=True,bake_anim=False,path_mode='STRIP',add_leaf_bones=False,embed_textures=False)
print('BROKEN JAW',len(vs),'vertices;',sum(len(f)-2 for f in fs),'tris; bounds',np.min(vs,axis=0),np.max(vs,axis=0),flush=True)
