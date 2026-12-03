"""Non-Unity verification using the existing rig's real clips in Blender 4.3.

blender -b --python-exit-code 1 --python verify_arm_weights.py -- old.fbx repaired.fbx YoungMan.fbx
"""
from collections import defaultdict
import sys
import bpy
import numpy as np
from io_scene_fbx import parse_fbx


def same_asset(before, after):
    """Only alter the per-bone skin clusters, not bind matrices or vertex data."""
    assert before.id == after.id and before.props_type == after.props_type
    assert before.props == after.props or before.id in (b'FileId', b'CreationTime')
    a, b = before.elems, after.elems
    if before.id == b'Deformer' and b'Cluster' in before.props:
        a = [n for n in a if n.id not in (b'Indexes', b'Weights')]
        b = [n for n in b if n.id not in (b'Indexes', b'Weights')]
    assert len(a) == len(b)
    for left, right in zip(a, b):
        same_asset(left, right)


def vertices(obj):
    a = np.zeros(len(obj.data.vertices) * 3, dtype=np.float32)
    obj.data.vertices.foreach_get('co', a)
    return a.reshape(-1, 3)


def inspect(path, animations, expect_fixed):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=path, use_image_search=False)
    mesh = next(o for o in bpy.data.objects if o.type == 'MESH')
    rig = mesh.parent
    before = vertices(mesh)
    shared = defaultdict(list)
    for i, point in enumerate(before):
        if .68 < point[2] < 1.48 and abs(point[0]) > .15:
            shared[tuple(np.rint(point / 2e-6).astype(int))].append(i)
    duplicates = [indices for indices in shared.values() if len(indices) > 1]
    a = np.array([group[0] for group in duplicates for _ in group[1:]], dtype=int)
    b = np.array([i for group in duplicates for i in group[1:]], dtype=int)
    assert a.size > 100 and a.size == b.size
    bpy.ops.import_scene.fbx(filepath=animations, use_image_search=False)
    rig.animation_data_create()
    for name in ('Idle', 'Walk', 'Run', 'Scream', 'Hurt', 'Death'):
        action = next(item for item in bpy.data.actions if item.name.startswith('Hero_Rig')
                      and item.name.endswith('|' + name))
        assert any(curve.data_path.startswith('pose.bones') for curve in action.fcurves)
        rig.animation_data.action = action
        worst = 0.
        count = 0
        start, stop = map(int, action.frame_range)
        for frame in sorted(set(np.linspace(start, stop, 10).round().astype(int).tolist())):
            bpy.context.scene.frame_set(frame)
            current = vertices(mesh.evaluated_get(bpy.context.evaluated_depsgraph_get()))
            distance = np.linalg.norm(current[a] - current[b], axis=1)
            worst = max(worst, float(distance.max()))
            count = max(count, int(np.count_nonzero(distance > .001)))
        print(path, name, 'worst seam mm:', round(worst * 1000, 5), 'pairs > 1 mm:', count,
              flush=True)
        if expect_fixed:
            assert worst < 0.00001
    if expect_fixed:
        assert all(1 <= len(vertex.groups) <= 4 and abs(1 - sum(g.weight for g in vertex.groups)) < 1e-4
                   for vertex in mesh.data.vertices)


if __name__ == "__main__":
    old, new, animations = sys.argv[sys.argv.index('--') + 1:]
    left, lv = parse_fbx.parse(old)
    right, rv = parse_fbx.parse(new)
    assert lv == rv
    same_asset(left, right)
    print("PASS mesh, bones, bind matrices, materials, UVs and authored shape keys identical")
    inspect(old, animations, False)
    inspect(new, animations, True)
