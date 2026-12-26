"""Household red metal flashlight, original resting pose and tilted optical head."""
import bpy,sys,math,bmesh
from mathutils import Vector
from pathlib import Path
out=Path(sys.argv[-1]);bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_Flashlight');glass=bpy.data.materials.new('FPR_Flashlight_Glass');parts=[]
def finish(o,zone,meta=None,bevel=0):
 bpy.context.view_layer.objects.active=o;o.select_set(True)
 if bevel:
  mod=o.modifiers.new('rolled machining edge','BEVEL');mod.width=bevel;mod.segments=2;mod.limit_method='ANGLE';mod.angle_limit=.25;bpy.ops.object.modifier_apply(modifier=mod.name)
 for p in o.data.polygons:p.use_smooth=True
 if bevel:
  mod=o.modifiers.new('weighted normals','WEIGHTED_NORMAL');mod.keep_sharp=True;bpy.ops.object.modifier_apply(modifier=mod.name)
 o.data.materials.append(glass if zone==5 else mat);o.select_set(False);parts.append((o,zone,meta));return o
def mesh(name,v,f,zone,meta=None):
 m=bpy.data.meshes.new(name);m.from_pydata(v,[],f);m.update()
 bm=bmesh.new();bm.from_mesh(m);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(m);bm.free()
 o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o);return finish(o,zone,meta)
# arbitrary axis lathe, actual closed shell or ring; flatten lower casing facet like old resting profile
def lathe(name,profile,zone,origin,axis,n=32,closed=False,floor=None):
 origin=Vector(origin);axis=Vector(axis).normalized();a=Vector((1,0,0));b=axis.cross(a).normalized()
 v=[]
 for r,d in profile:
  for k in range(n):
   p=origin+axis*d+r*(a*math.cos(k*math.tau/n)+b*math.sin(k*math.tau/n))
   if floor is not None:p.z=max(floor,p.z)
   v.append(tuple(p))
 f=[]
 for j in range(len(profile) if closed else len(profile)-1):
  for k in range(n):f.append((j*n+k,j*n+(k+1)%n,((j+1)%len(profile))*n+(k+1)%n,((j+1)%len(profile))*n+k))
 if not closed:f.extend([tuple(range(n-1,-1,-1)),tuple(range(len(v)-n,len(v)))])
 return mesh(name,v,f,zone,('lathe',n,len(profile)))
B=(0,-.111,.026);D=(0,1,.00556)
H=(0,.068,.027);E=(0,.954479,.298274)
# Durable red anodized case, subtly shaped shoulders and physical grip channels.
prof=[(.0215,.005),(.0238,.007),(.0245,.012),(.0245,.020),(.0235,.024)]
for j in range(7):
 d=.028+j*.011
 prof += [(.0246,d),(.0253,d+.0016),(.0253,d+.0058),(.0242,d+.0070)]
