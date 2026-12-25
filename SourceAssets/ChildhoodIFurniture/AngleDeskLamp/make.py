"""Vintage articulated metal desk lamp, preserve old pose/opening axis and light anchor."""
import bpy,sys,math,bmesh
from mathutils import Vector
from pathlib import Path
out=Path(sys.argv[-1]);bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_AngleDeskLamp');parts=[]
def finish(o,zone,meta=None,bevel=0):
 bpy.context.view_layer.objects.active=o;o.select_set(True)
 if bevel:
  mod=o.modifiers.new('pressed softened metal','BEVEL');mod.width=bevel;mod.segments=2;mod.limit_method='ANGLE';mod.angle_limit=.25;bpy.ops.object.modifier_apply(modifier=mod.name)
 for p in o.data.polygons:p.use_smooth=True
 if bevel:
  mod=o.modifiers.new('weighted normals','WEIGHTED_NORMAL');mod.keep_sharp=True;bpy.ops.object.modifier_apply(modifier=mod.name)
 o.data.materials.append(mat);o.select_set(False);parts.append((o,zone,meta));return o
def mesh(name,v,f,zone,meta=None):
 m=bpy.data.meshes.new(name);m.from_pydata(v,[],f);m.update()
 bm=bmesh.new();bm.from_mesh(m);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(m);bm.free()
 o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o);return finish(o,zone,meta)
# arbitrary axis lathe, separate true ring profiles
def lathe(name,profile,zone,origin=(0,0,0),axis=(0,0,1),n=40,closed=False,facezones=None):
 origin=Vector(origin);axis=Vector(axis).normalized();a=Vector((1,0,0))
 if abs(axis.dot(a))>.95:a=Vector((0,1,0))
 a=(a-axis*axis.dot(a)).normalized();b=axis.cross(a).normalized()
 v=[tuple(origin+axis*d+r*(a*math.cos(k*math.tau/n)+b*math.sin(k*math.tau/n))) for r,d in profile for k in range(n)]
 f=[]
 for j in range(len(profile) if closed else len(profile)-1):
  for k in range(n):f.append((j*n+k,j*n+(k+1)%n,((j+1)%len(profile))*n+(k+1)%n,((j+1)%len(profile))*n+k))
 if not closed:f.extend([tuple(range(n-1,-1,-1)),tuple(range(len(v)-n,len(v)))])
 return mesh(name,v,f,zone,('lathe',n,len(profile),facezones,tuple(axis),tuple(origin)))
# Weighted base: a real dark lower rubber ring, pressed shallow metal dome, discrete switch.
lathe('flat weighted rubber base sole',[(.128,0),(.138,0),(.144,.003),(.145,.006),(.145,.010),(.142,.014),(.135,.015)],3)
lathe('pressed enamel base shell',[(.134,.0105),(.142,.0105),(.146,.0145),(.146,.022),(.143,.028),(.137,.033),(.121,.040),(.092,.044),(.058,.046),(.020,.0465),(.007,.0465)],0)
# central cast socket, base pivot plate and switch
lathe('cast rotary collar',[(.033,.043),(.035,.047),(.035,.052),(.030,.055),(.026,.057),(.022,.058),(.009,.058)],1,n=24)
def box(name,lo,hi,zone,bevel=.002):
 bpy.ops.mesh.primitive_cube_add(size=1,location=tuple((a+b)/2 for a,b in zip(lo,hi)))
 o=bpy.context.object;o.name=name;o.dimensions=tuple(b-a for a,b in zip(lo,hi))
 bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 return finish(o,zone,bevel=min(bevel,.24*min(b-a for a,b in zip(lo,hi))))
box('switch recessed black collar',(.051,.036,.042),(.077,.060,.047),3,.002)
box('rocker power switch',(.055,.041,.046),(.072,.056,.053),3,.0015)
# maintain old arm centerline and pose; true link sections and joints, not one blunt rectangle
p0=Vector((0,0,.054));p1=Vector((-.010,-.113,.225));p2=Vector((-.010,.002,.447))
def beam(name,a,b,width,depth,zone):
 a=Vector(a);b=Vector(b);d=b-a
 bpy.ops.mesh.primitive_cube_add(size=1,location=(a+b)/2)
 o=bpy.context.object;o.name=name;o.dimensions=(width,depth,d.length)
 o.rotation_euler=d.to_track_quat('Z','Y').to_euler()
 bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 return finish(o,zone,bevel=min(.0019,.23*min(width,depth)))
