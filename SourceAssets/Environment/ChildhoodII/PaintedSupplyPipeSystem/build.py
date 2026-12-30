import bpy, math, sys, os, random, json, re, shutil
from mathutils import Vector, Matrix, Quaternion
from math import sin,cos,pi
out=sys.argv[sys.argv.index('--')+1];os.makedirs(out,exist_ok=True)
root=r'C:\Users\papamxzhet\FamilyPortrait'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
# Reuse existing authored riser atlas and actual material characteristics, not the rectangular service shaft geometry.
source=os.path.join(root,'Assets/_Game/Resources/ChildhoodIServiceRiser')
for n in ('RiserAlbedo.png','RiserSurface.png'):shutil.copyfile(os.path.join(source,n),os.path.join(out,n))
mat=bpy.data.materials.new('FPR_ChildhoodIServiceRiser');mat.use_nodes=True;nt=mat.node_tree
p=next((x for x in nt.nodes if x.type=='BSDF_PRINCIPLED'),None) or nt.nodes.new('ShaderNodeBsdfPrincipled')
q=next((x for x in nt.nodes if x.type=='OUTPUT_MATERIAL'),None) or nt.nodes.new('ShaderNodeOutputMaterial')
nt.links.new(p.outputs['BSDF'],q.inputs['Surface'])
im=nt.nodes.new('ShaderNodeTexImage');im.image=bpy.data.images.load(os.path.join(out,'RiserAlbedo.png'));im.image.pack();nt.links.new(im.outputs['Color'],p.inputs['Base Color'])
su=nt.nodes.new('ShaderNodeTexImage');su.image=bpy.data.images.load(os.path.join(out,'RiserSurface.png'));su.image.colorspace_settings.name='Non-Color';su.image.pack();nt.links.new(su.outputs['Color'],p.inputs['Metallic'])
inv=nt.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;nt.links.new(su.outputs['Alpha'],inv.inputs[1]);nt.links.new(inv.outputs[0],p.inputs['Roughness'])
# Exact existing per-group transforms from both rooms. Three component archetypes.
maps={}
for room in ['ch2-landing','ch2-sideways-kitchen']:
    raw=open(os.path.join(root,'Assets/_Game/Floors/ChildhoodII/Rooms',room+'.prefab'),encoding='utf-8').read()
    b=re.split(r'(?m)^--- !u!',raw);d={}
    for i,x in enumerate(b):
        for name in ('Painted supply pipe','Old pipe collar','Low pipe return'):
            if 'm_Name: '+name+'\n' in x:
                t=b[i+1];pos=[float(v) for v in re.search(r'm_LocalPosition: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}',t).groups()]
                rot=[float(v) for v in re.search(r'm_LocalRotation: \{x: ([^,]+), y: ([^,]+), z: ([^,]+), w: ([^}]+)\}',t).groups()]
                scale=[float(v) for v in re.search(r'm_LocalScale: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}',t).groups()]
                d.setdefault(name,[]).append({'pos':pos,'rot':rot,'scale':scale,'id':re.match(r'1 &(\d+)',x)[1]})
    assert [len(d[k]) for k in ('Painted supply pipe','Old pipe collar','Low pipe return')]==[3,3,1]
    maps[room]=d
