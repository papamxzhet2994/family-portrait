import bpy, sys, struct, zlib, math
from pathlib import Path
from mathutils import Vector
import numpy as np
from math import sin,cos,pi
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
W,H=1536,1024;tw,th=W//4,H//2
rng=np.random.default_rng(1967);y,x=np.mgrid[0:th,0:tw];u=x/(tw-1);v=y/(th-1)
al=np.zeros((H,W,4),np.uint8);su=np.zeros_like(al)
def png(path,im):
 def chunk(a,b):return struct.pack('!I',len(b))+a+b+struct.pack('!I',zlib.crc32(a+b)&0xffffffff)
 path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('!2I5B',W,H,8,6,0,0,0))+chunk(b'IDAT',zlib.compress(b''.join(b'\x00'+row.tobytes() for row in im),7))+chunk(b'IEND',b''))
def blend(c,col,mask):
 mask=np.clip(mask,0,1);return c*(1-mask[...,None])+np.array(col)[None,None,:]*mask[...,None]
def oval(a,b,rx,ry):return np.exp(-2*((u-a)/rx)**2-2*((v-b)/ry)**2)
def organic(k):return np.sin(12*u+2*np.sin(10*v)+k)*np.cos(8*v+k)+.46*np.sin(57*u+19*v+k)+.20*np.sin(79*u-31*v)
# Old desaturated workshop-green paint, darker stamped lid, black gasket, tarnished brass, galvanized steel, Bakelite, raw oxide, faded trim.
for k,(rgb,me,sm) in enumerate([((99,118,99),.03,.41),((64,78,71),.06,.43),((36,39,34),.02,.25),((129,103,62),.65,.50),((123,128,119),.78,.51),((52,45,34),.02,.30),((108,66,40),.28,.35),((125,137,112),.04,.42)]):
 w=organic(k)*4+rng.normal(0,1.9,(th,tw));c=np.array(rgb)[None,None,:]+w[...,None]
 rough=np.full((th,tw),sm)+organic(k)*.025;metal=np.full((th,tw),me)
 if k in (0,1,7):
  # Edge corrosion accumulated in rolled sheet steel and around carrying handle.
  edge=np.exp(-((u-.04)/.065)**2)+.62*np.exp(-((u-.96)/.063)**2)+.85*np.exp(-((v-.95)/.075)**2)+.29*np.exp(-((v-.045)/.045)**2)
  c=blend(c,(70,49,26),edge*.32);rough-=edge*.10
  wear=.49*oval(.12,.83,.18,.22)+.39*oval(.81,.91,.17,.15)+.25*oval(.89,.20,.14,.12)+.19*oval(.35,.34,.23,.17)
  wear*=.58+.42*np.sin(21*u+15*v+2*k)**2
  c=blend(c,(146,143,112),wear*.65);rough+=wear*.12
  stain=.28*oval(.68,.74,.18,.19)+.17*oval(.38,.87,.13,.11)
  c=blend(c,(59,47,28),stain*(.6+.4*np.cos(49*u+17*v)))
  for j in range(24 if k==1 else 14):
   a,b=rng.uniform(.09,.91,2);length=rng.uniform(.018,.11);slope=rng.uniform(-1.5,1.5)
   line=(abs(u-a)<length)*np.exp(-((v-b-slope*(u-a)-.006*np.sin(25*u+j))/.0032)**2)
   c=blend(c,(52,43,29),line*rng.uniform(.3,.66))
   shine=(abs(u-a)<length)*np.exp(-((v-b-slope*(u-a)-.0037)/.0019)**2)
   c=blend(c,(172,168,132),shine*.36)
  # small chipped surfaces expose oxide border and bare edges, not uniform noise.
  for j in range(34):
   side=int(rng.integers(0,4))
   if side==0:a,b=rng.uniform(.018,.09),rng.uniform(.08,.92)
   elif side==1:a,b=rng.uniform(.91,.982),rng.uniform(.08,.92)
   elif side==2:a,b=rng.uniform(.08,.92),rng.uniform(.018,.075)
   else:a,b=rng.uniform(.08,.92),rng.uniform(.925,.982)
   rx,ry=rng.uniform(.0034,.012),rng.uniform(.0026,.008);d=((u-a)/rx)**2+((v-b)/ry)**2+.21*np.sin(645*u+247*v+j)
   border=np.clip((1-d)*2.1,0,1)*.68;inside=np.clip((.55-d)*2.5,0,1)*.72
   c=blend(c,(94,51,24),border);c=blend(c,(142,141,118),inside);metal=np.maximum(metal,inside*.48)
  # Larger isolated dents in paint by latches/edge, with irregular warm oxidation.
  for a,b,rx,ry in [(.14,.20,.024,.012),(.80,.86,.021,.015),(.77,.33,.014,.021),(.30,.91,.022,.011)]:
   d=((u-a)/rx)**2+((v-b)/ry)**2+.29*np.sin(341*u+227*v)+.14*np.sin(587*u-97*v)
   chipped=np.clip((.65-d)*2.6,0,1)*.77;oxide=np.clip((1.28-d)*2.2,0,1)*.68
   c=blend(c,(105,61,29),oxide);c=blend(c,(147,144,122),chipped);metal=np.maximum(metal,chipped*.45);rough-=oxide*.15
  # Lid was used as work surface: larger rubbed hand marks by handle and a dry abrasion patch.
  if k==1:
   c=blend(c,(129,125,98),.35*oval(.52,.61,.24,.14)*(.53+.47*np.sin(28*u+21*v)**2))
   c=blend(c,(62,49,31),.30*oval(.78,.28,.18,.14)*(.50+.50*np.cos(38*u+23*v)**2))
 elif k==3 or k==4:
  c+=np.sin(v*620)[...,None]*2.8
  patina=.39*oval(.10,.83,.17,.18)+.30*oval(.92,.24,.14,.22)+.16*oval(.46,.51,.28,.14)
  c=blend(c,(82,67,44),patina);rough-=patina*.27
 elif k==5:
  c=blend(c,(100,82,57),.22*np.exp(-((v-.12)/.12)**2)*(.5+.5*np.sin(25*u)**2))
 iy=k//4*th;ix=k%4*tw
 al[iy:iy+th,ix:ix+tw,:3]=np.clip(c,0,255);al[iy:iy+th,ix:ix+tw,3]=255
 su[iy:iy+th,ix:ix+tw,:3]=np.clip(metal[...,None]*255,0,255)
 su[iy:iy+th,ix:ix+tw,3]=np.clip(rough*255,0,255)
