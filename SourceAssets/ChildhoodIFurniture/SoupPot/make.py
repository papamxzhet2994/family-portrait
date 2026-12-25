"""Old household enamel soup pot, real hollow shell and separate pressed lid."""
import bpy,sys,math,bmesh
from mathutils import Vector
from pathlib import Path
out=Path(sys.argv[-1]);bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_SoupPot');parts=[]
def finish(o,zone,meta=None):
 bpy.context.view_layer.objects.active=o;o.select_set(True)
 for p in o.data.polygons:p.use_smooth=True
 o.data.materials.append(mat);o.select_set(False);parts.append((o,zone,meta));return o
def mesh(name,v,f,zone,meta=None):
 m=bpy.data.meshes.new(name);m.from_pydata(v,[],f);m.update()
 bm=bmesh.new();bm.from_mesh(m);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(m);bm.free()
 o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o);return finish(o,zone,meta)
# Radius,z pole surfaces capped; separate profiled annular rim and dark enamel metal.
def lathe(name,profile,zone,n=48,closed=False):
 v=[(r*math.cos(k*math.tau/n),r*math.sin(k*math.tau/n),z) for r,z in profile for k in range(n)]
 f=[]
 for j in range(len(profile) if closed else len(profile)-1):
  for k in range(n):f.append((j*n+k,j*n+(k+1)%n,((j+1)%len(profile))*n+(k+1)%n,((j+1)%len(profile))*n+k))
 if not closed:f.extend([tuple(range(n-1,-1,-1)),tuple(range(len(v)-n,len(v)))])
 return mesh(name,v,f,zone,('lathe',n,len(profile)))
# hollow stamped pot shell: flat old support datum, radiused lower corner, subtly curved body,
# continuous inner wall down to solid enclosed base. Lip overlaps the actual rolled rim.
lathe('deep pressed enamel body',[(.132,0),(.143,0),(.149,.003),(.154,.010),(.157,.021),(.158,.043),(.159,.078),(.159,.115),(.159,.145),(.160,.171),(.160,.182),(.157,.189),
      (.153,.189),(.153,.171),(.153,.145),(.153,.115),(.153,.078),(.152,.043),(.150,.020),(.145,.010),(.136,.008),(.120,.008),(.008,.008)],0)
# True rolled rim with dark steel lip; separate pressed bead hides shell wall return.
lathe('rolled dark enamel mouth rim',[(.157,.179),(.161,.180),(.163,.1825),(.163,.187),(.1615,.190),(.157,.192),(.153,.190),(.1515,.187),(.152,.182)],1,closed=True)
# Narrow lower foot ring in same navy enamel, flat bottom contact in original envelope.
lathe('dark fired lower rim',[(.143,.002),(.149,.0025),(.152,.006),(.1547,.0105),(.154,.013),(.150,.016),(.148,.014),(.145,.007)],1,closed=True)
# Lid is an independent convex pressed sheet with rolled skirt and slight gap at rim.
# A low dome instead of generic conical cap, and actual underside thickness.
lathe('domed faded blue enamel lid',[(.148,.1885),(.151,.1905),(.152,.194),(.152,.197),(.150,.1995),(.145,.201),(.138,.204),(.125,.210),(.108,.216),(.085,.220),(.058,.223),(.030,.225),(.008,.225),
      (.008,.2205),(.030,.2205),(.058,.2185),(.085,.2155),(.108,.2115),(.125,.2055),(.138,.1995),(.145,.1965),(.148,.193),(.146,.190)],2)