# Each arm is twin stamped flat links, offset in the movement plane so separation reads from side/front.
for plane in (-1,1):
 for a,b in ((p0,p1),(p1,p2)):
  d=(b-a).normalized();n=Vector((0,-d.z,d.y));n.normalize()
  off=n*.0105*plane+Vector((plane*.008,0,0))
  beam('pressed adjustable linkage bar',a+off,b+off,.014,.0105,0)
# cast hinge bodies, real through-pins and slotted screw heads along X at each pivot
for idx,p in enumerate((p0,p1,p2)):
 lathe('dark cast pivot barrel',[(.017,-.018),(.019,-.015),(.019,.015),(.017,.018),(.008,.018)],1,origin=p,axis=(1,0,0),n=24)
 for side in (-1,1):
  ax=(side,0,0)
  lathe('silver pivot washer',[(.014,.016),(.015,.017),(.015,.019),(.013,.020),(.004,.020)],2,origin=p,axis=ax,n=24)
  lathe('brass pivot screw',[(.008,.019),(.009,.020),(.009,.022),(.0075,.023),(.002,.023)],2,origin=p,axis=ax,n=24)
# Two tension springs following lower and upper arm side, physical helical wire and terminal hooks.
def tube(name,points,r,zone,n=8,closed=False):
 points=[Vector(p) for p in points];v=[]
 for j,p in enumerate(points):
  j0=(j-1)%len(points) if closed else max(0,j-1);j1=(j+1)%len(points) if closed else min(j+1,len(points)-1)
  t=(points[j1]-points[j0]).normalized();a=t.cross(Vector((1,0,0)))
  if a.length<.05:a=t.cross(Vector((0,1,0)))
  a.normalize();b=t.cross(a).normalized()
  for k in range(n):q=math.tau*k/n;v.append(tuple(p+r*(math.cos(q)*a+math.sin(q)*b)))
 f=[]
 for j in range(len(points) if closed else len(points)-1):
  for k in range(n):f.append((j*n+k,j*n+(k+1)%n,((j+1)%len(points))*n+(k+1)%n,((j+1)%len(points))*n+k))
 if not closed:f.extend([tuple(range(n-1,-1,-1)),tuple(range(len(v)-n,len(v)))])
 return mesh(name,v,f,zone)
def spring(a,b,side):
 d=(b-a).normalized();e=Vector((1,0,0));f=d.cross(e).normalized()
 begin=a+(b-a)*.22+Vector((.030*side,0,0));end=a+(b-a)*.70+Vector((.030*side,0,0))
 pts=[];turns=11
 for i in range(turns*7+1):
  t=i/(turns*7);q=t*turns*math.tau
  pts.append(tuple(begin.lerp(end,t)+.0055*(e*math.cos(q)+f*math.sin(q))))
 tube('helical steel balance spring',pts,.0014,2,n=5)
 tube('spring end attachment',[tuple(begin),tuple(a+(b-a)*.12+Vector((.019*side,0,0)))],.0018,2,n=7)
 tube('spring second attachment',[tuple(end),tuple(a+(b-a)*.79+Vector((.019*side,0,0)))],.0018,2,n=7)
spring(p0,p1,1);spring(p1,p2,-1)
# black cable integrated, does not alter envelope or existing separately-authored room light
tube('insulated cable at pivot',[(.022,-.012,.052),(.024,-.032,.073),(.023,-.067,.132),(.02,-.105,.206),(.025,-.111,.228),(.022,-.095,.250),(.020,-.044,.334),(.020,-.007,.419),(.010,.002,.450)],.0024,3,n=8)
# old shade axis and mouth center: A=(-.01,.002,.46), mouth d=.143 along (0,.384615,-.923077).
# Separate pressed metal outer shell and real ivory interior, continuous annular double-wall, no false filled disc.
A=(-.010,.002,.460);D=(0,.384615194,-.923077002)
profile=[(.035,0),(.036,.004),(.037,.013),(.041,.025),(.048,.041),(.060,.061),(.075,.082),(.090,.103),(.103,.124),(.110,.137),(.112,.143),(.110,.145),
         (.107,.144),(.106,.137),(.099,.124),(.086,.103),(.071,.082),(.056,.061),(.045,.041),(.038,.025),(.034,.013),(.033,.003),(.033,0)]
