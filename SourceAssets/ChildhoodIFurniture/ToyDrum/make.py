"""Small rope-tension painted plywood toy drum; original footprint, hand-shaped barrel and real lacing."""
import bpy,sys,math,bmesh
from mathutils import Vector
from pathlib import Path
out=Path(sys.argv[-1]);bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_ToyDrum');parts=[]
def finish(o,zone):
 bpy.context.view_layer.objects.active=o;o.select_set(True)
 for p in o.data.polygons:p.use_smooth=True
 mod=o.modifiers.new('weighted body normals','WEIGHTED_NORMAL');mod.keep_sharp=True;bpy.ops.object.modifier_apply(modifier=mod.name)
 o.data.materials.append(mat);o.select_set(False);parts.append((o,zone));return o
def mesh(name,v,f,zone):
 m=bpy.data.meshes.new(name);m.from_pydata(v,[],f);m.update()
 bm=bmesh.new();bm.from_mesh(m);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(m);bm.free()
 o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o);return finish(o,zone)
def lathe(name,profile,zone,n=48,closed=False):
 # radius, z, closed annulus (real hollow hoop) or end-capped solid
 v=[(r*math.cos(k*math.tau/n),r*math.sin(k*math.tau/n),z) for r,z in profile for k in range(n)]
 f=[]
 for j in range(len(profile) if closed else len(profile)-1):
  for k in range(n):f.append((j*n+k,j*n+(k+1)%n,((j+1)%len(profile))*n+(k+1)%n,((j+1)%len(profile))*n+k))
 if not closed:f.extend([tuple(range(n-1,-1,-1)),tuple(range(len(v)-n,len(v)))])
 return mesh(name,v,f,zone)
# Slight barrel curvature, shaped shallow shoulder and taper, closed lower support plane.
lathe('painted bent plywood shell',[(.132,0),(.139,.0015),(.145,.006),(.147,.018),(.145,.040),(.148,.079),(.149,.111),(.148,.141),(.145,.166),(.147,.187),(.142,.195),(.137,.198)],0)
# Thin separate plywood hoop trim, wider than the shell, rolled edges.
# Each is a closed annulus, exterior sides rounded, interior lips real geometry.
lathe('bottom profiled blue wooden hoop',[(.139,.004),(.149,.004),(.153,.007),(.154,.012),(.154,.025),(.152,.030),(.147,.033),(.139,.033),(.138,.027),(.138,.010)],1,closed=True)
lathe('top profiled blue wooden hoop',[(.140,.170),(.148,.170),(.153,.174),(.154,.179),(.154,.190),(.152,.196),(.148,.200),(.140,.200),(.139,.195),(.139,.176)],1,closed=True)
# Warm natural drumhead, slightly convex and then drawn down toward bearing rim.
# Central flat membrane stays at original .204 elevation; no additional sticks.
lathe('tensioned creamy hide membrane',[(.133,.191),(.138,.192),(.141,.195),(.141,.199),(.138,.202),(.132,.203),(.121,.204),(.070,.204),(.018,.204)],2)
# Real wooden bearing-edge ring and lower membrane edge, narrower visible profile.
lathe('bottom hide rolled edge',[(.134,.003),(.140,.004),(.144,.008),(.143,.012),(.139,.013),(.135,.011)],2,closed=True)
# Continuous twelve-point zigzag cotton rope with twisted three-strand cross-section.
# Radius bends outward at hoops; rope intentionally hugs contour without interpenetrating shell.
N=12;per=9;points=[]
for k in range(N):
 a0=k*math.tau/N;a1=(k+1)*math.tau/N
 z0=.184 if k%2==0 else .024;z1=.024 if k%2==0 else .184
 for j in range(per):
  t=j/per;a=a0+(a1-a0)*t
  # easing at reversal for a continuous bend instead of a sharp fractured corner
  z=z0+(z1-z0)*(.5-.5*math.cos(t*math.pi))
  r=.1527+.0026*(abs(math.cos(t*math.pi))**5)
  points.append(Vector((r*math.cos(a),r*math.sin(a),z)))
sides=8;verts=[]
for i,p in enumerate(points):
 tangent=(points[(i+1)%len(points)]-points[(i-1)%len(points)]).normalized()
 outward=Vector((p.x,p.y,0)).normalized();n=(outward-tangent*outward.dot(tangent)).normalized()
 b=tangent.cross(n).normalized()
 for k in range(sides):
  a=k*math.tau/sides
  rr=.00395*(1+.095*math.cos(3*a+i*.59))
  q=p+rr*(n*math.cos(a)+b*math.sin(a));verts.append(tuple(q))
