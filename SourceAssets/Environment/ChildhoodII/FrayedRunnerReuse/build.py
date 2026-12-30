import bpy, math, sys, os, random, json, re
from mathutils import Vector
out=sys.argv[sys.argv.index('--')+1];os.makedirs(out,exist_ok=True)
root=r'C:\Users\papamxzhet\FamilyPortrait'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
def mkmat(name,albedo,normal=None,surface=None,rough=.75,tint=None):
    m=bpy.data.materials.new(name);m.use_nodes=True;nt=m.node_tree;p=next((x for x in nt.nodes if x.type=='BSDF_PRINCIPLED'),None) or nt.nodes.new('ShaderNodeBsdfPrincipled');q=next((x for x in nt.nodes if x.type=='OUTPUT_MATERIAL'),None) or nt.nodes.new('ShaderNodeOutputMaterial')
    nt.links.new(p.outputs['BSDF'],q.inputs['Surface']);p.inputs['Roughness'].default_value=rough
    tex=nt.nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(albedo);tex.image.pack()
    if tint:
        mix=nt.nodes.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=1;mix.inputs[2].default_value=(*tint,1);nt.links.new(tex.outputs['Color'],mix.inputs[1]);nt.links.new(mix.outputs['Color'],p.inputs['Base Color'])
    else:nt.links.new(tex.outputs['Color'],p.inputs['Base Color'])
    if normal:
        ntex=nt.nodes.new('ShaderNodeTexImage');ntex.image=bpy.data.images.load(normal);ntex.image.colorspace_settings.name='Non-Color';ntex.image.pack();node=nt.nodes.new('ShaderNodeNormalMap');node.inputs['Strength'].default_value=.6;nt.links.new(ntex.outputs['Color'],node.inputs['Color']);nt.links.new(node.outputs['Normal'],p.inputs['Normal'])
    if surface:
        st=nt.nodes.new('ShaderNodeTexImage');st.image=bpy.data.images.load(surface);st.image.colorspace_settings.name='Non-Color';st.image.pack();nt.links.new(st.outputs['Color'],p.inputs['Metallic']);inv=nt.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;nt.links.new(st.outputs['Alpha'],inv.inputs[1]);nt.links.new(inv.outputs[0],p.inputs['Roughness'])
    return m
entry=os.path.join(root,'Assets/_Game/Resources/ChildhoodIFurniture/EntryRunner')
living=os.path.join(root,'Assets/_Game/Resources/ChildhoodIFurniture/LivingRoomRug')
m1=mkmat('FP_EntryRunner_Cloth',os.path.join(entry,'RunnerShell.png'),os.path.join(entry,'RunnerNormal.png'),rough=.83)
m2=mkmat('FPR_LivingRoomRug',os.path.join(living,'RugAlbedo.png'),os.path.join(living,'RugNormal.png'),os.path.join(living,'RugSurface.png'),rough=.86)
# Lightweight color-only variants. Keep original approved first-floor materials and image maps unchanged.
tints={'BlueGray':(.20,.75,1.00),'SageGreen':(.23,1.00,.61)}
tintmats={}
for base in (m1,m2):
    for tone,tint in tints.items():
        clone=base.copy();clone.name=('FP_CH2_EntryRunner_' if base==m1 else 'FP_CH2_LivingRoomRug_')+tone
        nt=clone.node_tree;bs=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED');inp=bs.inputs['Base Color'];old=inp.links[0].from_socket
        mix=nt.nodes.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=1;mix.inputs[2].default_value=(*tint,1)
        nt.links.new(old,mix.inputs[1]);nt.links.new(mix.outputs['Color'],inp)
        tintmats[(base.name,tone)]=clone

oldgray=mkmat('Original moth-eaten rug',os.path.join(root,'Assets/_Game/Floors/ChildhoodII/Materials/Moth-eaten rug.png'),rough=.88,tint=(.76,.80,.83))
oldgreen=mkmat('Original threadbare green fabric',os.path.join(root,'Assets/_Game/Floors/ChildhoodII/RoomSurfaces/Threadbare green fabric.png'),rough=.20)
def import_original(path,mat):
    old=set(bpy.context.scene.objects);bpy.ops.import_scene.fbx(filepath=path)
    o=next(x for x in bpy.context.scene.objects if x not in old and x.type=='MESH')
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    data=o.data.copy();data.materials.clear();data.materials.append(mat)
    for f in data.polygons:f.material_index=0
    bpy.data.objects.remove(o,do_unlink=True);return data