n=40
fz=[0]*11+[1,2]+[2]*9+[1]
assert len(fz)==len(profile)
lathe('pressed bell shade with hollow reflector',profile,0,origin=A,axis=D,n=n,closed=True,facezones=fz)
# rolled dark-green bead at shade mouth, open ring, no aperture obstruction
lathe('rolled shade edge bead',[(.109,.1418),(.113,.1428),(.113,.145),(.1115,.146),(.108,.1454),(.1065,.1435),(.108,.1422)],1,origin=A,axis=D,n=n,closed=True)
# narrowed top socket cap and actual ceramic bulb holder
lathe('neck spun metal socket cap',[(.026,-.002),(.030,0),(.031,.005),(.029,.013),(.024,.017),(.018,.017)],1,origin=A,axis=D,n=24)
lathe('dark internal bulb socket',[(.016,.009),(.020,.013),(.020,.033),(.017,.040),(.013,.041),(.007,.041)],3,origin=A,axis=D,n=32)
# Convex frosted bulb seated entirely inside reflector, geometry only (no added light).
lathe('matte frosted bulb',[(.010,.038),(.012,.045),(.017,.052),(.023,.061),(.029,.072),(.031,.083),(.030,.094),(.026,.104),(.017,.111),(.004,.114)],4,origin=A,axis=D,n=24)
# Fit evaluated legacy envelope; opening center/axis and placement remain virtually identical.
targetlo=Vector((-.146,-.146,0));targethi=Vector((.146,.161307737,.473461539))
allvs=[o.matrix_world@v.co for o,_,_ in parts for v in o.data.vertices]
lo=Vector([min(v[i] for v in allvs) for i in range(3)]);hi=Vector([max(v[i] for v in allvs) for i in range(3)])
for o,zone,meta in parts:
 M=o.matrix_world.copy()
 for v in o.data.vertices:
  p=M@v.co;v.co=Vector([targetlo[j]+(p[j]-lo[j])*(targethi[j]-targetlo[j])/(hi[j]-lo[j]) for j in range(3)])
 o.matrix_world.identity();o.data.update()
 while o.data.uv_layers:o.data.uv_layers.remove(o.data.uv_layers[0])
 uv=o.data.uv_layers.new(name='Atlas')
 l=[min(v.co[j] for v in o.data.vertices) for j in range(3)];h=[max(v.co[j] for v in o.data.vertices) for j in range(3)]
 for p in o.data.polygons:
  pzone=zone
  if meta and meta[0]=='lathe' and meta[3]:pzone=meta[3][p.index//meta[1]]
  ids=[o.data.loops[ll].vertex_index for ll in p.loop_indices]
  for li in p.loop_indices:
   idx=o.data.loops[li].vertex_index;v=o.data.vertices[idx].co
   if meta and meta[0]=='lathe' and (meta[3] or abs(p.normal.z)<.88):
    n,nr=meta[1:3];j,k=divmod(idx,n);u=k/n;t=j/(nr-1)
    if k==0 and any(q%n==n-1 for q in ids):u=1
   else:
    ax=max(range(3),key=lambda j:abs(p.normal[j]))
    axes=([1,2] if ax==0 else [0,2] if ax==1 else [0,1])
    u,t=[(v[j]-l[j])/max(h[j]-l[j],.000001) for j in axes]
   uv.data[li].uv=((pzone%3+.025+.95*u)/3,(pzone//3+.025+.95*t)/2)
 o.select_set(True)
bpy.context.view_layer.objects.active=parts[0][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_AngleDeskLamp_Authored';o.data.name='FPR_AngleDeskLampMesh'
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',object_types={'MESH'},add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
