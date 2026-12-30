import bpy,math,json,os
from pathlib import Path
from mathutils import Vector
p=Path(__file__).parent;base=Path(os.environ.get('FP_PROJECT_ROOT',str(p.parents[3])));art=base/'Assets/_Game/Art/Environment';enamel=base/'Assets/_Game/Resources/ChildhoodIFurniture/WallRadiator'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
def mat(name,tex=None,col=(.16,.16,.16,1),rough=.6,metal=0,emit=None):
 m=bpy.data.materials.new(name);m.use_nodes=True;n=m.node_tree.nodes;l=m.node_tree.links;b=next(x for x in n if x.type=='BSDF_PRINCIPLED');b.inputs['Base Color'].default_value=col;b.inputs['Roughness'].default_value=rough;b.inputs['Metallic'].default_value=metal
 if tex:
  t=n.new('ShaderNodeTexImage');t.image=bpy.data.images.load(str(tex),check_existing=True);t.image.pack();l.new(t.outputs['Color'],b.inputs['Base Color']);bn=n.new('ShaderNodeBump');bn.inputs['Strength'].default_value=.18;bn.inputs['Distance'].default_value=.0015;l.new(t.outputs['Color'],bn.inputs['Height']);l.new(bn.outputs['Normal'],b.inputs['Normal'])
 if emit:
  b.inputs['Emission Color'].default_value=emit;b.inputs['Emission Strength'].default_value=.25
 return m
oldmat=mat('Old household actual texture',art/'Childhood/Textures/Household.png');metal=mat('FPR_WallRadiator',enamel/'EnamelAlbedo.png',rough=.58,metal=.28);opal=mat('FP_Bulkhead_OpalGlass',col=(.51,.45,.32,1),rough=.42,metal=0,emit=(.72,.59,.37,1))
# Actual old fixture, intact world UVs, no invented geometry comparison.
before=set(bpy.data.objects);bpy.ops.import_scene.fbx(filepath=str(art/'Stage04/Architecture/BulkheadLight.fbx'));new=[o for o in bpy.data.objects if o not in before];o=next(o for o in new if o.type=='MESH');old=o.copy();old.data=o.data.copy();old.name='Old Bulkhead actual';bpy.context.collection.objects.link(old);old.parent=None;mx=o.matrix_world.copy();old.matrix_world.identity();old.data.transform(mx);old.data.materials[0]=oldmat
for o in new:bpy.data.objects.remove(o,do_unlink=True)
parts=[]
def mesh(name,verts,faces,material,region=(.57,.06,.94,.44),uv=None,smooth=True):
 m=bpy.data.meshes.new(name);m.from_pydata(verts,[],faces);m.update();o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o);m.materials.append(material);layer=m.uv_layers.new(name='SurfaceUV');u0,v0,u1,v1=region
 for j,f in enumerate(m.polygons):
  f.use_smooth=smooth
  for k,l in enumerate(f.loop_indices):
   a,b=uv[j][k] if uv else ((k%2),(j%19)/18);layer.data[l].uv=(u0+(u1-u0)*a,v0+(v1-v0)*b)
 parts.append(o);return o
# Oval die-cast body: real mounting flange always at back wall y=0, rim tapered
# around the frosted glass. Same overall width/height/depth as old model.
N=64;zc=.124
def oval(a,rx,rz):return (rx*math.copysign(abs(math.cos(a))**.77,math.cos(a)),zc+rz*math.copysign(abs(math.sin(a))**.77,math.sin(a)))
def rings(name,rows,region,material,capback=False):
 vs=[];fs=[];uv=[]
 for y,rx,rz in rows:
  for i in range(N):x,z=oval(2*math.pi*i/N,rx,rz);vs.append((x,y,z))
 for j in range(len(rows)-1):
  for i in range(N):k=(i+1)%N;fs.append((j*N+i,(j+1)*N+i,(j+1)*N+k,j*N+k));uv.append([(i/N,j/(len(rows)-1)),(i/N,(j+1)/(len(rows)-1)),((i+1)/N,(j+1)/(len(rows)-1)),((i+1)/N,j/(len(rows)-1))])
 if capback:fs.append(tuple(range(N)));uv.append([(0,0)]*N)
 return mesh(name,vs,fs,material,region,uv)
