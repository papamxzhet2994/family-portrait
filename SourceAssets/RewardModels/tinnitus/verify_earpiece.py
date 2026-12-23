"""Offline geometry validation: blender -b -P verify_earpiece.py.
Checks the exported artifact (not the model generator's in-memory mesh).
Unity import, renderer, performance, and PlayMode remain separate checks.
"""
from pathlib import Path
import math,re
import bpy,bmesh
from mathutils import Matrix,Vector
from mathutils.bvhtree import BVHTree
ROOT=Path(__file__).resolve().parents[3]/'Assets/_Game/Resources/RewardModels/tinnitus'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(ROOT/'Model.fbx'))
obj,=[o for o in bpy.context.selected_objects if o.type=='MESH']
m=obj.data;assert not m.validate()
bm=bmesh.new();bm.from_mesh(m)
assert all(v.link_faces for v in bm.verts)
assert all(e.is_manifold for e in bm.edges)
assert all(f.calc_area()>1.e-12 for f in bm.faces)
bm.free()
assert m.uv_layers.active and all(0<=c<=1 for e in m.uv_layers.active.data for c in e.uv)
assert [mat.name for mat in m.materials]==['FP_Tinnitus']
m.calc_loop_triangles()
assert 1000<len(m.loop_triangles)<12000
# Check the actual FBX remappings; the packed map must be linear RGBA.
def guid(n):return re.search(r'(?m)^guid: (\w+)',(ROOT/n).read_text())[1]
meta=(ROOT/'Model.fbx.meta').read_text();material=(ROOT/'FP_Tinnitus.mat').read_text()
assert 'name: FP_Tinnitus' in meta and guid('FP_Tinnitus.mat.meta') in meta and 'addColliders: 0' in meta
assert guid('EarpieceAlbedo.png.meta') in material and guid('EarpieceMetalSmooth.png.meta') in material
assert 'sRGBTexture: 0' in (ROOT/'EarpieceMetalSmooth.png.meta').read_text()
assert 'alphaUsage: 1' in (ROOT/'EarpieceMetalSmooth.png.meta').read_text()
assert '_METALLICSPECGLOSSMAP' in material
points=[obj.matrix_world@v.co for v in m.vertices]
size=[max(p[i] for p in points)-min(p[i] for p in points) for i in range(3)]
assert .47<size[0]<.60 and .15<size[1]<.50 and .17<size[2]<.50
# Rays travel through real machined slots into the recessed interior. A solid
# disk with painted stripes (or a failed Boolean) cannot pass this test.
bvh=BVHTree.FromPolygons(points,[p.vertices for p in m.loop_triangles],all_triangles=True)
T=Matrix.Rotation(math.radians(-51),3,'X');normal=T@Vector((0,-1,0))
for y in [-.055,-.0285,-.001,.0275,.054]:
    _,_,_,distance=bvh.ray_cast(T@Vector((-.131,-.090,.058+y)),-normal,.045)
    assert distance is not None and .026<distance<.043
for y in [-.070,-.041,-.015,.014,.042,.071]:
    _,_,_,distance=bvh.ray_cast(T@Vector((-.131,-.090,.058+y)),-normal,.045)
    assert distance is not None and .012<distance<.024
print('Tinnitus FBX verified:',len(m.loop_triangles),'triangles, size',size,'metres; 5 open grille slots.')
