import bpy,bmesh,math,sys,json,numpy as np
from math import sin,cos,pi
from pathlib import Path
from mathutils import Vector,Matrix,Quaternion
out=Path(__file__).parent
repo=next(p for p in out.parents if (p/'Assets/_Game').is_dir())
oldRoot=repo/'Assets/_Game/Art/Environment/Childhood'
newRoot=repo/'Assets/_Game/Art/Environment/OpeningWallClock'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
bpy.context.preferences.filepaths.save_version=0
def material(n,rgba,roughness=.7):
    m=bpy.data.materials.new(n);m.use_nodes=True;m.diffuse_color=rgba;p=m.node_tree.nodes['Principled BSDF'];p.inputs['Base Color'].default_value=rgba;p.inputs['Roughness'].default_value=roughness;return m,p
def image_mat(n,path,roughness=.7):
    m,p=material(n,(1,1,1,1),roughness);t=m.node_tree.nodes.new('ShaderNodeTexImage');t.image=bpy.data.images.load(str(path));m.node_tree.links.new(t.outputs['Color'],p.inputs['Base Color']);return m,p,t
oldMat,oldbs,oldt=image_mat('Original Childhood Household atlas',oldRoot/'Textures/Household.png')
bodyMat,bs,al=image_mat('Reuse OpeningWallClock_Surface',newRoot/'OpeningWallClock_BaseColor.png',.7)
normal=bodyMat.node_tree.nodes.new('ShaderNodeTexImage');normal.image=bpy.data.images.load(str(newRoot/'OpeningWallClock_Normal.png'));normal.image.colorspace_settings.name='Non-Color'
norm=bodyMat.node_tree.nodes.new('ShaderNodeNormalMap');norm.inputs['Strength'].default_value=.86;bodyMat.node_tree.links.new(normal.outputs['Color'],norm.inputs['Color']);bodyMat.node_tree.links.new(norm.outputs[0],bs.inputs['Normal'])
mask=bodyMat.node_tree.nodes.new('ShaderNodeTexImage');mask.image=bpy.data.images.load(str(newRoot/'OpeningWallClock_Mask.png'));mask.image.colorspace_settings.name='Non-Color'
sep=bodyMat.node_tree.nodes.new('ShaderNodeSeparateColor');bodyMat.node_tree.links.new(mask.outputs['Color'],sep.inputs[0]);bodyMat.node_tree.links.new(sep.outputs[0],bs.inputs['Metallic'])
inv=bodyMat.node_tree.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;bodyMat.node_tree.links.new(mask.outputs['Alpha'],inv.inputs[1]);bodyMat.node_tree.links.new(inv.outputs[0],bs.inputs['Roughness'])
# Existing OpeningClock glass material is tinted alpha .055 with high smoothness.
# A low-alpha lit reflection preserves that look in the studio preview; no opaque cover.
glassMat,p=material('Reuse OpeningWallClock_Glass',(.90,.945,.95,.055),.115)
p.inputs['Alpha'].default_value=.055
# Create a NEW high-resolution physical dial retaining exactly the original tick-only motif.
# No numbers, lettering, added symbols, or change to the original stopped time.
# Original atlas contains painted short/long arrows at approximately -43° and +40°.
# Real hands from the approved opening clock will now carry those same angles.
N=1024
Y,X=np.mgrid[0:N,0:N].astype(np.float32);x=(X+.5-N/2)/(N/2);z=(Y+.5-N/2)/(N/2);r=np.sqrt(x*x+z*z)
rng=np.random.default_rng(26471)
cloud=.009*np.sin(7*x+1.9*z)+.011*np.sin(5.1*z-2*x)+.004*np.sin(21*x+13*z)
vignette=.028*np.clip((r-.55)/.45,0,1)**2
fiber=.004*rng.standard_normal((N,N))+.002*np.sin(53*x+22*z)
rgb=np.stack([.68+cloud+fiber-vignette,.635+cloud+fiber-vignette,.544+cloud+fiber-vignette],axis=2)
def paint(mask,ink,strength=1.):
    global rgb
    f=np.clip(mask*strength,0,1)[...,None];rgb=rgb*(1-f)+np.array(ink,dtype=np.float32)*f
# Original 12 hour marks, no minute numeral labels or Arabic numerals.
paint(np.clip((.004-np.abs(r-.865))/.003,0,1),(.28,.245,.19),.74)
for j in range(12):
    a=2*pi*j/12;s,c=sin(a),cos(a)
    along=x*s+z*c;across=x*c-z*s
    # Narrow clean blackened ink stroke, softened paper edge and realistic wear.
    stroke=np.minimum(np.minimum((along-.787)/.003,(.855-along)/.003),(.0095-np.abs(across))/.003)
    paint(np.clip(stroke,0,1),(.112,.101,.082),.92)
