"""Family Portrait | bent pince / school spectacles. Run from repository root:
blender -b -P SourceAssets/RewardModels/broken_glasses/build_glasses.py
Meters, Blender Z up, optical front -Y, tilt built into the frame for the high game camera."""
import bpy, math, sys, random
from math import sin, cos, pi
from pathlib import Path
from mathutils import Vector
from mathutils.geometry import tessellate_polygon
from mathutils.noise import noise_vector
import bmesh
BASE=Path(__file__).resolve().parents[3]
OUT=BASE/'Assets/_Game/Resources/RewardModels/broken_glasses'
OUT.mkdir(exist_ok=True,parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
def srgb(v): return v/12.92 if v <= .04045 else ((v+.055)/1.055)**2.4
def mat(name,rgb,m,s,a=1):
    mtl=bpy.data.materials.new(name); mtl.use_nodes=True; sh=mtl.node_tree.nodes.get('Principled BSDF')
    sh.inputs['Base Color'].default_value=(*map(srgb,rgb),1); sh.inputs['Roughness'].default_value=1-s; sh.inputs['Metallic'].default_value=m
    sh.inputs['Alpha'].default_value=a; mtl.diffuse_color=(*map(srgb,rgb),a); return mtl
acet=mat('BG_TeaAcetate',(.35,.22,.12),.03,.39)
metal=mat('BG_Nickel',(.65,.55,.41),.60,.45)
glass=mat('BG_SmokeGlass',(.61,.74,.72),.12,.84,.54)
edge=mat('BG_CutGlass',(.68,.77,.71),.12,.65)
# A baked slice through mottled tea-coloured acetate, not painted marks on top.
N=128
img=bpy.data.images.new('TeaAcetate',width=N,height=N,alpha=False)
rand=random.Random(631); px=[]
for j in range(N):
 for i in range(N):
    x=i/N; y=j/N
    field=.68*noise_vector((x*6.2,y*4.3,1.3))[0]+.31*noise_vector((x*16,y*11,2))[1]+.14*noise_vector((x*36,y*27,1.8))[2]
    band=min(1,max(0,(field+.17)*1.85)); f=band*band*(3-2*band); grit=rand.uniform(-.012,.012)
    col=(.235+.31*f+grit,.128+.213*f+grit,.091+.118*f+grit)
    px.extend((*col,1))
img.pixels.foreach_set(px); img.filepath_raw=str(OUT/'TeaAcetate.png'); img.file_format='PNG'; img.save()
tex=acet.node_tree.nodes.new('ShaderNodeTexImage'); tex.image=img
acet.node_tree.links.new(tex.outputs['Color'],acet.node_tree.nodes['Principled BSDF'].inputs['Base Color'])
def geom(name,vs,fs,m,uvs=None,smooth=True):
    mesh=bpy.data.meshes.new(name); mesh.from_pydata(vs,[],fs); mesh.update(); ob=bpy.data.objects.new(name,mesh); bpy.context.collection.objects.link(ob)
    mesh.materials.append(m); uv=mesh.uv_layers.new(name='SurfaceUV')
    for p in mesh.polygons:
        p.use_smooth=smooth
        for li in p.loop_indices:
            idx=mesh.loops[li].vertex_index
            if uvs: uv.data[li].uv=uvs[idx]
            else: uv.data[li].uv=(vs[idx][0]+.5,vs[idx][2]+.5)
    bm=bmesh.new(); bm.from_mesh(mesh); bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces)); bm.to_mesh(mesh); bm.free(); mesh.update()
    return ob
def cat(points,t,cyc=True):
    n=len(points);
    if not cyc: t=min(n-1-1.e-7,max(0,t))
    k=math.floor(t); h=t-k
    def val(i): return Vector(points[i%n if cyc else min(max(i,0),n-1)])
    a,b,c,d=[val(k+i) for i in [-1,0,1,2]]
    return ((2*b)+(-a+c)*h+(2*a-5*b+4*c-d)*h*h+(-a+3*b-3*c+d)*h**3)*.5