png(out/'ToolboxAlbedo.png',al);png(out/'ToolboxSurface.png',su)
mat=bpy.data.materials.new('FPR_MetalToolbox');mat.use_nodes=True
p=mat.node_tree.nodes.get('Principled BSDF');L=mat.node_tree.links
im=mat.node_tree.nodes.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'ToolboxAlbedo.png'));L.new(im.outputs['Color'],p.inputs['Base Color'])
su=mat.node_tree.nodes.new('ShaderNodeTexImage');su.image=bpy.data.images.load(str(out/'ToolboxSurface.png'));su.image.colorspace_settings.name='Non-Color';L.new(su.outputs['Color'],p.inputs['Metallic'])
inv=mat.node_tree.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;L.new(su.outputs['Alpha'],inv.inputs[1]);L.new(inv.outputs[0],p.inputs['Roughness'])
parts=[]
def finish(o,n,k):
 o.name=n;o.data.materials.append(mat);parts.append((o,k));return o
def box(n,loc,ds,k,bev=.008,seg=3,taper=0):
 bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.dimensions=ds;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 if taper:
  for vt in o.data.vertices:
   t=(vt.co.z+ds[2]*.5)/ds[2];s=1-taper*(1-t);vt.co.x*=s;vt.co.y*=s
 m=o.modifiers.new('rolled sheet-metal corners','BEVEL');m.width=min(bev,min(ds)*.45);m.segments=seg;m.limit_method='ANGLE';bpy.ops.object.modifier_apply(modifier=m.name)
 for f in o.data.polygons:f.use_smooth=True
 m=o.modifiers.new('weighted casing normals','WEIGHTED_NORMAL');bpy.ops.object.modifier_apply(modifier=m.name)
 return finish(o,n,k)