rgba=np.ones((N,N,4),dtype=np.float32);rgba[:,:,:3]=np.clip(rgb,0,1)
im=bpy.data.images.new('CH2 stopped clock original-style tick-only dial',width=N,height=N,alpha=True)
im.pixels.foreach_set(rgba.ravel());im.filepath_raw=str(out/'StoppedClockDial.png');im.file_format='PNG';im.save()
dialMat,dialbs=material('FPR_CH2_StoppedDial',(.68,.635,.544,1),.87)
t=dialMat.node_tree.nodes.new('ShaderNodeTexImage');t.image=im;dialMat.node_tree.links.new(t.outputs['Color'],dialbs.inputs['Base Color'])
# Inspect/use actual old and approved model assets, using only existing geometry.
def imported(path):
    before=set(bpy.data.objects);bpy.ops.import_scene.fbx(filepath=str(path));objs=[o for o in bpy.data.objects if o not in before and o.type=='MESH']
    for o in objs:
        mw=o.matrix_world.copy();o.parent=None;o.matrix_world=mw
        bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
        bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    return objs
old=imported(oldRoot/'Models/WallClock.fbx')[0]
old.name='Old 62-triangle WallClock, comparison only';old.data.materials.clear();old.data.materials.append(oldMat)
objs=imported(newRoot/'OpeningWallClock.fbx')
housing=next(o for o in objs if o.name.startswith('Housing'));glass=next(o for o in objs if o.name.startswith('Glass'))
for o in objs:
    if o not in [housing,glass]:bpy.data.objects.remove(o,do_unlink=True)
housing.name='CH2_StoppedClock_Housing';glass.name='CH2_StoppedClock_Glass';m=housing.data
housing.data.materials.clear();housing.data.materials.append(bodyMat);housing.data.materials.append(dialMat)
glass.data.materials.clear();glass.data.materials.append(glassMat)
# Discover the exact approved mesh components by welded position (UV seams are not component boundaries).
pts=[v.co.copy() for v in m.vertices];orig=list(range(len(pts)))
def find(i):
    while orig[i]!=i:orig[i]=orig[orig[i]];i=orig[i]
    return i
def union(a,b):
    a=find(a);b=find(b)
    if a!=b:orig[b]=a
seen={}
for i,v in enumerate(pts):
    key=tuple(round(x,6) for x in v)
    if key in seen:union(i,seen[key])
    else:seen[key]=i
for e in m.edges:union(*e.vertices)
comp={}
for p in m.polygons:comp.setdefault(find(p.vertices[0]),[]).append(p)
def bounds(pp):
    ids=set(i for p in pp for i in p.vertices);xyz=[m.vertices[j].co for j in ids];lo=[min(v[i] for v in xyz) for i in range(3)];hi=[max(v[i] for v in xyz) for i in range(3)]
    return ids,lo,hi
dial=[]
hands=[]
for pp in comp.values():
    ids,lo,hi=bounds(pp)
    if len(pp)==476 and abs(hi[0]-.206)<.0001 and abs(lo[1]+.0565)<.0001:dial=pp
    if len(pp)==62 and -.07<lo[1]<-.058 and hi[1]<-.058:hands.append((ids,lo,hi))
assert len(dial)==476 and len(hands)==2,(len(dial),len(hands))
for p in dial:
    p.material_index=1
    for l in p.loop_indices:
        v=m.vertices[m.loops[l].vertex_index].co;m.uv_layers.active.data[l].uv=(v.x/.412+.5,v.z/.412+.5)
# Move the two real hour/minute hands to the original stopped dial's measured directions.
handInfo=[]
hands.sort(key=lambda i:max((m.vertices[j].co.x**2+m.vertices[j].co.z**2)**.5 for j in i[0]))
for (ids,lo,hi),target in zip(hands,[-43.,40.]):
    far=max((m.vertices[j].co for j in ids),key=lambda p:p.x*p.x+p.z*p.z);current=math.degrees(math.atan2(far.x,far.z))
    R=Matrix.Rotation(math.radians(target-current),3,'Y')
    for j in ids:m.vertices[j].co=R@m.vertices[j].co
    handInfo.append({'sourceTipAngle':current,'targetLegacyAngle':target,'longestRadiusMeters':math.hypot(far.x,far.z)})
# Both actual quality models share exact .49 diameter. Fit only depth to the old WallClock
# envelope [-.02,+.055], and face +Y instead of Opening's -Y so orientation matches old art.
for o in [housing,glass]:
    for v in o.data.vertices:
        x,y,z=v.co;v.co=(-x,-.02+(-y+.029)*.075/.127,z)
    o.data.update();o.data.calc_loop_triangles()
