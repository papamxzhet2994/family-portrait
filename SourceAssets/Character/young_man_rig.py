"""Fit the project rig, weights, facial keys and actions to the scan's landmarks."""
from math import exp

from collections import defaultdict, deque

import bpy

from hero_motion import make_actions


def make_fitted_rig():
    skeleton = bpy.data.armatures.new("Young Man Skeleton")
    rig = bpy.data.objects.new("Hero_Rig", skeleton)
    bpy.context.collection.objects.link(rig)
    rig.show_in_front = True
    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.view_layer.objects.active = rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")

    def bone(name, head, tail, parent=None, deform=True):
        node = skeleton.edit_bones.new(name)
        node.head, node.tail, node.use_deform = head, tail, deform
        if parent:
            node.parent = skeleton.edit_bones[parent]
        return node

    bone("Root", (0, 0, 0), (0, 0, .14), deform=False)
    bone("Pelvis", (0, .054, .870), (0, .050, 1.017), "Root")
    bone("Spine", (0, .050, 1.017), (.008, .041, 1.206), "Pelvis")
    bone("Chest", (.008, .041, 1.206), (.012, .033, 1.452), "Spine")
    bone("Neck", (.012, .033, 1.452), (.016, .025, 1.545), "Chest")
    bone("Head", (.016, .025, 1.545), (.014, .012, 1.752), "Neck")

    for sign, side in ((-1, "R"), (1, "L")):
        shoulder = (sign * .181, .049, 1.404)
        elbow = (sign * .264, .048, 1.076)
        wrist = (sign * .315, -.005, .864)
        palm = (sign * .316, -.024, .789)
        hip = (sign * .115, .063, .857)
        knee = (sign * .126, -.012, .515)
        ankle = (sign * .161, .063, .136)
        toe = (sign * .174, -.145, .050)
        bone(f"Clavicle_{side}", (sign * .029, .040, 1.421), shoulder, "Chest")
        bone(f"UpperArm_{side}", shoulder, elbow, f"Clavicle_{side}")
        bone(f"Forearm_{side}", elbow, wrist, f"UpperArm_{side}")
        bone(f"Hand_{side}", wrist, palm, f"Forearm_{side}")
        bone(f"Thigh_{side}", hip, knee, "Pelvis")
        bone(f"Shin_{side}", knee, ankle, f"Thigh_{side}")
        bone(f"Foot_{side}", ankle, toe, f"Shin_{side}")

    for name, pos, parent, back in [
        ("Head", (.012, .025, 1.795), "Head", False),
        ("Face", (.012, -.102, 1.600), "Head", False),
        ("Mouth", (.012, -.110, 1.574), "Head", False),
        ("Eyes", (.014, -.087, 1.647), "Head", False),
        ("Neck", (.012, -.039, 1.479), "Neck", False),
        ("Back", (0, .165, 1.188), "Chest", True),
        ("Chest", (.005, -.101, 1.212), "Chest", False),
        ("LeftHand", (.317, -.040, .779), "Hand_L", False),
        ("RightHand", (-.317, -.040, .779), "Hand_R", False),
        ("Waist", (0, -.076, .873), "Pelvis", False),
    ]:
        bone(f"Socket_{name}", pos, (pos[0], pos[1] + (.065 if back else -.065), pos[2]), parent, False)

    bpy.ops.object.mode_set(mode="OBJECT")
    for item in rig.pose.bones:
        item.rotation_mode = "XYZ"
    return rig


