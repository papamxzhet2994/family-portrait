"""FAMILY PORTRAIT / Tinnitus. Original miniature radio mono earpiece.
Blender 4.3.2 headless: blender -b -P make_earpiece.py.
Closed molded Bakelite body, true milled grille slots, woven inner strainer,
one continuous deformed helical cord, worn strain relief and bent contact.
One packed URP PBR material; no stock assets, text labels or baked lighting.
"""
import math
from pathlib import Path
import bpy
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter
from mathutils import Vector,Matrix
OUT=Path(__file__).resolve().parents[3]/'Assets/_Game/Resources/RewardModels/tinnitus';OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
rng=np.random.default_rng(31233);pi=math.pi;T=2*pi
# Material atlas, deliberately generous islands with gutters.
S=512
u,v=np.meshgrid((np.arange(S)+.5)/S,(np.arange(S)+.5)/S)
def noise(s):
    f=gaussian_filter(rng.normal(0,1,(S,S)),s,mode='wrap');return f/(f.std()+1.e-6)
coarse=noise(12);grain=noise(3);fine=noise(.65)
mottle=.65*coarse+.35*grain
X=(u-.5)/1.77;Y=(v-.73)/1.5
edge=np.clip((np.hypot(X/.143,Y/.131)-.74)*2.1,0,1)
scuff=np.clip((grain-.85)*.8,0,1)
shell=np.array([57,72,76])+mottle[:,:,None]*[10,12,11]+fine[:,:,None]*[2,2,2]
shell+=edge[:,:,None]*[20,18,14]+(edge*scuff)[:,:,None]*[32,28,21]
# Thin rubbed-through Bakelite edges and localized scratches. No generic "dirt everywhere."
for t in range(13):
    p=t*T/13+.14*math.sin(3*t);cx=.122*math.cos(p);cy=.112*math.sin(p)
    dx=X-cx;dy=Y-cy
    d=dx*math.sin(p)-dy*math.cos(p);l=dx*math.cos(p)+dy*math.sin(p)
    scrape=np.exp(-((d/.0016)**2+(l/.018)**6))*(.4+.6*rng.random())
    shell+=scrape[:,:,None]*[30,25,18]
rubber=np.array([42,45,43])+mottle[:,:,None]*[8,9,7]+fine[:,:,None]*[2,2,2]
metal=np.array([118,128,119])+mottle[:,:,None]*[14,15,12]+fine[:,:,None]*[3,3,3]
oxide=np.clip((coarse*.7+grain*.3-.25)*.66,0,1)
metal+=oxide[:,:,None]*[13,-10,-15]
brushed=np.cos(1100*u+12*np.sin(v*39)+4*grain)**19;metal+=brushed[:,:,None]*[6,6,6]
rim=np.array([105,94,67])+mottle[:,:,None]*[14,11,7]+fine[:,:,None]*[3,3,2]
rim+=np.clip(grain-.67,0,1)[:,:,None]*[20,7,-4]
mesh=np.array([39,44,40])+mottle[:,:,None]*[8,8,7]+fine[:,:,None]*[2,2,1.5]
cable=np.array([63,78,71])+mottle[:,:,None]*[10,11,9]+fine[:,:,None]*[2,2,2]
copper=np.array([125,83,48])+mottle[:,:,None]*[19,12,8]
C=np.zeros((S,S,3))
bands=[(0,.067,rubber,0,.24),(.067,.135,metal,.65,.41),(.135,.203,rim,.57,.36),
       (.203,.270,mesh,.07,.19),(.270,.337,cable,0,.29),(.337,.404,copper,.75,.38)]
P=np.zeros((S,S,4),float);P[:,:,3]=.43
for lo,hi,c,metallic,sm in bands:
    sel=(v>=lo)&(v<hi);C=np.where(sel[:,:,None],c,C)
    P[sel,0]=metallic;P[sel,3]=sm
