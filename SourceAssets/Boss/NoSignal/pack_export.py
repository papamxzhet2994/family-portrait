"""Preserve authoring parts in .blend; merge only exported FBX meshes by pivot and surface."""
import bpy
from pathlib import Path
from collections import defaultdict
root=Path.cwd()
assets=root/'Assets/_Game/Art/Boss/Resources/NoSignal'
src=root/'SourceAssets/Boss/NoSignal'
bpy.ops.wm.open_mainfile(filepath=str(src/'NoSignal.blend'))
groups=defaultdict(list)
for obj in list(bpy.data.objects):
    if obj.type!='MESH' or obj.name=='ScreenGlass':continue
    key=(obj.parent.name if obj.parent else '',obj.active_material.name if obj.active_material else '')
    groups[key].append(obj)
for (pivot,surface),items in groups.items():
    if len(items)<2:continue
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active=items[0]
    for o in items:o.select_set(True)
    bpy.ops.object.join()
    items[0].name=f'{pivot or "body"}__{surface}'
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=str(assets/'NoSignal.fbx'),use_selection=True,
    object_types={'EMPTY','MESH'},axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',
    mesh_smooth_type='OFF',bake_anim=False,path_mode='STRIP')
print('BATCHED DRAW PARTS',sum(1 for o in bpy.data.objects if o.type=='MESH'))