M=Matrix(((1,0,0),(0,0,-1),(0,1,0)))
def atlas(k,u,v):return ((k%2+.025+.95*u)/2,(1-k//2+.025+.95*v)/2)
def planar_uv(o,k):
    me=o.data;uv=me.uv_layers.new(name='SurfaceUV');mn=[min(v.co[i] for v in me.vertices) for i in range(3)];mx=[max(v.co[i] for v in me.vertices) for i in range(3)]
    for f in me.polygons:
        axis=max(range(3),key=lambda j:abs(f.normal[j]));a,b=[i for i in range(3) if i!=axis]
        for li in f.loop_indices:
            co=me.vertices[me.loops[li].vertex_index].co;aa=(co[a]-mn[a])/max(1e-8,mx[a]-mn[a]);bb=(co[b]-mn[b])/max(1e-8,mx[b]-mn[b]);uv.data[li].uv=atlas(k,aa,bb)
def mesh_profile(n,rings,axis='z',N=32,close=True):
    # rings are (axis-coordinate, radial X/Y scale, atlas tile). Continuous turned metal geometry.
    vs=[];fs=[];uvlist=[]
    for z,rx,ry,k in rings:
        for i in range(N):
            a=2*pi*i/N;x=rx*cos(a);y=ry*sin(a)
            vs.append((x,y,z) if axis=='z' else (z,y,x))
    for j in range(len(rings)-1):
        for i in range(N):
            ni=(i+1)%N;fs.append((j*N+i,j*N+ni,(j+1)*N+ni,(j+1)*N+i))
            k=rings[j][3];u0=i/N;u1=(i+1)/N;v0=j/(len(rings)-1);v1=(j+1)/(len(rings)-1);uvlist.append([atlas(k,u0,v0),atlas(k,u1,v0),atlas(k,u1,v1),atlas(k,u0,v1)])
    if close:
        fs += [tuple(reversed(range(N))),tuple(range((len(rings)-1)*N,len(rings)*N))]
        for cap in (rings[0][3],rings[-1][3]):uvlist.append([atlas(cap,.5+.48*cos(2*pi*i/N),.5+.48*sin(2*pi*i/N)) for i in range(N)])
    if axis=='x':fs=[tuple(reversed(f)) for f in fs];uvlist=[list(reversed(u)) for u in uvlist]
    me=bpy.data.meshes.new(n);me.from_pydata(vs,[],fs);me.update();o=bpy.data.objects.new(n,me);bpy.context.collection.objects.link(o);me.materials.append(mat)
    layer=me.uv_layers.new(name='SurfaceUV')
    for f,uv in zip(me.polygons,uvlist):
        f.use_smooth=len(f.vertices)==4
        for li,v in zip(f.loop_indices,uv):layer.data[li].uv=v
    return o
def box(n,loc,dimensions,k):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.name=n;o.dimensions=dimensions
    bpy.ops.object.transform_apply(location=True,rotation=False,scale=True)
    b=o.modifiers.new('Stamped metal edge','BEVEL');b.width=min(dimensions)*.18;b.segments=2
    bpy.ops.object.modifier_apply(modifier=b.name);o.data.materials.append(mat);planar_uv(o,k);return o
def bolt(n,loc,rad,depth,k):
    bpy.ops.mesh.primitive_cylinder_add(vertices=12,radius=rad,depth=depth,location=loc,rotation=(pi/2,0,0));o=bpy.context.object;o.name=n
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True);o.data.materials.append(mat);planar_uv(o,k);return o
def collect(n,objs,scale):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:o.select_set(True)
    bpy.context.view_layer.objects.active=objs[0]
    if len(objs)>1:bpy.ops.object.join()
    o=bpy.context.object;bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR');bpy.ops.object.transform_apply(location=True,rotation=True,scale=True);o.name=n;o.data.name=n
    for v in o.data.vertices:
        for i in range(3):v.co[i]/=scale[i]
    return o
# Original vertical radius is 0.0325 m, diameter < original cube. Short stepped unions at top/bottom
# and a slight reduction in length so the lower end sits against header rather than poking through.
piperings=[(-1.11,.031,.032,1),(-1.105,.032,.033,1),(-1.065,.032,.033,1),(-1.06,.0285,.029,1),(-1.025,.0285,.029,0),(-.98,.0285,.029,0),(.93,.0285,.029,0),(1.08,.0285,.029,0),(1.085,.032,.033,1),(1.17,.032,.033,1),(1.196,.031,.032,1)]
pipe=collect('PaintedSupplyPipe',[mesh_profile('Seamed aged vertical steel tube',piperings)],(.065,.067,2.4))
# Ring clamp with split flange face, mounting tab touching wall and brass bolt. Open ring (inner bore).
# profile runs around cross-section closed in radial plane without filling bore.
ring=[(-.033,.036,.038,2),(-.033,.047,.049,1),(-.026,.051,.052,1),(.025,.051,.052,1),(.033,.047,.049,1),(.033,.036,.038,2),(-.033,.036,.038,2)]
collarobjs=[mesh_profile('Pressed split-ring collar',ring,close=False)]
collarobjs+=[box('Wall mounting lug',(0,-.045,0),(.072,.022,.051),1),box('Split clamp tab',(.046,.008,0),(.016,.043,.045),1),bolt('Brass clamp screw',(.045,.033,0),.009,.013,3),box('Screw slot',(.045,.040,0),(.009,.0015,.0014),2)]
collar=collect('OldPipeCollar',collarobjs,(.105,.111,.07))
# Low return/header pipe (horizontal). Symmetric ends tolerate original negative X scale. Slight collar sleeves.
rr=[(-.848,.040,.037,1),(-.838,.041,.039,1),(-.785,.041,.039,1),(-.777,.035,.034,1),(-.76,.035,.034,0),(.76,.035,.034,0),(.777,.035,.034,1),(.785,.041,.039,1),(.838,.041,.039,1),(.848,.040,.037,1)]
retparts=[mesh_profile('Low horizontal return header',rr,axis='x')]
for x in (-.43,.57):
    rings=[(x-.022,.036,.034,2),(x-.022,.044,.043,1),(x+.022,.044,.043,1),(x+.022,.036,.034,2),(x-.022,.036,.034,2)]
    retparts.append(mesh_profile('Header wall support ring',rings,axis='x',close=False))
    retparts.append(box('Header mounting lug',(x,-.047,0),(.054,.021,.047),1))
    retparts.append(bolt('Header bracket brass screw',(x,.044,0),.007,.010,3))
ret=collect('LowPipeReturn',retparts,(1.7,.082,.087))
# Export three stand-alone archetypes with local normalized transforms. Actual materials reference existing resource atlas.
report={'source_material':'Assets/_Game/Resources/ChildhoodIServiceRiser/FPR_ChildhoodIServiceRiser.mat','rooms':maps,'meshes':{}}
for o in (pipe,collar,ret):
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;o.data.calc_loop_triangles()
    report['meshes'][o.name]={'bounds':[[min(v.co[i] for v in o.data.vertices),max(v.co[i] for v in o.data.vertices)] for i in range(3)],'triangles':len(o.data.loop_triangles),'materials':[m.name for m in o.data.materials]}
    bpy.ops.export_scene.fbx(filepath=os.path.join(out,o.name+'.fbx'),use_selection=True,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',path_mode='COPY',embed_textures=False,add_leaf_bones=False)
# Exact group preview from landing original transforms. Duplicates share mesh.
origin=Vector((5.65,0,5.43));d=maps['ch2-landing']
for n,base in [('Painted supply pipe',pipe),('Old pipe collar',collar),('Low pipe return',ret)]:
    for i,t in enumerate(d[n]):
        o=base if i==0 else base.copy()
        if i>0:bpy.context.collection.objects.link(o)
        o.location=M@(Vector(t['pos'])-origin);q=t['rot'];rot=Quaternion((q[3],q[0],q[1],q[2]));o.rotation_mode='QUATERNION';o.rotation_quaternion=(M@rot.to_matrix()@M.transposed()).to_quaternion()
        o.scale=(t['scale'][0],t['scale'][2],t['scale'][1])
open(os.path.join(out,'audit.json'),'w').write(json.dumps(report,indent=2))
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'PaintedSupplyPipeSystem.blend'))
# Context group on neutral plaster wall/floor: preview geometry only, not part of any export.
def previewmat(name,rgb,rough):
    m=bpy.data.materials.new(name);m.diffuse_color=(*rgb,1);m.use_nodes=True;nt=m.node_tree;p=next((x for x in nt.nodes if x.type=='BSDF_PRINCIPLED'),None) or nt.nodes.new('ShaderNodeBsdfPrincipled');q=next((x for x in nt.nodes if x.type=='OUTPUT_MATERIAL'),None) or nt.nodes.new('ShaderNodeOutputMaterial');nt.links.new(p.outputs['BSDF'],q.inputs['Surface']);p.inputs['Base Color'].default_value=(*rgb,1);p.inputs['Roughness'].default_value=rough;return m