lathe('lid dark curled lower edge',[(.149,.1905),(.1525,.1915),(.155,.194),(.155,.197),( .153,.1995),(.1505,.1997),(.148,.197),(.1478,.1928)],1,closed=True)
# Fine central press ring giving a real depression beneath heat-resistant knob.
lathe('knob nickel washer',[(.014,.224),(.022,.224),(.023,.225),(.022,.227),(.014,.227),(.012,.226)],3,closed=True,n=40)
# Sculpted old Bakelite knob, broader mushroom silhouette, scalloped edge and actual grip undercut.
lathe('turned dark Bakelite lifting knob',[(.011,.225),(.014,.226),(.015,.230),(.014,.235),(.015,.238),(.022,.241),(.028,.244),(.031,.248),(.032,.252),(.030,.256),(.026,.258),(.010,.258)],4,n=48)
# D-shaped continuous twin bent enamel handles, true clear opening for fingers.
# Profile is a rounded oval slightly flattened at outer grip and roots lying against body.
def handle(sx):
 centers=[]
 # a true closed path, physically curved, not disconnected square fragments
 path=[(.151,-.032),(.165,-.040),(.184,-.043),(.201,-.033),(.209,-.018),(.210,0),(.209,.018),(.201,.033),(.184,.043),(.165,.040),(.151,.032),(.145,.020),(.144,0),(.145,-.020)]
 for j,(x,y) in enumerate(path):
  a=Vector(path[(j-1)%len(path)]);b=Vector(path[(j+1)%len(path)]);p=Vector((x,y))
  # sample quadratic corner from midpoint to midpoint, so continuous hand-shaped curve
  start=(a+p)/2;end=(p+b)/2
  for k in range(3):
   t=k/3;q=(1-t)**2*start+2*(1-t)*t*p+t*t*end
   z=.124+.0025*math.sin(j*math.tau/len(path))
   centers.append(Vector((sx*q.x,q.y,z)))
 v=[];n=10
 for j,p in enumerate(centers):
  d=(centers[(j+1)%len(centers)]-centers[(j-1)%len(centers)]).normalized()
  a=Vector((0,0,1));b=d.cross(a).normalized()
  for k in range(n):
   t=k*math.tau/n;v.append(tuple(p+a*.0064*math.cos(t)+b*.0060*math.sin(t)))
 f=[(j*n+k,j*n+(k+1)%n,((j+1)%len(centers))*n+(k+1)%n,((j+1)%len(centers))*n+k) for j in range(len(centers)) for k in range(n)]
 mesh('continuous formed dark enamel side handle',v,f,1,('grid',n,len(centers)))
 # Welded oblong oval lugs on enamel side, distinct real geometry
 for sy in (-1,1):
  center=Vector((sx*.155,sy*.034,.124))
  profile=[(.0,-.004),(.012,-.004),(.014,-.001),(.014,.003),(.010,.006)]
  v=[tuple(center+Vector((sx*profile[0][1],0,0)))]
  n=20
  for r,d in profile[1:]:
   for k in range(n):
    a=math.tau*k/n;v.append(tuple(center+Vector((sx*d,r*.85*math.cos(a),r*1.05*math.sin(a)))))
  f=[(0,1+k,1+(k+1)%n) for k in range(n)]
  for j in range(len(profile)-2):
   for k in range(n):i=1+j*n;f.append((i+k,i+(k+1)%n,i+n+(k+1)%n,i+n+k))
  f.append(tuple(range(len(v)-n,len(v))))
  mesh('oval welded handle lug',v,f,1)
for sx in (-1,1):handle(sx)
# Preserve exact original exterior AABB (body radius, both handle tips and lid grip).
targetlo=Vector((-.21556931734,-.163,0));targethi=Vector((.21556931734,.163,.258))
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
   if meta and meta[0]=='grid':
    n,nr=meta[1:];j,k=divmod(idx,n);u=k/n;t=j/nr
    if k==0 and any(q%n==n-1 for q in ids):u=1
    if j==0 and any(q//n==nr-1 for q in ids):t=1
   elif meta and meta[0]=='lathe' and zone in (0,1) and abs(p.normal.z)<.88:
    n,nr=meta[1:];j,k=divmod(idx,n);u=k/n;t=(v.z-l[2])/max(h[2]-l[2],.000001)
    if k==0 and any(q%n==n-1 for q in ids):u=1
   else:
    ax=max(range(3),key=lambda j:abs(p.normal[j]))
    axes=([1,2] if ax==0 else [0,2] if ax==1 else [0,1])
    u,t=[(v[j]-l[j])/max(h[j]-l[j],.000001) for j in axes]
   uv.data[li].uv=((zone%3+.025+.95*u)/3,(zone//3+.025+.95*t)/2)
 o.select_set(True)
bpy.context.view_layer.objects.active=parts[0][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_SoupPot_Authored';o.data.name='FPR_SoupPotMesh'
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',object_types={'MESH'},add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