def smooth_between(a, b, x):
    t = min(1., max(0., (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


def pair(a, b, w):
    return {a: 1 - w, b: w}


def body_weights(point, in_forelimb):
    x, _, z = point
    width = abs(x)
    side = "L" if x >= 0 else "R"
    arm_gate = .219 - .073 * smooth_between(1.16, 1.41, z)
    arm_mix = smooth_between(arm_gate - .012, arm_gate + .034, width)
    arm_mix *= 1 - smooth_between(1.392, 1.507, z)
    if z < 1.166:
        arm_mix = float(in_forelimb)
    elif z < 1.235:
        shoulder_mix = smooth_between(1.166, 1.235, z)
        arm_mix = (1 - shoulder_mix) * float(in_forelimb) + arm_mix * shoulder_mix
    if z < .68 or z > 1.51:
        arm_mix = 0

    if z >= 1.505:
        core = pair("Neck", "Head", smooth_between(1.505, 1.552, z))
    elif z >= 1.293:
        core = pair("Chest", "Neck", smooth_between(1.427, 1.505, z))
    elif z >= 1.025:
        core = pair("Spine", "Chest", smooth_between(1.066, 1.293, z))
    elif z >= .891:
        core = pair("Pelvis", "Spine", smooth_between(.905, 1.025, z))
    elif z >= .570:
        core = pair(f"Thigh_{side}", "Pelvis", smooth_between(.715, .891, z))
    elif z >= .224:
        core = pair(f"Shin_{side}", f"Thigh_{side}", smooth_between(.435, .570, z))
    else:
        core = pair(f"Foot_{side}", f"Shin_{side}", smooth_between(.104, .224, z))

    if arm_mix > 0:
        if z >= 1.17:
            arms = pair(f"UpperArm_{side}", f"Clavicle_{side}", smooth_between(1.298, 1.438, z))
        elif z >= .925:
            arms = pair(f"Forearm_{side}", f"UpperArm_{side}", smooth_between(1.008, 1.152, z))
        else:
            arms = pair(f"Hand_{side}", f"Forearm_{side}", smooth_between(.816, .921, z))
        core = {name: weight * (1 - arm_mix) for name, weight in core.items()}
        for name, weight in arms.items():
            core[name] = weight * arm_mix

    largest = sorted(core.items(), key=lambda item: (-item[1], item[0]))[:4]
    total = sum(weight for _, weight in largest)
    return [(name, weight / total) for name, weight in largest if weight > 1e-5]


def headset_weights(point):
    _, _, z = point
    if z < 1.24:
        blend = pair("Pelvis", "Spine", smooth_between(.89, 1.21, z))
    else:
        blend = pair("Spine", "Chest", smooth_between(1.178, 1.337, z))
    return [(name, w) for name, w in blend.items() if w > 1e-5]


def forelimb_members(mesh):
    """Accurately separate arms and hands from nearby cloth on the torso."""
    neighbors = defaultdict(list)
    for edge in mesh.edges:
        a, b = edge.vertices
        neighbors[a].append(b)
        neighbors[b].append(a)
    vertices = mesh.vertices
    result = set()
    for sign in (-1, 1):
        allowed = {vertex.index for vertex in vertices if .655 < vertex.co.z < 1.235 and sign * vertex.co.x > .195}
        wrist = [i for i in allowed if .805 < vertices[i].co.z < .935]
        start = max(wrist, key=lambda i: sign * vertices[i].co.x)
        found = {start}
        pending = deque([start])
        while pending:
            for i in neighbors[pending.popleft()]:
                if i in allowed and i not in found:
                    found.add(i)
                    pending.append(i)
        result.update(found)
    return result


def skin(obj, rig, accessory=False):
    obj.parent = rig
    deform = obj.modifiers.new("Young Man deformation", "ARMATURE")
    deform.object = rig
    groups = {}
    arms = set() if accessory else forelimb_members(obj.data)
    for vertex in obj.data.vertices:
        weights = headset_weights(vertex.co) if accessory else body_weights(vertex.co, vertex.index in arms)
        for name, strength in weights:
            if name not in groups:
                groups[name] = obj.vertex_groups.new(name=name)
            groups[name].add([vertex.index], strength, "REPLACE")


def morphs(obj, tags):
    obj.shape_key_add(name="Basis", from_mix=False)
    for name in ("Blink", "Fear", "Anger", "Scream", "Hurt"):
        key = obj.shape_key_add(name=name, from_mix=False)
        for vertex in obj.data.vertices:
            key.data[vertex.index].co = expression(vertex.co, name, tags.get(vertex.index))


def expression(point, name, tag):
    p = point.copy()
    x, y, z = p
    if not tag and (z < 1.48 or y > -.038):
        return p

    opening = {"Blink": 0., "Fear": .020, "Anger": .009, "Scream": .051, "Hurt": .033}[name]
    if tag and tag[0] != "rim":
        region, lower = tag
        weight = .84 if region == "tooth" else 1.0
        p.z += opening * (.15 - lower * weight)
        p.y -= opening * .12 * lower
        if name == "Hurt":
            p.z += (x - .012) * .17
        if region in {"lip", "tooth"} and name in {"Fear", "Scream"}:
            p.x += (x - .012) * .07 * lower
        return p

    front = smooth_between(.046, .101, -y)
    mouth_x = exp(-((x - .012) / .058) ** 2)
    under = (1 - smooth_between(1.567, 1.586, z)) * smooth_between(1.477, 1.549, z)
    p.z -= opening * .83 * under * mouth_x * front
    p.y -= opening * .16 * under * mouth_x * front
    if name == "Hurt":
        p.z += (x - .011) * .20 * mouth_x * exp(-((z - 1.574) / .040) ** 2) * front
    if name == "Anger":
        p.x += (x - .012) * .12 * mouth_x * exp(-((z - 1.574) / .012) ** 2) * front

    for side, center in ((-1, -.022), (1, .054)):
        eye_level = 1.650 if side > 0 else 1.653
        width = exp(-((x - center) / .026) ** 2)
        depth = smooth_between(.039, .083, -y)
        eye = width * exp(-((z - eye_level) / .025) ** 2) * depth
        brow = width * exp(-((z - eye_level - .023) / .013) ** 2) * depth
        if name == "Blink":
            p.z -= (z - eye_level + .003) * eye * .96
        elif name == "Fear":
            p.z += (z - eye_level) * eye * .46 + .011 * brow
        elif name == "Anger":
            p.z -= (z - eye_level) * eye * .49 + brow * (.005 - .25 * side * (x - center))
        elif name == "Scream":
            p.z -= (z - eye_level) * eye * .53 + .003 * brow
        else:
            p.z -= (z - eye_level) * eye * (.78 if side > 0 else .44)
            p.z += (.0035 if side > 0 else -.0045) * brow
    return p


def animate(rig):
    return make_actions(rig)
