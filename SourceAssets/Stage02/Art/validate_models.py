"""Verify exported creature meshes, skinning, action durations and floor contact."""

from pathlib import Path

import bpy


MODELS = Path(__file__).resolve().parents[3] / "Assets/_Game/Art/Stage02"
DURATIONS = {"Idle": 24, "Chase": 18, "Telegraph": 18, "Attack": 12,
             "Recovery": 18, "Hurt": 9, "Death": 24, "Spawn": 16, "Reposition": 18}


def curve_count(action):
    if hasattr(action, "fcurves"):
        return len(action.fcurves)
    return sum(len(bag.fcurves)
               for layer in action.layers
               for strip in layer.strips
               for slot in action.slots
               if (bag := strip.channelbag(slot)))


def minimum_height(armature, mesh, action):
    armature.animation_data.action = action
    depsgraph = bpy.context.evaluated_depsgraph_get()
    lowest = float("inf")
    start, end = map(round, action.frame_range)
    for frame in range(start, end + 1):
        bpy.context.scene.frame_set(frame)
        obj = mesh.evaluated_get(depsgraph)
        posed = obj.to_mesh()
        lowest = min(lowest, min((obj.matrix_world @ vertex.co).z for vertex in posed.vertices))
        obj.to_mesh_clear()
    return lowest


def verify(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(path))
    mesh = next(obj for obj in bpy.data.objects if obj.type == "MESH")
    mesh.data.calc_loop_triangles()
    assert all(triangle.area > 1e-8 for triangle in mesh.data.loop_triangles), path.name
    print(path.name, len(mesh.data.loop_triangles), "triangles",
          tuple(round(dim, 3) for dim in mesh.dimensions), "meters (X,Y,Z)", flush=True)
    if path.stem == "BrokenMicrophone":
        return

    uv = mesh.data.uv_layers.active
    assert uv and len(uv.data) == len(mesh.data.loops), path.name
    unique_uvs = {tuple(round(axis, 5) for axis in loop.uv) for loop in uv.data}
    assert len(unique_uvs) >= 40, path.name
    armature = next(obj for obj in bpy.data.objects if obj.type == "ARMATURE")
    if path.stem == "Watcher":
        assert armature.data.bones["Iris"].parent.name == "Head"
    assert all(len(vertex.groups) == 1 and vertex.groups[0].weight > .999
               for vertex in mesh.data.vertices), path.name
    actions = {action.name.rsplit("|", 1)[-1]: action for action in bpy.data.actions}
    expected = DURATIONS | ({"Frenzy": 24} if path.stem == "Tantrum" else {})
    assert set(actions) == set(expected) and len(bpy.data.actions) == len(expected), path.name
    for name, duration in expected.items():
        action = actions[name]
        start, end = action.frame_range
        assert round(end - start) == duration and curve_count(action) > 12, (path.name, name)
        if path.stem in ("Crawler", "Toy"):
            floor = minimum_height(armature, mesh, action)
            assert floor >= (-.057 if name == "Spawn" else -.016), (path.name, name, floor)
    print(len(actions), "takes", ", ".join(expected), "|", len(unique_uvs), "distinct UVs", flush=True)


if __name__ == "__main__":
    for model in sorted(MODELS.glob("*.fbx")):
        verify(model)
