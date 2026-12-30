import bpy, math, sys, os, random, json, re
from mathutils import Vector, Matrix, Quaternion
import numpy as np
from math import sin,cos,pi
out=sys.argv[sys.argv.index('--')+1]
root=r'C:\Users\papamxzhet\FamilyPortrait'
os.makedirs(out,exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
# Shared original procedural material/polygon tools; no dependency on prior output when running.
code=open(os.path.join(out,'helpers.py'),encoding='utf-8').read()
exec(code)
enamel=mat('FP_Kitchen_AgedCreamEnamel',(.58,.54,.42),.63,.18,'paint')
wood=mat('FP_Kitchen_ExposedWalnut',(.28,.17,.10),.84,0,'wood')
sage=mat('FP_Kitchen_FadedSage',(.25,.33,.28),.73,.19,'paint')
steel=mat('FP_Kitchen_DullSteel',(.43,.43,.38),.53,.61,'bare')
rubber=mat('FP_Kitchen_Gasket',(.069,.063,.055),.91,0,'bare')
ceramic=mat('FP_Kitchen_Ceramic',(.60,.54,.40),.45,.02,'bare')
def deselect():bpy.ops.object.select_all(action='DESELECT')
def collect(name,objs,fit=False):
    for o in objs:
        deselect();o.select_set(True);bpy.context.view_layer.objects.active=o
        if o.type=='CURVE':bpy.ops.object.convert(target='MESH');o=bpy.context.object
        for md in list(o.modifiers):bpy.ops.object.modifier_apply(modifier=md.name)
        bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
        bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=1.15,island_margin=.008);bpy.ops.object.mode_set(mode='OBJECT')
    deselect()
    for o in objs:o.select_set(True)
    bpy.context.view_layer.objects.active=objs[0];bpy.ops.object.join();o=bpy.context.object
    bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR');o.name=name;o.data.name=name
    if fit:
        mn=[min(v.co[i] for v in o.data.vertices) for i in range(3)];mx=[max(v.co[i] for v in o.data.vertices) for i in range(3)]
        for v in o.data.vertices:
            for i in range(3):v.co[i]=(v.co[i]-(mx[i]+mn[i])/2)/(mx[i]-mn[i])
    return o
def makewarped(name,x,y,z,w,d,h,material,phase):
    # bowed board, segmented and beveled; phase is deterministic.
    vs=[];fs=[]
    for i in range(9):
        t=i/8; zz=z-h/2+h*t
        bend=.027*sin(pi*t)*phase
        lean=.012*(t-.5)*phase
        for a,b in [(-1,-1),(1,-1),(1,1),(-1,1)]:vs.append((x+a*w/2+bend,y+b*d/2+lean,zz))
    for j in range(8):
        for i in range(4):fs.append((j*4+i,j*4+(i+1)%4,(j+1)*4+(i+1)%4,(j+1)*4+i))
    fs+=[(3,2,1,0),(32,33,34,35)]
    me=bpy.data.meshes.new(name);me.from_pydata(vs,[],fs);me.update();o=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(o);me.materials.append(material);bevel(o,.005);return o
def reuse(which):
    old=set(bpy.context.scene.objects);bpy.ops.import_scene.fbx(filepath=os.path.join(root,'Assets/_Game/Art/Environment/Stage04/Kenney',which+'.fbx'))
    o=next(x for x in bpy.context.scene.objects if x not in old and x.type=='MESH')
    # Reuse actual model topology, cabinet shell and recognizable handle/faucet geometry; assign new coordinated finish by normal/height rather than replacing geometry.
    bpy.context.view_layer.objects.active=o;deselect();o.select_set(True);bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    lo=[min(v.co[i] for v in o.data.vertices) for i in range(3)];hi=[max(v.co[i] for v in o.data.vertices) for i in range(3)]
    for v in o.data.vertices:
        x=(v.co.x-(hi[0]+lo[0])/2)/(hi[0]-lo[0]);y=(v.co.y-(hi[1]+lo[1])/2)/(hi[1]-lo[1]);z=(v.co.z-lo[2])/(hi[2]-lo[2])
        v.co=(x*.93,-y*.89-.015,z*.36-.48)
    import bmesh
    bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.reverse_faces(bm,faces=list(bm.faces));bm.to_mesh(o.data);bm.free();o.data.update()
    o.data.materials.clear()
    for m in (enamel,wood,steel,sage):o.data.materials.append(m)
    for f in o.data.polygons:
        c=sum((o.data.vertices[i].co for i in f.vertices),Vector())/len(f.vertices)
        f.material_index=2 if c.z>-.155 and which.endswith('Sink') else (1 if c.z>-.155 and f.normal.z>.7 else (0 if c.y>.13 and f.normal.y>.65 else 3))
    bevel(o,.002);return o
