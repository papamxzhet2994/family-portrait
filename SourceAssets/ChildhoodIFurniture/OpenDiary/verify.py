import bpy,sys,math,bmesh
import collections
from mathutils import Vector
from mathutils.bvhtree import BVHTree
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=sys.argv[-1])
objs=[o for o in bpy.context.scene.objects if o.type=='MESH'];assert len(objs)==1
o=objs[0];m=o.data;m.calc_loop_triangles()
v=[o.matrix_world@p.co for p in m.vertices]
bbox=tuple(min(p[i] for p in v) for i in range(3))+tuple(max(p[i] for p in v) for i in range(3))
target=(-.1765,-.117,0,.1765,.117,.05599863827228546)
assert max(abs(a-b) for a,b in zip(bbox,target))<2e-6,(bbox,target)
assert len(m.materials)==1 and m.materials[0].name=='FPR_OpenDiary'
assert all(t.area>1e-12 for t in m.loop_triangles)
assert len(m.uv_layers)==1 and all(math.isfinite(x) and 0<=x<=1 for uv in m.uv_layers.active.data for x in uv.uv)
tree=BVHTree.FromPolygons(v,[tuple(t.vertices) for t in m.loop_triangles],all_triangles=True)
contacts=[]
for x in (-.12,-.06,.06,.12):
 for y in (-.07,0,.07):
  p,*_=tree.ray_cast(Vector((x,y,-.04)),Vector((0,0,1)),1)
  assert p and abs(p.z)<.0003,(x,y,p)
  contacts.append(round(p.z,6))
# Separate pencil barrel from curved book by connected welded component, validate no major penetration.
bm=bmesh.new();bm.from_mesh(m);bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=1e-7)
bad=sum(not e.is_manifold for e in bm.edges)
assert bad==0,bad
seen=set();pencil=None;book=[];bm.verts.ensure_lookup_table();bm.faces.ensure_lookup_table()
for vert in bm.verts:
 if vert in seen:continue
 q=[vert];seen.add(vert)
 for n in q:
  for e in n.link_edges:
   x=e.other_vert(n)
   if x not in seen:seen.add(x);q.append(x)
 points=[x.co for x in q];ext=[max(p[i] for p in points)-min(p[i] for p in points) for i in range(3)]
 faces=set(f for x in q for f in x.link_faces)
 if ext[0]>.175 and ext[1]<.14 and max(p.z for p in points)>.050:pencil=(q,faces)
 else:book.append((q,faces))
assert pencil is not None
# Actual FBX local coordinates are already world coordinates (FBX root is identity after export).
def bv(parts):
 verts=[];faces=[]
 for q,fs in parts:
  mapping={v:len(verts)+i for i,v in enumerate(q)};verts += [o.matrix_world@x.co for x in q]
  faces += [tuple(mapping[x] for x in f.verts) for f in fs]
 return BVHTree.FromPolygons(verts,faces,all_triangles=False)
pt=bv([pencil]);bt=bv(book)
# x/y sample along original pencil barrel diagonal, excluding graphite tip.
clear=[]
for t in (.05,.15,.25,.35,.45,.55,.65,.75,.82):
 x=-.079+(.134+.079)*t;y=-.037+(.060+.037)*t
 a,*_=pt.ray_cast(Vector((x,y,0)),Vector((0,0,1)),.1)
 b,*_=bt.ray_cast(Vector((x,y,.1)),Vector((0,0,-1)),.1)
 assert a and b,(t,a,b)
 gap=a.z-b.z;clear.append(round(gap,6));assert gap>-.0012,(t,gap)
bm.free()
print('Bounds',bbox,'triangles',len(m.loop_triangles),'min area',min(t.area for t in m.loop_triangles),'base z',contacts,'pencil/page contact offsets',clear,'nonmanifold',bad)