# Individual eye shape in optical plane; bridge side is narrow and scalloped.
profile=[(-.092,.069),(-.035,.090),(.053,.091),(.106,.084),(.128,.061),(.131,.023),(.116,-.031),(.084,-.072),(.034,-.087),(-.039,-.085),(-.081,-.063),(-.104,-.021),(-.115,.027)]
T=math.radians(42)
def optical(side,u,v,d=0):
    roll=math.radians(-11 if side==1 else 2); x=u*cos(roll)-v*sin(roll); z=u*sin(roll)+v*cos(roll)
    return Vector((side*(.151+x), .002+(.032 if side==1 else .018)*(u/.14)**2 + z*sin(T) - d*cos(T),(.012 if side==-1 else -.012)+z*cos(T)+d*sin(T)))
def frame(side):
    n=len(profile)*4; broken=(side==1)
    # Right lower-outer rail is torn away, exposing one cut face on each lip.
    ts=[i/4 for i in range(n)] if not broken else [(7.61+j/4)%len(profile) for j in range(47)]+[6.39]
    # The thicker brow and slimmer lower edge vary continuously, like moulded acetate.
    vs=[];uvs=[];fs=[]
    for i,t in enumerate(ts):
        p=cat(profile,t); tangent=(cat(profile,t+.001)-cat(profile,t-.001)).normalized()
        normal=Vector((-tangent.y,tangent.x))
        brow=max(0,min(1,(p.y+.014)/.10)); thick=.0057+.011*brow
        deep=.010+.004*brow
        section=[(-.85,-.65),(-.42,-1),(.72,-1),(1,-.60),(1,.54),(.71,1),(-.38,1),(-.85,.57)]
        for k,(a,b) in enumerate(section):
            q=p+normal*(a*thick); vs.append(optical(side,q.x,q.y,b*deep)); uvs.append((.13+.73*(t/len(profile)),.15+k*.085))
        if i:
            for k in range(8): fs.append((8*(i-1)+k,8*(i-1)+(k+1)%8,8*i+(k+1)%8,8*i+k))
    if not broken:
        for k in range(8): fs.append((8*(len(ts)-1)+k,8*(len(ts)-1)+(k+1)%8,(k+1)%8,k))
    else: fs += [tuple(reversed(range(8))),tuple(range(len(vs)-8,len(vs)))]
    geom(('Right' if side==1 else 'Left')+' acetate rim',vs,fs,acet,uvs)
for s in [-1,1]: frame(s)
def sweep(name,points,radii,mtl,res=4):
    # Transport an elliptical cross section along the curve; angle is never camera-dependent.
    vs=[];fs=[];uv=[]; rings=(len(points)-1)*res+1; seg=8; prev=None
    for i in range(rings):
        t=i/res; c=cat(points,t,False); tangent=(cat(points,t+.001,False)-cat(points,t-.001,False)).normalized()
        seed=prev if prev is not None else (Vector((0,0,1)) if abs(tangent.z)<.92 else Vector((1,0,0)))
        v=(seed-seed.dot(tangent)*tangent).normalized(); h=tangent.cross(v).normalized(); prev=v
        r=cat(radii,t,False)
        for j in range(seg):
            ang=2*pi*j/seg;vs.append(c+h*r.x*cos(ang)+v*r.y*sin(ang)); uv.append((.50+i/rings*.46,.05+j/seg*.88))
        if i:
            for j in range(seg): fs.append(((i-1)*seg+j,(i-1)*seg+(j+1)%seg,i*seg+(j+1)%seg,i*seg+j))
    fs += [tuple(reversed(range(seg))),tuple(range((rings-1)*seg,rings*seg))]
    geom(name,vs,fs,mtl,uv)
