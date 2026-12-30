import bpy, math, sys, os, random, json, re
from mathutils import Vector, Matrix, Quaternion
import numpy as np
from math import sin,cos,pi
out=sys.argv[sys.argv.index('--')+1];os.makedirs(out,exist_ok=True)
root=r'C:\Users\papamxzhet\FamilyPortrait'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
exec(open(os.path.join(out,'helpers.py'),encoding='utf-8').read())
# Weathered oiled timber, exposed cut end grain, and aged varnish for spindle details.
grain=mat('FP_Landing_WornTimber',(.40,.255,.145),.80,0,'wood')
dark=mat('FP_Landing_RiserWood',(.27,.17,.10),.84,0,'wood')
edge=mat('FP_Landing_RubbedNosing',(.50,.34,.20),.72,0,'wood')
railmat=mat('FP_Landing_OldVarnishedOak',(.33,.21,.115),.67,0,'wood')
metal=mat('FP_Landing_OxidisedFastener',(.29,.25,.19),.73,.55,'bare')
# Parse exact original room transforms and object IDs, retaining all original gameplay boxes.
pref=os.path.join(root,'Assets/_Game/Floors/ChildhoodII/Rooms/ch2-landing.prefab')
raw=open(pref,encoding='utf-8').read();blocks=re.split(r'(?m)^--- !u!',raw);maps={}
for i,b in enumerate(blocks):
    for name in ('Compressed landing tread','Bent stair baluster','Handrail out of line'):
        if 'm_Name: '+name+'\n' in b:
            t=blocks[i+1];pos=[float(x) for x in re.search(r'm_LocalPosition: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}',t).groups()]
            rot=[float(x) for x in re.search(r'm_LocalRotation: \{x: ([^,]+), y: ([^,]+), z: ([^,]+), w: ([^}]+)\}',t).groups()]
            scale=[float(x) for x in re.search(r'm_LocalScale: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}',t).groups()]
            maps.setdefault(name,[]).append({'pos':pos,'rot':rot,'scale':scale,'id':re.match(r'1 &(\d+)',b)[1]})
assert [len(maps[k]) for k in ('Compressed landing tread','Bent stair baluster','Handrail out of line')]==[6,4,1]
# Unity coordinates to Blender Z-up (right-handed local preview convention).
M=Matrix(((1,0,0),(0,0,-1),(0,1,0)))
origin=Vector((5.56,0,2.65)); report={}
def mat3(t):
    q=t['rot'];return Quaternion((q[3],q[0],q[1],q[2])).to_matrix()
def inv_world(t,p):
    x=mat3(t).transposed()@(Vector(p)-Vector(t['pos']))
    return M@Vector([x[i]/t['scale'][i] for i in range(3)])
def local_to_world(t,p):
    x=M.transposed()@Vector(p);return Vector(t['pos'])+mat3(t)@Vector([x[i]*t['scale'][i] for i in range(3)])
def assemble(o,t):
    o.location=M@(Vector(t['pos'])-origin);o.rotation_mode='QUATERNION';o.rotation_quaternion=(M@mat3(t)@M.transposed()).to_quaternion();o.scale=(t['scale'][0],t['scale'][2],t['scale'][1])
def collect(name,objs,normalize_scale=None):
    for o in objs:
        bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
        if o.type=='CURVE':bpy.ops.object.convert(target='MESH');o=bpy.context.object
        for md in list(o.modifiers):bpy.ops.object.modifier_apply(modifier=md.name)
        bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
        bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=1.15,island_margin=.008);bpy.ops.object.mode_set(mode='OBJECT')
        o.data.uv_layers.active.name='PropUV'
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:o.select_set(True)
    bpy.context.view_layer.objects.active=objs[0];bpy.ops.object.join();o=bpy.context.object
    bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR');o.name=name;o.data.name=name
    if normalize_scale:
        for v in o.data.vertices:
            for i in range(3):v.co[i]/=normalize_scale[i]
    return o
