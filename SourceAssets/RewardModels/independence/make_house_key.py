"""Original FAMILY PORTRAIT / Independence. Old front-door key.
Build with Blender 4.3.2: blender -b -P make_house_key.py.
Solid beveled brass bow and blade with real perforation, machined bitting and
milled channels, interlocked two-turn spring-steel split ring. No extra charms.
One packed PBR material and original procedural worn metal maps.
"""
import math
from pathlib import Path
import bpy
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter
from mathutils import Vector,Matrix
from mathutils.geometry import tessellate_polygon
OUT=Path(__file__).resolve().parents[3]/'Assets/_Game/Resources/RewardModels/independence';OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
rng=np.random.default_rng(11621);pi=math.pi;T=2*pi
# UV atlas: lower strip=steel, broad upper region=stained brass with worn
# grip/tip and oxide pits. Smoothness is data, never baked illumination.
S=512
u,v=np.meshgrid((np.arange(S)+.5)/S,(np.arange(S)+.5)/S)
def noise(s):
    f=gaussian_filter(rng.normal(0,1,(S,S)),s,mode='wrap');return f/(f.std()+1.e-6)
coarse=noise(13);grain=noise(2.4);micro=noise(.63);mottle=coarse*.64+grain*.36
x=(u-.365)/2.26;y=(v-.73)/2.65
edge=np.clip((np.hypot((x+.056)/.077,y/.067)-.72)*2.5,0,1)
touch=np.exp(-((x+.054)/.055)**2-((y-.028)/.042)**2)+.62*np.exp(-((x-.203)/.047)**2-((y+.015)/.038)**2)
ridge=np.exp(-((y-.026)/.005)**2)*np.clip((x-.016)/.025,0,1)
oxide=np.clip((coarse*.87+grain*.13-.21)*.65,0,1)*(1-.70*np.clip(touch,0,1))
pits=np.clip((grain+.35*micro-1.10)*1.3,0,1)
brass=np.array([160,122,66])+mottle[:,:,None]*[12,11,8]+micro[:,:,None]*[3,3,2]
brass+=np.clip(touch+ridge,0,1)[:,:,None]*[37,33,19]
brass-=oxide[:,:,None]*[26,21,11]+pits[:,:,None]*[11,10,7]
# Worked blade has long shallow scratches following the milling direction.
striations=(.5+.5*np.cos((y+.00034*np.sin(x*125))*2110+grain*.24))**12
brass+=striations[:,:,None]*[8,7,5]*np.clip((x+.005)/.05,0,1)[:,:,None]
# Fine wear scratches on the bow, not flat artificial crosses.
for i in range(10):
    ang=rng.uniform(-pi,pi);cx=-.055+rng.uniform(-.051,.045);cy=rng.uniform(-.05,.05)
    A=(x-cx)*math.cos(ang)+(y-cy)*math.sin(ang);B=-(x-cx)*math.sin(ang)+(y-cy)*math.cos(ang)
    s=np.exp(-((A/rng.uniform(.012,.030))**6+(B/.0007)**2))
    brass+=s[:,:,None]*[23,20,13]
steel=np.array([115,118,113])+mottle[:,:,None]*[18,16,14]+micro[:,:,None]*[5,5,4]
steel+=np.clip((grain-.6)*.6,0,1)[:,:,None]*[19,6,-5]+(.5+.5*np.sin(v*1590+.35*grain))[:,:,None]*[9,9,8]
base=np.where((v<.43)[:,:,None],steel,brass)
packed=np.zeros((S,S,4),float)
packed[:,:,0]=np.where(v<.43,.88,.77)
packed[:,:,3]=np.where(v<.43,np.clip(.53+.08*mottle,.32,.72),np.clip(.39+.24*np.clip(touch+ridge,0,1)-.13*oxide-.08*pits,.18,.72))
col=OUT/'KeyAlbedo.png'; Image.fromarray(np.uint8(np.clip(base[::-1],0,255))).save(col,optimize=True)
mask=OUT/'KeyMetalSmooth.png';Image.fromarray(np.uint8(np.round(packed[::-1]*255)),'RGBA').save(mask,optimize=True)
mat=bpy.data.materials.new('FP_Independence');mat.use_nodes=True;nt=mat.node_tree;sh=nt.nodes.get('Principled BSDF')
tx=nt.nodes.new('ShaderNodeTexImage');tx.image=bpy.data.images.load(str(col));nt.links.new(tx.outputs['Color'],sh.inputs['Base Color'])
mt=nt.nodes.new('ShaderNodeTexImage');mt.image=bpy.data.images.load(str(mask));mt.image.colorspace_settings.name='Non-Color';mt.image.alpha_mode='CHANNEL_PACKED'
sep=nt.nodes.new('ShaderNodeSeparateColor');nt.links.new(mt.outputs['Color'],sep.inputs['Color']);nt.links.new(sep.outputs['Red'],sh.inputs['Metallic'])
inv=nt.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;nt.links.new(mt.outputs['Alpha'],inv.inputs[1]);nt.links.new(inv.outputs[0],sh.inputs['Roughness'])
# Author the brass key in a nominal face plane with a slightly flattened oval bow
# and a narrow, stepped root into the bit. One solid silhouette, not cubes.
bowcenter=(-.056,.001)
outline=[]
for i in range(39):
    a=math.radians(54+252*i/38)
    r=1+.016*math.sin(5*a+.7)+.008*math.cos(9*a)
    outline.append((bowcenter[0]+.079*r*math.cos(a),bowcenter[1]+.067*r*math.sin(a)))