d1=import_original(os.path.join(entry,'Model.fbx'),m1);d2=import_original(os.path.join(living,'Model.fbx'),m2)
def normalize(name,data,rotate=False):
    data=data.copy();data.name=name
    if rotate:
        for v in data.vertices:v.co.x,v.co.y=-v.co.y,v.co.x
    lo=[min(v.co[i] for v in data.vertices) for i in range(3)];hi=[max(v.co[i] for v in data.vertices) for i in range(3)]
    for v in data.vertices:
        for i in range(3):v.co[i]=(v.co[i]-(lo[i]+hi[i])/2)/(hi[i]-lo[i])
    if name=='FrayedRunnerLong':
        oldjoin=1.558/(hi[1]-lo[1]);newjoin=.478
        for v in data.vertices:
            y=v.co.y;u=abs(y);v.co.y=math.copysign(u*newjoin/oldjoin if u<=oldjoin else newjoin+(u-oldjoin)*(.5-newjoin)/(.5-oldjoin),y)
    data.update();o=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(o)
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
    bpy.ops.export_scene.fbx(filepath=os.path.join(out,name+'.fbx'),use_selection=True,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',path_mode='COPY',embed_textures=False,add_leaf_bones=False)
    data.calc_loop_triangles();info={'source_bounds':[lo,hi],'triangles':len(data.loop_triangles),'material':data.materials[0].name,'normalized_bounds':[[min(v.co[i] for v in data.vertices),max(v.co[i] for v in data.vertices)] for i in range(3)],'uv_layers':len(data.uv_layers)}
    bpy.data.objects.remove(o,do_unlink=True);return data,info
adapt={};reps={}
for name,data,rot in [('FrayedRunnerLong',d1,False),('FrayedRugHorizontal',d2,False)]:
    adapt[name],reps[name]=normalize(name,data,rot)
# Read exact original positions/scales/material profile. Three true long runner uses; four true wide rug uses.
rooms=['ch2-crooked-gallery','ch2-landing','ch2-linen-canyon','ch2-empty-stage','ch2-nursery-after','ch2-nursery-stage','ch2-unclaimed-gifts']
entries=[]
for i,room in enumerate(rooms):
    raw=open(os.path.join(root,'Assets/_Game/Floors/ChildhoodII/Rooms',room+'.prefab'),encoding='utf-8').read()
    b=re.split(r'(?m)^--- !u!',raw)
    for j,x in enumerate(b):
        if 'm_Name: Frayed runner\n' in x:
            t=b[j+1];pos=[float(v) for v in re.search(r'm_LocalPosition: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}',t).groups()]
            rot=[float(v) for v in re.search(r'm_LocalRotation: \{x: ([^,]+), y: ([^,]+), z: ([^,]+), w: ([^}]+)\}',t).groups()]
            scale=[float(v) for v in re.search(r'm_LocalScale: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}',t).groups()]
            guid=re.search(r'm_Materials:\n  - \{fileID: 2100000, guid: ([a-f0-9]{32})',b[j+3])[1]
            name='FrayedRunnerLong' if i<3 else 'FrayedRugHorizontal'
            entries.append({'room':room,'id':re.match(r'1 &(\d+)',x)[1],'pos':pos,'rot':rot,'scale':scale,'old_material_guid':guid,'new_mesh':name})
assert len(entries)==7
open(os.path.join(out,'audit.json'),'w').write(json.dumps({'meshes':reps,'placements':entries,'tints':{m.name:list(tints[k[1]]) for k,m in tintmats.items()}},indent=2))
# Build studio comparison with original solid flat cube and exact old texture. No gameplay geometry is exported here.
def oldcube(n,loc,scale,guid):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.name=n+' original';o.scale=scale
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    o.data.materials.append(oldgray if guid=='72183f2b28b75a39d3afc677734b2b0c' else oldgreen)
    uv=o.data.uv_layers.active
    for f in o.data.polygons:
        for li in f.loop_indices:
            v=o.data.vertices[o.data.loops[li].vertex_index].co;uv.data[li].uv=(v.x/scale[0]+.5,v.y/scale[1]+.5)
    return o
def newrug(n,loc,scale,data,guid):
    o=bpy.data.objects.new(n+' reuse',data);bpy.context.collection.objects.link(o);o.location=loc;o.scale=scale;tone='BlueGray' if guid=='72183f2b28b75a39d3afc677734b2b0c' else 'SageGreen';o.material_slots[0].link='OBJECT';o.material_slots[0].material=tintmats[(data.materials[0].name,tone)];return o
def solid(name,col):
    m=bpy.data.materials.new(name);m.diffuse_color=(*col,1);return m
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.0005));bpy.context.object.data.materials.append(solid('Studio floor',(.22,.19,.16)))
bpy.context.scene.world.color=(.22,.22,.22)
def area(n,p,e,s,col):
    bpy.ops.object.light_add(type='AREA',location=p);l=bpy.context.object;l.name=n;l.data.energy=e;l.data.shape='DISK';l.data.size=s;l.data.color=col;l.rotation_euler=(Vector((0,0,0))-l.location).to_track_quat('-Z','Y').to_euler()
