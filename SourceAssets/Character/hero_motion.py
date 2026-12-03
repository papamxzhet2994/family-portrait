"""Meter-scale armature, sockets, and the six in-place motion takes."""
from math import cos, radians, sin, tau

import bpy
from mathutils import Vector


def make_rig():
    skeleton = bpy.data.armatures.new("Hero Skeleton")
    rig = bpy.data.objects.new("Hero_Rig", skeleton)
    bpy.context.collection.objects.link(rig)
    rig.show_in_front = True
    bpy.context.view_layer.objects.active = rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")

    def bone(name, head, tail, parent=None, deform=True):
        node = skeleton.edit_bones.new(name)
        node.head, node.tail, node.use_deform = head, tail, deform
        if parent:
            node.parent = skeleton.edit_bones[parent]
        return node

    bone("Root", (0, 0, 0), (0, 0, .15), deform=False)
    bone("Pelvis", (0, .026, .825), (.007, .017, .975), "Root")
    bone("Spine", (.007, .017, .975), (.005, -.008, 1.128), "Pelvis")
    bone("Chest", (.005, -.008, 1.128), (.014, -.044, 1.297), "Spine")
    bone("Neck", (.014, -.044, 1.297), (.015, -.062, 1.390), "Chest")
    bone("Head", (.015, -.062, 1.390), (.015, -.043, 1.704), "Neck")

    for sign, side in ((-1, "R"), (1, "L")):
        shoulder, elbow = (sign * .229, -.021, 1.246), (sign * .329, -.037, 1.034)
        wrist, palm = (sign * .350, -.094, .828), (sign * .358, -.119, .747)
        hip, knee = (sign * .106, .020, .827), (sign * .121, -.035, .511)
        ankle, toe = (sign * .135, .016, .156), (sign * .138, -.158, .058)
        bone(f"Clavicle_{side}", (.022 * sign, -.035, 1.260), shoulder, "Chest")
        bone(f"UpperArm_{side}", shoulder, elbow, f"Clavicle_{side}")
        bone(f"Forearm_{side}", elbow, wrist, f"UpperArm_{side}")
        bone(f"Hand_{side}", wrist, palm, f"Forearm_{side}")
        bone(f"Thigh_{side}", hip, knee, "Pelvis")
        bone(f"Shin_{side}", knee, ankle, f"Thigh_{side}")
        bone(f"Foot_{side}", ankle, toe, f"Shin_{side}")

    for name, pos, parent, back in [
        ("Head", (.015, -.052, 1.795), "Head", False),
        ("Face", (.014, -.224, 1.549), "Head", False),
        ("Mouth", (.008, -.222, 1.468), "Head", False),
        ("Eyes", (.015, -.191, 1.591), "Head", False),
        ("Neck", (.015, -.114, 1.319), "Neck", False),
        ("Back", (0, .111, 1.179), "Chest", True),
        ("Chest", (.003, -.156, 1.165), "Chest", False),
        ("LeftHand", (.354, -.138, .763), "Hand_L", False),
        ("RightHand", (-.354, -.138, .763), "Hand_R", False),
        ("Waist", (0, -.092, .887), "Pelvis", False),
    ]:
        bone(f"Socket_{name}", pos, (pos[0], pos[1] + (.065 if back else -.065), pos[2]), parent, False)

    bpy.ops.object.mode_set(mode="OBJECT")
    for item in rig.pose.bones:
        item.rotation_mode = "XYZ"
    return rig


def key_pose(rig, frame, rotations=None, bob=(0, 0, 0)):
    rotations = rotations or {}
    for bone in rig.pose.bones:
        if bone.name.startswith("Socket_"):
            continue
        bone.rotation_euler = tuple(radians(angle) for angle in rotations.get(bone.name, (0, 0, 0)))
        bone.keyframe_insert(data_path="rotation_euler", frame=frame, group=bone.name)
    pelvis = rig.pose.bones["Pelvis"]
    # Blender bone-local Y is height for the pelvis.
    pelvis.location = bob
    pelvis.keyframe_insert(data_path="location", frame=frame, group=pelvis.name)


