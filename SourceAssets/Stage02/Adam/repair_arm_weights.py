"""Repair the existing Adam FBX skin without touching its mesh, morphs or bind pose.

Run with Blender 4.3: blender -b --python repair_arm_weights.py -- in.fbx out.fbx
"""
from bisect import bisect_right
from collections import defaultdict
from pathlib import Path
import sys
import bpy
from io_scene_fbx import encode_bin, parse_fbx

# Per-side body/sleeve boundary, sampled on the original Adam mesh in metres.
# The generous blend band only intersects the mesh at the armpit/sleeve junction.
BOUNDARY = ((.65, .244), (.87, .235), (.99, .215), (1.07, .194),
            (1.15, .197), (1.24, .208), (1.32, .186), (1.41, .147),
            (1.52, .135))
HEIGHTS = [p[0] for p in BOUNDARY]
PROPERTY_ENCODERS = {
    'Z': 'int8', 'Y': 'int16', 'B': 'bool', 'C': 'char', 'I': 'int32',
    'F': 'float32', 'D': 'float64', 'L': 'int64', 'R': 'bytes', 'S': 'string',
    'b': 'bool_array', 'c': 'byte_array', 'i': 'int32_array',
    'l': 'int64_array', 'f': 'float32_array', 'd': 'float64_array',
}


def smooth(lo, hi, x):
    t = min(1., max(0., (x - lo) / (hi - lo)))
    return t * t * (3 - 2 * t)


def pair(a, b, t):
    return {a: 1. - t, b: t}


def arm_weights(side, height):
    if height < .94:
        return pair("Forearm_" + side, "Hand_" + side, 1. - smooth(.82, .93, height))
    if height < 1.185:
        return pair("UpperArm_" + side, "Forearm_" + side, 1. - smooth(1.005, 1.17, height))
    return pair("UpperArm_" + side, "Clavicle_" + side, smooth(1.30, 1.445, height))


def trunk_weights(side, z):
    if z >= 1.505:
        return pair("Neck", "Head", smooth(1.505, 1.552, z))
    if z >= 1.293:
        return pair("Chest", "Neck", smooth(1.427, 1.505, z))
    if z >= 1.025:
        return pair("Spine", "Chest", smooth(1.066, 1.293, z))
    if z >= .891:
        return pair("Pelvis", "Spine", smooth(.905, 1.025, z))
    return pair("Thigh_" + side, "Pelvis", smooth(.715, .891, z))


def repaired(x, y, z, old):
    if not (.65 <= z <= 1.52) or abs(x) < .113:
        return old
    i = max(0, min(len(BOUNDARY) - 2, bisect_right(HEIGHTS, z) - 1))
    (za, xa), (zb, xb) = BOUNDARY[i:i + 2]
    width = xa + (xb - xa) * smooth(za, zb, z)
    fade = 1. - smooth(1.407, 1.516, z)
    aperture = .016 + .042 * smooth(1.015, 1.15, z) * (1.-.55 * smooth(1.26, 1.43, z))
    arm = smooth(width - aperture, width + aperture, abs(x)) * fade
    if arm < 1.e-6 and not any(k.startswith(("Clavicle_", "UpperArm_", "Forearm_", "Hand_")) for k in old):
        return old
    side = "L" if x >= 0 else "R"
    blend = {key: value * (1. - arm) for key, value in trunk_weights(side, z).items()}
    for key, value in arm_weights(side, z).items():
        blend[key] = value * arm
    return blend


def encode(elem):
    output = encode_bin.FBXElem(elem.id)
    for typ, val in zip(elem.props_type, elem.props):
        getattr(output, "add_" + PROPERTY_ENCODERS[chr(typ)])(val)
    output.elems.extend(encode(child) for child in elem.elems)
    return output


def normalized(values):
    top = sorted(((value, key) for key, value in values.items() if value > .00001), reverse=True)[:4]
    total = sum(v for v, _ in top)
    if not total:
        raise ValueError("Unweighted vertex")
    return {key: val / total for val, key in top}


def fix(source, destination):
    tree, version = parse_fbx.parse(str(source))
    objects = next(node for node in tree.elems if node.id == b'Objects')
    geometries = [m for m in objects.elems if m.id == b'Geometry' and m.props[2] == b'Mesh']
    if len(geometries) != 1:
        raise ValueError("Expected the existing single-body Adam model.")
    coords = next(e.props[0] for e in geometries[0].elems if e.id == b'Vertices')
    positions = list(zip(coords[::3], coords[1::3], coords[2::3]))
    if not (1.8 < max(v[2] for v in positions) < 1.84 and min(v[2] for v in positions) >= -.001):
        raise ValueError("Unexpected Adam coordinate system or scale.")

    clusters = {e.props[1].split(b'\x00', 1)[0].decode('utf-8'): e for e in objects.elems
                if e.id == b'Deformer' and e.props[2] == b'Cluster'}
    weights = [dict() for _ in positions]
    for name, node in clusters.items():
        fields = {e.id: e.props[0] for e in node.elems if e.id in (b'Indexes', b'Weights')}
        for index, value in zip(fields.get(b'Indexes', ()), fields.get(b'Weights', ())):
            weights[index][name] = value
    updated = [repaired(*v, w) for v, w in zip(positions, weights)]

    # A logical weld only for weights. Do not actually weld or reshape the model:
    # coincident control points may have separate normals, UVs and facial deltas.
    shared = defaultdict(list)
    for i, p in enumerate(positions):
        shared[tuple(round(c / .000002) for c in p)].append(i)
    for group in shared.values():
        if len(group) < 2:
            continue
        union = defaultdict(float)
        for i in group:
            for n, value in updated[i].items():
                union[n] += value
        averaged = normalized(union)
        for i in group:
            updated[i] = averaged

    export = {g: ([], []) for g in clusters}
    for i, vertex in enumerate(updated):
        for name, value in normalized(vertex).items():
            export[name][0].append(i)
            export[name][1].append(value)
    with encode_bin.FBXElem.enable_multithreading_cm():
        result = encode(tree)
        encoded_objects = next(node for node in result.elems if node.id == b'Objects')
        for raw, node in zip(objects.elems, encoded_objects.elems):
            if raw.id != b'Deformer' or raw.props[2] != b'Cluster':
                continue
            name = raw.props[1].split(b'\x00', 1)[0].decode('utf-8')
            indices, values = export[name]
            kept = [e for e in node.elems if e.id not in {b'Indexes', b'Weights'}]
            if indices:
                e_index = encode_bin.FBXElem(b'Indexes')
                e_index.add_int32_array(indices)
                e_weight = encode_bin.FBXElem(b'Weights')
                e_weight.add_float64_array(values)
                kept[2:2] = [e_index, e_weight]
            node.elems[:] = kept
    encode_bin.write(str(destination), result, version)
    print(f"Skin repair: {len(positions)} original control points, {len(clusters)} original clusters,"
          f" {sum(len(group) > 1 for group in shared.values())} duplicate groups unified.", flush=True)


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:]
    if len(args) != 2 or Path(args[0]).resolve() == Path(args[1]).resolve():
        raise SystemExit("Pass two distinct FBX paths: original and repaired.")
    fix(*map(Path, args))