bpy.ops.mesh.primitive_cube_add(size=1,location=(.0,-.111,1.43));o=bpy.context.object;o.dimensions=(3.3,.105,2.86);o.data.materials.append(previewmat('Plaster preview wall',(.25,.23,.19),.90))
bpy.ops.mesh.primitive_plane_add(size=20,location=(0,0,0));bpy.context.object.data.materials.append(previewmat('Neutral floor',(.14,.125,.11),.82))
bpy.context.scene.world.color=(.22,.22,.22)
def area(n,p,e,s,col):
    bpy.ops.object.light_add(type='AREA',location=p);l=bpy.context.object;l.name=n;l.data.energy=e;l.data.shape='DISK';l.data.size=s;l.data.color=col;l.rotation_euler=(Vector((.45,0,1.28))-l.location).to_track_quat('-Z','Y').to_euler()
area('Key',(-3,4,5),550,4,(1,.89,.73));area('Fill',(3,3,3),250,3,(.75,.85,1))
bpy.ops.object.camera_add();cam=bpy.context.object;bpy.context.scene.camera=cam;cam.data.type='ORTHO';cam.data.ortho_scale=3.45
sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=16;sc.cycles.use_denoising=True;sc.render.threads_mode='FIXED';sc.render.threads=2;sc.render.resolution_x=960;sc.render.resolution_y=820;sc.render.resolution_percentage=100
for name,az,el in [('PaintedSupplyPipeSystem_ThreeQuarter',65,24),('PaintedSupplyPipeSystem_Game52',75,52)]:
    a=math.radians(az);e=math.radians(el);target=Vector((0,.03,1.23));cam.location=target+Vector((cos(a)*cos(e),sin(a)*cos(e),sin(e)))*6;cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();sc.render.filepath=os.path.join(out,name+'.png');bpy.ops.render.render(write_still=True)
print('FP_PAINTED_PIPE',json.dumps(report['meshes']))
