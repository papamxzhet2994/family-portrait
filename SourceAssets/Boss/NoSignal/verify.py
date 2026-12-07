"""Round-trip export validation: blender -b --python-exit-code 1 --python SourceAssets/Boss/NoSignal/verify.py."""
from pathlib import Path
import math
import bpy
from mathutils import Vector

assets=Path.cwd()/'Assets/_Game/Art/Boss/Resources/NoSignal/NoSignal.fbx'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(assets),use_image_search=False)
parts=[p for p in bpy.data.objects if p.type=='MESH']
triangles=sum(sum(len(p.vertices)-2 for p in obj.data.polygons) for obj in parts)
assert 10 <= len(parts) <= 28, len(parts)
assert 4000 <= triangles <= 6500, triangles
glass=bpy.data.objects['ScreenGlass']
head=bpy.data.objects['CRT_Head']
port=bpy.data.objects['Port']
assert glass.parent==head and port.parent==head
assert port.matrix_world.translation.y < head.matrix_world.translation.y - .59
assert set(('CableRoot_L','CableRoot_R','CRT_Head','Port','ScreenGlass')).issubset({o.name for o in bpy.data.objects})
assert glass.data.uv_layers.active is not None
coords=[o.matrix_world @ Vector(v) for o in parts for v in o.bound_box]
assert all(math.isfinite(x) for pt in coords for x in pt)
bounds=[(min(pt[i] for pt in coords),max(pt[i] for pt in coords)) for i in range(3)]
assert bounds[2][0]>=-.035 and 3.03<=bounds[2][1]<=3.22,bounds
print(f'NO SIGNAL FBX {len(parts)} material batching parts, {triangles} triangles; bounds {bounds}')
