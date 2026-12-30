import bpy, math, sys, os, random, json, shutil, bmesh
from mathutils import Vector
import numpy as np
from math import sin,cos,pi
out=sys.argv[sys.argv.index('--')+1];os.makedirs(out,exist_ok=True)
root=r'C:\Users\papamxzhet\FamilyPortrait'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
exec(open(os.path.join(out,'helpers.py'),encoding='utf-8').read())
# Deliberately different workshop furniture: spare open joinery, no bulky full desk pedestal.
wood=mat('FP_MirrorBench_AgedOak',(.29,.18,.10),.84,0,'wood')
dark=mat('FP_MirrorBench_OldDarkTimber',(.17,.103,.057),.87,0,'wood')
rim=mat('FP_MirrorBench_RubbedFrame',(.34,.235,.12),.76,0,'wood')
steel=mat('FP_MirrorBench_OxidisedSteel',(.32,.33,.31),.60,.62,'bare')
brass=mat('FP_MirrorBench_Brass',(.46,.305,.14),.60,.65,'bare')
rag=mat('FP_MirrorBench_Linen',(.49,.43,.32),.92,0,'bare')
silver=mat('FP_MirrorBench_TarnishedSilver',(.62,.67,.67),.13,.91,'bare')
edge=mat('FP_MirrorBench_EdgeOxide',(.27,.34,.31),.49,.55,'paint')
rubber=mat('FP_MirrorBench_Charcoal',(.069,.065,.060),.92,0,'bare')
# Reuse actual approved WritingDesk tabletop geometry (not the whole generic desk), preserving original UV.
deskpath=os.path.join(root,'Assets/_Game/Resources/ChildhoodIFurniture/WritingDesk')
bpy.ops.import_scene.fbx(filepath=os.path.join(deskpath,'Model.fbx'))
orig=next(x for x in bpy.context.scene.objects if x.type=='MESH')
bpy.ops.object.select_all(action='DESELECT');orig.select_set(True);bpy.context.view_layer.objects.active=orig;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
data=orig.data.copy();bm=bmesh.new();bm.from_mesh(data)
# The tabletop in approved source is at .721..795, underlip .7025..7255; retain top only, remove underlip vertices.
bmesh.ops.delete(bm,geom=[v for v in bm.verts if v.co.z<.7205],context='VERTS')
bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS')
assert len(bm.faces)>0;bm.to_mesh(data);bm.free();data.update();bpy.data.objects.remove(orig,do_unlink=True)
lo=[min(v.co[i] for v in data.vertices) for i in range(3)];hi=[max(v.co[i] for v in data.vertices) for i in range(3)]
for v in data.vertices:
    v.co.x=(v.co.x-(hi[0]+lo[0])/2)/(hi[0]-lo[0])*1.48
    v.co.y=(v.co.y-(hi[1]+lo[1])/2)/(hi[1]-lo[1])*.55
    v.co.z=(v.co.z-lo[2])/(hi[2]-lo[2])*.057+.584
    # subtle real surface wear and asymmetry, no change to physical height beyond 2mm.
    v.co.z-=.0021*math.exp(-((v.co.x+.18)**2/.08+(v.co.y-.10)**2/.03))