rings('Bolted back flange',[(0,.1635,.1175),(.006,.1665,.124),(.013,.1665,.124),(.025,.158,.116),(.040,.152,.110)],(.57,.06,.94,.44),metal,True)
rings('Cast enamel housing and inset lens seat',[(.027,.158,.116),(.049,.151,.108),(.070,.143,.102),(.081,.138,.098),(.083,.128,.088),(.071,.125,.085)],(.57,.06,.94,.44),metal)
# Real fluted convex glass dome, modeled rather than flat glowing image.
rx=.126;rz=.086;front=.148;baseY=.073;rs=[0.0001]+[i/18 for i in range(1,19)];vs=[];fs=[];uv=[]
for j,t in enumerate(rs):
 for i in range(N):
  a=2*math.pi*i/N;x,z=oval(a,rx*t,rz*t);ripple=.00165*(math.cos((x+.126)*math.pi*2/.012))*math.sin(math.pi*t)**.4;y=baseY+(front-baseY)*math.sqrt(max(0,1-t*t))+ripple;vs.append((x,y,z))
for j in range(len(rs)-1):
 for i in range(N):k=(i+1)%N;fs.append((j*N+i,j*N+k,(j+1)*N+k,(j+1)*N+i));uv.append([(i/N,j/18),((i+1)/N,j/18),((i+1)/N,(j+1)/18),(i/N,(j+1)/18)])
mesh('Convex fluted opal lens',vs,fs,opal,(0,0,1,1),uv)
# Curved protecting rods follow actual dome contour and anchor to metal rim.
def tube(name,path,radius,region=(.57,.06,.94,.44),sides=10):
 pts=[Vector(v) for v in path];vs=[];fs=[];uv=[]
 for j,c in enumerate(pts):
  t=(pts[min(j+1,len(pts)-1)]-pts[max(j-1,0)]).normalized();n=t.cross(Vector((0,1,0)))
  if n.length<.05:n=t.cross(Vector((0,0,1)))
  n.normalize();b=t.cross(n).normalized()
  for i in range(sides):a=2*math.pi*i/sides;vs.append(c+radius*(math.cos(a)*n+math.sin(a)*b))
 for j in range(len(pts)-1):
  for i in range(sides):k=(i+1)%sides;fs.append((j*sides+i,j*sides+k,(j+1)*sides+k,(j+1)*sides+i));uv.append([(i/sides,j/(len(pts)-1)),((i+1)/sides,j/(len(pts)-1)),((i+1)/sides,(j+1)/(len(pts)-1)),(i/sides,(j+1)/(len(pts)-1))])
 fs.append(tuple(reversed(range(sides))));uv.append([(0,0)]*sides);fs.append(tuple((len(pts)-1)*sides+i for i in range(sides)));uv.append([(1,1)]*sides);return mesh(name,vs,fs,metal,region,uv)
def domeY(x,z):
 r=(abs(x)/rx)**(2/.77)+(abs(z-zc)/rz)**(2/.77);return baseY+(front-baseY)*math.sqrt(max(0,1-r))
# 3 vertical enclosing ribs, a horizontal cross rail; clear cage silhouette.
for i,x in enumerate((-.073,0,.073)):
 zrange=.090*(max(.03,1-(abs(x)/.135)**(2/.77)))**(.77/2);path=[]
 for j in range(19):
  z=zc-zrange+2*zrange*j/18;y=domeY(x,z)+.0105
  if j in (0,18):y=.079
  path.append((x,y,z))
 tube('Curved protection rib '+str(i),path,.0063)
path=[]
for j in range(27):
 x=-.136+.272*j/26;path.append((x,.081 if j in (0,26) else domeY(x,zc)+.017,zc))
tube('Cross protection rail',path,.0065)
# Continuous rim wire directly on flange; short fastening bolts in cast bosses.
path=[]
for i in range(N+1):
 x,z=oval(2*math.pi*i/N,.135,.095);path.append((x,.085,z))
