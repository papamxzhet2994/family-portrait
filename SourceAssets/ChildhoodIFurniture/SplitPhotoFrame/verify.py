"""Reimport legacy/generated FBX; exact broken rail envelopes and original print UV."""
import bpy,bmesh,math,sys,re
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
root=Path.cwd();kind='SplitPhotoFrame'
def imp(p):
 bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(p));o=next(o for o in bpy.context.scene.objects if o.type=='MESH')
 vs=[o.matrix_world@x.co for x in o.data.vertices];return o,vs,[(min(x[i]for x in vs),max(x[i]for x in vs)) for i in range(3)]
old,ov,ob=imp(root/'Assets/_Game/Art/Environment/Stage04/Distortion/SplitPhotoFrame.fbx')
o,v,b=imp(root/'Assets/_Game/Resources/ChildhoodIFurniture/SplitPhotoFrame/Model.fbx');m=o.data;m.calc_loop_triangles()
assert max(abs(x-y)for p,q in zip(ob,b)for x,y in zip(p,q))<2e-6,(b,ob)
assert len(m.materials)==2 and {q.name for q in m.materials}=={'FPR_SplitPhotoFrame_Wood','FPR_SplitPhotoFrame_Print'}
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
def box(s):return [(min(v.co[k]for v in s),max(v.co[k]for v in s))for k in range(3)]
for lo,hi in [((-.215,0,0),(.238,.058,.396)),((-.211,.001,.045),(.217,.069,.388))]:
 assert any(max(abs(a-b)for (a,c),b in zip(box(s),lo))<2e-6 and max(abs(c-b)for (a,c),b in zip(box(s),hi))<2e-6 for s in parts)
print(kind,'tris',len(m.loop_triangles),'bounds',b,'legacy',ob,'min triangle area',min(t.area for t in m.loop_triangles),'min UV triangle area',min(areas),'all edges manifold; parts',len(parts))
print('Both original broken L rail bounds exact, including offset Y=0/.001 and fronts .058/.069')
bv=BVHTree.FromBMesh(bm);rear=[]
for x,z,target in [(0,.018,0),(.21,.17,0),(-.19,.18,.001),(0,.365,.001)]:
 q,*_=bv.ray_cast(Vector((x,-.03,z)),Vector((0,1,0)),.15);assert q and abs(q.y-target)<2e-6,(x,z,q);rear.append(q.y)
print('4 original rear support rays',rear)
pm=next(i for i,mat in enumerate(m.materials)if mat.name.endswith('_Print'))
faces=[p for p in m.polygons if p.material_index==pm];assert len(faces)==2,len(faces)
for f in faces:
 assert (o.matrix_world.to_3x3()@f.normal).y>.99
 for li in f.loop_indices:
  q=v[m.loops[li].vertex_index];U=uv[li].uv;left=-.1405-.026*(q.z-.0515)/.293
  expected=(.240234375-.1064453125*(q.x-left)/.331,.3837890625+.1064453125*(q.z-.0515)/.293)
  assert abs(U.x-expected[0])<1e-5 and abs(U.y-expected[1])<1e-5,(U,expected)
  assert .133788<U.x<.240235 and .383788<U.y<.490235
print('Both paper fragments preserve exact original silhouette atlas UV and +Y face')
# Verify old crack path is a real paper opening exposing backing rather than raised bar.
for x,z in [(-.142,.296),(-.037,.185),(.056,.213),(.167,.170)]:
 q,*_=bv.ray_cast(Vector((x,.2,z)),Vector((0,-1,0)),.3);assert q and abs(q.y-.051)<2e-6,(x,z,q)
print('4 measured split-ray positions expose recessed backing')
for x,z in [(-.12,.14),(-.08,.12),(.01,.13),(.10,.12),(-.09,.31),(0,.30),(.1,.30)]:
 q,*_=bv.ray_cast(Vector((x,.2,z)),Vector((0,-1,0)),.3);assert q and abs(q.y-.053)<2e-6,(x,z,q)
print('7 unobstructed actual portrait rays across two torn pieces')
a=(root/'Assets/_Game/Resources/ChildhoodIFurniture/SplitPhotoFrame/FPR_SplitPhotoFrame_Print.mat').read_text()
assert a.count('234e3be5998a6da458943e7adc84abdf')>=2
assert '_SpecularHighlights: 0' in a and '_EnvironmentReflections: 0' in a
print('Existing Household atlas GUID retained, no reflective overlay; PASS')