def tube(n,pts,radius,k,sides=10,oval=1.0):
 v=[];f=[];count=len(pts)
 for i,p in enumerate(pts):
  pp=Vector(p);t=(Vector(pts[min(i+1,count-1)])-Vector(pts[max(0,i-1)])).normalized()
  ref=Vector((0,1,0));a=t.cross(ref)
  if a.length<.05:a=t.cross(Vector((1,0,0)))
  a.normalize();b=t.cross(a)
  for j in range(sides):v.append(pp+radius*(cos(2*pi*j/sides)*a+oval*sin(2*pi*j/sides)*b))
 for i in range(count-1):
  for j in range(sides):a=i*sides+j;b=i*sides+(j+1)%sides;f.append((a,b,b+sides,a+sides))
 f.extend([tuple(reversed(range(sides))),tuple((count-1)*sides+j for j in range(sides))])
 m=bpy.data.meshes.new(n);m.from_pydata(v,[],f);m.update();o=bpy.data.objects.new(n,m);bpy.context.collection.objects.link(o)
 for p in m.polygons:p.use_smooth=len(p.vertices)==4
 return finish(o,n,k)
def rivet(n,x,y,z,k,r=.004,axis='y'):
 bpy.ops.mesh.primitive_uv_sphere_add(segments=8,ring_count=4,radius=r,location=(x,y,z));o=bpy.context.object;o.scale=(1,.43,1) if axis=='y' else (1,1,.43);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 for f in o.data.polygons:f.use_smooth=True
 return finish(o,n,k)
# Original closed toolbox, long X, latch front +Y, dark rolled lip and body in worn sage enamel.
box('pressed green steel lower chest',(0,-.003,.087),(.445,.207,.172),0,.017,5,taper=.026)
box('rolled bottom flange',(0,-.003,.012),(.430,.198,.020),0,.007,3)
# Distinct seam and real cover, not a featureless cube. Lid overlaps the chest by its folded rim.
box('black compressed lid seal',(0,-.001,.164),(.446,.207,.013),2,.008,3)
box('folded charcoal steel lid rim',(0,0,.178),(.461,.218,.032),1,.012,4)
box('slightly crowned stamped metal cover',(0,0,.196),(.451,.210,.030),1,.013,5)
# Top panel is pressed into two broad, shallow ridges, not covered in random junk.
for y in [-.062,.062]:
 box('long raised stamped lid reinforcement',(0,y,.210),(.353,.019,.009),1,.004,3)
# Subtle reinforced ribs on front and back faces, painted steel and rolled edge.
for s in [-1,1]:
 for z in [.051,.115]:
  box('pressed chest side strength rib',(0,s*.101-.003,z),(.332,.011,.011),0,.004,3)
# Back piano-hinge leaves and barrel (within old back bound).
for x in [-.145,.145]:
 box('aged rear hinge backing plate',(x,-.100,.158),(.074,.010,.030),4,.003,2)
 tube('short cylindrical steel hinge barrel',[(x-.035,-.106,.169),(x+.035,-.106,.169)],.006,4,10)
# Two heavy metal latch clasps bridging the old lid and box upper lip.
for x in [-.151,.151]:
 box('aged brass latch mounting plate',(x,.107,.136),(.060,.014,.059),3,.007,3)
 box('dark inner latch plate',(x,.117,.141),(.044,.008,.040),2,.004,2)
 box('pressed spring latch tongue',(x,.124,.155),(.041,.011,.058),3,.005,3)
 box('latch folded lower release lip',(x,.129,.128),(.038,.006,.014),4,.003,2)
 box('upper latch keeper on lid',(x,.110,.184),(.051,.018,.019),4,.004,3)
 for dx in [-.021,.021]:rivet('small latch mounting rivet',x+dx,.122,.119,4,.004)
# Carry handle: two metal saddles/arms with old black Bakelite raised grip in the original slot.
for x in [-.095,.095]:
 box('thick handle mounting plate',(x,0,.213),(.046,.052,.010),4,.005,3)
 tube('folded steel handle hinge',[(x,-.017,.222),(x,.017,.222)],.008,4,10)
 for y in [-.018,.018]:rivet('old handle mounting rivet',x,y,.221,3,.0045,'z')