def cabinet(idx):
    objs=[reuse('KenneyKitchenSink' if idx==2 else 'KenneyKitchenDrawers')]
    for x in (-.46,.46):objs.append(makewarped('Bow warped pantry side',x,-.018,.16,.069,.94,.67,wood,(-1 if x<0 else 1)*(1 if idx%2 else -1)))
    objs.append(makewarped('Recessed plywood back',0,-.466,.17,.89,.038,.66,wood,.5))
    objs.append(box('Sagging top plank',(0,0,.472),(.99,.97,.048),sage,.008,-.012*(idx-2)))
    objs.append(box('Worn upper shelf',(0,-.032,.073),(.86,.82,.039),wood,.008,.02*(idx-2)))
    objs.append(box('Worn mid shelf',(0,-.037,.30),(.86,.82,.035),wood,.007,-.021*(idx-2)))
    for x in (-.448,.448):objs.append(makewarped('Worn enamel stile',x,.462,.17,.065,.044,.67,sage,(-1 if idx%2 else 1)))
    # one readable ceramic bowl or old pot, placed within the carcass footprint
    if idx in (1,3):
        objs.append(cyl('Stacked chipped enamel bowl',(0,-.065,.105),.18,.06,ceramic,'z',24))
        objs.append(cyl('Pot rim',(0,-.065,.138),.185,.018,steel,'z',24))
    return collect('WarpedKitchenCarcass_%02d'%idx,objs,True)
def door(idx):
    # thin physical enamel door with concave pressed panel; all details fit the original visual thickness.
    o=makewarped('Bent painted door slab',0,-.13,0,.96,.46,.99,enamel,(-1 if idx%2 else 1)*.43)
    objs=[o,makewarped('Raised inset panel',0,.125,0,.75,.30,.81,sage if idx in (1,4) else enamel,(-1 if idx%2 else 1)*.40)]
    for x in (-.41,.41):objs.append(makewarped('Pressed folded edge',x,.158,0,.036,.16,.94,steel,.24))
    for z in (-.44,.44):objs.append(box('Enamel raised rail',(0,.17,z),(.88,.14,.035),enamel,.009))
    sign=-1 if idx%2 else 1
    x=.31*sign
    objs.append(tube('Tarnished pull handle',[(x,.26,-.058),(x,.43,-.043),(x,.43,.043),(x,.26,.058)],.024,steel))
    for z in (-.058,.058):objs.append(box('Handle escutcheon',(x,.27,z),(.08,.17,.032),bakelite if 'bakelite' in globals() else rubber,.01))
    for z in (-.32,.32):objs.append(box('Old visible hinge',(-.455*sign,.14,z),(.09,.24,.10),steel,.008))
    return collect('LooseEnamelDoor_%02d'%idx,objs,True)
