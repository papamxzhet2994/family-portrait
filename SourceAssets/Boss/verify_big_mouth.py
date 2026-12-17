"""Verify rig, geometry, UVs and isolated takes after Blender FBX reimport."""

import sys
import wave
from pathlib import Path

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
from build_big_mouth import ART, DURATIONS, REPO


def action_curves(action):
    return sum(len(bag.fcurves) for layer in action.layers for strip in layer.strips
               for slot in action.slots if (bag := strip.channelbag(slot)))


def measure_floor_contact(armature, action, body):
    low, high = float("inf"), -float("inf")
    armature.animation_data.action = action
    depsgraph = bpy.context.evaluated_depsgraph_get()
    start, end = map(round, action.frame_range)
    for frame in range(start, end + 1):
        bpy.context.scene.frame_set(frame)
        obj = body.evaluated_get(depsgraph)
        mesh = obj.to_mesh()
        heights = [(obj.matrix_world @ vertex.co).z for vertex in mesh.vertices]
        obj.to_mesh_clear()
        low, high = min(low, min(heights)), max(high, max(heights))
    return low, high


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(ART / "BigMouth.fbx"))
    body = bpy.data.objects["Body"]
    wounds = bpy.data.objects["PhaseWounds"]
    armature = bpy.data.objects["Puppet"]
    assert armature.type == "ARMATURE", armature.type
    for bone, parent in (("Jaw", "Head"), ("Eye_L", "Head"), ("Eye_R", "Head"),
                         ("MouthSocket", "Head"), ("Arm_L", "Trunk"),
                         ("Arm_R", "Trunk"), ("Foot_L", "Root"), ("Foot_R", "Root")):
        assert armature.data.bones[bone].parent.name == parent, bone
    for mesh in (body, wounds):
        data = mesh.data
        data.calc_loop_triangles()
        assert len(data.materials) == 1 and len(data.uv_layers) == 1
        assert all(triangle.area > 1e-8 for triangle in data.loop_triangles)
        assert all(1 <= len(vertex.groups) <= 2 and
                   abs(sum(group.weight for group in vertex.groups) - 1) < .001 for vertex in data.vertices)
        assert all(0 <= axis <= 1 for loop in data.uv_layers[0].data for axis in loop.uv), mesh.name
        print(mesh.name, len(data.loop_triangles), "triangles",
              tuple(round(dim, 3) for dim in mesh.dimensions), "meters (X,Y,Z)")
    min_floor, max_height = float("inf"), -float("inf")
    for name, duration in DURATIONS.items():
        found = [action for action in bpy.data.actions if action.name.split("|")[-1] == name]
        assert len(found) == 1, (name, found)
        assert round(found[0].frame_range[1] - found[0].frame_range[0]) == duration, name
        assert action_curves(found[0]) >= 60, name
        floor, height = measure_floor_contact(armature, found[0], body)
        min_floor, max_height = min(floor, min_floor), max(height, max_height)
        assert floor >= -.025, (name, floor)
    assert len(bpy.data.actions) == len(DURATIONS), [action.name for action in bpy.data.actions]
    print(len(bpy.data.actions), "authored takes:", ", ".join(DURATIONS))
    print(f"Animated body envelope across baked frames: {min_floor:.3f}–{max_height:.3f} m above floor")
    wavs = sorted((REPO / "Assets/_Game/Audio/Boss").glob("BigMouth*.wav"))
    names = "Breath Grind Laugh Inhale Shout Bite MilkTeeth Spit Slam Knell Hurt HurtLow HurtHigh Phase Death Burst"
    assert {wav.stem for wav in wavs} == {"BigMouth" + name for name in names.split()}
    for wav in wavs:
        with wave.open(str(wav), "rb") as stream:
            assert (stream.getnchannels(), stream.getsampwidth(), stream.getframerate()) == (1, 2, 32_000), wav.name
            assert stream.readframes(1) == b"\0\0", wav.name
            stream.setpos(stream.getnframes() - 1)
            assert stream.readframes(1) == b"\0\0", wav.name
    print(len(wavs), "mono WAVs 32 kHz / PCM16, silent endpoints")


if __name__ == "__main__":
    main()
