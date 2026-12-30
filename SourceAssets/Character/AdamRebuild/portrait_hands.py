"""Перенос кистей AdamPortrait на кинематографическую модель Адама в Blender."""
import bmesh
from math import cos, sin, tau
from mathutils import Vector


def fit_portrait_hands(body, hands):
    # Both FBX files share the same rest skeleton. Keep the donor skin weights
    # instead of projecting knuckle weights onto the broad source triangles.
    mesh = bmesh.new()
    mesh.from_mesh(body.data)
    world = body.matrix_world
    to_body = world.inverted() @ hands.matrix_world
    uv = mesh.loops.layers.uv.active
    deform = mesh.verts.layers.deform.verify()
    shapes = list(mesh.verts.layers.shape.values())
    original = len(mesh.verts)
    assert original == 5924 and len(shapes) > 10
    arm_groups = {g.index for g in body.vertex_groups
                  if g.name.startswith(("UpperArm", "Forearm", "Hand"))}
    cut = []
    for v in mesh.verts:
        p = world @ v.co
        if .59 < p.z < 1.112 and sum(w for k, w in v[deform].items() if k in arm_groups) > .49:
            cut.append(v)
    assert cut
    bmesh.ops.delete(mesh, geom=cut, context="VERTS")
    groups = {}
    for g in hands.vertex_groups:
        dest = body.vertex_groups.get(g.name)
        if dest is None:
            dest = body.vertex_groups.new(name=g.name)
        groups[g.index] = dest.index

    def map_skin(face):
        face.smooth = True
        for loop in face.loops:
            p = world @ loop.vert.co
            # Reuse the inside of the forearm island on Adam_Color.
            loop[uv].uv = (.782 + .075 * p.y, .475 + .085 * (p.z - .84))

    verts = []
    for src in hands.data.vertices:
        v = mesh.verts.new(to_body @ src.co)
        for key in shapes:
            v[key] = v.co
        for group in src.groups:
            v[deform][groups[group.group]] = group.weight
        verts.append(v)
    # The thumb mound belongs partly to the palm. Ease that transition
    # before the thumb opposes the other fingers against a phone edge.
    for side in ("_L", "_R"):
        thumb = body.vertex_groups["Hand"+side+"Thumb1"].index
        hand = body.vertex_groups["Hand"+side].index
        for v in verts:
            skin = v[deform]
            if thumb in skin and hand in skin:
                amount = .22 * skin[thumb]
                skin[thumb] -= amount
                skin[hand] += amount
    for poly in hands.data.polygons:
        map_skin(mesh.faces.new([verts[i] for i in poly.vertices]))

    # The donor is a cropped costume piece. Close the two clipped fingertips
    # on each side before joining the wrist and blend them into the distal pads.
    tips = [e for e in mesh.edges if e.is_boundary and all(
        abs((world @ v.co).x) > .21 and .69 < (world @ v.co).z < .77 for v in e.verts)]
    caps = bmesh.ops.holes_fill(mesh, edges=tips)["faces"]
    assert tips and all(e.is_manifold for e in tips)
    for face in caps:
        map_skin(face)
    bmesh.ops.triangulate(mesh, faces=caps)
    rim = list({v for e in tips for v in e.verts})
    for _ in range(2):
        bmesh.ops.smooth_vert(mesh, verts=rim, factor=.45, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    for v in rim:
        for key in shapes:
            v[key] = v.co

    def join(rings):
        seam = bmesh.ops.bridge_loops(mesh, edges=rings)
        for face in seam["faces"]:
            map_skin(face)
        assert not any(e.is_boundary for e in rings)

    # Replace the long, oblique forearm triangles by cross sections. Each
    # ring can turn as a unit without a diagonal cutting through the skin.
    inverse = world.inverted()
    for sign in (-1, 1):
        side = "_L" if sign > 0 else "_R"
        body.vertex_groups.new(name="Forearm"+side+"Hinge")
        def boundary(low, high):
            return [e for e in mesh.edges if e.is_boundary and all(
                (world @ v.co).x * sign > .20 and low < (world @ v.co).z < high for v in e.verts)]
        wrist = boundary(.88, .91)
        elbow = boundary(1.111, 1.16)
        assert len(wrist) == 22 and len(elbow) >= 10
        for v in {v for e in elbow for v in e.verts}:
            p = world @ v.co
            p.y -= .012
            v.co = inverse @ p
            for key in shapes:
                v[key] = v.co
        count = 20
        previous = None
        for i in range(22):
            t = i / 21
            z = .909 + .193*t
            x = sign*(.307 - .05*t)
            y = .005 + .047*t + .014*t**6
            radius = .023 + .015*sin(t*2.15)
            depth = .028 + .013*sin(t*2.35)
            ring = []
            for j in range(count):
                angle = tau*j/count
                p = Vector((x + radius*cos(angle), y + depth*sin(angle), z))
                v = mesh.verts.new(inverse @ p)
                for key in shapes:
                    v[key] = v.co
                # The hinge holds the elbow volume at half the flexion angle.
                mix = min(1., max(-1., (z - 1.076) / .041))
                v[deform][body.vertex_groups["Forearm"+side].index] = max(0., -mix)
                v[deform][body.vertex_groups["UpperArm"+side].index] = max(0., mix)
                v[deform][body.vertex_groups["Forearm"+side+"Hinge"].index] = 1. - abs(mix)
                ring.append(v)
            if previous:
                for j in range(count):
                    k = (j+1) % count
                    map_skin(mesh.faces.new((previous[j], previous[k], ring[k], ring[j])))
            previous = ring
        join(wrist + boundary(.908, .91))
        join(elbow + boundary(1.101, 1.103))
    mesh.normal_update()
    mesh.to_mesh(body.data)
    mesh.free()
    body.data.update()


def distribute_twist(body, rig):
    """Распределение сгиба и поворота без смены родителей кисти."""
    import bpy
    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    for side in ("_L", "_R"):
        bones = rig.data.edit_bones
        arm = bones["Forearm" + side]
        for tag in ("Base", "Mid", "Hinge"):
            layer = bones.new(arm.name + tag)
            layer.head, layer.tail, layer.roll = arm.head, arm.tail, arm.roll
            layer.parent = arm
    bpy.ops.object.mode_set(mode="OBJECT")

    mesh = bmesh.new()
    mesh.from_mesh(body.data)
    world = body.matrix_world
    def in_arm(v):
        p = world @ v.co
        return abs(p.x) > .21 and 1.101 < p.z < 1.181
    edges = [edge for edge in mesh.edges if all(in_arm(v) for v in edge.verts)]
    bmesh.ops.subdivide_edges(mesh, edges=edges, cuts=1, use_grid_fill=True, smooth=.36)
    keys = list(mesh.verts.layers.shape.values())
    for v in mesh.verts:
        if in_arm(v):
            for key in keys:
                v[key] = v.co
    mesh.normal_update()
    mesh.to_mesh(body.data)
    mesh.free()
    for side in ("_L", "_R"):
        groups = body.vertex_groups
        forearm = groups["Forearm" + side]
        base = groups.new(name=forearm.name + "Base")
        mid = groups.new(name=forearm.name + "Mid")
        elbow = rig.matrix_world @ rig.data.bones[forearm.name].head_local
        wrist = rig.matrix_world @ rig.data.bones["Hand" + side].head_local
        for v in body.data.vertices:
            weight = next((g.weight for g in v.groups if g.group == forearm.index), 0)
            if weight <= 0:
                continue
            t = ((world @ v.co).z - elbow.z) / (wrist.z - elbow.z)
            t = min(1., max(0., (t - .07) / .81))
            for group, part in ((base, max(0., 1 - 2*t)), (mid, 1 - abs(2*t - 1)), (forearm, max(0., 2*t - 1))):
                if part > 0:
                    group.add([v.index], weight*part, "REPLACE")
                elif group == forearm:
                    group.remove([v.index])
    # Unity uses four influences per vertex. Subdivision can introduce
    # a fifth influence at the sleeve seam, so normalize after trimming.
    for v in body.data.vertices:
        if len(v.groups) <= 4:
            continue
        ranked = sorted(((w.weight, w.group) for w in v.groups), reverse=True)
        for _, group in ranked[4:]:
            body.vertex_groups[group].remove([v.index])
        total = sum(w for w, _ in ranked[:4])
        for weight, group in ranked[:4]:
            body.vertex_groups[group].add([v.index], weight / total, "REPLACE")
    body.data.update()