data.update();desk=bpy.data.objects.new('Reused original veneered tabletop',data);bpy.context.collection.objects.link(desk)
# Existing original atlas: keep actual colors and texture but create one mild darker visual material instance.
veneer=bpy.data.materials.new('FP_MirrorBench_DeskVeneer');veneer.use_nodes=True;nt=veneer.node_tree;p=next((x for x in nt.nodes if x.type=='BSDF_PRINCIPLED'),None) or nt.nodes.new('ShaderNodeBsdfPrincipled');q=next((x for x in nt.nodes if x.type=='OUTPUT_MATERIAL'),None) or nt.nodes.new('ShaderNodeOutputMaterial');nt.links.new(p.outputs['BSDF'],q.inputs['Surface']);p.inputs['Roughness'].default_value=.82
# Bake modest tint into one small local albedo copy for this distinct prop, retaining actual source UV.
origtex=bpy.data.images.load(os.path.join(deskpath,'DeskVeneer.png'));pixels=np.asarray(origtex.pixels[:],dtype=np.float32).reshape((*origtex.size[::-1],4));pixels[:,:,:3]*=np.array([.65,.68,.67],dtype=np.float32)
im=bpy.data.images.new('FP_MirrorBench_DeskVeneer',origtex.size[0],origtex.size[1]);im.pixels.foreach_set(pixels.ravel());im.filepath_raw=os.path.join(out,'FP_MirrorBench_DeskVeneer.png');im.file_format='PNG';im.save();im.pack()
tex=nt.nodes.new('ShaderNodeTexImage');tex.image=im;nt.links.new(tex.outputs['Color'],p.inputs['Base Color'])
data.materials.clear();data.materials.append(veneer);data.uv_layers.active.name='PropUV'
for f in data.polygons:f.material_index=0
# Open joisted repair bench: tapered splayed legs, timber aprons and low cross brace/short shelf.
for sx in (-1,1):
    for sy in (-1,1):
        X=sx*.625;Y=sy*.207
        vs=[];fs=[]
        for z,r,dx,dy in [(0,.032,sx*.012,sy*.006),(.045,.033,sx*.012,sy*.006),(.42,.039,0,0),(.581,.041,0,0)]:
            for a,b in [(-1,-1),(1,-1),(1,1),(-1,1)]:vs.append((X+dx+a*r,Y+dy+b*r,z))
        for j in range(3):
            for i in range(4):fs.append((j*4+i,j*4+(i+1)%4,(j+1)*4+(i+1)%4,(j+1)*4+i))
        fs+=[(3,2,1,0),(12,13,14,15)]
        me=bpy.data.meshes.new('Tapered old bench leg');me.from_pydata(vs,[],fs);me.update();o=bpy.data.objects.new('Tapered old bench leg',me);bpy.context.collection.objects.link(o);me.materials.append(wood);bevel(o,.005)
for y in (-.208,.208):
    box('Long under-top apron',(0,y,.550),(1.275,.062,.105),dark,.006)
for x in (-.625,.625):
    box('Side apron mortise rail',(x,0,.549),(.063,.420,.103),dark,.006)
    box('Low side stretcher',(x,0,.176),(.057,.42,.057),wood,.005)
# Practical rear stretcher and short slatted lower work shelf, open front.
box('Rear structural cross brace',(0,-.205,.184),(1.25,.056,.068),dark,.005)
for y in (-.13,-.02,.09):
    box('Lower tool shelf slat',(0,y,.208),(1.235,.102,.033),wood,.007)
# Only one small shallow drawer above the open working gap.
box('Shallow left drawer body',(-.41,.03,.504),(.37,.33,.098),wood,.008)
box('Setback dark drawer recess',(-.41,.224,.506),(.35,.030,.091),dark,.006)
box('Worn small drawer front',(-.41,.242,.505),(.337,.023,.079),rim,.007)
tube('Simple old drawer pull',[(-.485,.258,.515),(-.477,.275,.507),(-.343,.275,.507),(-.335,.258,.515)],.008,steel)
for x in (-.485,-.335):cyl('Drawer handle pin',(x,.259,.515),.009,.006,brass,'y',12)
# Visible mortise pegs, two per frame joint, actual wood not clutter.
for x in (-.625,.625):
    for z in (.54,.18):
        cyl('Old joinery dowel',(x,.241,z),.008,.004,rim,'y',12)
# One main low rectangular repair mirror on a proper folding stand facing the playable room +Y.
# Frame less than 2cm wide; actual reflective glass is broken into a principal piece + one separated corner.
cx=-.26;base=.641;w=.43;h=.362;lean=.24;yaw=.10;cy=-.055
def tr(x,y,z):
    # Front +Y. Lean the top toward rear (-Y).
    Y=cy+y*cos(lean)-z*sin(lean);Z=base+z*cos(lean)+y*sin(lean)
    return (cx+x*cos(yaw)-Y*sin(yaw),x*sin(yaw)+Y*cos(yaw),Z)
def panel(name,poly,y0,y1,material):
    N=len(poly);vs=[tr(x,y0,z) for x,z in poly]+[tr(x,y1,z) for x,z in poly]
    fs=[tuple(reversed(range(N))),tuple(range(N,2*N))]+[(i,(i+1)%N,N+(i+1)%N,N+i) for i in range(N)]
    me=bpy.data.meshes.new(name);me.from_pydata(vs,[],fs);me.update();o=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(o);me.materials.append(material)
    # ensure normals outward after front coordinate convention
    bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(me);bm.free();return o