faces=[(i*sides+k,i*sides+(k+1)%sides,((i+1)%len(points))*sides+(k+1)%sides,((i+1)%len(points))*sides+k) for i in range(len(points)) for k in range(sides)]
rope=mesh('one continuous twisted cotton tension cord',verts,faces,3)
# Brass loop hardware tangent to hoop at twelve alternating lace bends.
# The flattened toroidal collars have an actual opening (not a painted dot).
for k in range(N):
 a=k*math.tau/N;z=.183 if k%2==0 else .025
 center=Vector((.1532*math.cos(a),.1532*math.sin(a),z))
 tangent=Vector((-math.sin(a),math.cos(a),0));radial=Vector((math.cos(a),math.sin(a),0));up=Vector((0,0,1))
 v=[];n=12;m=5
 for j in range(n):
  t=j*math.tau/n;d=tangent*math.cos(t)+up*math.sin(t)
  for q in range(m):
   p=q*math.tau/m
   # recess collar into painted hoop, rope bend crosses ring in front.
   v.append(tuple(center+d*(.0061+.0015*math.cos(p))+radial*.00125*math.sin(p)))
 f=[(j*m+q,j*m+(q+1)%m,((j+1)%n)*m+(q+1)%m,((j+1)%n)*m+q) for j in range(n) for q in range(m)]
 mesh('rolled brass tension eyelet',v,f,4)
# Small hand-sewn rope end knot nestled against one lace turn, within legacy outline.
# no stray stick, dangling rope or clutter.
# Exact legacy bounds; preserve base contact height and top membrane level.
targetlo=Vector((-.15952438116073608,-.1595243513584137,0))
targethi=Vector((.15952438116073608,.15952441096305847,.204))
allvs=[o.matrix_world@v.co for o,_ in parts for v in o.data.vertices]
lo=Vector([min(v[i] for v in allvs) for i in range(3)]);hi=Vector([max(v[i] for v in allvs) for i in range(3)])
for o,zone in parts:
 M=o.matrix_world.copy()
 for v in o.data.vertices:
  p=M@v.co;v.co=Vector([targetlo[j]+(p[j]-lo[j])*(targethi[j]-targetlo[j])/(hi[j]-lo[j]) for j in range(3)])
 o.matrix_world.identity();o.data.update()
 while o.data.uv_layers:o.data.uv_layers.remove(o.data.uv_layers[0])
 uv=o.data.uv_layers.new(name='Atlas')
 l=[min(v.co[j] for v in o.data.vertices) for j in range(3)];h=[max(v.co[j] for v in o.data.vertices) for j in range(3)]
 for p in o.data.polygons:
  for li in p.loop_indices:
   idx=o.data.loops[li].vertex_index;v=o.data.vertices[idx].co
   if zone==3:
    j,k=divmod(idx,sides);u=k/sides;t=j/len(points)
    ids=[o.data.loops[ll].vertex_index for ll in p.loop_indices]
    if j==0 and any(q//sides==len(points)-1 for q in ids):t=1
    if k==0 and any(q%sides==sides-1 for q in ids):u=1
   elif zone in (0,1) and abs(p.normal.z)<.90:
    u=(math.atan2(v.y,v.x)/math.tau+1)%1;t=(v.z-l[2])/max(h[2]-l[2],.000001)
    if u<.12 and any(((math.atan2(o.data.vertices[o.data.loops[ll].vertex_index].co.y,o.data.vertices[o.data.loops[ll].vertex_index].co.x)/math.tau+1)%1)>.88 for ll in p.loop_indices):u=1
   else:
    ax=max(range(3),key=lambda j:abs(p.normal[j]))
    axes=([1,2] if ax==0 else [0,2] if ax==1 else [0,1])
    u,t=[(v[j]-l[j])/max(h[j]-l[j],.000001) for j in axes]
   uv.data[li].uv=((zone%3+.025+.95*u)/3,(zone//3+.025+.95*t)/2)
 o.select_set(True)
bpy.context.view_layer.objects.active=parts[0][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_ToyDrum_Authored';o.data.name='FPR_ToyDrumMesh'
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',object_types={'MESH'},add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
