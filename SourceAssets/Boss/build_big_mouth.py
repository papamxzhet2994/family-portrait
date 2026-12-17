"""FAMILY PORTRAIT: rig and export the Meshy Big Mouth supplied by the author.

blender -b -Y -P SourceAssets/Boss/build_big_mouth.py -- --source <original.blend>
The editable game rig can also be exported directly using --reexport.
"""
import math
import sys
from pathlib import Path

import bpy
import bmesh
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree


SOURCE = Path(__file__).resolve().parent
REPO = SOURCE.parents[1]
ART = REPO / "Assets/_Game/Art/Boss"
FPS = 24
MATERIAL = "BigMouth_FadedSkin"
SCALE = 1.86
BASE = -.839208

# The source is in a four-point crouch, facing -Y after the object's rotation.
def point(x, y, z):
    return Vector((x * SCALE, y * SCALE, (z - BASE) * SCALE + .012))


def ease(lo, hi, value):
    t = min(1., max(0., (value - lo) / (hi - lo)))
    return t * t * (3 - 2 * t)


def surface_weights(x, y, z):
    side = "_L" if x < 0 else "_R"
    a = abs(x)
    # The ragged cuffs hang in front of the thighs. Account for the depth
    # discontinuity to keep the fingers planted when the head turns.
    sleeve = ease(.40, .62, a) * ease(.64, .29, y) * ease(-.45, -.06, y)
    if a > .47 and z < -.23 and y < .4:
        sleeve = 1.
    arm = sleeve * ease(.51, -.18, z)
    leg = ease(-.19, -.58, z) * ease(.13, .39, y)
    if z < -.45 and y > .3:
        leg = 1.
    face = ease(.10, -.34, y) * ease(-.41, -.18, z)
    face = max(face, ease(.29, .71, z) * ease(.52, -.07, y))
    jaw = ease(.13, -.09, z + .18 * a) * ease(-.17, -.50, y) * ease(.56, .34, a)
    eye = ease(1., .42, math.hypot((a - .238) / .145, (z - .375) / .095)) * ease(-.61, -.75, y)
    if arm > .01:
        return {"Arm" + side: arm, "Trunk": 1. - arm}
    if leg > .01:
        return {"Foot" + side: leg, "Trunk": 1. - leg}
    if jaw > .01:
        return {"Jaw": jaw, "Head": 1. - jaw}
    if eye > .01:
        return {"Eye" + side: eye, "Head": 1. - eye}
    return {"Head": face, "Trunk": 1. - face}


def bind(obj, rig, weights):
    for bone in rig.data.bones:
        obj.vertex_groups.new(name=bone.name)
    for i, group in enumerate(weights):
        for name, strength in group.items():
            if strength > 0.00001:
                obj.vertex_groups[name].add([i], strength, 'REPLACE')
    obj.parent = rig
    obj.modifiers.new("Performance", "ARMATURE").object = rig