C=np.where((v>=.404)[:,:,None],shell,C)
P[:,:,3]=np.clip(P[:,:,3]+noise(5)*.020,.11,.58)
albedo=OUT/'EarpieceAlbedo.png'; Image.fromarray(np.uint8(np.clip(C[::-1],0,255))).save(albedo,optimize=True)
mask=OUT/'EarpieceMetalSmooth.png';Image.fromarray(np.uint8(np.round(P[::-1]*255)),'RGBA').save(mask,optimize=True)
mat=bpy.data.materials.new('FP_Tinnitus');mat.use_nodes=True;nt=mat.node_tree;sh=nt.nodes.get('Principled BSDF')
tx=nt.nodes.new('ShaderNodeTexImage');tx.image=bpy.data.images.load(str(albedo));nt.links.new(tx.outputs['Color'],sh.inputs['Base Color'])
mt=nt.nodes.new('ShaderNodeTexImage');mt.image=bpy.data.images.load(str(mask));mt.image.colorspace_settings.name='Non-Color';mt.image.alpha_mode='CHANNEL_PACKED'
sep=nt.nodes.new('ShaderNodeSeparateColor');nt.links.new(mt.outputs['Color'],sep.inputs['Color']);nt.links.new(sep.outputs['Red'],sh.inputs['Metallic'])
inv=nt.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;nt.links.new(mt.outputs['Alpha'],inv.inputs[1]);nt.links.new(inv.outputs[0],sh.inputs['Roughness'])
# Author in face plane XY; Z projects out from user's ear.
CX=-.131;CY=.058
vs=[]; fs=[]; us=[]; sm=[]
def V(p):vs.append(tuple(float(j) for j in p));return len(vs)-1
uvbands={1:(.006,.061),2:(.075,.127),3:(.143,.195),4:(.211,.262),5:(.278,.329),6:(.345,.396)}
def uv(i,m):
    x,y,z=vs[i]
    if m==0:return(.5+1.77*(x-CX),.73+1.5*(y-CY))
    l,h=uvbands[m]
    return(.5+.75*(x+z)+.2*y,(l+h)*.5+(h-l)*.32*math.sin(y*24+z*13))
def face(ids,m=0,coords=None,smooth=True):
    fs.append(ids);us.append(coords if coords else [uv(j,m) for j in ids]);sm.append(smooth)
def ring(a,b,z,n=48,center=(CX,CY)):
    return [V((center[0]+a*math.cos(i*T/n),center[1]+b*math.sin(i*T/n),z)) for i in range(n)]
def connect(A,B,m=0,smooth=True):
    for i in range(len(A)):
        k=(i+1)%len(A);face([A[i],A[k],B[k],B[i]],m,None,smooth)
def cap(R,P,m=0):
    c=V(P)
    for i,j in enumerate(R):face([j,R[(i+1)%len(R)],c],m,None,False)
def oval(profiles,m=0,n=48,closed=True,center=(CX,CY)):
    seq=[ring(a,b,z,n,center) for a,b,z in profiles]
    for i in range(len(seq)-1):
        a,b,z=profiles[i];a2,b2,z2=profiles[i+1];connect(seq[i],seq[i+1],m,abs(z2-z)>.0007 or abs(a2-a)<.0008)
    if closed:connect(seq[-1],seq[0],m,abs(profiles[-1][2]-profiles[0][2])>.0007)
    else:cap(seq[0],(*center,profiles[0][2]),m);cap(seq[-1],(*center,profiles[-1][2]),m)
# Thin relief body and buried grille base; projected width .287 m.
oval([(.085,.074,-.068),(.111,.096,-.064),(.132,.115,-.047),(.141,.124,-.020),
      (.145,.130,.008),(.143,.128,.018),(.141,.126,.024),(.143,.128,.029),
      (.139,.124,.049),(.131,.116,.066),(.122,.106,.075),(.112,.097,.077),
      (.108,.093,.069),(.103,.090,.037),(.095,.083,.031)],0,44,False)
# A real recessed hard-rubber sound isolation gasket. Different material from the bakelite.
oval([(.126,.112,.057),(.129,.114,.064),(.127,.112,.071),(.118,.103,.076),
      (.108,.094,.076),(.105,.091,.069),(.109,.095,.058)],1,44)
# Thin oxidized retainer lip and dark diaphragm below perforated speaker shield.
oval([(.109,.094,.066),(.108,.093,.076),(.103,.089,.079),(.099,.086,.075),(.098,.085,.066)],3,44)
oval([(.097,.084,.040),(.097,.084,.045)],4,48,False)
# Tubes along arbitrary 3D curves (the cable is one continuous watertight sweep).
def tube(path,r,m=5,N=9):
    rings=[];lastn=None
    for i,(p,rad) in enumerate(zip(path,r if hasattr(r,'__len__') else [r]*len(path))):
        d=(path[min(len(path)-1,i+1)]-path[max(0,i-1)]).normalized()
        # Parallel transport prevents sudden twisting or tube collapse around the helix.
        basis=Vector((0,0,1)) if lastn is None else lastn
        n=(basis-d*basis.dot(d)).normalized()
        if n.length<.05:n=d.cross(Vector((0,1,0))).normalized()
        b=d.cross(n).normalized();lastn=n
        row=[V(p+rad*(n*math.cos(j*T/N)+b*math.sin(j*T/N))) for j in range(N)]
        if rings:connect(rings[-1],row,m)
        rings.append(row)
    cap(rings[0],path[0],m);cap(rings[-1],path[-1],m)