# Rounded corners, narrow four distinct mitered frame pieces.
W=w/2;H=h;f=.024
outer=[(-W+.012,0),(W-.012,0),(W,.015),(W,H-.012),(W-.012,H),(-W+.012,H),(-W,H-.012),(-W,.015)]
inner=[(-W+f,f),(W-f,f),(W-f,H-f),(-W+f,H-f)]
# Use entire thin rim as a real ring, with matching octagonal inner corners.
inner8=[(-W+f+.004,f),(W-f-.004,f),(W-f,f+.004),(W-f,H-f-.004),(W-f-.004,H-f),(-W+f+.004,H-f),(-W+f,H-f-.004),(-W+f,f+.004)]
N=len(outer);vs=[]
for points,y in ((outer,.014),(inner8,.016),(outer,-.016),(inner8,-.012)):
    vs.extend(tr(x,y,z) for x,z in points)
faces=[]
for i in range(N):
    j=(i+1)%N;faces.extend([(i,j,N+j,N+i),(i,2*N+i,2*N+j,j),(2*N+i,3*N+i,3*N+j,2*N+j),(N+i,N+j,3*N+j,3*N+i)])
me=bpy.data.meshes.new('Thin beveled oak mirror surround');me.from_pydata(vs,[],faces);me.update();o=bpy.data.objects.new('Thin beveled oak mirror surround',me);bpy.context.collection.objects.link(o);me.materials.append(rim);bevel(o,.003)
bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(me);bm.free()
# Backing board remains behind mirror and visible through missing corner. Not a thick solid frame.
panel('Exposed damaged backing',inner,-.019,-.016,dark)
# Flat mirror with one physically missing upper corner and angular split seam. Gap exposes dark backing.
x0=-W+f;x1=W-f;z0=f;z1=H-f
main=[(x0,z0),(x1,z0),(x1,z1-.065),(x1-.065,z1-.115),(x1-.145,z1),(x0,z1)]
o=panel('Principal flat cracked silver mirror',main,-.012,.013,silver)
# Remaining narrow separated triangular fragment installed in opposite corner, actual gap not drawn line.
piece=[(x1-.138,z1),(x1-.060,z1-.109),(x1,z1-.052),(x1,z1)]
panel('Separated silvered corner fragment',piece,-.010,.012,silver)
# Tiny sharp branching fracture in main surface, true straight polyline, no red markers.
for pts in [[(x1-.065,z1-.115),(.015,.194),(-.056,.158),(-.13,.106)],[(.015,.194),(-.018,.249),(-.084,.277)]]:
    d=bpy.data.curves.new('Fine fracture','CURVE');d.dimensions='3D';d.bevel_depth=.00095;d.bevel_resolution=1;d.use_fill_caps=True
    line=d.splines.new('POLY');line.points.add(len(pts)-1)
    for pt,(x,z) in zip(line.points,pts):pt.co=(*tr(x,.0147,z),1)
    o=bpy.data.objects.new('Fine angular glass fracture',d);bpy.context.collection.objects.link(o);d.materials.append(edge)
# Folding rear legs supported on real bench surface, front stopper to keep glass stable.
for x in (-.14,.14):
    tube('Hinged wooden rear support',[tr(x,-.027,.255),tr(x,-.035,.175),(cx+x,-.23,.643)],.013,dark)
    tube('Small front mirror rest',[tr(x,.018,.019),(cx+x,.018,.651)],.012,wood)