outline += [(.003,-.032),(.014,-.028),(.023,-.043),(.043,-.043),(.051,-.027),
            (.076,-.027),(.094,-.028),(.104,-.041),(.123,-.041),(.129,-.018),
            (.150,-.018),(.153,-.045),(.176,-.045),(.184,-.025),(.202,-.025),
            (.210,-.037),(.224,-.036),(.242,-.021),(.249,-.008),(.244,.012),
            (.226,.026),(.058,.027),(.050,.034),(.044,.045),(.024,.045),(.015,.031),
            (.002,.032)]
# The profile is closed by the extrusion. A physically milled bore and grooves
# will be cut with EXACT booleans. Geometry remains intentionally anonymous.
def extrusion(name,points,z0,z1):
    n=len(points);v=[(x,y,z) for z in [z0,z1] for x,y in points]
    f=[list(range(n))[::-1],list(range(n,2*n))]
    for i in range(n):
        j=(i+1)%n;f.append([i,j,j+n,i+n])
    me=bpy.data.meshes.new(name);me.from_pydata(v,[],f);me.update()
    ob=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(ob)
    return ob
ob=extrusion('Solid forged key',outline,-.009,.009)
# Hole close to the left of the original bow, large enough to link real split ring.
HC=Vector((-.093,.011,0));rx=.027;ry=.026
hole=extrusion('Bore cutter',[(HC.x+rx*math.cos(i*T/48),HC.y+ry*math.sin(i*T/48)) for i in range(48)],-.042,.042)
def subtract(target,tool):
    bpy.context.view_layer.objects.active=target
    mod=target.modifiers.new('Milled cavity','BOOLEAN');mod.operation='DIFFERENCE';mod.solver='EXACT';mod.object=tool
    bpy.ops.object.modifier_apply(modifier=mod.name);bpy.data.objects.remove(tool,do_unlink=True)
subtract(ob,hole)
# One broad milled guide flute cut into each blade face, following the original
# notched shank, with a round-ended path and no intersection with the cut teeth.
def capsule(x0,x1,y,r,z0,z1):
    pts=[]
    for cx,base in [(x1,-pi/2),(x0,pi/2)]:
        for i in range(13):
            a=base+i*pi/12;pts.append((cx+r*math.cos(a),y+r*math.sin(a)))
    return extrusion('Milling cutter',pts,z0,z1)
