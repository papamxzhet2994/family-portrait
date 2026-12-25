"""Re-import actual exported FBX and verify fit, true aperture and contact planes."""
import bpy,bmesh,sys,math
from mathutils import Vector
from mathutils.bvhtree import BVHTree
p=sys.argv[-1];bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=p)
mesh=[x for x in bpy.context.scene.objects if x.type=='MESH'];assert len(mesh)==2;vs=[];faces=[]
byname={}
for o in mesh:
 m=o.data;m.calc_loop_triangles();co=[o.matrix_world@v.co for v in m.vertices];offset=len(vs);vs+=co;faces.extend([tuple(offset+i for i in t.vertices) for t in m.loop_triangles]);assert min(t.area for t in m.loop_triangles)>1e-12;assert len(m.uv_layers)==1;assert all(math.isfinite(x) and 0<=x<=1 for l in m.uv_layers[0].data for x in l.uv)
 bm=bmesh.new();bm.from_mesh(m);bmesh.ops.transform(bm,matrix=o.matrix_world,verts=bm.verts[:]);bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=.00000005);nonmanifold=sum(not e.is_manifold for e in bm.edges);assert nonmanifold==0,(o.name,nonmanifold);bv=BVHTree.FromBMesh(bm);byname['Glass' if 'Pane' in o.name else 'Wood']=bv;bm.free()
 print('MESH',o.name,'tris=',len(m.loop_triangles),'minArea=',min(t.area for t in m.loop_triangles),'mat=',[x.name for x in m.materials],'UV=',len(m.uv_layers[0].data),'manifold')
lo=[min(x[i] for x in vs)for i in range(3)];hi=[max(x[i] for x in vs)for i in range(3)];assert all(abs(a-b)<2e-6 for a,b in zip(lo,[-.59,-.29,0]));assert all(abs(a-b)<2e-6 for a,b in zip(hi,[.59,.29,.4515]));print('AABB',lo,hi)
# Existing Unity group placements rotated 3deg around Y. legacy +Y front, Unity -Z.
# Contact points conservatively test both center and nearby base positions around each prop.
# Glass must remain planar with no wooden slab immediately underneath it.
count=0
for x,y in [(-.38,-.14),(-.21,-.02),(0,0),(.24,-.09),(.38,.14)]:
 for dx,dy in [(0,0),(.05,0),(-.05,0),(0,.045),(0,-.045)]:
  q=Vector((x+dx,y+dy,.52));v=Vector((0,0,-1));gl=byname['Glass'].ray_cast(q,v,.15)[0];assert gl and abs(gl.z-.4515)<1e-6,(q,gl)
  w=byname['Wood'].ray_cast(q,v,.33)[0];assert w is None or w.z<.2,(q,w);count+=1
print('TRUE_APERTURE_CONTACT_RAYS',count)
