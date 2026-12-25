"""Reimport final FBX and check geometry, material/remap name and contact surfaces."""
import bpy,sys,math,bmesh
from mathutils import Vector
from mathutils.bvhtree import BVHTree
path=sys.argv[sys.argv.index('--')+1]
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=path)
mesh=[o for o in bpy.context.scene.objects if o.type=='MESH'];assert len(mesh)==1
o=mesh[0];m=o.data;m.calc_loop_triangles()
coords=[o.matrix_world@v.co for v in m.vertices]
lo=[min(v[k] for v in coords) for k in range(3)];hi=[max(v[k] for v in coords) for k in range(3)]
assert all(abs(a-b)<1e-5 for a,b in zip(lo,[-.430,-.275,0]))
assert all(abs(a-b)<1e-5 for a,b in zip(hi,[.430,.255,.528]))
assert all(t.area>=1e-12 for t in m.loop_triangles)
assert len(m.uv_layers)==1
assert all(0<=c<=1 for uv in m.uv_layers[0].data for c in uv.uv)
assert all(p.normal.length>.99 for p in m.polygons)
assert [x.name for x in m.materials]==['FPR_TelevisionStand']
bm=bmesh.new();bm.from_mesh(m);bmesh.ops.transform(bm,matrix=o.matrix_world,verts=bm.verts[:]);bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=.00000005)
nonmanifold=sum(not e.is_manifold for e in bm.edges);assert nonmanifold==0,nonmanifold
bv=BVHTree.FromBMesh(bm)
hits=[]
for above,z,xy in [(.65,.528,[(x,y) for x in [-.33,0,.33] for y in [-.20,.016,.20]]),
                   (.304,.276,[(x,y) for x in [-.31,-.24,-.08,.21,.31] for y in [-.14,-.08,.033,.14]])]:
 for x,y in xy:
  hit=bv.ray_cast(Vector((x,y,above)),Vector((0,0,-1)),above+.01)
  assert hit[0]!=None and abs(hit[0].z-z)<1e-5,(x,y,hit[0],z)
  hits.append(hit[0].z)
print('TV_VERIFY',{'tris':len(m.loop_triangles),'minArea':min(t.area for t in m.loop_triangles),'uvLayers':len(m.uv_layers),'lo':lo,'hi':hi,'materials':[x.name for x in m.materials],'nonManifold':nonmanifold,'flat_contact_rays':len(hits)})
