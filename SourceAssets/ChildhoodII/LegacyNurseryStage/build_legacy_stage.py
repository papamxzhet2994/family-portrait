from pathlib import Path
import bpy,bmesh,math,sys,json,struct,re
from math import sin,cos,pi
from mathutils import Vector,Matrix,Quaternion
out=Path(__file__).parent
repo=next(p for p in out.parents if (p/'Assets/_Game').is_dir())
shared=repo/'Assets/_Game/Resources/ChildhoodIFurniture'
placements=json.loads((out/'legacy-stage-placements.json').read_text(encoding='utf-8-sig'))
assert placements['blob']=='d595386f35b6c7278731a6a13695243bc5bb7d28'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
bpy.context.preferences.filepaths.save_version=0
def atlas(n,base,surface,tint=None):
    m=bpy.data.materials.new(n);m.use_nodes=True;p=m.node_tree.nodes['Principled BSDF'];l=m.node_tree.links
    a=m.node_tree.nodes.new('ShaderNodeTexImage');a.image=bpy.data.images.load(str(base))
    if tint:
        f=m.node_tree.nodes.new('ShaderNodeMixRGB');f.blend_type='MULTIPLY';f.inputs[0].default_value=1;f.inputs[2].default_value=(*tint,1);l.new(a.outputs['Color'],f.inputs[1]);l.new(f.outputs[0],p.inputs['Base Color'])
    else:l.new(a.outputs['Color'],p.inputs['Base Color'])
    mm=m.node_tree.nodes.new('ShaderNodeTexImage');mm.image=bpy.data.images.load(str(surface));mm.image.colorspace_settings.name='Non-Color';l.new(mm.outputs['Color'],p.inputs['Metallic'])
    iv=m.node_tree.nodes.new('ShaderNodeMath');iv.operation='SUBTRACT';iv.inputs[0].default_value=1;l.new(mm.outputs['Alpha'],iv.inputs[1]);l.new(iv.outputs[0],p.inputs['Roughness'])
    return m
def simple_tex(n,path):
    m=bpy.data.materials.new(n);m.use_nodes=True;p=m.node_tree.nodes['Principled BSDF'];p.inputs['Roughness'].default_value=.84;a=m.node_tree.nodes.new('ShaderNodeTexImage');a.image=bpy.data.images.load(str(path));m.node_tree.links.new(a.outputs['Color'],p.inputs['Base Color']);return m
wood=atlas('FPR_CH2_DetachedOakLeaf',shared/'TallWardrobe/WardrobeAlbedo.png',shared/'TallWardrobe/WardrobeSurface.png',(.66,.62,.56))
toy=atlas('FPR_WoodBuildingBlocks',shared/'WoodBuildingBlocks/ToyLacquer.png',shared/'WoodBuildingBlocks/ToySurface.png')
# Three handcrafted plain stage-board variants. Each is a single solid piece with
# genuine beveled fracture and chipped grain, no cabinet hinges, handles or junk.
# Local physical dimensions fixed exactly: .46 x .12 x 2.50m, lowered .019m to seat
# on old floor while leaving root transform, old extents and authored yaw unchanged.
def outline(i):
    # z=0...2.5. Widest bowed ends must remain within original dimensions.
    # Density supports smooth deformation without pretending wooden splinters are teeth.
    if i==0:
        l=[(-.213,0),(-.222,.15),(-.228,.49),(-.222,.83),(-.212,1.12),(-.218,1.40),(-.230,1.67),(-.225,1.93),(-.218,2.24),(-.207,2.475),(-.192,2.500)]
        top=[(-.095,2.498),(-.065,2.486),(-.051,2.27),(-.041,2.493),(.128,2.496),(.204,2.476)]
        r=[(.220,2.442),(.228,2.15),(.216,1.88),(.207,1.57),(.211,1.27),(.228,1.03),(.230,.72),(.221,.47),(.214,.20),(.206,.038),(.186,.007),(.123,0)]
        bottom=[(.067,.009),(.049,.18),(.035,.005),(-.083,.004)]
    elif i==1:
        l=[(-.226,.016),(-.23,.26),(-.213,.47),(-.205,.71),(-.213,.97),(-.221,1.26),(-.216,1.53),(-.230,1.76),(-.226,2.00),(-.218,2.29),(-.208,2.468),(-.170,2.494)]
        top=[(-.006,2.5),(.052,2.495),(.066,2.31),(.079,2.493),(.113,2.489),(.138,2.489),(.148,2.34),(.154,2.472),(.204,2.452)]
        r=[(.221,2.39),(.229,2.16),(.216,1.89),(.209,1.61),(.226,1.35),(.230,1.08),(.226,.74),(.213,.51),(.218,.25),(.214,.018),(.180,0)]
        bottom=[(.039,.006),(-.067,.01),(-.22,.012)]
    else:
        l=[(-.201,.035),(-.216,.23),(-.226,.50),(-.219,.79),(-.205,1.06),(-.213,1.38),(-.228,1.65),(-.230,1.9),(-.211,2.17),(-.216,2.43),(-.190,2.477)]
        top=[(-.128,2.491),(-.113,2.482),(-.098,2.05),(-.087,2.492),(.046,2.500),(.206,2.487)]
        r=[(.222,2.46),(.230,2.18),(.221,1.94),(.211,1.72),(.214,1.44),(.230,1.13),(.214,.89),(.209,.67),(.222,.39),(.213,.15),(.184,0)]
        bottom=[(.053,0),(.034,.009),(.021,.235),(.007,.005),(-.146,.006),(-.178,.016)]
    return l+top+r+bottom
