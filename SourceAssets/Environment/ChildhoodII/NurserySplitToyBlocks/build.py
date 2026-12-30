import bpy, math, sys, os, random, json, re, shutil, bmesh
from mathutils import Vector, Matrix, Quaternion
out=sys.argv[sys.argv.index('--')+1];os.makedirs(out,exist_ok=True)
root=r'C:\Users\papamxzhet\FamilyPortrait'
source=os.path.join(root,'Assets/_Game/Resources/ChildhoodIFurniture/WoodBuildingBlocks')
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
bpy.ops.import_scene.fbx(filepath=os.path.join(source,'Model.fbx'))
orig=next(x for x in bpy.context.scene.objects if x.type=='MESH')
bpy.ops.object.select_all(action='DESELECT');orig.select_set(True);bpy.context.view_layer.objects.active=orig;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
assert len(orig.data.uv_layers)>0
# Original real mesh geometry and full atlas UVs from approved first-floor FBX. No new texture/model provider.
for n in ('ToyLacquer.png','ToySurface.png'):shutil.copyfile(os.path.join(source,n),os.path.join(out,n))
mat=bpy.data.materials.new('FPR_WoodBuildingBlocks');mat.use_nodes=True;nt=mat.node_tree
p=next((x for x in nt.nodes if x.type=='BSDF_PRINCIPLED'),None) or nt.nodes.new('ShaderNodeBsdfPrincipled')
q=next((x for x in nt.nodes if x.type=='OUTPUT_MATERIAL'),None) or nt.nodes.new('ShaderNodeOutputMaterial')
nt.links.new(p.outputs['BSDF'],q.inputs['Surface'])
im=nt.nodes.new('ShaderNodeTexImage');im.image=bpy.data.images.load(os.path.join(out,'ToyLacquer.png'));im.image.pack();nt.links.new(im.outputs['Color'],p.inputs['Base Color'])
su=nt.nodes.new('ShaderNodeTexImage');su.image=bpy.data.images.load(os.path.join(out,'ToySurface.png'));su.image.colorspace_settings.name='Non-Color';su.image.pack();nt.links.new(su.outputs['Color'],p.inputs['Metallic'])
inv=nt.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;nt.links.new(su.outputs['Alpha'],inv.inputs[1]);nt.links.new(inv.outputs[0],p.inputs['Roughness'])
# Existing source bounding ranges from SourceAssets/ChildhoodIFurniture/WoodBuildingBlocks/make.py.
shapes={'Blue':((.073,-.105,0),(.171,-.017,.110)),'Ochre':((-.174,.008,0),(-.076,.096,.098)),'Red':((-.064,-.135,0),(.034,-.047,.096)),'Green':((.026,.05,0),(.124,.138,.086))}
cores={}
for name,(lo,hi) in shapes.items():
    data=orig.data.copy();bm=bmesh.new();bm.from_mesh(data)
    kill=[v for v in bm.verts if not all(lo[i]-.00002<=v.co[i]<=hi[i]+.00002 for i in range(3))]
    bmesh.ops.delete(bm,geom=kill,context='VERTS')
    bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS')
    assert len(bm.faces)>0
    bm.to_mesh(data);bm.free();data.update()
    # Removed roof from blue selection by original spatial bounds, retain only true cube component.
    # Normalize extracted geometry to exact unit bounds, no new faces added.
    mn=[min(v.co[i] for v in data.vertices) for i in range(3)];mx=[max(v.co[i] for v in data.vertices) for i in range(3)]
    for v in data.vertices:
        for i in range(3):v.co[i]=(v.co[i]-(mn[i]+mx[i])/2)/(mx[i]-mn[i])
    data.update();data.materials.clear();data.materials.append(mat)
    for f in data.polygons:f.material_index=0
    data.calc_loop_triangles();cores[name]=data
    print('EXTRACTED',name,len(data.vertices),len(data.loop_triangles))
