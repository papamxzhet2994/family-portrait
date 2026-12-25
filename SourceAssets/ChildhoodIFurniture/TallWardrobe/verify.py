"""Re-import both final FBXs, verify hinge reach, UVs and preserved open shelf contact planes."""
import bpy,sys,math,bmesh
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
root=Path(sys.argv[sys.argv.index('--')+1])
for model,desired_y in [('Model',.388281345),('Open',.934243679)]:
 bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(root/(model+'.fbx')))
 obs=[o for o in bpy.context.scene.objects if o.type=='MESH'];assert len(obs)==1
 o=obs[0];m=o.data;m.calc_loop_triangles();co=[o.matrix_world@v.co for v in m.vertices]
 lo=[min(v[k] for v in co) for k in range(3)];hi=[max(v[k] for v in co) for k in range(3)]
 assert max(abs(a-b) for a,b in zip(lo+hi,[-.75,-.319999665,0,.75,desired_y,2.109999895]))<1e-5
 assert all(t.area>=1e-12 for t in m.loop_triangles)
 assert len(m.uv_layers)==1 and all(math.isfinite(c) and 0<=c<=1 for uv in m.uv_layers[0].data for c in uv.uv)
 assert all(p.normal.length>.99 for p in m.polygons);assert [x.name for x in m.materials]==['FPR_TallWardrobe']
 bm=bmesh.new();bm.from_mesh(m);bmesh.ops.transform(bm,matrix=o.matrix_world,verts=bm.verts[:]);bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=.00000005)
 nonmanifold=sum(not e.is_manifold for e in bm.edges)
 samples=0;bv=BVHTree.FromBMesh(bm)
 if model=='Open':
  # Shelves retain original planes. Probe just above shelf at free region and props' old center plane.
  for z in [.5245,1.0475]:
   for x in [-.48,-.25,0,.18,.34,.48]:
    for y in [-.19,-.02,.16]:
     loc,n,i,dist=bv.ray_cast(Vector((x,y,z+.0008)),Vector((0,0,-1)),.002)
     assert loc is not None and abs(loc.z-z)<.00015,(x,y,z,loc)
     samples+=1
 print('VERIFY',model,'tris',len(m.loop_triangles),'minArea',min(t.area for t in m.loop_triangles),'bounds',lo,hi,'UVs',len(m.uv_layers[0].data),'mats',[a.name for a in m.materials],'nonManifold',nonmanifold,'shelf probes',samples)