tube('Perimeter cage wire',path,.0057)
for i,(x,z) in enumerate(((-.149,.124),(.149,.124),(-.097,.026),(.097,.222))):
 tube('Retaining screw '+str(i),[(x,.031,z),(x,.044,z)],.0078,region=(.56,.60,.90,.88),sides=12)
 # actual screw slot dark relief, shallow cast groove visual only
 tube('Screw groove '+str(i),[(x-.0044,.0445,z),(x+.0044,.0445,z)],.00125)
# Molded back gland, tucked inside original silhouette.
tube('Sealed cable gland',[(0,.013,.008),(0,.038,.008)],.006,region=(.57,.06,.94,.44))
bpy.ops.object.select_all(action='DESELECT')
for o in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();model=bpy.context.object;model.name='BulkheadLight';model.data.name='BulkheadLight';model.data.calc_loop_triangles();vv=[model.matrix_world@v.co for v in model.data.vertices];bounds=[[min(v[i] for v in vv),max(v[i] for v in vv)] for i in range(3)]
assert bounds[0][0]>=-.16651 and bounds[0][1]<=.16651 and bounds[1][0]>=-.0001 and bounds[1][1]<=.17289 and bounds[2][0]>=-.0001 and bounds[2][1]<=.24801,bounds
bpy.ops.object.select_all(action='DESELECT');model.select_set(True);bpy.context.view_layer.objects.active=model;bpy.ops.export_scene.fbx(filepath=str(p/'BulkheadLight.fbx'),use_selection=True,object_types={'MESH'},axis_up='Y',axis_forward='-Z',apply_unit_scale=True,bake_anim=False)
(p/'model_audit.json').write_text(json.dumps({'source':'actual old FBX; original detailed caged fixture; reuse existing radiator enamel atlas, new small emissive opal lens material only','placements':['hall-clock','hall-clock-shape','sonya-window','storage-paper','storage-stacks'],'true_back_wall_y':0,'old_depth_m':.17288154,'blender_bounds':bounds,'triangles':len(model.data.loop_triangles),'materials':[m.name for m in model.data.materials],'front':'Blender positive Y same as original, native fit Unity -Z; existing authored Lights unchanged'},indent=2))
# Same mounting wall, actual 3/4 and 52-degree comparisons. New left, old right.
old.location.x-=.27;model.location.x+=.27
wall=mat('Neutral mounting surface',col=(.17,.155,.14,1),rough=.9);bpy.ops.mesh.primitive_cube_add(size=1,location=(0,-.041,.124));o=bpy.context.object;o.dimensions=(3,.08,1.3);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);o.data.materials.append(wall)
scene=bpy.context.scene;scene.world.color=(.26,.26,.26)
def area(n,pos,power,sz,col):
 bpy.ops.object.light_add(type='AREA',location=pos);o=bpy.context.object;o.name=n;o.data.energy=power;o.data.shape='DISK';o.data.size=sz;o.data.color=col;o.rotation_euler=(Vector((0,.07,.124))-o.location).to_track_quat('-Z','Y').to_euler()
area('Key',(0,1.6,1.4),75,1.4,(1,.89,.76));area('Fill',(-1.3,1.0,.6),44,1.2,(.78,.87,1));area('Rim',(1,.35,1.5),40,1.2,(.8,.85,1))
bpy.ops.object.camera_add();cam=bpy.context.object;scene.camera=cam;cam.data.type='ORTHO';scene.render.engine='CYCLES';scene.cycles.samples=16;scene.cycles.use_denoising=True;scene.render.threads_mode='FIXED';scene.render.threads=2;scene.render.resolution_x=1000;scene.render.resolution_y=720;scene.render.resolution_percentage=100;scene.view_settings.view_transform='AgX';scene.render.image_settings.file_format='PNG'
def view(n,az,el):
 a=math.radians(az);e=math.radians(el);target=Vector((0,.07,.124));cam.location=target+Vector((math.cos(a)*math.cos(e),math.sin(a)*math.cos(e),math.sin(e)))*2.1;cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=1.15;scene.render.filepath=str(p/(n+'.png'));bpy.ops.render.render(write_still=True)
bpy.ops.wm.save_as_mainfile(filepath=str(p/'BulkheadLight.blend'));view('Bulkhead_Original_New_ThreeQuarter',72,23);view('Bulkhead_Original_New_Game52',76,52)
print('BULKHEAD',bounds,len(model.data.loop_triangles))