def wire(name,pts,rs,m=metal,res=4): sweep(name,pts,[(r,r) for r in rs],m,res)
# The saddle is not a straight bar. Left eye sits higher than the sagging broken one.
wire('Cranked nickel saddle',[optical(-1,-.098,.047),(-.039,-.008,.058),(-.018,-.015,.068),(.008,-.020,.066),(.033,-.014,.042),optical(1,-.104,.026)],[.009,.008,.007,.007,.008,.009])
for s in [-1,1]:
    attach=optical(s,.123,.064)
    hinge=[attach,(s*.286,.059,attach.z+.002),(s*.302,.078,attach.z-.002),(s*.299,.100,attach.z-.004)]
    sweep(('R' if s==1 else 'L')+' hinge lug',hinge,[(.014,.015),(.015,.014),(.009,.013),(.008,.010)],acet)
    for k in range(2):
        a=optical(s,.107+.012*k,.072,.014)
        wire('Nickel peened rivet',[a,a+Vector((0,-.002,.0020))],[.0042,.0038],metal,2)
    a=hinge[-1]
    if s==-1:
        points=[a,(-.292,.12,.050),(-.235,.162,.055),(-.12,.228,.039),(.01,.287,.012),(.087,.300,-.011),(.112,.289,-.034),(.119,.276,-.043)]
        rs=[(.007,.010),(.009,.013),(.008,.012),(.007,.010),(.006,.009),(.008,.011),(.010,.012),(.003,.004)]
    else:
        points=[a,(.302,.131,.020),(.303,.210,.008),(.281,.261,.008),(.240,.284,.037),(.220,.318,.074),(.230,.351,.079),(.240,.364,.074)]
        rs=[(.007,.010),(.0085,.012),(.0065,.010),(.005,.007),(.007,.007),(.0085,.011),(.009,.009),(.002,.003)]
    sweep(('Folded left' if s==-1 else 'Bent-up right')+' earpiece',points,rs,acet)
    wire('Visible piano hinge axle',[(s*.299,.093,attach.z-.016),(s*.299,.093,attach.z+.007)],[.005,.005],metal)
# Intact lens: shallow convex ground surface and thickness. Glass and rim are separate draws.
def lens(side):
    P=[]
    if side==-1:
        P=[cat(profile,i/4)*.956 for i in range(len(profile)*4)]
        centre=Vector((.003,.002))
    else:
        # Only a small splinter remains in the upper outer groove (no sheet behind the open eye).
        P=[cat(profile,i/4)*.956 for i in range(8,21)]+[Vector((.110,.028)),Vector((.102,.045)),Vector((.089,.038)),Vector((.080,.062)),Vector((.062,.053)),Vector((.066,.068)),Vector((.047,.063))]
        centre=None
    def pos(p,depth):
        bulge=.010*max(0,1-(p.x/.145)**2-(p.y/.118)**2); return optical(side,p.x,p.y,depth+bulge)
    vs=[]; fs=[]; n=len(P)
    for offset in [0,-.0048]:
        vs.extend([pos(p,offset) for p in P])
    if centre is not None:
        for k,offset in enumerate([0,-.0048]):
            inneridx=len(vs); vs.extend([pos(centre+(p-centre)*.58,offset) for p in P])
            ci=len(vs);vs.append(pos(centre,offset))
            for i in range(n):
                ni=(i+1)%n;fs.append((k*n+i,k*n+ni,inneridx+ni,inneridx+i)); fs.append((inneridx+i,inneridx+ni,ci))
    else:
        tris=tessellate_polygon([[Vector((p.x,p.y,0)) for p in P]])
        for k in range(2): fs.extend(tuple(k*n+i for i in tri) for tri in tris)
    nfront=len(fs)
    for i in range(n): fs.append((i,(i+1)%n,n+(i+1)%n,n+i))
    o=geom(('Clouded left optic' if side==-1 else 'Jagged remaining right splinter'),vs,fs,glass)
    o.data.materials.append(edge)
    for poly in list(o.data.polygons)[nfront:]: poly.material_index=1
lens(-1);lens(1)
# Join opaque elements and glass separately: limited draw calls and proper alpha sorting.
for label,materials in [('Bent acetate and hinge work',{acet,metal}),('Surviving glass',{glass,edge})]:
    bpy.ops.object.select_all(action='DESELECT')
    parts=[o for o in bpy.context.scene.objects if o.type=='MESH' and o.data.materials[0] in materials]
    for o in parts:o.select_set(True)
    bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();parts[0].name=label
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',object_types={'MESH'},use_mesh_modifiers=True,mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