def make_actions(rig):
    actions = {}

    def record(name, frames):
        action = bpy.data.actions.new(name)
        action.use_fake_user = True
        animation = rig.animation_data_create()
        animation.action = action
        for frame, pose, bob in frames:
            key_pose(rig, frame, pose, bob)
        actions[name] = action

    record("Idle", [
        (1, {"Head": (1.3, -1.2, -2.0), "Chest": (-1.6, .7, .8)}, (0, 0, 0)),
        (20, {"Head": (-1, -2.0, -2.6), "Chest": (.8, 1.1, 1.3), "Forearm_L": (-2, 0, 0)}, (0, .008, 0)),
        (37, {"Head": (3.3, -.8, -1.5), "Chest": (-1.2, .4, .4)}, (.004, -.003, 0)),
        (49, {"Head": (1.8, 4.3, .7), "Neck": (.4, 5, 0), "Chest": (-1.2, .4, .4)}, (.002, .001, 0)),
        (60, {"Head": (1.3, -1.2, -2), "Chest": (-1.6, .7, .8)}, (0, 0, 0)),
    ])

    for name, length, stride, drive, lean in [("Walk", 30, 21, 21, -2), ("Run", 22, 38, 43, -13)]:
        keys = []
        for i in range(9):
            phase = i * tau / 8
            pose = {
                "Pelvis": (0, 3.2 * sin(phase), .9 * cos(phase)),
                "Spine": (lean, -4 * sin(phase), 0),
                "Chest": (1.7 * cos(phase * 2), 3 * sin(phase + .3), 0),
                "Head": (2.1 * cos(phase * 2) - lean * .35, -2.5 * sin(phase), -2),
            }
            for offset, side in ((0, "L"), (tau * .5, "R")):
                swing = sin(phase + offset)
                kick = max(0, -cos(phase + offset))
                pose[f"Thigh_{side}"] = (stride * swing - (5 if name == "Run" else 0), 0, 0)
                pose[f"Shin_{side}"] = (drive * kick, 0, 0)
                pose[f"Foot_{side}"] = (-13 * kick - 4.5 * swing, 0, 0)
                pose[f"UpperArm_{side}"] = (-stride * .52 * swing, 0, 0)
                pose[f"Forearm_{side}"] = (-drive * .78 - 9 * max(0, swing), 0, 0)
            keys.append((1 + round(length * i / 8), pose,
                         (.010 * sin(phase), (.020 if name == "Run" else .009) * cos(2 * phase), 0)))
        record(name, keys)

    record("Scream", [
        (1, {}, (0, 0, 0)),
        (4, {"Chest": (9, -5, 1), "Neck": (9, 0, -4), "Head": (8, -4, 1)}, (0, 0, 0)),
        (8, {"Chest": (-11, 0, -1), "Neck": (-10, 0, 1), "Head": (-14, 1, -1),
             "Clavicle_L": (0, 0, -9), "Clavicle_R": (0, 0, 8),
             "UpperArm_L": (-9, 0, 4), "UpperArm_R": (-7, 0, -4)}, (0, 0, 0)),
        (16, {"Chest": (-8, 0, 1), "Neck": (-7, -1, 0), "Head": (-10, -1, -1),
              "Clavicle_L": (0, 0, -6), "Clavicle_R": (0, 0, 6)}, (0, 0, 0)),
        (24, {"Chest": (2, 0, 0), "Head": (3, 0, -1)}, (0, 0, 0)),
        (31, {}, (0, 0, 0)),
    ])
    record("Hurt", [
        (1, {}, (0, 0, 0)),
        (5, {"Spine": (9, 7, -4), "Chest": (-7, 12, 8), "Neck": (7, -7, 5),
             "Head": (10, -8, 7), "UpperArm_L": (-12, 0, 18), "Forearm_R": (-19, 0, 7)}, (-.026, -.031, .019)),
        (13, {"Spine": (-7, -2, 3), "Chest": (4, -4, 0), "Head": (4, 5, -3)}, (.009, -.019, -.01)),
        (23, {}, (0, 0, 0)),
    ])
    record("Death", [
        (1, {}, (0, 0, 0)),
        (11, {"Spine": (8, 5, -8), "Head": (9, 10, -9), "Thigh_L": (-16, 0, 3),
              "Thigh_R": (-14, 2, -4), "Shin_L": (19, 0, 1), "Shin_R": (15, 0, 0)}, (-.025, -.057, .015)),
        (22, {"Pelvis": (12, -9, -26), "Spine": (17, 0, -10), "Chest": (14, -5, 4), "Head": (21, -5, -4),
              "Thigh_L": (-42, 0, 8), "Thigh_R": (-31, 0, -7), "Shin_L": (66, 0, 0), "Shin_R": (58, 0, 0),
              "UpperArm_L": (10, 0, 20), "UpperArm_R": (-19, 0, -21)}, (-.17, -.28, .073)),
        (41, {"Pelvis": (10, -19, -83), "Spine": (4, 0, -12), "Chest": (9, -4, 3), "Head": (19, -14, 8),
              "Thigh_L": (-20, 0, 3), "Thigh_R": (-11, 0, -8), "Shin_L": (38, 0, 0), "Shin_R": (23, 0, 0),
              "UpperArm_L": (22, 0, 14), "UpperArm_R": (-28, 0, -17), "Forearm_R": (-37, 0, 0)}, (-.45, -.62, .087)),
        (57, {"Pelvis": (9, -18, -87), "Spine": (4, 0, -12), "Chest": (9, -4, 3), "Head": (16, -14, 8),
              "Thigh_L": (-20, 0, 3), "Thigh_R": (-11, 0, -8), "Shin_L": (38, 0, 0), "Shin_R": (23, 0, 0),
              "UpperArm_L": (22, 0, 14), "UpperArm_R": (-28, 0, -17), "Forearm_R": (-37, 0, 0)}, (-.45, -.64, .087)),
    ])
    rig.animation_data.action = actions["Idle"]
    bpy.context.scene.frame_set(1)
    return actions
