"""Five old upright schoolbooks, preserve legacy leaning blue volume and four differently sized books."""
import bpy,sys,math,bmesh
from mathutils import Vector
from pathlib import Path
out=Path(sys.argv[-1]);bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_KenneySchoolbooks');parts=[]
# Original book volumes measured from legacy FBX. Thin air gaps replace exact coplanar shared faces.
# x_start,y_min,y_max,height,width, lean. Lean originally ~14 degrees around Y.
books=[
 (-.1592769027,-.100045912,.073367,.213431,.053357,True),
 (-.054154+.00035,-.100045912,.086706,.213431,.052657,False),
 (-.000797+.00035,-.100045912,.060028,.186752,.052658,False),
 (.052561+.00035,-.100045912,.086706,.213431,.052658,False),
 (.105919+.00035,-.100045912,.100045942,.200092,.0530079027,False)]
def world(i,p):
 x,y,z=p;x0,y0,y1,h,w,lean=books[i]
 if not lean:return (x0+x,y,z)
 c=.9701425;s=.2425356
 return (x0+c*x+s*z,y,.012941-s*x+c*z)
def local_mesh(name,v,f,i,kind,zone):
 m=bpy.data.meshes.new(name);m.from_pydata([world(i,p) for p in v],[],f);m.update()
 bm=bmesh.new();bm.from_mesh(m);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(m);bm.free()
 o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o)
 for p in o.data.polygons:p.use_smooth=True
 o.data.materials.append(mat);parts.append((o,zone,i,kind,v));return o
# Rounded corners and actual clothboard thickness with gently beveled face.
def rounded(y0,y1,z0,z1,r):
 yc=(y0+y1)/2;zc=(z0+z1)/2;hy=(y1-y0)/2;hz=(z1-z0)/2
 v=[]
 for sy,sz,start in [(1,1,0),(-1,1,90),(-1,-1,180),(1,-1,270)]:
  for k in range(5):
   a=math.radians(start+k*90/4);v.append((yc+sy*(hy-r)+r*math.cos(a),zc+sz*(hz-r)+r*math.sin(a)))
 return v
def board(i,side):
 x0,y0,y1,h,w,lean=books[i]
 th=.0037
 rings=[(0,.0010),(.0007,0),(.0030,0),(.0037,.0007)]
 v=[]
 for x,pad in rings:
  xx=x if side==0 else w-x
  for y,z in rounded(y0+pad,y1-.0058-pad,pad,h-pad,.0045):v.append((xx,y,z))
 n=20;f=[tuple(range(n-1,-1,-1)),tuple(range(len(v)-n,len(v)))]
 for j in range(len(rings)-1):
  for k in range(n):f.append((j*n+k,j*n+(k+1)%n,(j+1)*n+(k+1)%n,(j+1)*n+k))
 local_mesh('worn cloth-covered book board',v,f,i,'cover',i)
def page_block(i):
 x0,y0,y1,h,w,lean=books[i]
 nx=18;ny=5;v=[]
 for upper in (False,True):
  for j in range(ny+1):
   t=j/ny
   for k in range(nx+1):
    u=k/nx
    x=.0043+u*(w-.0086)
    # page fore-edge has slight convex rounding, corners worn but flush enough for support
    a=y0+.0038+.0012*math.cos(math.pi*u*2)
    y=a+(y1-.008-a)*t
    uneven=.00026*math.sin(k*2.7+i*.8)+.00013*math.cos(k*1.1+j*.9)
    z=(h-.0020+uneven-.00045*(t**5)) if upper else .0027+.00022*math.sin(k*1.6+i)
    v.append((x,y,z))
 n=(nx+1)*(ny+1);f=[]
 for j in range(ny):
  for k in range(nx):
   a=j*(nx+1)+k;q=(a,a+1,a+nx+2,a+nx+1)
   f.extend([tuple(reversed(q)),tuple(x+n for x in q)])
 b=list(range(nx+1))+[j*(nx+1)+nx for j in range(1,ny+1)]+list(range(n-2,n-nx-2,-1))+[j*(nx+1) for j in range(ny-1,0,-1)]
 for j,k in enumerate(b):q=b[(j+1)%len(b)];f.append((k,q,q+n,k+n))
 local_mesh('real layered paper page block',v,f,i,'paper',5)
