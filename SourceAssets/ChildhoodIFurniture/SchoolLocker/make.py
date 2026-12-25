"""One-door utility locker, painted pressed steel, worn fittings, and real apertures."""
import bpy,sys,math,bmesh
from mathutils import Vector
from pathlib import Path
out=Path(sys.argv[-1]);bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_SchoolLocker');parts=[]
def finish(o,zone,bevel=.004):
 bpy.context.view_layer.objects.active=o;o.select_set(True)
 if bevel:
  mod=o.modifiers.new('folded steel edge','BEVEL');mod.width=bevel;mod.segments=2;mod.limit_method='ANGLE';mod.angle_limit=.25
  bpy.ops.object.modifier_apply(modifier=mod.name)
 for p in o.data.polygons:p.use_smooth=True
 mod=o.modifiers.new('weighted panel normals','WEIGHTED_NORMAL');mod.keep_sharp=True;bpy.ops.object.modifier_apply(modifier=mod.name)
 o.data.materials.append(mat);o.select_set(False);parts.append((o,zone));return o
def rawbox(name,lo,hi):
 bpy.ops.mesh.primitive_cube_add(size=1,location=tuple((a+b)/2 for a,b in zip(lo,hi)))
 o=bpy.context.object;o.name=name;o.dimensions=tuple(b-a for a,b in zip(lo,hi))
 bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);return o
def box(name,lo,hi,zone,bevel=.004):return finish(rawbox(name,lo,hi),zone,min(bevel,.23*min(b-a for a,b in zip(lo,hi))))
# Steel sheet shell, no visible protrusions outside original footprint
box('left folded carcass',(-.31,-.225,0),(-.273,.225,1.858),0,.009)
box('right folded carcass',(.273,-.225,0),(.31,.225,1.858),0,.009)
box('rear sheet',(-.280,-.224,.004),(.280,-.195,1.855),0,.006)
box('top pressed cap',(-.277,-.221,1.818),(.277,.224,1.86),0,.009)
box('base folded plinth',(-.277,-.221,.002),(.277,.224,.083),0,.009)
box('recessed dark interior back',(-.278,.14,.08),(.278,.21,1.82),2,.003)
# Door face perforated by exact horizontal vents, rounded slots in the door
# Continuous front and back panel grid, actual rectangular apertures with hooded fronts.
xs=[-.267,-.151,.151,.267]
zs=[.095,1.531,1.549,1.591,1.609,1.651,1.669,1.809]
verts=[(x,y,z) for y in (.221,.249) for z in zs for x in xs]
nx=len(xs);nz=len(zs);n=nx*nz
front=[];edges={}
for j in range(nz-1):
 for i in range(nx-1):
  if i==1 and j in (1,3,5):continue
  q=(j*nx+i,j*nx+i+1,(j+1)*nx+i+1,(j+1)*nx+i)
  front.append(q)
  for a,b in zip(q,q[1:]+q[:1]):
   e=tuple(sorted((a,b)));edges[e]=edges.get(e,0)+1
faces=[tuple(reversed(q)) for q in front]+[tuple(a+n for a in q) for q in front]
faces += [(a,b,b+n,a+n) for (a,b),c in edges.items() if c==1]
m=bpy.data.meshes.new('perforated closed leaf');m.from_pydata(verts,[],faces);m.update()
bm=bmesh.new();bm.from_mesh(m);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(m);bm.free()
door=bpy.data.objects.new('pressed hinged door leaf',m);bpy.context.collection.objects.link(door);finish(door,1,0)
# Hooded louvers, top lip stands slightly proud of pressed face and leaves a dark aperture beneath.
def extrude_louver(z):
 profile=[(.248,z+.014),(.256,z+.012),(.2585,z+.004),(.254,z+.0015),(.249,z+.004)]
 n=len(profile);v=[(x,y,h) for x in (-.148,.148) for y,h in profile]
 faces=[tuple(range(n-1,-1,-1)),tuple(range(n,2*n))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
 m=bpy.data.meshes.new('louver');m.from_pydata(v,[],faces);m.update()
 bm=bmesh.new();bm.from_mesh(m);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(m);bm.free()
 o=bpy.data.objects.new('folded louver hood',m);bpy.context.collection.objects.link(o);return finish(o,1,.001)
for z in (1.54,1.60,1.66):extrude_louver(z)
# Slender pressed door return rail, subtle lip around recessed inner face.
for x in (-.261,.261):
 box('pressed vertical return',(x-.008,.248,.111),(x+.008,.255,1.793),1,.003)
for z in (.111,1.793):
 box('pressed horizontal return',(-.259,.248,z-.009),(.259,.255,z+.009),1,.003)
# Two rolled hinges on original right-hand edge.
for z in (.31,1.56):
 box('hinge leaf',(.245,.251,z-.037),(.277,.257,z+.037),3,.003)
 bpy.ops.mesh.primitive_cylinder_add(vertices=16,radius=.010,depth=.083,location=(.277,.255,z))
 finish(bpy.context.object,3,.001)
# Original left horizontal handle preserved around one metre. Hollow grip formed from tube, separate feet.
def tube(name,centers,r,zone):
 s=16;verts=[]
 for i,p in enumerate(centers):
  p=Vector(p);dv=Vector(centers[min(i+1,len(centers)-1)])-Vector(centers[max(0,i-1)]);dv.normalize()
  a=Vector((0,0,1));b=dv.cross(a).normalized()
  for k in range(s):verts.append(p+r*(math.cos(k*math.tau/s)*a+math.sin(k*math.tau/s)*b))
 faces=[tuple(range(s-1,-1,-1)),tuple(range((len(centers)-1)*s,len(centers)*s))]
 for j in range(len(centers)-1):
  for k in range(s):faces.append((j*s+k,j*s+(k+1)%s,(j+1)*s+(k+1)%s,(j+1)*s+k))
 m=bpy.data.meshes.new(name);m.from_pydata(verts,[],faces);m.update()
 bm=bmesh.new();bm.from_mesh(m);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(m);bm.free()
 o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o);finish(o,zone,0)