# Real fine wires behind the slots, with the recessed diaphragm visible between them.
for grid,axis in [(19,0),(17,1)]:
    for k in range(grid):
        f=(2*k/(grid-1)-1)*.92
        if axis==0:
            x=.093*f;ext=.079*math.sqrt(1-f*f)
            path=[Vector((CX+x,CY-ext,.052)),Vector((CX+x,CY,.054)),Vector((CX+x,CY+ext,.052))]
        else:
            y=.079*f;ext=.093*math.sqrt(1-f*f)
            path=[Vector((CX-ext,CY+y,.055)),Vector((CX,CY+y,.056)),Vector((CX+ext,CY+y,.055))]
        tube(path,.00095,2,5)
# Lathe a solid convex oval shield, then mill out five rounded horizontal holes
# with the exact Blender Boolean solver. This yields genuine slot faces and shadows.
gv=[];gf=[]
def gring(a,b,z,n=44):
    inds=[]
    for i in range(n):
        p=i*T/n;inds.append(len(gv));gv.append((CX+a*math.cos(p),CY+b*math.sin(p),z))
    return inds
def gbridge(A,B):
    for i in range(len(A)):
        j=(i+1)%len(A);gf.append([A[i],A[j],B[j],B[i]])
prof=[(.10,.087,.063),(.10,.087,.067),(.095,.082,.070),(.070,.061,.0715),(.035,.031,.0725)]
R=[gring(*p) for p in prof]
for i in range(len(R)-1):gbridge(R[i],R[i+1])
gf.append(R[0][::-1]);gf.append(R[-1])
me=bpy.data.meshes.new('Perforated pressed shield');me.from_pydata(gv,[],gf);me.update()
ob=bpy.data.objects.new('Grille cutter target',me);bpy.context.collection.objects.link(ob)
def capsule(cx,cy,total,width,z0,z1):
    r=width/2; half=total/2-r; verts=[];faces=[]
    for z in [z0,z1]:
        for ox,st in [(half,-pi/2),(-half,pi/2)]:
            for i in range(13):
                a=st+i*pi/12;verts.append((cx+ox+r*math.cos(a),cy+r*math.sin(a),z))
    m=len(verts)//2
    faces=[list(range(m))[::-1],list(range(m,2*m))]
    for i in range(m):
        j=(i+1)%m;faces.append([i,j,j+m,i+m])
    me=bpy.data.meshes.new('Slot tool');me.from_pydata(verts,[],faces);me.update()
    cutter=bpy.data.objects.new('slot',me);bpy.context.collection.objects.link(cutter)
    return cutter
for i,y in enumerate([-.055,-.0285,-.001,.0275,.054]):
    length=[.116,.153,.163,.152,.113][i];w=[.011,.0105,.012,.0108,.0102][i]
    c=capsule(CX,CY+y,length,w,.049,.092)
    bpy.context.view_layer.objects.active=ob
    modifier=ob.modifiers.new('Actual grille aperture','BOOLEAN');modifier.operation='DIFFERENCE';modifier.solver='EXACT';modifier.object=c
    bpy.ops.object.modifier_apply(modifier=modifier.name)
    bpy.data.objects.remove(c,do_unlink=True)
# Triangulate once to make the UV/culling deterministic; copy into shared authored mesh.
tr=ob.modifiers.new('Triangulation','TRIANGULATE');bpy.context.view_layer.objects.active=ob;bpy.ops.object.modifier_apply(modifier=tr.name)
offset=len(vs);vs.extend(tuple(p.co[:]) for p in ob.data.vertices)
for p in ob.data.polygons:face([offset+i for i in p.vertices],2,None,abs(p.normal.z)<.95)
bpy.data.objects.remove(ob,do_unlink=True)
# Original coiled lead; the helical winding bends around the earpiece, not a row
# of blocks or many unrelated rings. Compressed/damaged bends stay continuous.
# Shell's cable shoulder is a molded teardrop with ribbed strain relief.
exit=Vector((-.045,-.031,-.018))
def arc(s):
    a=math.radians(-156+220*s)
    return Vector((.109+.128*math.cos(a)+.008*math.sin(2*a),
                   -.066+.133*math.sin(a),-.035+.052*math.sin(T*s-.28)+.009*math.sin(4*a)))
