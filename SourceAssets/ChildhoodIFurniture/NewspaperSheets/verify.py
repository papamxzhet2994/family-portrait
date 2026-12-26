import bpy,sys,math,bmesh
from mathutils import Vector
from mathutils.bvhtree import BVHTree
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=sys.argv[-1])
objs=[o for o in bpy.context.scene.objects if o.type=='MESH'];assert len(objs)==1
o=objs[0];m=o.data;m.calc_loop_triangles()
v=[o.matrix_world@p.co for p in m.vertices]
bbox=tuple(min(p[i] for p in v) for i in range(3))+tuple(max(p[i] for p in v) for i in range(3))
target=(-.258500009775,-.231499999762,.002848984674,.323500007391,.164499998093,.044500023127)
assert max(abs(a-b) for a,b in zip(bbox,target))<2e-6,(bbox,target)
assert len(m.materials)==1 and m.materials[0].name=='FPR_NewspaperSheets'
assert all(t.area>1e-12 for t in m.loop_triangles)
assert len(m.uv_layers)==1 and all(math.isfinite(x) and 0<=x<=1 for uv in m.uv_layers.active.data for x in uv.uv)
bm=bmesh.new();bm.from_mesh(m);bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=1e-7)
bad=sum(not e.is_manifold for e in bm.edges);assert bad==0,bad
seen=set();parts=[]
for vert in bm.verts:
 if vert in seen:continue
 q=[vert];seen.add(vert)
 for n in q:
  for e in n.link_edges:
   x=e.other_vert(n)
   if x not in seen:seen.add(x);q.append(x)
 fs=set(f for x in q for f in x.link_faces)
 vs=[o.matrix_world@p.co for p in q];mapping={p:i for i,p in enumerate(q)}
 tree=BVHTree.FromPolygons(vs,[tuple(mapping[p] for p in f.verts) for f in fs],all_triangles=False)
 a=tuple(min(p[i] for p in vs) for i in range(3));b=tuple(max(p[i] for p in vs) for i in range(3))
 parts.append((a,b,tree,vs))
bm.free()
assert len(parts)==3,len(parts)
parts.sort(key=lambda p:p[0][0]);base=parts[1];left=parts[0];right=parts[2]
# Check the actual per-sheet XY bounds remain in the legacy rectangles.
legacy=[(-.2585,-.1935,.0245,.0775),(-.0805,-.1065,.2025,.1645),(.0405,-.2315,.3235,.0395)]
for (a,b,tree,vs),target in zip(parts,legacy):
 vals=(a[0],a[1],b[0],b[1]);assert max(abs(x-y) for x,y in zip(vals,target))<.0017,(vals,target)
# Dense sampled overlap: upper sheet's actual bottom above lower sheet's actual top.
gaps=[];thick=[]
for other in (left,right):
 a,b,_,_=base;c,d,_,_=other
 lo=(max(a[0],c[0]),max(a[1],c[1]));hi=(min(b[0],d[0]),min(b[1],d[1]))
 for i in range(1,36):
  for j in range(1,36):
   x=lo[0]+(hi[0]-lo[0])*i/36;y=lo[1]+(hi[1]-lo[1])*j/36
   p,*_=base[2].ray_cast(Vector((x,y,.1)),Vector((0,0,-1)),1)
   q,*_=other[2].ray_cast(Vector((x,y,-.04)),Vector((0,0,1)),1)
   if p and q:gaps.append(q.z-p.z)
for a,b,tree,vs in parts:
 for i in (.2,.5,.8):
  for j in (.2,.5,.8):
   x=a[0]+(b[0]-a[0])*i;y=a[1]+(b[1]-a[1])*j
   p,*_=tree.ray_cast(Vector((x,y,.1)),Vector((0,0,-1)),1);q,*_=tree.ray_cast(Vector((x,y,-.04)),Vector((0,0,1)),1)
   assert p and q;thick.append(p.z-q.z)
assert len(gaps)>2000 and min(gaps)>-1e-5,(len(gaps),min(gaps))
assert all(.00025<t<.0009 for t in thick),(min(thick),max(thick))
print('Bounds',bbox,'triangles',len(m.loop_triangles),'min area',min(t.area for t in m.loop_triangles),'thickness rays',len(thick),min(thick),max(thick),'overlap gaps',len(gaps),min(gaps),max(gaps),'nonmanifold',bad)