pts=[(-.095,0,.221),(-.093,0,.233),(-.087,0,.242),(-.073,0,.246),(-.05,0,.246),(0,0,.246),(.05,0,.246),(.073,0,.246),(.087,0,.242),(.093,0,.233),(.095,0,.221)]
tube('genuine raised carry handle steel bow',pts,.0085,4,12)
tube('worn black handle grip',[(-.070,0,.246),(-.060,0,.247),(-.035,0,.247),(0,0,.247),(.035,0,.247),(.060,0,.247),(.070,0,.246)],.013,5,12,1.06)
# Exact asymmetric legacy AABB and zero pivot; old toolbox is one solid closed object.
for o,k in parts:
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
allv=[v.co for o,k in parts for v in o.data.vertices]
mn=[min(v[i] for v in allv) for i in range(3)];mx=[max(v[i] for v in allv) for i in range(3)]
lo=[-.2305,-.108999967575,.000999985728];hi=[.2305,.131500035524,.258363753557]
for o,k in parts:
 m=o.data
 for vt in m.vertices:
  for a in range(3):vt.co[a]=lo[a]+(vt.co[a]-mn[a])*(hi[a]-lo[a])/(mx[a]-mn[a])
 m.update()
 while m.uv_layers:m.uv_layers.remove(m.uv_layers[0])
 uv=m.uv_layers.new(name='SurfaceUV');mn1=[min(v.co[i] for v in m.vertices) for i in range(3)];mx1=[max(v.co[i] for v in m.vertices) for i in range(3)]
 for f in m.polygons:
  axis=max(range(3),key=lambda j:abs(f.normal[j]));a,b=[i for i in range(3) if i!=axis]
  for li in f.loop_indices:
   co=m.vertices[m.loops[li].vertex_index].co;aa=(co[a]-mn1[a])/max(1e-8,mx1[a]-mn1[a]);bb=(co[b]-mn1[b])/max(1e-8,mx1[b]-mn1[b])
   uv.data[li].uv=((k%4+.02+.96*aa)/4,(1-k//4+.02+.96*bb)/2)
bpy.ops.object.select_all(action='DESELECT')
for o,k in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_MetalToolbox'
m=o.modifiers.new('game triangles','TRIANGULATE');m.keep_custom_normals=True;bpy.ops.object.modifier_apply(modifier=m.name)
o.data.calc_loop_triangles();print('TRIS',len(o.data.loop_triangles),'minArea',min(t.area for t in o.data.loop_triangles),'bounds',[[min(v.co[k] for v in o.data.vertices) for k in range(3)],[max(v.co[k] for v in o.data.vertices) for k in range(3)]])
assert min(t.area for t in o.data.loop_triangles)>1e-12
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
# Neutral studio: authentic authored model, not Unity gameplay.
def solid(name,col,rough):
 m=bpy.data.materials.new(name);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*col,1);p.inputs['Roughness'].default_value=rough;return m
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.003));bpy.context.object.data.materials.append(solid('warm charcoal studio',(.072,.086,.092),.81))
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=20;scene.cycles.use_denoising=True;scene.render.threads_mode='FIXED';scene.render.threads=2
scene.render.resolution_x=600;scene.render.resolution_y=600;scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new('Neutral studio');scene.world.use_nodes=True;scene.world.node_tree.nodes.get('Background').inputs[0].default_value=(.24,.24,.24,1);scene.world.node_tree.nodes.get('Background').inputs[1].default_value=.45
def area(name,loc,energy,col,size):
 d=bpy.data.lights.new(name,'AREA');d.energy=energy;d.color=col;d.size=size;o=bpy.data.objects.new(name,d);scene.collection.objects.link(o);o.location=loc;o.rotation_euler=(Vector((0,0,.12))-o.location).to_track_quat('-Z','Y').to_euler()
area('warm key',(2.4,3.8,4),410,(1,.85,.67),3);area('cool side',(-3,1,2.4),260,(.54,.72,1),2.6);area('top rim',(0,-2.5,4),420,(.86,.94,1),2)
data=bpy.data.cameras.new('Preview');cam=bpy.data.objects.new('Preview',data);scene.collection.objects.link(cam);scene.camera=cam
for name,loc,aim,lens in [('Toolbox_3quarter',(.57,.90,.48),(0,0,.128),62),('Toolbox_gameplay',(.48,.75,1.24),(0,0,.12),76)]:
 cam.location=loc;cam.rotation_euler=(Vector(aim)-cam.location).to_track_quat('-Z','Y').to_euler();data.lens=lens;scene.render.filepath=str(out.parent/(name+'.png'));bpy.ops.render.render(write_still=True)
print('COMPLETE')
