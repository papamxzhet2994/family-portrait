import bpy,sys,math
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]); bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(out/'Model.fbx'))
meshes=[o for o in bpy.data.objects if o.type=='MESH']; assert len(meshes)==1
o=meshes[0]; m=o.data; m.calc_loop_triangles(); vs=[o.matrix_world@v.co for v in m.vertices]
lo=[min(v[i] for v in vs) for i in range(3)]; hi=[max(v[i] for v in vs) for i in range(3)]
print('IMPORT',len(m.vertices),len(m.loop_triangles),'minArea',min(t.area for t in m.loop_triangles),'bounds',lo,hi,'pivot',tuple(o.matrix_world.translation),'materials',[x.name for x in m.materials],flush=True)
assert len(m.materials)==1 and min(t.area for t in m.loop_triangles)>1e-12
assert max(abs(a-b) for a,b in zip(lo,[-.185436636209,-.351549685001,-.01184091717]))<1e-5
assert max(abs(a-b) for a,b in zip(hi,[.185436636209,.350507646799,.489499956369]))<1e-5
assert o.matrix_world.translation.length<1e-5
uv=m.uv_layers.active; assert uv and all(0<=c<=1 for d in uv.data for c in d.uv)
def uvarea(t):
 a,b,c=[uv.data[i].uv for i in t.loops]; return abs((b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x))*.5
print('UV: min/max',min(c for d in uv.data for c in d.uv),max(c for d in uv.data for c in d.uv),'zero planar-area',sum(uvarea(t)<1e-10 for t in m.loop_triangles),flush=True)
upper=[v for v in vs if v.z>.40]; print('upper silhouette +Y/-Y',sum(v.y>0 for v in upper),sum(v.y<0 for v in upper),flush=True)
from mathutils.bvhtree import BVHTree
bvh=BVHTree.FromPolygons(vs,[tuple(t.vertices) for t in m.loop_triangles],all_triangles=True)
for x in [-.16,.16]:
 hit,normal,index,distance=bvh.ray_cast(Vector((x,0,-.08)),Vector((0,0,1))); print('ground rail',x,tuple(hit) if hit else 'missing',flush=True); assert hit is not None and abs(hit.z-lo[2])<.006

import numpy as np
for n in ('RockingHorse_3quarter','RockingHorse_gameplay'):
 a=bpy.data.images.load(str(out.parent.parent/(n+'.png'))); b=bpy.data.images.load(str(out.parent/(n+'.png')))
 x=np.array(a.pixels[:],dtype=np.float32).reshape(-1,4)[:,:3]; y=np.array(b.pixels[:],dtype=np.float32).reshape(-1,4)[:,:3]
 diff=np.abs(x-y);print('PIXEL',n,'MAE',float(np.mean(diff)),'pixels >.08',float(np.mean(np.max(diff,axis=1)>.08)),flush=True)