for x in (-.226,-.156):
 box('recessed circular handle plate',(x-.015,.249,.985),(x+.015,.255,1.015),3,.005)
points=[(-.226,.253,1)]
for j in range(1,7):
 a=math.pi-j*math.pi/12;points.append((-.211+.015*math.cos(a),.253+.015*math.sin(a),1))
points.append((-.171,.268,1))
for j in range(1,7):
 a=math.pi/2-j*math.pi/12;points.append((-.171+.015*math.cos(a),.253+.015*math.sin(a),1))
tube('formed steel hand grip',points,.008,3)
# Little cylinder lock barrel, recessed key slot rendered geometrically
bpy.ops.mesh.primitive_cylinder_add(vertices=20,radius=.014,depth=.005,rotation=(math.pi/2,0,0),location=(-.191,.252,.945))
finish(bpy.context.object,3,.001)
box('recessed lock slot',(-.196,.254,.944),(-.186,.257,.947),2,.0006)
# Framed worn document card holder attached to the original door; no loose paper or decals
for x in (-.064,.064):
 box('label frame side',(x-.004,.249,1.726),(x+.004,.256,1.764),3,.0015)
for z in (1.725,1.765):
 box('label frame lip',(-.068,.249,z-.003),(.068,.256,z+.003),3,.0015)
box('recessed paper label',(-.060,.249,1.729),(.060,.252,1.761),4,.001)
# Fit evaluated legacy bounds exactly. UV atlas 3×2; normalized project per part to prevent wrapping.
targetlo=Vector((-.31,-.225,0));targethi=Vector((.31,.2812812924,1.86))
allvs=[o.matrix_world@v.co for o,_ in parts for v in o.data.vertices]
lo=Vector([min(v[i] for v in allvs) for i in range(3)]);hi=Vector([max(v[i] for v in allvs) for i in range(3)])
for o,zone in parts:
 M=o.matrix_world.copy()
 for v in o.data.vertices:
  p=M@v.co;v.co=Vector([targetlo[j]+(p[j]-lo[j])*(targethi[j]-targetlo[j])/(hi[j]-lo[j]) for j in range(3)])
 o.matrix_world.identity();o.data.update()
 while o.data.uv_layers: o.data.uv_layers.remove(o.data.uv_layers[0])
 uv=o.data.uv_layers.new(name='Atlas')
 l=[min(v.co[j] for v in o.data.vertices) for j in range(3)];h=[max(v.co[j] for v in o.data.vertices) for j in range(3)]
 for p in o.data.polygons:
  ax=max(range(3),key=lambda j:abs(p.normal[j]))
  axes=([1,2] if ax==0 else [0,2] if ax==1 else [0,1])
  for li in p.loop_indices:
   v=o.data.vertices[o.data.loops[li].vertex_index].co
   u,t=[(v[j]-l[j])/max(h[j]-l[j],.000001) for j in axes]
   uv.data[li].uv=((zone%3+.025+.95*u)/3,(zone//3+.025+.95*t)/2)
 o.select_set(True)
bpy.context.view_layer.objects.active=parts[0][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_SchoolLocker_Authored';o.data.name='FPR_SchoolLockerMesh'
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',object_types={'MESH'},add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
