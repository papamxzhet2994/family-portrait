"""Re-import and verify the FBX, UVs and preserved shelf clearances in Blender."""
import bpy,sys,math,bmesh
from mathutils import Vector
from mathutils.bvhtree import BVHTree
path=sys.argv[sys.argv.index('--')+1]
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=path)
mesh=[o for o in bpy.context.scene.objects if o.type=='MESH'];assert len(mesh)==1
o=mesh[0];m=o.data;m.calc_loop_triangles()
coords=[o.matrix_world@v.co for v in m.vertices]
lo=[min(v[k] for v in coords) for k in range(3)];hi=[max(v[k] for v in coords) for k in range(3)]
assert all(abs(a-b)<1e-5 for a,b in zip(lo,[-.5035,-.1635,0]))
assert all(abs(a-b)<1e-5 for a,b in zip(hi,[.5035,.160,1.804]))
assert all(t.area>=1e-12 for t in m.loop_triangles)
assert len(m.uv_layers)==1
assert all(math.isfinite(c) and 0<=c<=1 for uv in m.uv_layers[0].data for c in uv.uv)
assert all(p.normal.length>.99 for p in m.polygons)
assert [x.name for x in m.materials]==['FPR_OpenBookcase']
bm=bmesh.new();bm.from_mesh(m);bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=.00000005)
nonmanifold=sum(not e.is_manifold for e in bm.edges)
# Test nine positions on all shelf support regions. Old shelf planes
# z=.099/.484/.894/1.334/1.804; jar anchor at .897 keeps 3 mm gap.
tree=BVHTree.FromPolygons(coords,[tuple(p.vertices) for p in m.polygons],all_triangles=True)
checks=[]
for h,ceil in [(.099,.436),(.484,.846),(.894,1.286),(1.334,1.735),(1.804,1.9)]:
 for x in [-.24,0,.24]:
  for y in [-.1,0,.1]:
   loc,normal,index,distance=tree.ray_cast(Vector((x,y,ceil-.005)),Vector((0,0,-1)),ceil-h+.02)
   assert loc is not None
   checks.append(loc.z)
   assert abs(loc.z-h)<1e-5,(x,y,h,loc)
print("FINAL_VERIFY",{'tris':len(m.loop_triangles),'minArea':min(t.area for t in m.loop_triangles),'uvLayers':len(m.uv_layers),'lo':lo,'hi':hi,'materials':[x.name for x in m.materials],'nonManifold':nonmanifold,'shelfSupportProbes':len(checks)})
