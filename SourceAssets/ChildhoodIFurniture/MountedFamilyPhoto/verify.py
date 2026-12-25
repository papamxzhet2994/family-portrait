"""Reimport actual legacy/generated FBX; verify mount envelope, UVs and original portrait visibility."""
import bpy,bmesh,math,sys,re
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
root=Path.cwd();kind='MountedFamilyPhoto'
def imp(p):
 bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(p));o=next(o for o in bpy.context.scene.objects if o.type=='MESH')
 vs=[o.matrix_world@x.co for x in o.data.vertices];return o,vs,[(min(x[i]for x in vs),max(x[i]for x in vs)) for i in range(3)]
old,ov,ob=imp(root/'Assets/_Game/Art/Environment/Stage04/Decoration/MountedFamilyPhoto.fbx')
o,v,b=imp(root/'Assets/_Game/Resources/ChildhoodIFurniture/MountedFamilyPhoto/Model.fbx');m=o.data;m.calc_loop_triangles()
assert max(abs(x-y)for p,q in zip(ob,b)for x,y in zip(p,q))<2e-6,(b,ob)
assert len(m.materials)==2 and {q.name for q in m.materials}=={'FPR_MountedFamilyPhoto_Wood','FPR_MountedFamilyPhoto_Print'}
assert min(t.area for t in m.loop_triangles)>1e-12
assert len(m.uv_layers)==1 and all(math.isfinite(x)and 0<=x<=1 for l in m.uv_layers[0].data for x in l.uv)
uv=m.uv_layers[0].data;areas=[]
for t in m.loop_triangles:
 a,b0,c=[uv[i].uv for i in t.loops];areas.append(abs((b0.x-a.x)*(c.y-a.y)-(b0.y-a.y)*(c.x-a.x))/2)
assert min(areas)>1e-12,min(areas)
bm=bmesh.new();bm.from_mesh(m);bmesh.ops.transform(bm,matrix=o.matrix_world,verts=bm.verts[:]);bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=1e-7)
assert all(e.is_manifold for e in bm.edges),sum(not e.is_manifold for e in bm.edges)
seen=set();parts=[]
for q in bm.verts:
 if q in seen:continue
 st=[q];ss=set([q])
 while st:
  q0=st.pop()
  for e in q0.link_edges:
   k=e.other_vert(q0)
   if k not in ss:ss.add(k);st.append(k)
 seen|=ss;parts.append(ss)
assert len(parts)==5,len(parts)
print(kind,'tris',len(m.loop_triangles),'bounds',b,'legacy',ob,'min triangle area',min(t.area for t in m.loop_triangles),'min UV triangle area',min(areas),'all edges manifold; parts',len(parts))
# Flat rear mounting contact at the exact original plane.
bv=BVHTree.FromBMesh(bm);rear=[]
for x,z in [(0,.15),(.20,.05),(-.20,.05),(.20,.25),(-.20,.25)]:
 q,*_=bv.ray_cast(Vector((x,-.03,z)),Vector((0,1,0)),.15);assert q and abs(q.y-.002)<2e-6,(x,z,q);rear.append(q.y)
print('5 rear support rays',rear)
# Front photo is original +Y facing with original mirrored X UV, no added glare overlay.
pm=next(i for i,mat in enumerate(m.materials)if mat.name.endswith('_Print'))
faces=[p for p in m.polygons if p.material_index==pm];assert len(faces)==1,len(faces)
f=faces[0];assert (o.matrix_world.to_3x3()@f.normal).y>.99
corners=[]
for li in f.loop_indices:
 q=v[m.loops[li].vertex_index];U=uv[li].uv;assert abs(U.x-(.2279-q.x)/.4558)<1e-5;assert abs(U.y-(q.z-(.15-.2279*300/640))/(.4558*300/640))<1e-5;corners.append((tuple(q),tuple(U)))
print('Exact original photo orientation/full image UV',corners)
# Sample at 35 actual face rays through molding opening; no wood/card or glass crosses print.
for x in [-.222,-.16,-.08,0,.08,.16,.222]:
 for z in [.047,.10,.15,.20,.253]:
  q,*_=bv.ray_cast(Vector((x,.2,z)),Vector((0,-1,0)),.3);assert q and abs(q.y-.0643)<2e-6,(x,z,q)
print('35 clear portrait-aperture rays; print recessed 5.7mm')
a=(root/'Assets/_Game/Resources/ChildhoodIFurniture/MountedFamilyPhoto/FPR_MountedFamilyPhoto_Print.mat').read_text()
assert a.count('c08178ccbc814dadb8c17aaaf153b440')>=2
assert '_SpecularHighlights: 0' in a and '_EnvironmentReflections: 0' in a and '_Surface: 0' in a
print('Original V4 Family Print.jpg GUID retained; no reflective overlay; PASS')