# One folded protective textile pad, one spare silvered oval piece, a clear short work-tool arrangement.
box('Folded cloth for spare glass',(.32,.065,.653),(.30,.20,.025),rag,.014,-.12)
# very low oval spare glass rests flat on cloth; polished front, dark backing rim.
bpy.ops.mesh.primitive_cylinder_add(vertices=40,radius=1,depth=1,location=(.31,.064,.672));o=bpy.context.object;o.name='Spare low oval mirror glass';o.scale=(.115,.070,.005);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);o.data.materials.append(silver);o.data.materials.append(edge)
for F in o.data.polygons:F.material_index=0 if F.normal.z>.5 else 1
bevel(o,.0017)
# Real glass cutter, wooden gripping handle and steel wheel, placed along front edge.
tube('Glass cutter turned wood grip',[(-.07,.188,.653),(.015,.173,.653),(.06,.148,.653)],.013,rim)
tube('Glass cutter steel neck',[(.06,.148,.653),(.095,.136,.652)],.005,steel)
cyl('Steel scoring wheel',(.101,.134,.652),.009,.006,steel,'y',16)
# Small clamping jaw on right front bench edge, mechanical support not random clutter.
tube('G-clamp metal bow',[(.56,.268,.645),(.56,.291,.625),(.56,.291,.585),(.56,.271,.568),(.56,.242,.568)],.010,steel)
cyl('Clamp screw rod',(.56,.242,.601),.007,.065,steel,'z',16)
cyl('Clamp swivel pressure pad',(.56,.242,.637),.016,.005,steel,'z',16)
tube('Clamp tommy bar',[(.537,.242,.569),(.583,.242,.569)],.005,brass)
# Consolidation, preserve actual existing UV atlas on tabletop.
for o in list(bpy.context.scene.objects):
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
    if o.type=='CURVE':o.data.use_fill_caps=True;bpy.ops.object.convert(target='MESH');o=bpy.context.object
    for md in list(o.modifiers):bpy.ops.object.modifier_apply(modifier=md.name)
    if o!=desk:
        bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=1.15,island_margin=.008);bpy.ops.object.mode_set(mode='OBJECT');o.data.uv_layers.active.name='PropUV'
bpy.ops.object.select_all(action='SELECT');bpy.context.view_layer.objects.active=desk;bpy.ops.object.join();o=bpy.context.object;o.name='MirrorRepairStall';o.data.name='MirrorRepairStall';bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR');bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
bounds=[[min(v.co[i] for v in o.data.vertices),max(v.co[i] for v in o.data.vertices)] for i in range(3)];o.data.calc_loop_triangles()
report={'bounds':bounds,'triangles':len(o.data.loop_triangles),'materials':[m.name for m in o.data.materials],'uv_layers':[l.name for l in o.data.uv_layers],'reused':'Original WritingDesk veneered tabletop only, original UV preserved','source_tabletop_bounds':[lo,hi]}
open(os.path.join(out,'audit.json'),'w').write(json.dumps(report,indent=2))
bpy.ops.export_scene.fbx(filepath=os.path.join(out,'MirrorRepairStall.fbx'),use_selection=True,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',path_mode='COPY',embed_textures=False,add_leaf_bones=False)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'MirrorRepairStall.blend'))
# Grounded studio preview, actual proportions and front +Y as placed on second floor.
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.0005));g=bpy.context.object;m=bpy.data.materials.new('Studio');m.diffuse_color=(.17,.15,.125,1);g.data.materials.append(m)
bpy.context.scene.world.color=(.22,.22,.22)
def area(n,p,e,s,col):
    bpy.ops.object.light_add(type='AREA',location=p);l=bpy.context.object;l.name=n;l.data.energy=e;l.data.shape='DISK';l.data.size=s;l.data.color=col;l.rotation_euler=(Vector((0,0,.57))-l.location).to_track_quat('-Z','Y').to_euler()
area('Key',(-3,4,4),450,4,(1,.89,.73));area('Fill',(2,-1.5,3),260,3,(.76,.86,1))
bpy.ops.object.camera_add();cam=bpy.context.object;bpy.context.scene.camera=cam;cam.data.type='ORTHO';cam.data.ortho_scale=2.12
sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=16;sc.cycles.use_denoising=True;sc.render.threads_mode='FIXED';sc.render.threads=2;sc.render.resolution_x=960;sc.render.resolution_y=720;sc.render.resolution_percentage=100
for name,az,el in [('MirrorRepairStall_ThreeQuarter',65,24),('MirrorRepairStall_Game52',75,52)]:
    a=math.radians(az);e=math.radians(el);target=Vector((0,0,.50));cam.location=target+Vector((cos(a)*cos(e),sin(a)*cos(e),sin(e)))*5;cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();sc.render.filepath=os.path.join(out,name+'.png');bpy.ops.render.render(write_still=True)
print('FP_MIRROR_V4',json.dumps(report))
