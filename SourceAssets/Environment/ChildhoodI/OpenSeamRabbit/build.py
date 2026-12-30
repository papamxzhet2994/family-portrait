import bpy,math,json,os
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
p=Path(__file__).parent;base=Path(os.environ.get('FP_PROJECT_ROOT',str(p.parents[3])));res=base/'Assets/_Game/Resources/ChildhoodIFurniture/SockRabbit';art=base/'Assets/_Game/Art/Environment'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
def mat(name,tex=None,col=(.4,.4,.4,1),rough=.82):
 m=bpy.data.materials.new(name);m.use_nodes=True;n=m.node_tree.nodes;l=m.node_tree.links;b=next(x for x in n if x.type=='BSDF_PRINCIPLED');b.inputs['Base Color'].default_value=col;b.inputs['Roughness'].default_value=rough
 if tex:
  t=n.new('ShaderNodeTexImage');t.image=bpy.data.images.load(str(tex),check_existing=True);t.image.pack();l.new(t.outputs['Color'],b.inputs['Base Color'])
  # Low fabric weave bump, using original atlas value, not a new unrelated texture.
  bump=n.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.21;bump.inputs['Distance'].default_value=.002;l.new(t.outputs['Color'],bump.inputs['Height']);l.new(bump.outputs['Normal'],b.inputs['Normal'])
 return m
oldmat=mat('Original household actual',art/'Childhood/Textures/Household.png');cloth=mat('FPR_SockRabbit',res/'RabbitAlbedo.png')
def import_one(path):
 before=set(bpy.data.objects);bpy.ops.import_scene.fbx(filepath=str(path));new=[o for o in bpy.data.objects if o not in before];o=next(o for o in new if o.type=='MESH');q=o.copy();q.data=o.data.copy();q.name=o.name+' copy';bpy.context.collection.objects.link(q);q.parent=None;mx=o.matrix_world.copy();q.matrix_world.identity();q.data.transform(mx)
 for o in new:bpy.data.objects.remove(o,do_unlink=True)
 return q
old=import_one(art/'Stage04/Distortion/OpenSeamRabbit.fbx');old.data.materials[0]=oldmat
rabbit=import_one(res/'Model.fbx');rabbit.data.materials[0]=cloth
# Fit to exact original footprint and support. This is a normally shaped stuffed
# animal, not the twisted ellipsoids used in the old memory prop.
for v in rabbit.data.vertices:
 x,y,z=v.co;v.co.x=x*(.2820795327/.288)+.0145406656;v.co.y=(y+.086546108)*(.2099238113/.20630195)-.07798662;v.co.z=(z-.004999985)*(.4445479/.4905752935)+.004
 # Fold one soft ear slightly inward rather than deforming the entire silhouette.
 if v.co.z>.345 and v.co.x>.025:
  t=min(1.,max(0.,(v.co.z-.345)/.10));v.co.x-=.012*t*t;v.co.y+=.007*t*t;v.co.z-=.006*t*t
rabbverts=[v.co.copy() for v in rabbit.data.vertices];faces=[tuple(f.vertices) for f in rabbit.data.polygons];surface=BVHTree.FromPolygons(rabbverts,faces,all_triangles=False)
def sample(x,z,off=.001):
 loc,n,idx,d=surface.ray_cast(Vector((x,.4,z)),Vector((0,-1,0)),.7)
 if loc is None:return None
 return loc+n*off,n
# Mesh threads/cloth strip along actual stuffed belly surface, front positive Y.
# UVs sampled from original existing rabbit dark/tan woven squares.
new=[rabbit]
def make(name,verts,faces,region):
 m=bpy.data.meshes.new(name);m.from_pydata(verts,[],faces);m.update();o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o);m.materials.append(cloth);u=m.uv_layers.new(name='SurfaceUV');u0,v0,u1,v1=region
 for f in m.polygons:
  f.use_smooth=True
  for j,l in enumerate(f.loop_indices):u.data[l].uv=(u0+(u1-u0)*((j%2)),v0+(v1-v0)*((f.index%7)/6))
 new.append(o);return o
def tube(name,path,radius,region):
 if len(path)<2:return
 pts=[Vector(x) for x in path];vs=[];fs=[];N=7
 for j,c in enumerate(pts):
  t=(pts[min(j+1,len(pts)-1)]-pts[max(j-1,0)]).normalized();n=t.cross(Vector((0,0,1)))
  if n.length<.05:n=t.cross(Vector((0,1,0)))
  n.normalize();b=t.cross(n).normalized()
  for i in range(N):a=2*math.pi*i/N;vs.append(c+radius*(math.cos(a)*n+math.sin(a)*b))
 for j in range(len(pts)-1):
  for i in range(N):k=(i+1)%N;fs.append((j*N+i,j*N+k,(j+1)*N+k,(j+1)*N+i))
 fs.append(tuple(reversed(range(N))));fs.append(tuple((len(pts)-1)*N+i for i in range(N)));make(name,vs,fs,region)