allv=[v.co for o in [housing,glass] for v in o.data.vertices]
lo=[min(v[i] for v in allv) for i in range(3)];hi=[max(v[i] for v in allv) for i in range(3)]
assert all(abs(a-b)<.00001 for a,b in zip(lo,[-.245,-.02,-.245])) and all(abs(a-b)<.00001 for a,b in zip(hi,[.245,.055,.245]))
stats={'oldRoundClockEnvelopeBlender':[[ -.245,-.02,-.245],[.245,.055,.245]],'newRoundClockEnvelopeBlender':[lo,hi],
 'reusedHousingTriangles':len(housing.data.loop_triangles),'reusedGlassTriangles':len(glass.data.loop_triangles),'reusedBodyMaterialSlots':len(housing.data.materials),
 'dialDigits':0,'tickCount':12,'measuredLegacyHandAngles':handInfo,
 'authoredRoomPose':{'position':[6.3,2.65,5.54],'scale':[.76,1.33,.81],'rotation':[-.12186934,.99254614,0,0]}}
(out/'clock-stats.json').write_text(json.dumps(stats,indent=2),encoding='utf8')
for im1 in [al.image,normal.image,mask.image,im]:im1.pack()
# Save a clean editable adaptation with its actual original housing and glass components.
bpy.data.objects.remove(old,do_unlink=True)
bpy.ops.wm.save_as_mainfile(filepath=str(out/'StoppedClock_ReuseOpening.blend'))
# Compare the two real models on identical physical mount planes in this studio view.
old=imported(oldRoot/'Models/WallClock.fbx')[0];old.name='Actual old WallClock reference';old.data.materials.clear();old.data.materials.append(oldMat)
old.location=(-.37,0,.60);housing.location=(.37,0,.60);glass.location=(.37,0,.60)
def plain(n,c):
    m,p=material(n,(*c,1),.9);return m
bpy.ops.mesh.primitive_cube_add(size=1,location=(0,-.116,.62));wall=bpy.context.object;wall.dimensions=(2.7,.19,1.7);wall.data.materials.append(plain('Studio wall / mounting plane only',(.14,.16,.17)))
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=12;scene.cycles.use_denoising=True
scene.render.threads_mode='FIXED';scene.render.threads=2;scene.render.resolution_x=1140;scene.render.resolution_y=820;scene.render.resolution_percentage=100
world=bpy.data.worlds.new('Muted room');scene.world=world;world.use_nodes=True;world.node_tree.nodes['Background'].inputs['Color'].default_value=(.24,.26,.27,1);world.node_tree.nodes['Background'].inputs['Strength'].default_value=.4
def lamp(pos,e,c,size):
    bpy.ops.object.light_add(type='AREA',location=pos);o=bpy.context.object;o.data.energy=e;o.data.color=c;o.data.size=size;o.rotation_euler=(Vector((0,.03,.62))-o.location).to_track_quat('-Z','Y').to_euler()
lamp((1.7,2.8,2.8),245,(1,.85,.67),2.3);lamp((-1.7,2.3,1.9),200,(.66,.84,1),2.0);lamp((0,1.6,3.8),100,(.87,.91,1),2.0)
bpy.ops.object.camera_add();cam=bpy.context.object;scene.camera=cam;cam.data.type='ORTHO'
cam.location=(-1.5,4.0,1.65);cam.rotation_euler=(Vector((0,0,.60))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=1.48
scene.render.filepath=str(out/'StoppedClock_compare34.png');bpy.ops.render.render(write_still=True)
# Exact mounted pose: source front +Y -> Unity root +Z; root quaternion yaw/roll preserves
# old intentional ellipse. Studio wall at authored old rear contact, not a Unity capture.
old.hide_render=True;housing.hide_render=True;glass.hide_render=True
A=Matrix(((-1,0,0),(0,0,1),(0,1,0))) # physical old Blender x,y,z -> Unity local -x,z,y
C=Matrix(((1,0,0),(0,0,-1),(0,1,0))) # Unity room axes -> Blender studio axes
Q=Quaternion((0,-.12186934,.99254614,0));Q.normalize()
S=Matrix.Diagonal(Vector((.76,1.33,.81)))
M=C@Q.to_matrix()@S@A
for o in [housing,glass]:
    ob=bpy.data.objects.new(o.name+'_actual_room_pose',o.data.copy());bpy.context.collection.objects.link(ob)
    for v in ob.data.vertices:v.co=M@v.co
    ob.data.update();ob.location=(0,0,1.0)
wall.location=(0,-.1112,1.0);wall.dimensions=(1.9,.19,2.0) # rear face at -.0162
for name,pos,scale in [('StoppedClock_mounted34',(1.2,3.2,1.92),1.04),('StoppedClock_mounted52',(.30,2.2,1.0+math.hypot(.30,2.2)*math.tan(math.radians(52))),1.02)]:
    cam.location=pos;cam.rotation_euler=(Vector((0,0,1.0))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=scale
    scene.render.filepath=str(out/(name+'.png'));bpy.ops.render.render(write_still=True)
print('COMPLETE',stats)