subtract(ob,capsule(.046,.228,.009,.0068,.0048,.035))
subtract(ob,capsule(.050,.218,-.003,.0056,-.035,-.0046))
# Small chamfers on all the actual metallic edges, including around the bore.
bev=ob.modifiers.new('Hand-worn edge bevel','BEVEL');bev.width=.0018;bev.segments=3;bev.limit_method='ANGLE';bev.angle_limit=.34
bev.use_clamp_overlap=True;bpy.context.view_layer.objects.active=ob;bpy.ops.object.modifier_apply(modifier=bev.name)
tri=ob.modifiers.new('Deterministic triangles','TRIANGULATE');bpy.ops.object.modifier_apply(modifier=tri.name)
V=[tuple(p.co) for p in ob.data.vertices];F=[list(p.vertices) for p in ob.data.polygons]
UV=[[(.365+2.26*V[i][0],.73+2.65*V[i][1]) for i in f] for f in F]
SM=[abs(p.normal.z)<.965 for p in ob.data.polygons]
bpy.data.objects.remove(ob,do_unlink=True)
# Continuous split-ring strip is properly threaded through the bore. The ring
# plane is tilted about its radius to pass from above to below the brass, not
# intersect both surfaces. Two overlapping windings end in real bevelled tabs.
radial=Vector((.075,-.056,0)).normalized(); normal0=Vector((0,0,1))
across=Vector((-radial.y,radial.x,0));slope=math.radians(58)
across=across*math.cos(slope)+normal0*math.sin(slope)
N=radial.cross(across).normalized()
R=.094;ctr=HC-radial*R
def center(a,f):
    # Slight dents in old spring steel; two turns differ in depth.
    rp=R+.0013*math.sin(3*a+.6)+.0011*math.cos(7*a+.2)
    if f<.025:rp+=.0015*(1-f/.025)
    if f>.97:rp+=.0018*(f-.97)/.03
    z=.0096*(a-3*pi)/T
    return ctr+rp*(radial*math.cos(a)+across*math.sin(a))+N*z
def vv(p):V.append(tuple(p));return len(V)-1
def face(ids,coords,sm=True):F.append(ids);UV.append(coords);SM.append(sm)
rings=[]; n=10; segs=150
start=2.40; span=T*1.95
for i in range(segs+1):
    f=i/segs;a=start+span*f;P=center(a,f)
    out=(radial*math.cos(a)+across*math.sin(a)).normalized()
    # Flatten ribbon cross section as real spring steel. End overlap is thinner
    # and turns up very slightly where a fingernail can prise the ring apart.
    end=min(1.,i/3,(segs-i)/3)
    rw=.0061*(.75+.25*end);th=.00405*(.78+.22*end)
    P+=N*.003*((1-end) if i<3 else -(1-end) if i>segs-3 else 0)
    ring=[]
    for j in range(n):
        t=T*j/n;c,s=math.cos(t),math.sin(t)
        x=math.copysign(abs(c)**.63,c);y=math.copysign(abs(s)**.63,s)
        ring.append(vv(P+out*rw*x+N*th*y))
    if rings:
        last=rings[-1]
        for j in range(n):
            k=(j+1)%n;u0=(i-1)/segs;u1=i/segs;v0=.075+.30*j/n;v1=.075+.30*(j+1)/n
            face([last[j],last[k],ring[k],ring[j]],[(u0,v0),(u0,v1),(u1,v1),(u1,v0)])
    rings.append(ring)
for e in [0,-1]:
    A=rings[e];C=vv(sum((Vector(V[i]) for i in A),Vector((0,0,0)))/len(A));u0=.001 if e==0 else .999
    for j,i in enumerate(A):
        k=(j+1)%n;ids=[i,C,A[k]] if e==0 else [i,A[k],C]
        face(ids,[(u0,.075+.30*j/n),(u0,.225),(u0,.075+.30*(j+1)/n)],False)
# Authored front follows Unity +Z = Blender -Y; incline upward so both the key
# bow and the spring-steel thread are readable at the approved game camera.
tilt=Matrix.Rotation(math.radians(-54),3,'X')
pts=[tilt@Vector((x,-z,y)) for x,y,z in V]
mesh=bpy.data.meshes.new('Independence key and split ring');mesh.from_pydata(pts,[],F);mesh.update()
obj=bpy.data.objects.new('Independence house key',mesh);bpy.context.collection.objects.link(obj)
mesh.materials.append(mat);ly=mesh.uv_layers.new(name='Surface')
for p,us,sm in zip(mesh.polygons,UV,SM):
    p.material_index=0;p.use_smooth=sm
    for i,u0 in zip(p.loop_indices,us):ly.data[i].uv=u0
import bmesh
bm=bmesh.new();bm.from_mesh(mesh)
bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free()
bpy.context.view_layer.objects.active=obj;obj.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,object_types={'MESH'},
    axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',
    use_mesh_modifiers=True,bake_anim=False,path_mode='STRIP',add_leaf_bones=False,embed_textures=False)
print('INDEPENDENCE',len(V),'verts;',sum(len(f)-2 for f in F),'tris;',np.min(pts,axis=0),np.max(pts,axis=0),flush=True)