area('Key',(-5,7,10),1100,8,(1,.89,.73));area('Fill',(5,-5,9),820,8,(.76,.86,1))
bpy.ops.object.camera_add();cam=bpy.context.object;bpy.context.scene.camera=cam;cam.data.type='ORTHO'
sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=8;sc.cycles.use_denoising=True;sc.render.threads_mode='FIXED';sc.render.threads=2;sc.render.resolution_percentage=100
# Text labels lie on floor, separate comparison staging only.
labelmat=solid('Label',(.035,.025,.018));labelmat.use_nodes=True;nt=labelmat.node_tree;lp=next((x for x in nt.nodes if x.type=='BSDF_PRINCIPLED'),None) or nt.nodes.new('ShaderNodeBsdfPrincipled');lq=next((x for x in nt.nodes if x.type=='OUTPUT_MATERIAL'),None) or nt.nodes.new('ShaderNodeOutputMaterial');nt.links.new(lp.outputs['BSDF'],lq.inputs['Surface']);lp.inputs['Base Color'].default_value=(.025,.018,.012,1);lp.inputs['Roughness'].default_value=1
def label(txt,loc,size=.15):
    c=bpy.data.curves.new(txt,'FONT');c.body=txt;c.size=size;c.align_x='CENTER';c.align_y='CENTER';o=bpy.data.objects.new(txt,c);bpy.context.collection.objects.link(o);o.location=loc;c.materials.append(labelmat);return o
def render(n,target,az,el,scale,w,h):
    a=math.radians(az);e=math.radians(el);target=Vector(target);cam.location=target+Vector((math.cos(a)*math.cos(e),math.sin(a)*math.cos(e),math.sin(e)))*24;cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=scale;sc.render.resolution_x=w;sc.render.resolution_y=h;sc.render.filepath=os.path.join(out,n+'.png');bpy.ops.render.render(write_still=True)
def clear(objs):
    for o in objs:bpy.data.objects.remove(o,do_unlink=True)
def pair(e,x,y):
    W,H,D=e['scale'];scale=(W,D,H);z=e['pos'][1]
    # comparison stage offset deliberately separate; actual sizes and 19mm height retained
    gap=.26
    c1=x-W/2-gap/2;c2=x+W/2+gap/2
    objs=[oldcube(e['room'],(c1,y,z),scale,e['old_material_guid']),newrug(e['room'],(c2,y,z),scale,adapt[e['new_mesh']],e['old_material_guid'])]
    objs.extend([label(e['room'][4:]+f'  {W:.2f} x {D:.2f} m',(x,y-D/2-.31,.01),.16),label('OLD',(c1,y+D/2+.24,.01),.15),label('REUSE',(c2,y+D/2+.24,.01),.15)])
    return objs
objs=[]
# three long old/new pairs with actual 2.02x6, 1.25x4.2, .97x6.21 sizes
for e,x in zip(entries[:3],[-3.40,.45,3.55]):objs+=pair(e,x,0)
render('RunnerReuse_Narrow52',(-.12,0,0),-90,52,11.8,1500,900)
clear(objs);objs=[]
# four broad old/new pairs in 2 rows, same actual size as original rooms
for i,e in enumerate(entries[3:]):
    x=-3.9 if i%2==0 else 3.9;y=2.45 if i<2 else -2.45;objs+=pair(e,x,y)
render('RunnerReuse_Broad52',(0,0,0),-90,52,15.5,1500,950)
clear(objs);objs=pair(entries[1],0,0)
render('RunnerReuse_LandingDetail3Quarter',(0,0,0),-65,34,5.75,1100,900)
# save Blender preview scene only; underlying normalized source meshes are provided separately.
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'FrayedRunnerReuse.blend'))
print('FP_RUNNER_REUSE',json.dumps(reps))