def import_body(path, puppet):
    with bpy.data.libraries.load(str(path)) as (available, assets):
        assert "output_unwrapped" in available.objects
        assets.objects = ["output_unwrapped"]
    body = assets.objects[0]
    bpy.context.collection.objects.link(body)
    bpy.context.view_layer.objects.active = body
    body.select_set(True)
    body.name = body.data.name = "Body"
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    material = body.data.materials[0]
    material.name = MATERIAL
    # Keep packed source texture bytes intact. Unity creates the runtime mip chain.
    for node in list(material.node_tree.nodes):
        if node.type != 'TEX_IMAGE':
            continue
        image = node.image
        if image.name not in ("texture_0.png", "texture_0_normal.png"):
            material.node_tree.nodes.remove(node)
            bpy.data.images.remove(image)
            continue
        texture = ART / ("BigMouth_Atlas.png" if image.name == "texture_0.png" else "BigMouth_Normal.png")
        assert image.packed_file and image.packed_file.data.startswith(b"\x89PNG")
        texture.write_bytes(image.packed_file.data)
        image.unpack(method='REMOVE')
        image.filepath = str(texture)
        image.name = texture.name
        image.reload()
    for node in material.node_tree.nodes:
        if node.type == 'BSDF_PRINCIPLED':
            node.inputs['Metallic'].default_value = 0.
            node.inputs['Roughness'].default_value = .79
        if node.type == 'NORMAL_MAP':
            node.inputs['Strength'].default_value = .62
    # Preserve the eyelids and teeth in the small camera close-up.
    detail = body.vertex_groups.new(name="Face")
    detail.add(range(len(body.data.vertices)), 1., 'REPLACE')
    detail.add([v.index for v in body.data.vertices if v.co.y < -.43 and v.co.z > -.25], .32, 'REPLACE')
    mod = body.modifiers.new("Stage reduction", 'DECIMATE')
    mod.ratio = .135
    mod.vertex_group = detail.name
    mod.vertex_group_factor = 1.8
    mod.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier=mod.name)
    body.vertex_groups.clear()
    mesh = body.data
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.triangulate(bm, faces=list(bm.faces))
    bmesh.ops.dissolve_degenerate(bm, edges=list(bm.edges), dist=.00008)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.calc_area() <= 4e-9], context='FACES')
    bm.to_mesh(mesh)
    bm.free()
    weights = []
    for v in mesh.vertices:
        weights.append(surface_weights(*v.co))
        v.co = point(*v.co)
    for p in mesh.polygons:
        p.use_smooth = True
    mesh.update()
    bind(body, puppet, weights)
    return body