def spine(i):
 x0,y0,y1,h,w,lean=books[i]
 # curved pressed book spine covers bound leaves, actual cloth wrap over both cover boards
 # outer profile bows forward, inner profile is recessed, creating a real shell.
 outer=[];inner=[];n=16
 for j in range(n+1):
  u=j/n;x=.0009+u*(w-.0018)
  y=y1-.0056+.0056*math.sin(math.pi*u)**.80
  outer.append((x,y));inner.append((x,y-.00375))
 profile=outer+list(reversed(inner));nr=len(profile);v=[]
 for z,pad in [(.0007,.0006),(.0023,0),(h-.0023,0),(h-.0007,.0006)]:
  for x,y in profile:
   # subtle bevel at tail and head, identical curved profile
   v.append((x,y-pad,z))
 f=[tuple(range(nr-1,-1,-1)),tuple(range(len(v)-nr,len(v)))]
 for j in range(3):
  for k in range(nr):f.append((j*nr+k,j*nr+(k+1)%nr,(j+1)*nr+(k+1)%nr,(j+1)*nr+k))
 local_mesh('rounded cloth spine shell',v,f,i,'spine',i)
 # small real cloth hinge edges (boundary not fake ink), tucked inside board joint
for i in range(len(books)):
 board(i,0);board(i,1);page_block(i);spine(i)
# Fit evaluated legacy global bounds; slight leaning book angle and individual book sizes retained.
targetlo=Vector((-.15927690267562866,-.10004591196775436,0))
targethi=Vector((.15927690267562866,.10004594177007675,.2200000137090683))
allvs=[o.matrix_world@v.co for o,_,_,_,_ in parts for v in o.data.vertices]
lo=Vector([min(v[i] for v in allvs) for i in range(3)]);hi=Vector([max(v[i] for v in allvs) for i in range(3)])
for o,zone,i,kind,local in parts:
 x0,y0,y1,h,w,lean=books[i]
 M=o.matrix_world.copy()
 for v in o.data.vertices:
  p=M@v.co;v.co=Vector([targetlo[j]+(p[j]-lo[j])*(targethi[j]-targetlo[j])/(hi[j]-lo[j]) for j in range(3)])
 o.matrix_world.identity();o.data.update()
 while o.data.uv_layers:o.data.uv_layers.remove(o.data.uv_layers[0])
 uv=o.data.uv_layers.new(name='Atlas')
 for p in o.data.polygons:
  for li in p.loop_indices:
   idx=o.data.loops[li].vertex_index;x,y,z=local[idx]
   xx=max(0,min(1,x/w));yy=max(0,min(1,(y-y0)/(y1-y0)));zz=max(0,min(1,z/h))
   if kind=='spine':
    # narrow left atlas strip, title reads upright from +Y.
    u=.025+.31*(1-xx);t=.035+.93*zz
   elif kind=='cover':
    # broad right atlas region, cloth and generic school subject title
    u=.38+.58*(yy if x>w/2 else 1-yy);t=.035+.93*zz
   else:
    # paper texture vertical line direction follows stacked leaf thickness (local X).
    u=.025+.95*xx;t=.025+.95*(zz if abs(p.normal.y)>.6 else yy)
   uv.data[li].uv=((zone%3+u)/3,(zone//3+t)/2)
 o.select_set(True)
bpy.context.view_layer.objects.active=parts[0][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_KenneySchoolbooks_Authored';o.data.name='FPR_KenneySchoolbooksMesh'
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',object_types={'MESH'},add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