# A small open seam off-center. Dark inner fabric strip, no exposed anatomy.
# Stitching crosses the actual curved surface and tucks into the original weave.
center=lambda z:.031+.009*math.sin((z-.105)*22)
zz=[.105+.012*i for i in range(10)];vv=[]
for z in zz:
 x=center(z);a=sample(x-.0033,z,.0008);b=sample(x+.0033,z,.0008)
 if a and b:vv.extend([a[0],b[0]])
if len(vv)>=12:make('Repaired open seam — shadowed fabric',vv,[(i,i+1,i+3,i+2) for i in range(0,len(vv)-2,2)],(.05,.70,.19,.88))
# Raised cream-colored thread stitches of irregular lengths; subtle fray at ends.
for i in range(8):
 z=.116+i*.013; x=center(z);pa=sample(x-.0075,z-.002,.0012);pb=sample(x+.0068,z+.0028,.0012);mid=sample(x,z,.0033)
 if pa and pb and mid:tube('Cotton cross-stitch %02d'%i,[pa[0],mid[0],pb[0]],.00115,(.73,.70,.88,.86))
# Short repaired tear at ear root, matching a hand-sewn sock toy rather than a monster.
for i in range(4):
 z=.355+i*.010;x=.058-.003*i;pa=sample(x-.004,z,.0009);pb=sample(x+.004,z+.003,.0009);mid=sample(x,z+.0015,.002)
 if pa and pb and mid:tube('Ear repair stitch %02d'%i,[pa[0],mid[0],pb[0]],.00085,(.08,.72,.19,.85))
# One actual textured mesh, shared original cloth atlas and no new textures/colliders.
bpy.ops.object.select_all(action='DESELECT')
for o in new:o.select_set(True)
bpy.context.view_layer.objects.active=rabbit;bpy.ops.object.join();rabbit=bpy.context.object;rabbit.name='OpenSeamRabbit';rabbit.data.name='OpenSeamRabbit';rabbit.data.calc_loop_triangles();vv=[rabbit.matrix_world@v.co for v in rabbit.data.vertices];bounds=[[min(v[i] for v in vv),max(v[i] for v in vv)] for i in range(3)]
assert bounds[0][0]>=-.12651 and bounds[0][1]<=.15559 and bounds[1][0]>=-.07800 and bounds[1][1]<=.13195 and bounds[2][0]>=.0039 and bounds[2][1]<=.44856,bounds
bpy.ops.object.select_all(action='DESELECT');rabbit.select_set(True);bpy.context.view_layer.objects.active=rabbit;bpy.ops.export_scene.fbx(filepath=str(p/'OpenSeamRabbit.fbx'),use_selection=True,object_types={'MESH'},axis_up='Y',axis_forward='-Z',apply_unit_scale=True,bake_anim=False)
(p/'model_audit.json').write_text(json.dumps({'source':'actual approved SockRabbit geometry & existing cloth atlas; genuine old OpenSeamRabbit FBX comparison','placements':['wardrobes','lost-corner','curse-faded-mirror','dinner-arena','mr-cuddles-arena','no-signal-arena'],'mattress_root_y':.571,'preserved_bottom_m':.004,'blender_bounds':bounds,'triangles':len(rabbit.data.loop_triangles),'materials':[m.name for m in rabbit.data.materials],'front':'Blender positive Y same as original, native fit Unity -Z'},indent=2))
old.location.x-=.27;rabbit.location.x+=.27
floor=mat('Review neutral floor',col=(.16,.14,.12,1),rough=.88);bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.0006));bpy.context.object.data.materials.append(floor)
scene=bpy.context.scene;scene.world.color=(.32,.32,.32)
def area(n,pos,power,sz,col):
 bpy.ops.object.light_add(type='AREA',location=pos);o=bpy.context.object;o.name=n;o.data.energy=power;o.data.shape='DISK';o.data.size=sz;o.data.color=col;o.rotation_euler=(Vector((0,0,.24))-o.location).to_track_quat('-Z','Y').to_euler()
area('Key',(0,2.4,2.6),130,2.1,(1,.86,.72));area('Fill',(-2.2,1.4,1.3),80,2,(.76,.86,1));area('Rim',(1,-2,2.0),110,1.8,(.8,.85,1))
bpy.ops.object.camera_add();cam=bpy.context.object;scene.camera=cam;cam.data.type='ORTHO';scene.render.engine='CYCLES';scene.cycles.samples=16;scene.cycles.use_denoising=True;scene.render.threads_mode='FIXED';scene.render.threads=2;scene.render.resolution_x=1000;scene.render.resolution_y=740;scene.render.resolution_percentage=100;scene.view_settings.view_transform='AgX';scene.render.image_settings.file_format='PNG'
def view(n,az,el):
 a=math.radians(az);e=math.radians(el);target=Vector((0,0,.22));cam.location=target+Vector((math.cos(a)*math.cos(e),math.sin(a)*math.cos(e),math.sin(e)))*3.2;cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=1.12;scene.render.filepath=str(p/(n+'.png'));bpy.ops.render.render(write_still=True)
bpy.ops.wm.save_as_mainfile(filepath=str(p/'OpenSeamRabbit.blend'));view('Rabbit_Original_New_ThreeQuarter',72,23);view('Rabbit_Original_New_Game52',76,52)
print('OPEN SEAM RABBIT',bounds,len(rabbit.data.loop_triangles))