def tangent(s):return (arc(s+.00008)-arc(s-.00008)).normalized()
def bez(p0,p1,p2,p3,t):return p0*(1-t)**3+p1*3*t*(1-t)**2+p2*3*t*t*(1-t)+p3*t**3
p0=exit; C0=arc(0);C1=arc(1);t0=tangent(0);t1=tangent(1)
shoulder=[exit+Vector((-.022,.022,-.005)),exit+Vector((-.003,.004,0)),exit+Vector((.008,-.007,0)),exit+Vector((.015,-.017,-.004))]
tube(shoulder,[.024,.021,.014,.010],1,16)
for j in range(5):
    u0=(j+.45)/5;P=shoulder[1].lerp(shoulder[-1],u0)
    d=(shoulder[-1]-shoulder[1]).normalized()
    tube([P-d*.0026,P+d*.0026],.015*(1-.30*u0),1,12)
path=[bez(shoulder[-1],shoulder[-1]+Vector((.014,-.027,-.004)),C0-t0*.028,C0,t) for t in np.linspace(0,1,17)[:-1]]
for k in range(224):
    t=k/223;P=arc(t);d=tangent(t);n=Vector((d.y,-d.x,0)).normalized();b=d.cross(n).normalized()
    envelope=min(1.,t/.067,(1-t)/.070)
    amp=envelope*(.022+.0038*math.sin(t*18)+.002*math.cos(t*36))
    phase=T*(16*t+.24*math.sin(2*pi*t)+.21*math.sin(4*pi*t))
    path.append(P+amp*(n*math.cos(phase)+b*math.sin(phase)))
end=C1+t1*.043+Vector((.007,.010,.004))
path.extend(bez(C1,C1+t1*.017,end-t1*.019,end,t) for t in np.linspace(0,1,10)[1:])
tube(path,.0061,5,8)
# Cracked connector body and split aged metal jack stub at the end of the same wire.
d=(end-path[-2]).normalized();q=d.cross(Vector((0,0,1))).normalized();b=d.cross(q).normalized()
def plug(prof,m,N=20,offset=0):
    rows=[]
    for length,r in prof:
        C=end+d*(length+offset)
        row=[V(C+r*(math.cos(k*T/N)*q+math.sin(k*T/N)*b)) for k in range(N)]
        if rows:connect(rows[-1],row,m)
        rows.append(row)
    cap(rows[0],end+d*(prof[0][0]+offset),m);cap(rows[-1],end+d*(prof[-1][0]+offset),m)
plug([(-.010,.007),(.000,.009),(.010,.016),(.016,.017),(.036,.017),(.044,.014),(.050,.012)],1)
for x in [.015,.027,.039]:plug([(x-.0024,.0173),(x+.0024,.0173)],5,16)
plug([(.047,.011),(.053,.010),(.065,.0075),(.068,.0075),(.070,.006)],3,20)
plug([(.066,.0070),(.076,.0070),(.079,.006)],1,16)
# Broken central contact bent off-axis, part of the plug rather than a loose prop.
tube([end+d*.074,end+d*.086+q*.002,end+d*.095+q*.006,end+d*.100+q*.010],.0037,6,10)
# Bake model's forward along Unity +Z with slight historic earpiece angle.
tilt=Matrix.Rotation(math.radians(-51),3,'X')
pts=[tilt@Vector((x,-z,y)) for x,y,z in vs]
mesh=bpy.data.meshes.new('Tinnitus earpiece mesh');mesh.from_pydata(pts,[],fs);mesh.update()
obj=bpy.data.objects.new('Tinnitus mono earpiece',mesh);bpy.context.collection.objects.link(obj)
mesh.materials.append(mat);ly=mesh.uv_layers.new(name='Surface')
for p,us0,sm0 in zip(mesh.polygons,us,sm):
    p.material_index=0;p.use_smooth=sm0
    for i,u0 in zip(p.loop_indices,us0):ly.data[i].uv=u0
# Correct winding over all components including machined slot boundaries.
import bmesh
bm=bmesh.new();bm.from_mesh(mesh)
bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free()
bpy.context.view_layer.objects.active=obj;obj.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,object_types={'MESH'},
    axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',
    use_mesh_modifiers=True,bake_anim=False,path_mode='STRIP',add_leaf_bones=False,embed_textures=False)
print('TINNITUS',len(vs),'verts;',sum(len(f)-2 for f in fs),'tris; bounds',np.min(pts,axis=0),np.max(pts,axis=0),flush=True)