def tread(idx,t):
    L,H,D=t['scale'];board=.035
    objs=[]
    # Distinct horizontal wooden skin, real riser and a worn nosing lip contained in exact original extent.
    objs.append(box('Solid seasoned timber support',(0,0,-board*.5),(L-.007,D-.006,H-board),dark,.005))
    # Top planks running across the stair width; seams and rounded edges are genuine geometry.
    num=4
    for j in range(num):
        w=L/num
        x=-L/2+(j+.5)*w
        objs.append(box('Worn upper tread plank',(x,0,H/2-board*.48),(w-.003,D,board),grain if j else edge,.005))
    # Riser front in shallow segments, no added volume beyond legacy collider.
    front_x=-L/2+.009
    for j in range(3):
        y=-D/2+(j+.5)*D/3
        objs.append(box('Original footprint riser panel',(front_x,y,-board*.5),(.018,D/3-.004,H-board),dark,.002))
    # Seal side end grain; top seam ends have two visible old nails.
    for y in (-D/2+.011,D/2-.011):
        objs.append(box('Side timber cap',(0,y,-board*.5),(L-.010,.022,H-board),dark,.002))
    for y in (-D*.41,D*.41):
        objs.append(cyl('Sunken original tread nail',(-L/2+.082,y,H/2-.0007),.007,.0014,metal,'z',12))
    o=collect('LandingTread_%02d'%idx,objs,(L,D,H))
    # enforce collider-matching extent: the physical maximum height remains exactly half its scale
    for v in o.data.vertices:
        for i in range(3):v.co[i]=min(.5,max(-.5,v.co[i]))
    return o
# Actual highest step at a horizontal coordinate; samples across the foot ensure real support.
def support(x,z):
    heights=[]
    for t in maps['Compressed landing tread']:
        r=mat3(t).transposed()@(Vector((x,t['pos'][1],z))-Vector(t['pos']))
        if abs(r.x)<=t['scale'][0]/2-.006 and abs(r.z)<=t['scale'][2]/2-.006:heights.append(t['pos'][1]+t['scale'][1]/2)
    return max(heights) if heights else None
def foot_candidate(t):
    p=local_to_world(t,(0,0,-.5));c=[]
    # avoid any post standing in a corner where the step is a lower level on one side
    for dx in np.linspace(-.11,.12,24):
        for z in np.linspace(3.16,3.37,43):
            x=p.x+float(dx);z=float(z)
            h=[support(x+a,z+b) for a,b in [(0,0),(-.025,-.025),(-.025,.025),(.025,-.025),(.025,.025)]]
            if h[0] is not None and all(v is not None and abs(v-h[0])<.001 for v in h):
                score=abs(x-p.x)*1.5+abs(z-p.z)*4+abs(h[0]-p.y)*.65;c.append((score,x,h[0],z))
    assert c
    _,x,y,z=min(c);return Vector((x,y+.0005,z))
rt=maps['Handrail out of line'][0]
def top_attach(t):
    p=local_to_world(t,(0,0,.5))
    # Solve exact underface of the tilted original rail at top spindle world X.
    theta=math.radians(13); y=rt['pos'][1]+(p.x-rt['pos'][0])*math.tan(theta)-rt['scale'][1]*.5/math.cos(theta)
    return Vector((p.x,y+.002,rt['pos'][2]))
def baluster(idx,t):
    foot=foot_candidate(t);top=top_attach(t);N=24
    # Lathed spindle: square plinth/tenon, turned bulb profile, elegant shallow bend in memory.
    # Ring radii in world metres with square-to-round transitions.
    profiles=[(0,.034,1),(.025,.034,1),(.06,.029,.85),(.09,.020,0),(.15,.024,0),(.20,.029,0),(.25,.023,0),(.31,.016,0),(.40,.014,0),(.55,.015,0),(.66,.021,0),(.73,.026,0),(.78,.021,0),(.86,.018,0),(.91,.028,.6),(.96,.032,1),(1,.032,1)]
    vs=[];fs=[]
    for u,r,square in profiles:
        P=foot.lerp(top,u);P.x+=.025*sin(pi*u)*(-1 if idx%2 else 1);P.z+=.012*sin(pi*u)*(-1 if idx%2 else 1)
        for i in range(N):
            a=2*pi*i/N;x=cos(a);z=sin(a);scale=(1-square)+square/max(abs(x),abs(z));v=Vector((P.x+r*x*scale,P.y,P.z+r*z*scale));vs.append(tuple(inv_world(t,v)))
    for j in range(len(profiles)-1):
        for i in range(N):fs.append((j*N+i,j*N+(i+1)%N,(j+1)*N+(i+1)%N,(j+1)*N+i))
    fs.append(tuple(reversed(range(N))));fs.append(tuple(range((len(profiles)-1)*N,len(profiles)*N)))
    me=bpy.data.meshes.new('Bent turned spindle');me.from_pydata(vs,[],fs);me.update();o=bpy.data.objects.new('Bent turned spindle',me);bpy.context.collection.objects.link(o);me.materials.append(railmat)
    for f in me.polygons:f.use_smooth=f.index<len(fs)-2
    o=collect('LandingBaluster_%02d'%idx,[o]);report['support_%02d'%idx]={'foot_world':list(foot),'top_world':list(top),'base_surface':support(foot.x,foot.z)}
    return o
