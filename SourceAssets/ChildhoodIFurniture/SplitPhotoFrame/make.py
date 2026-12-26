"""Rebuild two measured fractured walnut rails and original cracked family-paper art."""
from pathlib import Path
import bpy,bmesh,math,sys
from mathutils import Vector
out=Path.cwd()/'Assets/_Game/Resources/ChildhoodIFurniture/SplitPhotoFrame'
bpy.ops.wm.read_factory_settings(use_empty=True)
wood=bpy.data.materials.new('FPR_SplitPhotoFrame_Wood');wood.diffuse_color=(.25,.13,.06,1)
pr=bpy.data.materials.new('FPR_SplitPhotoFrame_Print');pr.diffuse_color=(.96,.94,.88,1)
parts=[]
def atlas(t,u,v):return ((t%4+.035+.93*u)/4,(t//4+.035+.93*v)/2)
z0=.0515;z1=.3445
def left(z):return -.1405-.026*(z-z0)/(z1-z0)
def photo_uv(x,z):
 return (.240234375-.1064453125*(x-left(z))/.331,.3837890625+.1064453125*(z-z0)/(z1-z0))
def mesh(name,verts,faces,tiles,style='frame',printface=None):
 d=bpy.data.meshes.new(name);d.from_pydata(verts,[],faces);d.update();o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);parts.append(o);d.materials.append(wood);d.materials.append(pr)
 bm=bmesh.new();bm.from_mesh(d);bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(d);bm.free()
 uv=d.uv_layers.new(name='Walnut and original silhouette UV')
 lo=[min(x[i]for x in verts)for i in range(3)];hi=[max(x[i]for x in verts)for i in range(3)]
 for p in d.polygons:
  t=tiles[p.index]if isinstance(tiles,list)else tiles
  p.use_smooth=False
  if printface is not None and p.index==printface:p.material_index=1
  dom=max(range(3),key=lambda j:abs(p.normal[j]));a,b=((1,2),(0,2),(0,1))[dom]
  if style=='frame' and dom==1 and abs(p.center.x-.01)/.226>abs(p.center.z-.198)/.198:a,b=2,0
  for li in p.loop_indices:
   co=d.vertices[d.loops[li].vertex_index].co
   if p.material_index==1:uv.data[li].uv=photo_uv(co.x,co.z)
   else:
    u=(co[a]-lo[a])/max(1e-8,hi[a]-lo[a]);v=(co[b]-lo[b])/max(1e-8,hi[b]-lo[b]);uv.data[li].uv=atlas(t,u,v)
 return o
def inset(poly,d):
 # Polygon inward offset at each corner (small profile amounts only); exact original
 # outline is used at zero inset, preserving old asymmetrical broken L contours.
 p=[Vector(q)for q in poly]
 area=sum(p[i].x*p[(i+1)%len(p)].y-p[i].y*p[(i+1)%len(p)].x for i in range(len(p)))
 s=1 if area>0 else -1
 out=[]
 for i,q in enumerate(p):
  a=(q-p[(i-1)%len(p)]).normalized();b=(p[(i+1)%len(p)]-q).normalized()
  na=Vector((-a.y,a.x))*s;nb=Vector((-b.y,b.x))*s
  den=1+na.dot(nb);off=(na+nb)*(d/max(1e-8,den));out.append(tuple(q+off))
 return out
def rail(name,poly,y0,y1):
 # Layered carved profile, dark recessed groove, softened front arris, two raw broken ends.
 N=len(poly);h=y1-y0
 prof=[(0,.002,1),(.055,.0008,1),(.12,0,0),(.33,0,0),(.42,.0011,1),(.50,.0011,0),(.64,.0004,0),(.76,.001,2),(.86,.0028,0),(.94,.0044,2),(1,.006,0)]
 v=[];f=[];ts=[]
 for frac,d,t in prof:v.extend([(x,y0+frac*h,z)for x,z in inset(poly,d)])
 for i in range(len(prof)-1):
  for j in range(N):
   f.append((i*N+j,i*N+(j+1)%N,(i+1)*N+(j+1)%N,(i+1)*N+j));ts.append(2 if j in (2,5) else prof[i][2])
 # Split front/back L cap at the join between its two rails, so each rail's
 # grain runs longitudinally rather than one atlas direction across the entire L.
 for base,t in [(0,1),((len(prof)-1)*N,0)]:
  for q in [(0,1,4,5),(1,2,3,4)]:
   f.append(tuple(base+j for j in (reversed(q)if base==0 else q)));ts.append(t)
 return mesh(name,v,f,ts)
# Exact old L-shaped broken frame coordinates and individually offset front/back depths.
rail('Broken lower and right rails',[(-.215,0),(.238,.010),(.231,.396),(.179,.389),(.184,.067),(-.201,.038)],0,.058)
rail('Broken upper and left rails',[(-.211,.045),(-.209,.387),(.217,.388),(.201,.342),(-.168,.335),(-.162,.08)],.001,.069)
# Original skewed print corners; a dark thin hardboard backing shows through actual split.
quad=[(left(z0),z0),(left(z0)+.331,z0),(left(z1)+.331,z1),(left(z1),z1)]
def slab(name,poly,ya,yb,back=4,front=3,printface=False):
 N=len(poly);v=[(x,ya,z)for x,z in poly]+[(x,yb,z)for x,z in poly];f=[tuple(reversed(range(N))),tuple(N+j for j in range(N))]+[(j,(j+1)%N,N+(j+1)%N,N+j)for j in range(N)]
 return mesh(name,v,f,[back,front]+[3]*N,'paper',printface=1 if printface else None)
slab('Dark fiber backing under tear',quad,.045,.051,7,7)
# Real torn paper along actual old crack centers. Extend to edges gently; add small
# irregular fibers to the old path rather than inventing a different fracture shape.
path=[(left(.296),.296),(-.152,.298),(-.142,.296),(-.125,.279),(-.093,.244),(-.072,.226),(-.037,.185),(-.014,.193),(.019,.202),(.056,.213),(.077,.204),(.108,.193),(.137,.180),(.167,.170),(left(.17)+.331,.17)]
# Split into lower/upper original paper polygons with 2.9–3.8mm tear opening.
def shifted(sign):
 q=[]
 for i,(x,z)in enumerate(path):
  dz=sign*(.00145+.00045*((i*7)%4)/3)
  nz=z+dz
  if i==0:x=left(nz)
  elif i==len(path)-1:x=left(nz)+.331
  q.append((x,nz))
 return q
# Print remains at exact former Y=.053 on both fragments.
lower=[quad[0],quad[1]]+list(reversed(shifted(-1)))
upper=shifted(1)+[quad[2],quad[3]]
slab('Original family print lower torn paper',lower,.0515,.053,3,3,True)
slab('Original family print upper torn paper',upper,.0516,.053,3,3,True)
bpy.ops.object.select_all(action='DESELECT')
for o in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();o=bpy.context.object;o.name='SplitPhotoFrame';o.data.name='FPR_SplitPhotoFrame';o.data.update()
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,add_leaf_bones=False,mesh_smooth_type='FACE',bake_anim=False,path_mode='STRIP')
print('BUILT',len(o.data.vertices),len(o.data.polygons))