bpy.data.objects.remove(orig,do_unlink=True)
# Exact existing eight decorative cube transforms and object IDs from nursery-after.
raw=open(os.path.join(root,'Assets/_Game/Floors/ChildhoodII/Rooms/ch2-nursery-after.prefab'),encoding='utf-8').read()
blocks=re.split(r'(?m)^--- !u!',raw);maps=[]
for i,x in enumerate(blocks):
    if 'm_Name: Split toy block\n' in x:
        t=blocks[i+1];pos=[float(v) for v in re.search(r'm_LocalPosition: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}',t).groups()]
        rot=[float(v) for v in re.search(r'm_LocalRotation: \{x: ([^,]+), y: ([^,]+), z: ([^,]+), w: ([^}]+)\}',t).groups()]
        scale=[float(v) for v in re.search(r'm_LocalScale: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}',t).groups()]
        maps.append({'pos':pos,'rot':rot,'scale':scale,'id':re.match(r'1 &(\d+)',x)[1]})
assert len(maps)==8
M=Matrix(((1,0,0),(0,0,-1),(0,1,0)))
def mat3(t):
    q=t['rot'];return Quaternion((q[3],q[0],q[1],q[2])).to_matrix()
def world(t,p):
    x=M.transposed()@Vector(p);return Vector(t['pos'])+mat3(t)@Vector([x[i]*t['scale'][i] for i in range(3)])
def local_delta(t,p):
    x=mat3(t).transposed()@Vector(p);return M@Vector([x[i]/t['scale'][i] for i in range(3)])
def assemble(o,t):
    o.location=M@Vector(t['pos']);o.rotation_mode='QUATERNION';o.rotation_quaternion=(M@mat3(t)@M.transposed()).to_quaternion()
    o.scale=(t['scale'][0],t['scale'][2],t['scale'][1])