prof += [(.0242,.108),(.0251,.113),(.0251,.151),(.026,.159),(.026,.171),(.0258,.177),(.0248,.181),(.022,.182)]
lathe('faded red machined battery tube and grip',prof,0,B,D,n=36,floor=.0022728983)
# Distinct battery cap with dark knurled ridges and rolled shoulder.
lathe('removable battery cap',[(.020,-.00015),(.0227,.0002),(.024,.002),(.0241,.0065),(.023,.0095),(.0225,.011)],1,B,D,n=32,floor=.003175)
lathe('tail cap knurled grip ring',[(.023,.0022),(.0243,.0028),(.0243,.0068),(.0232,.0075)],1,B,D,n=32,closed=True,floor=.003175)
# tiny recessed seam/ring marking cap joint.
lathe('battery cap metal seam',[(.0240,.0098),(.0244,.0104),(.0244,.0112),(.0239,.0117)],2,B,D,n=32,closed=True,floor=.003175)
# Distinct stepped front head, proper original optical axis. Shell truly hollow.
lathe('flared red flashlight head',[(.0253,-.0012),(.027,.0015),(.028,.006),(.029,.012),(.033,.023),(.037,.034),(.040,.042),(.0418,.046),(.0418,.0483),(.0398,.049),(.0362,.0487),(.035,.044),(.032,.035),(.028,.023),(.024,.012),(.023,.002)],0,H,E,n=36,closed=True,floor=.002966)
lathe('dark rolled lens retaining bezel',[(.0408,.044),(.0422,.045),(.043,.047),(.043,.0496),(.0415,.0502),(.0363,.0502),(.0354,.0488),(.036,.0455)],1,H,E,n=36,closed=True,floor=.002966)
# Parabolic polished reflector bowl, separate closed annular geometry; light source remains off.
lathe('polished metal inner reflector',[(.006,.010),(.009,.013),(.015,.020),(.021,.028),(.027,.036),(.031,.041),(.035,.046),(.035,.0475),(.032,.0475),(.029,.043),(.023,.036),(.017,.028),(.011,.020),(.005,.011)],2,H,E,n=36,closed=True)
# Physical central bulb stem and tiny frosted lamp, zero emission.
lathe('small bulb socket',[(.006,.008),(.007,.010),(.007,.015),(.005,.016),(.003,.016)],1,H,E,n=20)
lathe('matte incandescent bulb tip',[(.003,.014),(.0045,.016),(.005,.019),(.0048,.023),(.003,.025),(.001,.026)],4,H,E,n=20)
# Thin actual optical glass disc lies recessed behind rim, slight convex face.
# For transparent URP material, only outer visible sheet tinted; both sides geometrically modeled.
lathe('separate clear protective glass lens',[(.0337,.0476),(.0354,.048),(.0354,.049),(.034,.0494),(.026,.0497),(.013,.05),(.003,.0502)],5,H,E,n=36)
# Real molded mechanical slide switch, rounded collar/raised thumb lever with ridges.
def box(name,lo,hi,zone,bevel=.001):
 bpy.ops.mesh.primitive_cube_add(size=1,location=tuple((a+b)/2 for a,b in zip(lo,hi)))
 o=bpy.context.object;o.name=name;o.dimensions=tuple(b-a for a,b in zip(lo,hi))
 bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 return finish(o,zone,bevel=min(bevel,.24*min(b-a for a,b in zip(lo,hi))))
box('rubber switch base',(-.014,.0075,.045),(.014,.0465,.0535),1,.0025)
box('recessed switch rail',(-.010,.012,.0528),(.010,.042,.055),3,.001)
box('raised sliding switch thumb',(-.011,.020,.054),(.011,.036,.0602),1,.002)
for k in range(3):
 y=.0228+k*.0048
 box('thumb grip ridge',(-.0085,y,.059),(.0085,y+.0018,.061),1,.00045)
# Fit evaluated legacy envelope and centerline. Existing bed/floor support datum retained exactly.
targetlo=Vector((-.043,-.1111268028617,.0022728983313))
targethi=Vector((.043,.1281980872154,.0810338556767))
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
  ids=[o.data.loops[ll].vertex_index for ll in p.loop_indices]
  for li in p.loop_indices:
   idx=o.data.loops[li].vertex_index;v=o.data.vertices[idx].co
   if meta and meta[0]=='lathe':
    n,nr=meta[1:];j,k=divmod(idx,n);u=k/n;t=j/(nr-1)
    if k==0 and any(q%n==n-1 for q in ids):u=1
   else:
    ax=max(range(3),key=lambda j:abs(p.normal[j]))
    axes=([1,2] if ax==0 else [0,2] if ax==1 else [0,1])
    u,t=[(v[j]-l[j])/max(h[j]-l[j],.000001) for j in axes]
   if zone==5:uv.data[li].uv=(u,t)
   else:uv.data[li].uv=((zone%3+.025+.95*u)/3,(zone//3+.025+.95*t)/2)
 o.select_set(True)
bpy.context.view_layer.objects.active=parts[0][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_Flashlight_Authored';o.data.name='FPR_FlashlightMesh'
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',object_types={'MESH'},add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