def board(i):
    path=outline(i);N=len(path);V=[];F=[]
    # Pre-bevel segmented solid contour, routed chipped corners; final deformation occurs
    # after bevel so broad faces retain woven grain and no intersection at split edges.
    for y in [-.047,.047]:
        V.extend([(x,y,z-1.25) for x,z in path])
    F.extend([tuple(reversed(range(N))),tuple(N+k for k in range(N))])
    for j in range(N):F.append((j,(j+1)%N,(j+1)%N+N,j+N))
    m=bpy.data.meshes.new('Physical split timber board');m.from_pydata(V,[],F);m.update();m.materials.append(wood)
    o=bpy.data.objects.new('LegacyStageSlat_'+str(i+1),m);bpy.context.collection.objects.link(o);bpy.context.view_layer.objects.active=o;o.select_set(True)
    rm=bmesh.new();rm.from_mesh(m);bmesh.ops.recalc_face_normals(rm,faces=rm.faces[:]);rm.to_mesh(m);rm.free()
    b=o.modifiers.new('Mild worn edge bevel','BEVEL');b.width=.0042;b.segments=3;b.limit_method='ANGLE';bpy.ops.object.modifier_apply(modifier=b.name);o.select_set(False)
    m=o.data
    # Preserve surface UV. Old timber grain is directional, not a projected cabinet texture.
    m.update();uv=m.uv_layers.new(name='SurfaceUV');tiles=[0,2,1]
    for f in m.polygons:
        side=abs(f.normal.y)<.65;tile=1 if side else tiles[i];ox=(tile%4)*.25;oy=(1-tile//4)*.5
        for li in f.loop_indices:
            p=m.vertices[m.loops[li].vertex_index].co
            u=(p.z+1.25)/2.5;v=(p.y+.047)/.094 if abs(f.normal.x)>.7 else (p.x+.23)/.46
            uv.data[li].uv=(ox+.006+.238*max(0,min(1,u)),oy+.009+.482*max(0,min(1,v)))
    # Subtle buckling in the plank itself. Camera sees broad bowed face and chipped edge,
    # but maximum world-space X/Z dimensions will remain original. No spikes.
    for v in m.vertices:
        x,y,z=v.co;t=(z+1.25)/2.5
        v.co.x += [.012,-.014,.016][i]*sin(2*pi*t)+[.007,.010,-.006][i]*sin(pi*t)
        v.co.y += [.019,-.020,.016][i]*sin(pi*t)+[.007,-.009,.012][i]*sin(2*pi*t)+.010*x/.23*sin(pi*t)
    lo=[min(v.co[k] for v in m.vertices) for k in range(3)];hi=[max(v.co[k] for v in m.vertices) for k in range(3)]
    targets=(.46,.12,2.50)
    for v in m.vertices:
        v.co=tuple((v.co[k]-(lo[k]+hi[k])/2)*targets[k]/(hi[k]-lo[k]) for k in range(3))
        v.co.z-=.019
    # Triangulate real splits and recalc normals. No giant nonplanar ngon in exported mesh.
    bm=bmesh.new();bm.from_mesh(m);bmesh.ops.triangulate(bm,faces=bm.faces[:]);bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(m);bm.free();m.update();m.calc_loop_triangles()
    # Broad planar split face clean shading, small bevel physically effective.
    return o
boards=[board(i) for i in range(3)]
# EXACT same approved actor_polish extraction bounds as NurserySplitToyBlocks_V2.
# Existing slat room cubes are upright/yaw-only: avoid borrowing baked tilted floor correction
# for another room. Reuse four real original FBX component geometries and UV unchanged.
before=set(bpy.data.objects);bpy.ops.import_scene.fbx(filepath=str(shared/'WoodBuildingBlocks/Model.fbx'));new=[o for o in bpy.data.objects if o not in before];orig=next(o for o in new if o.type=='MESH')
bpy.ops.object.select_all(action='DESELECT');orig.select_set(True);bpy.context.view_layer.objects.active=orig;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
shapes={'Blue':((.073,-.105,0),(.171,-.017,.110)),'Ochre':((-.174,.008,0),(-.076,.096,.098)),'Red':((-.064,-.135,0),(.034,-.047,.096)),'Green':((.026,.05,0),(.124,.138,.086))}
cores={}
for name,(lo,hi) in shapes.items():
    data=orig.data.copy();bm=bmesh.new();bm.from_mesh(data)
    kill=[v for v in bm.verts if not all(lo[i]-.00002<=v.co[i]<=hi[i]+.00002 for i in range(3))]
    bmesh.ops.delete(bm,geom=kill,context='VERTS');bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS');assert len(bm.faces)>0
    bm.to_mesh(data);bm.free();data.update()
    mn=[min(v.co[i] for v in data.vertices) for i in range(3)];mx=[max(v.co[i] for v in data.vertices) for i in range(3)]
    for v in data.vertices:
        for i,S in enumerate((.29,.31,.25)):v.co[i]=(v.co[i]-(mn[i]+mx[i])/2)/(mx[i]-mn[i])*S
        v.co.z-=.014 # old local Y=.14, original height .25; seat at .001, exact unchanged yaw/root.
    data.update();data.materials.clear();data.materials.append(toy)
    for f in data.polygons:f.material_index=0
    data.calc_loop_triangles();assert len(data.loop_triangles)==428
    o=bpy.data.objects.new('LegacyStageToyBlock_'+name,data);bpy.context.collection.objects.link(o);cores[name]=o
for o in new:bpy.data.objects.remove(o,do_unlink=True)
models=boards+list(cores.values())
for im in bpy.data.images:
    if im.filepath and im.size[0]>0:im.pack()
bpy.ops.wm.save_as_mainfile(filepath=str(out/'LegacyNurseryStage_Review.blend'))
# Compose exact six authored positions and each original yaw; each row retains its own original
# wide spacing. Existing original face prints and stands preview only, no source modification.
M=Matrix(((1,0,0),(0,0,-1),(0,1,0)))
def localquat(q):return Quaternion((q[3],q[0],-q[2],q[1])).normalized()
def physical(P):return M@Vector(P)
offset=Vector((0,-4.65,0))
rows=[t for t in placements['placements'] if t['name']=='Buckled puppet-stage slat']
rows.sort(key=lambda t:t['pos'][0])
blocks=[t for t in placements['placements'] if t['name']=='Tumbled toy block']
blocks.sort(key=lambda t:t['pos'][0])
assert len(rows)==len(blocks)==6
# One of each design per wing; not repeated identical blocks across the whole row.
variants=[2,0,1,0,2,1];colors=['Ochre','Green','Red','Blue','Ochre','Red']
instances=[]
def use(model,t,kind,variant):
    o=bpy.data.objects.new(kind+' '+str(t['pos'][0]),model.data);bpy.context.collection.objects.link(o);o.rotation_mode='QUATERNION';Qp=localquat(t['parentRot']);o.rotation_quaternion=Qp@localquat(t['rot']);o.location=Qp@physical(t['pos'])-offset
    assert t['scale']==([.46,2.5,.12] if kind=='slat' else [.29,.25,.31]),t
    return {'model':model.name,'kind':kind,'variant':variant,'transformId':t['transformId'],'filterId':t['filterId'],'rendererId':t['rendererId'],'pos':t['pos'],'rot':t['rot'],'scale':t['scale'],'previewWorldGround':min((o.matrix_world@v.co).z for v in o.data.vertices) if False else min((Qp@localquat(t['rot'])@v.co+o.location).z for v in o.data.vertices)}
for t,k in zip(rows,variants):instances.append(use(boards[k],t,'slat',k))
for t,k in zip(blocks,colors):instances.append(use(cores[k],t,'block',k))
for a in instances:assert abs(a['previewWorldGround']-.001)<.00001,a
for o in models:o.hide_render=True
# Original real native old room assets used only for contextual preview; no new edits to them.
oldPrint=simple_tex('Old original blank face print',repo/'Assets/_Game/Floors/ChildhoodII/SetDressing/Silver nitrate contact sheet.png')
oldStand=simple_tex('Old original Washed ash veneer stand',repo/'Assets/_Game/Floors/ChildhoodII/RoomSurfaces/Washed ash veneer.png')
names={
  '6bafdf47f8be15840a9b094bee954478':'Curled print mesh',
  'da733d49293befc4faf7e62a9873e166':'profile-0p18-0p15-0p32-0p11-0p89-6',
  'fa9dc3fe7a45b1b41990b53790c6dc2b':'profile-0p18-0p15-0p32-0p11-1p05-6',
  'a54500a8b66d9f540a29dd49cc8ed730':'profile-0p18-0p15-0p32-0p11-1p21-6'}
def native_mesh(key,mat):
    s=(repo/'Assets/_Game/Floors/ChildhoodII/SetDressing'/(names[key]+'.asset')).read_text(encoding='utf-8-sig')
    N=int(re.search(r'm_VertexCount: (\d+)',s)[1]);raw=bytes.fromhex(re.search(r'_typelessdata: ([0-9a-f]+)',s)[1]);ind=bytes.fromhex(re.search(r'm_IndexBuffer: ([0-9a-f]+)',s)[1]);stride=len(raw)//N;assert stride in [32,48]
    V=[];U=[]
    for i in range(N):
        a=struct.unpack_from('<%df'%(stride//4),raw,i*stride);V.append(physical(a[:3]));U.append(a[-2:])
    I=struct.unpack('<%dH'%(len(ind)//2),ind);F=[tuple(I[i:i+3]) for i in range(0,len(I),3)]
    d=bpy.data.meshes.new(names[key]);d.from_pydata(V,[],F);d.update();d.materials.append(mat);uv=d.uv_layers.new(name='SurfaceUV')
    for f in d.polygons:
        for i in f.loop_indices:uv.data[i].uv=U[d.loops[i].vertex_index]
    return d
ctx={}
for t in placements['placements']:
    if t['name'] not in ("Puppet's blank face",'Dented puppet mask stand'):continue
    key=t['meshGuid'];isface=t['name']=="Puppet's blank face"
    if key not in ctx:ctx[key]=native_mesh(key,oldPrint if isface else oldStand)
    o=bpy.data.objects.new('UNCHANGED LEGACY '+t['name'],ctx[key]);bpy.context.collection.objects.link(o);Qp=localquat(t['parentRot']);o.location=Qp@physical(t['pos'])-offset;o.rotation_mode='QUATERNION';o.rotation_quaternion=Qp@localquat(t['rot']);o.scale=(t['scale'][0],t['scale'][2],t['scale'][1])
stats=[]
for o in models:
    d=o.data;stats.append({'mesh':o.name,'tris':len(d.loop_triangles),'material':d.materials[0].name,'physicalLocalBounds':[[min(v.co[k] for v in d.vertices),max(v.co[k] for v in d.vertices)] for k in range(3)]})
(out/'legacy-stage-stats.json').write_text(json.dumps({'baseBlob':placements['blob'],'legacyOnly':True,'meshes':stats,'instances':instances,'sourceSharedArt':'Approved actor_polish WoodBuildingBlocks extracted four actual components; approved DetachedOakLeaf wood atlas','untouchedContext':['Puppet blank faces','Dented puppet mask stands','Frayed runner','Torn family photograph','Ripped hanging stage flats group'],'colliders':'none added or changed','reviewOffset':list(offset)},indent=2),encoding='utf8')
# Real Blender product group. Actual authored transforms, original context on neutral floor,
# not a Unity capture or new content for active procedural rooms.
def plain(n,c):
    m=bpy.data.materials.new(n);m.use_nodes=True;p=m.node_tree.nodes['Principled BSDF'];p.inputs['Base Color'].default_value=(*c,1);p.inputs['Roughness'].default_value=.87;return m
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,0));o=bpy.context.object;o.data.materials.append(plain('Review only charcoal floor',(.081,.091,.092)))
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=13;scene.cycles.use_denoising=True;scene.render.threads_mode='FIXED';scene.render.threads=2;scene.render.resolution_x=1500;scene.render.resolution_y=820;scene.render.resolution_percentage=100
world=bpy.data.worlds.new('Muted room');scene.world=world;world.use_nodes=True;world.node_tree.nodes['Background'].inputs['Color'].default_value=(.24,.26,.27,1);world.node_tree.nodes['Background'].inputs['Strength'].default_value=.38
def lamp(pos,e,c,size,target):
    bpy.ops.object.light_add(type='AREA',location=pos);o=bpy.context.object;o.data.energy=e;o.data.color=c;o.data.size=size;o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
lamp((4.8,5,5),700,(1,.82,.65),5.0,(4,0,1));lamp((-5.1,4.7,4.9),690,(.72,.84,1),5.1,(-4,0,1));lamp((0,-4,4.6),430,(.87,.91,1),6,(0,0,1))
bpy.ops.object.camera_add();cam=bpy.context.object;scene.camera=cam;cam.data.type='ORTHO'
for n,pos,scale,focus in [('LegacyNurseryStage_34',(3.7,10,5.3),12.4,(0,0,1.23)),('LegacyNurseryStage_52',(.8,8,1.15+math.hypot(.8,8)*math.tan(math.radians(52))),12.2,(0,0,1.15))]:
    cam.location=pos;cam.rotation_euler=(Vector(focus)-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=scale
    scene.render.filepath=str(out/(n+'.png'));bpy.ops.render.render(write_still=True)
print('COMPLETE',json.dumps(stats))