def tears(body, puppet):
    # Three tracks of dried ink follow the actual curved cheek, including its folds.
    mesh = body.data
    tree = BVHTree.FromPolygons([v.co[:] for v in mesh.vertices], [p.vertices[:] for p in mesh.polygons])
    points, faces = [], []
    def on_skin(x, z):
        origin = point(x, -1.2, z)
        hit, _, _, _ = tree.ray_cast(origin, Vector((0, 1, 0)))
        assert hit is not None
        return hit + Vector((0, -.012, 0))
    for x, start, end, size in ((-.255,.343,.241,.021),(-.30,.341,.282,.010),
                                 (.241,.345,.258,.015),(.297,.357,.251,.009)):
        for i in range(13):
            t = i / 12
            mid = x * (1 + .19 * t) + math.sin(7 * t) * .006
            radius = size * (.84 - .52*t + .35*math.cos(9*t)) if i < 12 else .0012
            z = start + t * (end - start)
            k = len(points)
            points += [on_skin(mid + d * radius, z) for d in (-1, 1)]
            if i:
                faces.append((k-2, k, k+1, k-1))
    data = bpy.data.meshes.new("PhaseWounds")
    data.from_pydata(points, [], faces)
    data.materials.append(mesh.materials[0])
    uv = data.uv_layers.new(name="Ink")
    # Sample the inside of the mouth instead of adding a second material.
    _, _, face, _ = tree.ray_cast(point(0, -1.2, .06), Vector((0, 1, 0)))
    sample = mesh.uv_layers.active.data[mesh.polygons[face].loop_start].uv.copy()
    for loop in data.loops:
        i = loop.vertex_index
        uv.data[loop.index].uv = sample + Vector((i % 2, i // 2 % 13)) * .00012
    data.update()
    obj = bpy.data.objects.new("PhaseWounds",data)
    bpy.context.collection.objects.link(obj)
    bind(obj,puppet,[surface_weights(p.x/SCALE, p.y/SCALE, (p.z-.012)/SCALE+BASE) for p in points])
    return obj


DURATIONS = {
    "Intro": 72, "Idle": 48, "Move": 22, "TelegraphBite": 22,
    "TelegraphScream": 28, "TelegraphSpit": 23, "TelegraphLaugh": 28,
    "TelegraphSlam": 30, "Bite": 14, "Scream": 15, "ProjectileAttack": 15,
    "Laugh": 20, "Slam": 18, "Recovery": 21, "PhaseTransition": 28,
    "Hurt": 7, "Death": 53,
    "TelegraphMilkTeeth": 30, "MilkTeeth": 36, "TelegraphKnell": 36, "Knell": 54,
}


def rig():
    armature = bpy.data.armatures.new("Puppet")
    obj = bpy.data.objects.new("Puppet", armature)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    bones = [
        ("Root", point(0, .28, -.75), None), ("Trunk", point(0, .30, -.28), "Root"),
        ("Head", point(0, -.09, .18), "Trunk"), ("Jaw", point(0, -.26, .12), "Head"),
        ("Eye_L", point(-.236, -.77, .37), "Head"), ("Eye_R", point(.236, -.77, .37), "Head"),
        ("MouthSocket", point(0, -.83, .052), "Head"),
        ("Arm_L", point(-.56, .09, .28), "Trunk"), ("Arm_R", point(.56, .09, .28), "Trunk"),
        ("Foot_L", point(-.275, .47, -.34), "Root"), ("Foot_R", point(.275, .47, -.34), "Root"),
    ]
    for name, position, parent in bones:
        bone = armature.edit_bones.new(name)
        bone.head = position
        # Along +Y so the anatomical jaw hinge uses Blender local X.
        bone.tail = Vector(position) + Vector((0, .20, 0))
        if parent:
            bone.parent = armature.edit_bones[parent]
    bpy.ops.object.mode_set(mode="OBJECT")
    obj.animation_data_create()
    return obj


def rotation(pitch=0., yaw=0., roll=0.):
    return (pitch, roll, yaw)


def pose(jaw=0., nod=0., tilt=0., turn=0., h=0., lean=0., push=0.,
         arm_l=0., arm_r=0., left=0., right=0., eye=0., eye_open=1., breath=1.,
         fall=0., shift=0.):
    # Retarget the original performance to the open jaw, planted knuckles and short legs.
    jaw = min(19., jaw * .84 - 26)
    nod = .75 * nod - 15
    tilt *= .74
    turn *= .68
    arm_l *= .49
    arm_r *= .49
    left *= .65
    right *= .65
    if lean < 50.:
        lean *= .55
    return {
        "Root": (rotation(lean, 0, fall), (shift, push, h), (1., 1., 1.)),
        "Trunk": (rotation(-lean / 4), (0, 0, 0), (1., 1., breath)),
        "Head": (rotation(nod, turn, tilt), (0, 0, 0), (1., 1., 1.)),
        "Jaw": (rotation(jaw), (0, 0, 0), (1., 1., 1.)),
        "Arm_L": (rotation(arm_l, 0, -arm_l / 5), (0, 0, 0), (1., 1., 1.)),
        "Arm_R": (rotation(arm_r, 0, arm_r / 5), (0, 0, 0), (1., 1., 1.)),
        "Foot_L": (rotation(left), (0, 0, max(0., left) * .002), (1., 1., 1.)),
        "Foot_R": (rotation(right), (0, 0, max(0., right) * .002), (1., 1., 1.)),
        "Eye_L": (rotation(1, eye), (eye * .0014, 0, 0), (1., 1., eye_open)),
        "Eye_R": (rotation(-1, eye * .7), (eye * .001, 0, 0), (1., 1., eye_open)),
    }


def animate(obj, body):
    quiet = pose(jaw=6, nod=2, tilt=-4, eye=-6, breath=.97)
    heavy = pose(jaw=10, nod=-1, tilt=-2, eye=7, breath=1.06, h=.036, arm_l=5)
    curled = pose(jaw=0, nod=24, tilt=-13, lean=17, h=-.19, eye_open=.24, arm_l=22, arm_r=13)
    laugh_wind = pose(jaw=42, nod=-24, tilt=12, h=.085, arm_l=-26, arm_r=-19, eye_open=.38)
    shout_wind = pose(jaw=31, nod=-17, tilt=-2, lean=-10, push=.1, arm_l=-22, arm_r=-10, breath=1.10)
    bite_wind = pose(jaw=48, nod=-10, tilt=-13, lean=-11, push=.15, h=-.12, arm_l=-9, arm_r=-39)
    spit_wind = pose(jaw=5, nod=12, tilt=5, lean=-5, push=.11, eye_open=.56, breath=1.10)
    slam_wind = pose(jaw=29, nod=-23, lean=-20, h=.22, arm_l=-38, arm_r=-41, breath=1.08)
    slam_hit = pose(jaw=33, nod=34, lean=11, h=-.24, push=-.14, arm_l=32, arm_r=38, eye_open=.4)
    hurt = pose(jaw=24, nod=-13, tilt=17, turn=8, h=-.06, eye=-13, eye_open=.42, arm_l=-12)
    stagger = pose(jaw=52, nod=-8, tilt=13, turn=-12, lean=-5, h=-.085, eye_open=.5, arm_r=34)
    dead = pose(jaw=13, nod=7, tilt=-9, turn=12, lean=68, h=-.49, push=-.09, fall=-9, shift=-.11,
                arm_l=-46, arm_r=26, left=24, right=-16, eye_open=.11, breath=.91)

    bite_hold = pose(jaw=44, nod=-8, tilt=18, turn=-12, lean=-12, push=.11,
                     arm_l=-32, arm_r=11, eye=14, breath=1.07)
    knell_hold = pose(jaw=24, nod=-32, tilt=-4, lean=-15, push=.16, h=.16,
                      arm_l=-35, arm_r=-37, eye_open=.24, breath=1.14)
    takes = {
        # The main snap comes at 17% and the two echoes follow at 41% and 64%.
        "TelegraphMilkTeeth": [(0, quiet), (7, pose(jaw=1, nod=10, tilt=5, eye=-11)),
                               (15, pose(jaw=30, nod=-7, tilt=-9, turn=8, arm_l=-11)),
                               (18, pose(jaw=1, nod=3, tilt=-6, eye_open=.31)),
                               (27, bite_hold), (30, bite_hold)],
        "MilkTeeth": [(0, bite_hold), (4, pose(jaw=51, nod=-1, tilt=8, arm_l=-21)),
                      (6, pose(jaw=-4, nod=17, push=-.16, lean=10, eye_open=.29, arm_l=32, arm_r=19)),
                      (9, pose(jaw=5, nod=12, tilt=-9, turn=-7, arm_l=19, arm_r=11)),
                      (12, pose(jaw=38, nod=-8, tilt=-12, turn=-9, arm_r=-27, eye=8)),
                      (15, pose(jaw=0, nod=13, tilt=-6, turn=-9, lean=7, arm_r=34, eye_open=.45)),
                      (20, pose(jaw=32, nod=-5, tilt=14, turn=9, arm_l=-19, eye=-11)),
                      (23, pose(jaw=1, nod=11, tilt=8, turn=9, lean=4, arm_l=24, eye_open=.38)),
                      (29, pose(jaw=10, nod=8, tilt=11, eye=-8, breath=1.05)),
                      (36, pose(jaw=16, nod=10, tilt=3, h=-.085, arm_l=12, arm_r=11))],
        "TelegraphKnell": [(0, quiet), (9, curled),
                           (16, pose(jaw=1, nod=11, tilt=-7, lean=-4, arm_l=14, arm_r=12, eye_open=.4)),
                           (29, knell_hold), (32, pose(jaw=28, nod=-28, tilt=3, lean=-14, push=.13,
                                                    arm_l=-27, arm_r=-31, eye_open=.52, breath=1.12)),
                           (36, knell_hold)],
        "Knell": [(0, knell_hold), (4, pose(jaw=50, nod=-14, lean=-6, arm_l=-15, arm_r=-18)),
                  (6, pose(jaw=54, nod=9, lean=8, push=-.18, h=-.08, arm_l=32, arm_r=37, breath=1.10)),
                  (10, pose(jaw=46, nod=3, tilt=-8, lean=4, arm_l=14, arm_r=18, eye_open=.43)),
                  (15, pose(jaw=53, nod=-8, tilt=4, arm_l=6, arm_r=14, breath=1.08)),
                  (20, pose(jaw=44, nod=3, tilt=7, turn=6, lean=4, arm_l=16, arm_r=18)),
                  (25, pose(jaw=51, nod=-3, tilt=1, lean=2, eye_open=.67, breath=1.05)),
                  (32, pose(jaw=38, nod=4, tilt=-6, turn=-7, arm_l=8, arm_r=18, eye=9)),
                  (40, pose(jaw=29, nod=16, tilt=-11, lean=8, arm_l=12, arm_r=17, eye_open=.36)),
                  (47, pose(jaw=11, nod=18, tilt=-3, lean=6, arm_l=22, arm_r=14, breath=.95)),
                  (54, pose(jaw=16, nod=10, tilt=3, h=-.085, arm_l=12, arm_r=11))],
        "Intro": [(0, curled), (13, curled), (29, heavy), (39, laugh_wind), (45, pose(jaw=22, nod=-16, tilt=9)),
                  (52, laugh_wind), (60, pose(jaw=34, nod=-3, tilt=7, eye=-13)), (72, quiet)],
        "Idle": [(0, quiet), (12, heavy), (23, quiet),
                 (29, pose(jaw=8, nod=1, tilt=-3, eye=10, eye_open=.25)),
                 (35, pose(jaw=11, nod=-2, tilt=-4, eye=12)), (48, quiet)],
        "Move": [(0, pose(jaw=11, nod=9, tilt=-7, turn=-8, lean=4, fall=-4, shift=-.088,
                         arm_l=26, arm_r=-35, left=31, right=-21, eye=10)),
                 (4, pose(jaw=18, nod=3, tilt=-12, lean=-4, fall=-3, shift=-.055,
                          arm_l=1, arm_r=-6, left=4, right=-8, eye=17, h=.06)),
                 (8, pose(jaw=22, nod=-6, tilt=3, turn=8, lean=4, shift=.05,
                          arm_l=-25, arm_r=18, left=-19, right=18, eye=-6, h=.045)),
                 (12, pose(jaw=15, nod=8, tilt=11, turn=9, lean=7, fall=5, shift=.092,
                           arm_l=-27, arm_r=32, left=-15, right=29, eye=-19)),
                 (16, pose(jaw=10, nod=6, tilt=15, turn=6, lean=-2, shift=.05,
                           arm_l=-3, arm_r=9, left=-5, right=6, eye=-6, h=.045)),
                 (19, pose(jaw=22, nod=-3, tilt=-1, turn=-7, lean=-4, fall=-2, shift=-.045,
                           arm_l=20, arm_r=-21, left=13, right=-18, eye=5, h=.08)),
                 (22, pose(jaw=11, nod=9, tilt=-7, turn=-8, lean=4, fall=-4, shift=-.088,
                           arm_l=26, arm_r=-35, left=31, right=-21, eye=10))],
        "TelegraphBite": [(0, quiet), (7, pose(jaw=22, nod=12, arm_r=-12)), (19, bite_wind), (22, bite_wind)],
        "TelegraphScream": [(0, quiet), (9, pose(jaw=7, nod=3, lean=-4, eye=12)),
                            (23, shout_wind), (28, shout_wind)],
        "TelegraphSpit": [(0, quiet), (9, pose(jaw=16, nod=-11, tilt=11)),
                          (20, spit_wind), (23, spit_wind)],
        "TelegraphLaugh": [(0, quiet), (6, pose(jaw=5, nod=2, tilt=-8, turn=10, eye_open=.6)),
                           (18, laugh_wind), (24, pose(jaw=33, nod=-17, tilt=13, eye_open=.36)),
                           (28, laugh_wind)],
        "TelegraphSlam": [(0, quiet), (8, curled), (24, slam_wind), (30, slam_wind)],
        "Bite": [(0, bite_wind), (3, pose(jaw=55, nod=-4, push=-.09)),
                 (6, pose(jaw=-4, nod=8, tilt=5, lean=10, arm_l=24, arm_r=11)),
                 (14, pose(jaw=1, nod=11, tilt=4, h=-.08, arm_l=14, arm_r=8))],
        "Scream": [(0, shout_wind), (3, pose(jaw=52, nod=4, lean=7, arm_l=23, arm_r=26, breath=1.10)),
                   (7, pose(jaw=47, nod=1, tilt=-5, lean=3, arm_l=9, arm_r=19)),
                   (10, pose(jaw=52, tilt=6, lean=6, eye_open=.35)),
                   (15, pose(jaw=29, nod=13, tilt=3, h=-.055))],
        "ProjectileAttack": [(0, spit_wind), (3, pose(jaw=37, nod=5, lean=9, arm_l=19, arm_r=22)),
                             (7, pose(jaw=19, nod=-3, tilt=-4, h=-.025)),
                             (10, pose(jaw=27, nod=3, tilt=7)), (15, quiet)],
        "Laugh": [(0, laugh_wind), (3, pose(jaw=49, nod=-4, tilt=-9, lean=4, eye_open=.51)),
                  (6, pose(jaw=21, nod=-13, tilt=7)), (9, pose(jaw=44, nod=1, tilt=9, eye_open=.34)),
                  (13, pose(jaw=50, nod=-7, tilt=-8, eye_open=.31)),
                  (16, pose(jaw=23, nod=-9, tilt=3)), (20, quiet)],
        "Slam": [(0, slam_wind), (3, pose(jaw=40, nod=11, lean=4, h=.16, arm_l=28, arm_r=31)),
                 (5, slam_hit), (10, pose(jaw=25, nod=21, tilt=8, h=-.19, arm_l=27, arm_r=40)),
                 (18, pose(jaw=15, nod=17, lean=9, h=-.14, arm_l=16, arm_r=38))],
        "Recovery": [(0, pose(jaw=16, nod=10, tilt=3, h=-.085, arm_l=12, arm_r=11)),
                     (7, pose(jaw=7, nod=13, tilt=7, h=-.085, eye_open=.54)),
                     (15, pose(jaw=13, nod=6, tilt=-5, eye=8)), (21, quiet)],
        "PhaseTransition": [(0, quiet), (4, hurt), (9, curled), (13, stagger),
                            (17, pose(jaw=25, nod=-11, tilt=-16, turn=5, eye_open=.31, arm_l=12)),
                            (21, pose(jaw=52, nod=-10, tilt=13, arm_l=-29, arm_r=33)),
                            (28, pose(jaw=17, nod=5, tilt=7, eye=-9))],
        "Hurt": [(0, quiet), (2, hurt), (5, pose(jaw=14, nod=3, tilt=-7, eye_open=.65)), (7, quiet)],
        "Death": [(0, quiet), (7, stagger), (12, pose(jaw=43, nod=2, tilt=4, eye_open=.6)),
                  (16, pose(jaw=48, nod=-6, tilt=2)), (21, pose(jaw=42, nod=1, tilt=-7, eye_open=.37)),
                  (30, pose(jaw=35, nod=8, tilt=-10, lean=29, fall=-5, h=-.19,
                            arm_l=-18, arm_r=18, eye_open=.25)),
                  (42, dead), (47, pose(jaw=9, nod=8, tilt=-9, turn=12, h=-.48, lean=67, fall=-9,
                                        push=-.09, shift=-.11, arm_l=-45, arm_r=28, left=24,
                                        right=-16, eye_open=.13)), (53, dead)],
    }
    for name, frames in takes.items():
        assert frames[-1][0] == DURATIONS[name]
        action = bpy.data.actions.new(name)
        action.use_fake_user = True
        obj.animation_data.action = action
        for frame, values in frames:
            for bone, (turn, position, scale) in values.items():
                target = obj.pose.bones[bone]
                target.rotation_mode = "XYZ"
                target.rotation_euler = tuple(map(math.radians, turn))
                target.location = position
                target.scale = scale
                for channel in ("rotation_euler", "location", "scale"):
                    target.keyframe_insert(channel, frame=frame + 1, group=bone)
        floor_contact(obj, body, DURATIONS[name] + 1)
    obj.animation_data.action = bpy.data.actions["Idle"]
    bpy.context.scene.frame_set(1)


def floor_contact(obj, body, length):
    """Keep skinned feet and the toppled face above the floor during animation."""
    scene = bpy.context.scene
    track = obj.pose.bones["Root"]
    depsgraph = bpy.context.evaluated_depsgraph_get()
    # The old puppet walked on two legs. Solve the new forearms separately,
    # otherwise the long knuckles lift the hind feet on every snap of the jaw.
    action = obj.animation_data.action.name
    if action != "Death":
        limbs = [obj.pose.bones[key] for key in ("Arm_L", "Arm_R", "Foot_L", "Foot_R")]
        contact = []
        for limb in limbs:
            index = body.vertex_groups[limb.name].index
            contact.append([v.index for v in body.data.vertices if v.co.z < .25 and
                            any(g.group == index and g.weight > .98 for g in v.groups)])
        corrections = []
        for frame in range(1, length + 1):
            scene.frame_set(frame)
            evaluated = body.evaluated_get(depsgraph)
            xyz = np.empty(3 * len(evaluated.data.vertices), dtype=np.float32)
            evaluated.data.vertices.foreach_get("co", xyz)
            heights = xyz[2::3]
            for i, limb in enumerate(limbs):
                lowest = min(heights[contact[i]])
                # A forearm can rise in a wind-up. Anchor both hands on impact.
                step = 0.
                if action == "Move":
                    phase = (frame - 1) * math.tau / (length - 1)
                    step = .105 * max(0., math.sin(phase + (i % 2 + i // 2) * math.pi))
                elif i < 2 and action not in ("Idle", "Bite", "Recovery"):
                    step = min(.43, max(.0, lowest - .012))
                vertical = limb.parent.matrix.to_3x3()[2][2]
                offset = (.012 + step - lowest) / max(.45, vertical)
                corrections.append((frame, limb, limb.location.z + max(-.43, min(.49, offset))))
        for frame, limb, value in corrections:
            limb.location.z = value
            limb.keyframe_insert("location", index=2, frame=frame, group=limb.name)

    samples = []
    for frame in range(1, length + 1):
        scene.frame_set(frame)
        evaluated = body.evaluated_get(depsgraph)
        mesh = evaluated.to_mesh()
        vertices = np.empty(3 * len(mesh.vertices), dtype=np.float32)
        mesh.vertices.foreach_get("co", vertices)
        lowest = float(vertices[2::3].min())
        evaluated.to_mesh_clear()
        samples.append((frame, track.location.z + max(0., .012 - lowest)))
    for frame, elevation in samples:
        scene.frame_set(frame)
        track.location.z = elevation
        track.keyframe_insert("location", index=2, frame=frame, group="Root")


def preview(output, obj, wounds):
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 6
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 920
    scene.render.resolution_y = 760
    scene.render.resolution_percentage = 100
    scene.world = bpy.data.worlds.new("Dusty skylight")
    scene.world.color = (.11, .09, .09)
    obj.animation_data.action = bpy.data.actions["TelegraphScream"]
    scene.frame_set(24)
    wounds.hide_render = True

    def aim(obj, point):
        obj.rotation_euler = (Vector(point) - obj.location).to_track_quat("-Z", "Y").to_euler()

    for position, color, power, size in (
        ((-4.1, -4.5, 6.3), (1, .77, .57), 970, 4.2),
        ((3.9, -5, 4.2), (.72, .83, 1), 580, 3.2),
        ((.1, 3.5, 4.9), (1, .52, .33), 1050, 3.5),
    ):
        bpy.ops.object.light_add(type="AREA", location=position)
        light = bpy.context.object
        light.data.energy = power
        light.data.color = color
        light.data.shape = "DISK"
        light.data.size = size
        aim(light, (0, 0, 1.75))
    bpy.ops.object.camera_add(location=(2.1, -8.7, 7.6))
    cam = bpy.context.object
    aim(cam, (0, .10, 1.81))
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = 5.4
    scene.camera = cam
    soil = bpy.data.materials.new("Preview upholstery")
    soil.use_nodes = True
    next(node for node in soil.node_tree.nodes if node.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = (.025, .019, .018, 1)
    bpy.ops.mesh.primitive_plane_add(size=200, location=(0, 0, -.016))
    bpy.context.object.data.materials.append(soil)
    scene.render.filepath = str(output)
    bpy.ops.render.render(write_still=True)


def source_view(obj, wounds):
    """Open the editable source already framed on the model."""
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    obj.show_in_front = True
    wounds.hide_set(True)
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type != "VIEW_3D":
                continue
            view = area.spaces.active
            view.shading.color_type = "TEXTURE"
            view.region_3d.view_distance = 6.8
            view.region_3d.view_location = (0, 0, 1.65)
            view.region_3d.view_rotation = Vector((-2.1, 8.7, -4.7)).to_track_quat("-Z", "Y")
            view.region_3d.view_perspective = "ORTHO"


def main():
    ART.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.render.fps = FPS
    scene.frame_end = 73
    if "--reexport" in sys.argv:
        bpy.ops.wm.open_mainfile(filepath=str(SOURCE / "BigMouth.blend"), use_scripts=False)
        obj, body, wounds = [bpy.data.objects[k] for k in ("Puppet", "Body", "PhaseWounds")]
        wounds.hide_set(False)
    else:
        obj = rig()
        obj.select_set(False)
        body = import_body(Path(sys.argv[sys.argv.index("--source") + 1]), obj)
        wounds = tears(body, obj)
        animate(obj, body)
    for mesh in (body, wounds):
        mesh.data.calc_loop_triangles()
        print(mesh.name, len(mesh.data.vertices), "vertices", len(mesh.data.loop_triangles), "triangles", flush=True)
        assert all(triangle.area > 1e-8 for triangle in mesh.data.loop_triangles), mesh.name
    bpy.ops.object.select_all(action="DESELECT")
    for selected in (obj, body, wounds):
        selected.select_set(True)
    bpy.context.view_layer.objects.active = obj
    model = ART / "BigMouth.fbx"
    bpy.ops.export_scene.fbx(filepath=str(model), use_selection=True,
                            object_types={"ARMATURE", "MESH"}, axis_forward="-Z", axis_up="Y",
                            apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                            add_leaf_bones=False, use_armature_deform_only=False,
                            use_mesh_modifiers=False, use_triangles=True, mesh_smooth_type="OFF", bake_anim=True,
                            bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False,
                            bake_anim_use_all_actions=True, bake_anim_step=1., bake_anim_simplify_factor=.10)
    source_view(obj, wounds)
    bpy.context.preferences.filepaths.save_version = 0
    if "--reexport" not in sys.argv:
        location = SOURCE / "BigMouth.blend"
        for image in bpy.data.images:
            if image.source == 'FILE':
                image.filepath = bpy.path.relpath(image.filepath, start=str(SOURCE))
        bpy.ops.wm.save_as_mainfile(filepath=str(location), compress=True, relative_remap=False)
    if "--preview" in sys.argv:
        preview(Path(sys.argv[sys.argv.index("--preview") + 1]).resolve(), obj, wounds)


if __name__ == "__main__":
    main()
