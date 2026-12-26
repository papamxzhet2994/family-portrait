"""Open diary with curved paper blocks and authentic retained family drawing, matching legacy pencil axis."""
import bpy,sys,math,bmesh
from mathutils import Vector
from pathlib import Path
out=Path(sys.argv[-1]);bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_OpenDiary');parts=[]
def finish(o,zone,meta=None):
 bpy.context.view_layer.objects.active=o;o.select_set(True)
 for p in o.data.polygons:p.use_smooth=True
 o.data.materials.append(mat);o.select_set(False);parts.append((o,zone,meta));return o
def mesh(name,v,f,zone,meta=None):
 m=bpy.data.meshes.new(name);m.from_pydata(v,[],f);m.update()
 bm=bmesh.new();bm.from_mesh(m);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(m);bm.free()
 o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o);return finish(o,zone,meta)
# Exact legacy pencil centerline, slightly tilted across book. Reserve clearance on pages.
P=Vector((-.079,-.037,.050));Q=Vector((.134,.060,.045));D=(Q-P).normalized();L=(Q-P).length
def near_pencil(x,y):
 p=Vector((x,y,0));a=Vector((P.x,P.y,0));b=Vector((Q.x,Q.y,0));t=(p-a).dot(b-a)/(b-a).length_squared
 q=a+(b-a)*t;return t,(p-q).length
def page_top(x,y,u,v,side):
 # Paper at gutter and outer edge sags; curved stack arches and curls slightly at free corners.
 z=.0295+.0155*(math.sin(math.pi*u)**.80)
 z+=.0015*(u**4)*(abs(v)**5)
 z+=.00055*math.sin(2.5*math.pi*u+.8*side)*v
 t,dist=near_pencil(x,y)
 if -.025<t<1.025:
  pen=(P+(Q-P)*min(1,max(0,t))).z
  target=pen-.0053
  blend=math.exp(-(dist/.021)**2)
  z-=max(0,z-target)*blend
 return z
# Cover boards and curved leaves built as separate watertight grid meshes.
# Each board extends to the original outline; spine strip joins both halves.
def slab(name,side,width,hy,xinner,top_fn,bot_fn,zone,nx=16,ny=14,facezone=None,corner=.003,skin=False,shift=0):
 v=[]
 for upper in (False,True):
  for j in range(ny+1):
   t=j/ny;vv=2*t-1
   for i in range(nx+1):
    u=i/nx
    # fine rounded free corners, slight handmade uneven margin
    xc=xinner+u*(width-xinner)-corner*(u**10)*(abs(vv)**12)
    yy=hy*vv-corner*(u**10)*math.copysign(abs(vv)**12,vv)
    if skin:
     yy+=.00038*math.sin(4.5*math.pi*u+side+shift)*(abs(vv)**8)+shift
    x=side*xc;y=yy
    z=(top_fn if upper else bot_fn)(x,y,u,vv,side)
    v.append((x,y,z))
 n=(nx+1)*(ny+1);f=[]
 for j in range(ny):
  for i in range(nx):
   k=j*(nx+1)+i;q=(k,k+1,k+nx+2,k+nx+1)
   f.append(tuple(reversed(q)));f.append(tuple(a+n for a in q))
 b=list(range(nx+1))+[j*(nx+1)+nx for j in range(1,ny+1)]+list(range(n-2,n-nx-2,-1))+[j*(nx+1) for j in range(ny-1,0,-1)]
 for i,k in enumerate(b):q=b[(i+1)%len(b)];f.append((k,q,q+n,k+n))
 return mesh(name,v,f,zone,('grid',n,nx,ny,facezone))
for side in (-1,1):
 slab('aged oxblood cloth cover board',side,.1765,.117,.002,
      lambda x,y,u,v,s:.012+.002*math.exp(-u*12)+.0004*abs(v),
      lambda x,y,u,v,s:0 if u>.08 else .002*(1-u/.08),0,nx=10,ny=8,corner=.004)