colors=['Red','Blue','Ochre','Green','Red','Blue','Green','Ochre']
report={'source_model':'Assets/_Game/Resources/ChildhoodIFurniture/WoodBuildingBlocks/Model.fbx','source_material':'Assets/_Game/Resources/ChildhoodIFurniture/WoodBuildingBlocks/FPR_WoodBuildingBlocks.mat','room':'ch2-nursery-after','meshes':{}}
objs=[]
for i,(name,t) in enumerate(zip(colors,maps)):
    data=cores[name].copy();o=bpy.data.objects.new('SplitToyBlock_%02d'%i,data);bpy.context.collection.objects.link(o);data.name=o.name
    # Slight memory deformation of two corners from the real existing mesh, no new protrusion;
    # all other components remain exact scaled lacquer blocks. Keep body within original unit footprint.
    if i in (3,6):
        for v in data.vertices:
            if v.co.x>.2 and v.co.z>.2:v.co.x*=.98;v.co.z*=.985
    data.update()
    # Keep authored GameObject rotations, but settle the rigid visual on the nearest true support
    # face; existing exaggerated roll otherwise balances several cubes impossibly on corners.
    P=Vector(t['pos']);before=[world(t,v.co)-P for v in data.vertices]
    dirs=[mat3(t)@(M.transposed()@Vector((x,y,z))) for x,y,z in [(1,0,0),(-1,0,0),(0,1,0),(0,-1,0),(0,0,1),(0,0,-1)]]
    down=Vector((0,-1,0));normal=max(dirs,key=lambda d:d.dot(down));q=normal.rotation_difference(down)
    settled=[q@p for p in before]
    axes=[0,2]
    for j in axes:
        oldspan=max(v[j] for v in before)-min(v[j] for v in before)
        newspan=max(v[j] for v in settled)-min(v[j] for v in settled)
        # no increase of original XY footprint.
        factor=min(1.,oldspan/newspan)
        for v in settled:v[j]*=factor
    min_y=min(v.y+P.y for v in before);offset=.001-min(v.y+P.y for v in settled)
    for vertex,v in zip(data.vertices,settled):
        vertex.co=local_delta(t,(v.x,v.y+offset,v.z))
    data.update();data.calc_loop_triangles()

    post=min(world(t,v.co).y for v in data.vertices)
    assert abs(post-.001)<.00001
    report['meshes'][o.name]={'color':name,'triangles':len(data.loop_triangles),'material':'FPR_WoodBuildingBlocks','transform':t,'source_cube_unit_bounds':[[-.5,.5],[-.5,.5],[-.5,.5]],'world_ground_before':min_y,'world_ground_after':post,'grounding_delta_world_y':offset,'mesh_local_bounds':[[min(v.co[j] for v in data.vertices),max(v.co[j] for v in data.vertices)] for j in range(3)]}
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
    bpy.ops.export_scene.fbx(filepath=os.path.join(out,o.name+'.fbx'),use_selection=True,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',path_mode='COPY',embed_textures=False,add_leaf_bones=False)
    objs.append(o)
for o,t in zip(objs,maps):assemble(o,t)
open(os.path.join(out,'audit.json'),'w').write(json.dumps(report,indent=2))
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'NurserySplitToyBlocks.blend'))
# Grounded neutral studio, original layout preserved; close cameras on each cluster plus full 52° layout.
def previewmat(name,rgb,rough):
    m=bpy.data.materials.new(name);m.diffuse_color=(*rgb,1);m.use_nodes=True;nt=m.node_tree;p=next((x for x in nt.nodes if x.type=='BSDF_PRINCIPLED'),None) or nt.nodes.new('ShaderNodeBsdfPrincipled');q=next((x for x in nt.nodes if x.type=='OUTPUT_MATERIAL'),None) or nt.nodes.new('ShaderNodeOutputMaterial');nt.links.new(p.outputs['BSDF'],q.inputs['Surface']);p.inputs['Base Color'].default_value=(*rgb,1);p.inputs['Roughness'].default_value=rough;return m
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,0));bpy.context.object.data.materials.append(previewmat('Neutral floor',(.17,.145,.12),.88))
bpy.context.scene.world.color=(.22,.22,.22)
def area(n,p,e,s,col,target):
    bpy.ops.object.light_add(type='AREA',location=p);l=bpy.context.object;l.name=n;l.data.energy=e;l.data.shape='DISK';l.data.size=s;l.data.color=col;l.rotation_euler=(Vector(target)-l.location).to_track_quat('-Z','Y').to_euler()
area('Key right',(3,3,5),430,4,(1,.89,.73),(4.2,-2.4,.15));area('Key left',(-4,3,5),430,4,(1,.89,.73),(-3.7,-1.6,.15));area('Cool fill',(0,-6,5),500,5,(.77,.86,1),(0,-2,.15))
bpy.ops.object.camera_add();cam=bpy.context.object;bpy.context.scene.camera=cam;cam.data.type='ORTHO'
sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=12;sc.cycles.use_denoising=True;sc.render.threads_mode='FIXED';sc.render.threads=2;sc.render.resolution_percentage=100
def render(n,target,az,el,scale,w,h):
    a=math.radians(az);e=math.radians(el);target=Vector(target);cam.location=target+Vector((math.cos(a)*math.cos(e),math.sin(a)*math.cos(e),math.sin(e)))*12;cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=scale;sc.render.resolution_x=w;sc.render.resolution_y=h;sc.render.filepath=os.path.join(out,n+'.png');bpy.ops.render.render(write_still=True)
render('SplitToyBlocks_ThreeQuarter_Right',(4.20,-2.49,.12),65,28,3.35,1100,820)
render('SplitToyBlocks_ThreeQuarter_Left',(-3.70,-1.61,.12),65,28,.98,780,700)
render('SplitToyBlocks_Game52_All',(.73,-2.4,.07),85,52,10.30,1500,650)
print('FP_SPLIT_TOY_BLOCKS',json.dumps({k:{'color':v['color'],'ground_delta':v['grounding_delta_world_y'],'triangles':v['triangles']} for k,v in report['meshes'].items()}))