cabs=[];doors=[]
for i in range(5):cabs.append(cabinet(i));doors.append(door(i))
# Export normalized unit meshes independently; retain old transform/collider unmodified at assembly.
report={}
for o in cabs+doors:
    deselect();o.select_set(True);bpy.context.view_layer.objects.active=o
    o.data.calc_loop_triangles()
    report[o.name]={"triangles":len(o.data.loop_triangles),"materials":[m.name for m in o.data.materials],"unit_bounds":[[min(v.co[i] for v in o.data.vertices),max(v.co[i] for v in o.data.vertices)] for i in range(3)]}
    bpy.ops.export_scene.fbx(filepath=os.path.join(out,o.name+'.fbx'),use_selection=True,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',path_mode='COPY',embed_textures=False,add_leaf_bones=False)
# exact original room transforms converted for a grounded 5-unit assembly. Camera from front.
pref=os.path.join(root,'Assets/_Game/Floors/ChildhoodII/Rooms/ch2-sideways-kitchen.prefab');raw=open(pref,encoding='utf-8').read()
blocks=re.split(r'(?m)^--- !u!',raw);maps={}
for i,b in enumerate(blocks):
    if 'm_Name: Warped cabinet carcass' in b or 'm_Name: Loose enamel door' in b:
        name='cab' if 'm_Name: Warped cabinet carcass' in b else 'door'
        t=blocks[i+1];pos=[float(x) for x in re.search(r'm_LocalPosition: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}',t).groups()]
        rot=[float(x) for x in re.search(r'm_LocalRotation: \{x: ([^,]+), y: ([^,]+), z: ([^,]+), w: ([^}]+)\}',t).groups()]
        scale=[float(x) for x in re.search(r'm_LocalScale: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}',t).groups()]
        maps.setdefault(name,[]).append((pos,rot,scale))
M=Matrix(((1,0,0),(0,0,-1),(0,1,0)))
for name,objs in [('cab',cabs),('door',doors)]:
    for o,(pos,rot,scale) in zip(objs,maps[name]):
        o.location=M@Vector((pos[0]+4.46,pos[1],pos[2]-4.45));o.rotation_mode='QUATERNION';o.rotation_quaternion=(M@Quaternion((rot[3],rot[0],rot[1],rot[2])).to_matrix()@M.inverted()).to_quaternion();o.scale=(scale[0],scale[2],scale[1])
open(os.path.join(out,'audit.json'),'w').write(json.dumps({'mesh':report,'original_transforms':maps,'source_reused':['KenneyKitchenDrawers.fbx','KenneyKitchenSink.fbx']},indent=2))
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'SidewaysKitchen.blend'))
# Grounded neutral studio
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.005));g=bpy.context.object;g.name='Preview ground';m=bpy.data.materials.new('Studio');m.diffuse_color=(.17,.15,.125,1);g.data.materials.append(m)
bpy.context.scene.world.color=(.22,.22,.22)
def area(n,p,e,s,col):
    bpy.ops.object.light_add(type='AREA',location=p);l=bpy.context.object;l.name=n;l.data.energy=e;l.data.shape='DISK';l.data.size=s;l.data.color=col;l.rotation_euler=(Vector((0,0,1.4))-l.location).to_track_quat('-Z','Y').to_euler()
area('Key',(-4,5,7),1100,6,(1,.89,.73));area('Fill',(4,-2,5),620,4,(.76,.86,1))
bpy.ops.object.camera_add();cam=bpy.context.object;bpy.context.scene.camera=cam;cam.data.type='ORTHO';cam.data.ortho_scale=5.75
sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=16;sc.cycles.use_denoising=True;sc.render.threads_mode='FIXED';sc.render.threads=2;sc.render.resolution_x=1100;sc.render.resolution_y=820;sc.render.resolution_percentage=100
for name,az,el in [('SidewaysKitchen_ThreeQuarter',65,24),('SidewaysKitchen_Game52',75,52)]:
    a=math.radians(az);e=math.radians(el);target=Vector((0,.1,1.42));cam.location=target+Vector((cos(a)*cos(e),sin(a)*cos(e),sin(e)))*8;cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();sc.render.filepath=os.path.join(out,name+'.png');bpy.ops.render.render(write_still=True)
print('FP_SIDEWAYS_KITCHEN',json.dumps(report))
