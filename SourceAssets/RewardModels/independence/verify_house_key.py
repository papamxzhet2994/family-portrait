"""Offline geometry validation: blender -b -P verify_house_key.py.
Validates the real imported FBX, not the generating mesh. Unity checks separate.
"""
from pathlib import Path
import math,re
import bpy,bmesh
from mathutils import Vector,Matrix
from mathutils.bvhtree import BVHTree
ROOT=Path(__file__).resolve().parents[3]/'Assets/_Game/Resources/RewardModels/independence'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(ROOT/'Model.fbx'))
ob,=[o for o in bpy.context.selected_objects if o.type=='MESH'];m=ob.data
assert not m.validate()
bm=bmesh.new();bm.from_mesh(m)
assert all(v.link_faces for v in bm.verts)
assert all(e.is_manifold for e in bm.edges)
bm.free()
m.calc_loop_triangles()
assert all(t.area>=1.e-12 for t in m.loop_triangles)
assert m.uv_layers.active and all(0<=j<=1 for e in m.uv_layers.active.data for j in e.uv)
assert [mat.name for mat in m.materials]==['FP_Independence']
p=[ob.matrix_world@v.co for v in m.vertices]
size=[max(v[i] for v in p)-min(v[i] for v in p) for i in range(3)]
assert .44<size[0]<.60 and .14<size[1]<.35 and .10<size[2]<.34
# No accidental intersections of the steel ring and brass blade/bow; this is
# meaningful only on the exported artifact. UV bands distinguish the materials.
key=[];ring=[]
for t in m.loop_triangles:
    band=sum(m.uv_layers.active.data[i].uv.y for i in t.loops)/3
    (key if band>.43 else ring).append(tuple(t.vertices))
a=BVHTree.FromPolygons(p,key,all_triangles=True);b=BVHTree.FromPolygons(p,ring,all_triangles=True)
assert not a.overlap(b),'Split ring penetrates solid brass'
T=Matrix.Rotation(math.radians(-54),3,'X');normal=T@Vector((0,-1,0))
for x,y in [(-.093,.011),(-.088,.025),(-.094,.005),(-.097,-.003)]:
    hit=a.ray_cast(T@Vector((x,-.06,y)),-normal,.12)
    assert hit[3] is None,'Bow bore is blocked'
for x,y in [(-.052,.011),(-.011,-.015),(.082,.010)]:
    assert a.ray_cast(T@Vector((x,-.06,y)),-normal,.12)[3] is not None
# The ring actually passes within the opening. The surrounding solid brass is
# excluded by the separate BVH test rather than inferred from a painted image.
assert any(b.ray_cast(T@Vector((x,-.06,y)),-normal,.12)[3] is not None for x,y in
           [(-.093,.011),(-.088,.025),(-.094,.005),(-.097,-.003),(-.105,.016)])
def guid(n):return re.search(r'(?m)^guid: (\w+)',(ROOT/n).read_text())[1]
meta=(ROOT/'Model.fbx.meta').read_text();mat=(ROOT/'FP_Independence.mat').read_text()
assert 'name: FP_Independence' in meta and guid('FP_Independence.mat.meta') in meta and 'addColliders: 0' in meta
assert guid('KeyAlbedo.png.meta') in mat and guid('KeyMetalSmooth.png.meta') in mat
assert 'sRGBTexture: 0' in (ROOT/'KeyMetalSmooth.png.meta').read_text()
assert 'alphaUsage: 1' in (ROOT/'KeyMetalSmooth.png.meta').read_text()
assert '_METALLICSPECGLOSSMAP' in mat
print('Independence FBX verified:',len(m.loop_triangles),'triangles; minimum triangle area',min(t.area for t in m.loop_triangles),
      '; actual bore threaded without steel/brass intersections; size',size)