# Soft cloth-covered rounded spine at center: ring-like narrow spine presses between boards.
# Low seam, do not obstruct legibility of top leaves.
def extrude_spine():
 prof=[(-.008,.003),(-.009,.008),(-.005,.014),(0,.016),(.005,.014),(.009,.008),(.008,.003),(0,0)]
 n=len(prof);v=[(x,y,z) for y in (-.115,.115) for x,z in prof]
 f=[tuple(range(n-1,-1,-1)),tuple(range(n,2*n))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
 return mesh('cloth-covered bound spine',v,f,0)
extrude_spine()
# Paper block sides visible as genuine layered page edges; thick volume underneath the individual loose leaves.
for side in (-1,1):
 slab('curved paper block',side,.1631,.1073,.0025,
      lambda x,y,u,v,s:page_top(x,y,u,v,s)-.0038,
      lambda x,y,u,v,s:.0122+.004*math.exp(-u*8),1,nx=14,ny=10,corner=.0013)
 # Several uneven lower leaf edges, individual curved paper thickness and inset trim.
 for j in range(3):
  off=.0031-j*.00088
  width=.1634+j*.00035
  hy=.1074+j*.00028
  slab('individual layered paper leaf',side,width,hy,.0021,
       lambda x,y,u,v,s,o=off:page_top(x,y,u,v,s)-o,
       lambda x,y,u,v,s,o=off:page_top(x,y,u,v,s)-o-.00063,
       1,nx=12,ny=8,corner=.0009,skin=True,shift=(j-1)*.00014)
 # Upper leaf uses exact retained original illustration on negative-X page and ruled blank positive-X.
 zone=2 if side==-1 else 3
 slab('top illustrated leaf' if side==-1 else 'top ruled blank leaf',side,.1645,.1085,.0015,
      page_top,lambda x,y,u,v,s:page_top(x,y,u,v,s)-.00065,
      zone,nx=18,ny=14,facezone=zone,corner=.0011,skin=True)
# Pencil actual shaped hex wood barrel, sharpened exposed wood and graphite tip. No new stationery.
def pencil_mesh(name,prof,zone,n=12):
 a=D.cross(Vector((0,0,1))).normalized();b=D.cross(a).normalized()
 v=[]
 for j,(r,d) in enumerate(prof):
  for k in range(n):
   # rounded hexagonal longitudinal facets, alternating tiny edge bevel
   ang=k*math.tau/n;rr=r*(1.0 if k%2==0 else .914)
   v.append(tuple(P+D*d+rr*(a*math.cos(ang)+b*math.sin(ang))))
 f=[tuple(range(n-1,-1,-1)),tuple(range(len(v)-n,len(v)))]
 for j in range(len(prof)-1):
  for k in range(n):f.append((j*n+k,j*n+(k+1)%n,(j+1)*n+(k+1)%n,(j+1)*n+k))
 return mesh(name,v,f,zone,('pencil',n,len(prof)))
pencil_mesh('natural worn wood hex pencil barrel',[(.0048,0),(.0056,.0016),(.0058,.004),(.0058,L-.0255),(.0056,L-.024)],4)
pencil_mesh('actual sharpened raw wood taper',[(.00555,L-.0242),(.0054,L-.021),(.0038,L-.013),(.0018,L-.0055)],1)
pencil_mesh('graphite exposed tip',[(.00175,L-.0056),(.00135,L-.003),(.0006,L-.0008),(.00022,L)],5)
# Normalize to legacy envelope (preserves original bottom flat contacts/pivot and top pencil height).
targetlo=Vector((-.1765,-.117,0));targethi=Vector((.1765,.117,.05599863827228546))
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
  if meta and meta[0]=='grid' and meta[4] is not None and p.normal.z<.4:pzone=1
  for li in p.loop_indices:
   idx=o.data.loops[li].vertex_index;v=o.data.vertices[idx].co
   if meta and meta[0]=='grid' and pzone in (2,3) and p.normal.z>.4:
    n,nx,ny=meta[1:4];q=idx%n;j,k=divmod(q,nx+1)
    # Mirror according to legacy UV orientation: both world x and world y increment toward lower UV.
    u=k/nx if zone==2 else 1-k/nx;t=1-j/ny
   elif meta and meta[0]=='pencil':
    n,nr=meta[1:];j,k=divmod(idx,n);u=j/(nr-1);t=k/n
   else:
    ax=max(range(3),key=lambda j:abs(p.normal[j]))
    axes=([1,2] if ax==0 else [0,2] if ax==1 else [0,1])
    u,t=[(v[j]-l[j])/max(h[j]-l[j],.000001) for j in axes]
   uv.data[li].uv=((pzone%3+.025+.95*u)/3,(pzone//3+.025+.95*t)/2)
 o.select_set(True)
bpy.context.view_layer.objects.active=parts[0][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_OpenDiary_Authored';o.data.name='FPR_OpenDiaryMesh'
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',object_types={'MESH'},add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