def handrail(t):
    L,H,D=t['scale']
    # Real ovoid handrail with a broad flat contact underside; worn rounded ends contained in old volume.
    vs=[];fs=[];N=24
    for x,s in [(-L/2,.87),(-L/2+.020,1),(-.26*L,1),(0,1),(.26*L,1),(L/2-.020,1),(L/2,.87)]:
        for i in range(N):
            a=2*pi*i/N
            y=(D/2)*cos(a)*s;z=(H/2)*sin(a)*s
            # flatten underface to seat the turned spindle and smooth rounded top
            z=max(z,-H*.5)
            vs.append((x,y,z))
    for j in range(6):
        for i in range(N):fs.append((j*N+i,j*N+(i+1)%N,(j+1)*N+(i+1)%N,(j+1)*N+i))
    fs.extend([tuple(reversed(range(N))),tuple(range(6*N,7*N))])
    me=bpy.data.meshes.new('Shaped handrail');me.from_pydata(vs,[],fs);me.update();o=bpy.data.objects.new('Shaped handrail',me);bpy.context.collection.objects.link(o);me.materials.append(railmat);bevel(o,.0016)
    for f in me.polygons:f.use_smooth=f.index<len(fs)-2
    return collect('LandingHandrail',[o],(L,D,H))
components=[]
for i,t in enumerate(maps['Compressed landing tread']):components.append((tread(i,t),t))
for i,t in enumerate(maps['Bent stair baluster']):components.append((baluster(i,t),t))
components.append((handrail(rt),rt))
# Export every component centered on original local pivot (natively normalized mesh).
for o,t in components:
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;o.data.calc_loop_triangles()
    report[o.name]={'triangles':len(o.data.loop_triangles),'materials':[m.name for m in o.data.materials],'bounds':[[min(v.co[i] for v in o.data.vertices),max(v.co[i] for v in o.data.vertices)] for i in range(3)],'original_transform':t}
    bpy.ops.export_scene.fbx(filepath=os.path.join(out,o.name+'.fbx'),use_selection=True,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',path_mode='COPY',embed_textures=False,add_leaf_bones=False)
for o,t in components:assemble(o,t)
open(os.path.join(out,'audit.json'),'w').write(json.dumps(report,indent=2))
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'LandingStairs.blend'))
# Grounded studio preview. The assembly uses exact mutually positioned original transformed local meshes.
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,0));g=bpy.context.object;m=bpy.data.materials.new('Studio');m.diffuse_color=(.17,.15,.125,1);g.data.materials.append(m)
bpy.context.scene.world.color=(.22,.22,.22)
def area(n,p,e,s,col):
    bpy.ops.object.light_add(type='AREA',location=p);l=bpy.context.object;l.name=n;l.data.energy=e;l.data.shape='DISK';l.data.size=s;l.data.color=col;l.rotation_euler=(Vector((0,0,.85))-l.location).to_track_quat('-Z','Y').to_euler()
area('Key',(-4,-5,5),700,5,(1,.89,.73));area('Fill',(3,3,4),400,4,(.76,.86,1))
bpy.ops.object.camera_add();cam=bpy.context.object;bpy.context.scene.camera=cam;cam.data.type='ORTHO';cam.data.ortho_scale=4.75
sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=16;sc.cycles.use_denoising=True;sc.render.threads_mode='FIXED';sc.render.threads=2;sc.render.resolution_x=1100;sc.render.resolution_y=820;sc.render.resolution_percentage=100
for name,az,el in [('LandingStairs_ThreeQuarter',-120,25),('LandingStairs_Game52',-112,52)]:
    a=math.radians(az);e=math.radians(el);target=Vector((0,0,.74));cam.location=target+Vector((cos(a)*cos(e),sin(a)*cos(e),sin(e)))*8;cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();sc.render.filepath=os.path.join(out,name+'.png');bpy.ops.render.render(write_still=True)
print('FP_LANDING',json.dumps({k:v for k,v in report.items() if k.startswith('support_')}))
