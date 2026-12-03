"""Weld and simplify the supplied scan, then separate the headset and open the mouth."""
from collections import defaultdict, deque
from math import atan2, cos, sin

import bmesh
import bpy
import numpy as np


TRIANGLE_TARGET = 13_000
PALETTE_STRIP = 1 / 16
ATLAS_STRIP = 3 / 16
PATCHES = {"mouth": (.125, .007), "lip": (.125, .046), "cloth": (.375, .014), "skin": (.625, .054), "teeth": (.875, .025)}


def read_mesh(mesh):
    points = np.empty((len(mesh.vertices), 3), dtype=np.float32)
    mesh.vertices.foreach_get("co", points.ravel())
    corners = np.empty(len(mesh.loops), dtype=np.int32)
    mesh.loops.foreach_get("vertex_index", corners)
    uvs = np.empty((len(corners), 2), dtype=np.float32)
    mesh.uv_layers.active.uv.foreach_get("vector", uvs.ravel())
    return points, corners.reshape(-1, 3), uvs.reshape(-1, 3, 2)


def simplify_scan(source):
    raw = source.data
    points, faces, uvs = read_mesh(raw)
    points *= 1.80 / np.ptp(points[:, 2])
    points[:, 2] -= points[:, 2].min()
    points[:, :2] -= (points[:, :2].min(axis=0) + points[:, :2].max(axis=0)) * .5
    # Draco output has split positions per triangle. Preserve UVs per corner during the weld.
    quantized = np.rint(points * 12500).astype(np.int32)
    key = quantized.view(np.dtype((np.void, quantized.dtype.itemsize * 3))).ravel()
    _, unique, inverse = np.unique(key, return_index=True, return_inverse=True)
    welded = points[unique]
    faces = inverse[faces].astype(np.int32)
    valid = (faces[:, 0] != faces[:, 1]) & (faces[:, 0] != faces[:, 2]) & (faces[:, 1] != faces[:, 2])
    data = create_mesh("Young Man welded scan", welded, faces[valid], uvs[valid])
    body = bpy.data.objects.new("Retopology source", data)
    bpy.context.collection.objects.link(body)
    bpy.data.objects.remove(source, do_unlink=True)
    bpy.data.meshes.remove(raw)
    bpy.context.view_layer.objects.active = body
    body.select_set(True)
    collapse = body.modifiers.new("Preserve silhouette", "DECIMATE")
    collapse.decimate_type = "COLLAPSE"
    collapse.ratio = TRIANGLE_TARGET / len(data.polygons)
    collapse.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier=collapse.name)
    body.data.validate()
    refine_lips(body.data)
    points, faces, uvs = read_mesh(body.data)
    print(f"FP YOUNG weld={len(welded)} reduced={len(faces)}", flush=True)
    return body, points, faces, uvs


def refine_lips(data):
    work = bmesh.new()
    try:
        work.from_mesh(data)
        edges = set()
        for face in work.faces:
            x, y, z = face.calc_center_median()
            if -.029 < x < .051 and y < -.061 and 1.549 < z < 1.595:
                edges.update(face.edges)
        bmesh.ops.subdivide_edges(work, edges=list(edges), cuts=1, use_grid_fill=True)
        bmesh.ops.triangulate(work, faces=[face for face in work.faces if len(face.verts) > 3])
        work.to_mesh(data)
    finally:
        work.free()
    data.update()


def create_mesh(name, positions, indices, uvs):
    data = bpy.data.meshes.new(name)
    data.vertices.add(len(positions))
    data.vertices.foreach_set("co", np.ascontiguousarray(positions, dtype=np.float32).ravel())
    data.loops.add(3 * len(indices))
    data.loops.foreach_set("vertex_index", np.ascontiguousarray(indices, dtype=np.int32).ravel())
    data.polygons.add(len(indices))
    data.polygons.foreach_set("loop_start", np.arange(0, 3 * len(indices), 3, dtype=np.int32))
    data.polygons.foreach_set("use_smooth", np.ones(len(indices), dtype=bool))
    data.uv_layers.new(name="UV0").uv.foreach_set("vector", np.ascontiguousarray(uvs, dtype=np.float32).ravel())
    data.update(calc_edges=True)
    return data


def edge_uses(faces):
    uses = defaultdict(list)
    for i, face in enumerate(faces):
        a, b, c = map(int, face)
        for start, finish in ((a, b), (b, c), (c, a)):
            uses[tuple(sorted((start, finish)))].append((i, start, finish))
    return uses


def connected_faces(selected, uses):
    adjacency = defaultdict(list)
    for records in uses.values():
        members = [index for index, _, _ in records if selected[index]]
        if len(members) == 2:
            a, b = members
            adjacency[a].append(b)
            adjacency[b].append(a)
    unchecked = set(np.flatnonzero(selected).tolist())
    groups = []
    while unchecked:
        seed = min(unchecked)
        unchecked.remove(seed)
        pending = deque([seed])
        group = [seed]
        while pending:
            for neighbor in adjacency[pending.popleft()]:
                if neighbor in unchecked:
                    unchecked.remove(neighbor)
                    pending.append(neighbor)
                    group.append(neighbor)
        groups.append(group)
    return groups


def face_regions(points, faces, uses):
    x, y, z = points[faces].mean(axis=1).T
    center = .010
    side = np.abs(x - center)
    cups = ((side - .075) / .049) ** 2 + ((z - 1.464) / .062) ** 2 < 1
    cups &= y < -.006
    # The band follows the outer neck, higher toward the back.
    ring = np.sqrt(((x - center) / .081) ** 2 + ((y - .023) / .090) ** 2)
    band_level = 1.500 + .43 * (y - .021)
    band = (ring > .81) & (ring < 1.44) & (np.abs(z - band_level) < .024)
    band &= (y > -.032) & (z > 1.465) & ((side > .043) | (y > .086))
    height = np.array([.754, .900, 1.024, 1.10, 1.21, 1.31, 1.422])
    left = np.interp(z, height, [-.172, -.117, -.077, -.066, -.065, -.064, -.067])
    right = np.interp(z, height, [-.144, -.123, -.072, -.043, .020, .054, .069])
    front = np.interp(z, height, [-.101, -.111, -.112, -.099, -.081, -.061, -.036])
    wire = (np.minimum(abs(x - left), abs(x - right)) < .012) & (y < front) & (z > .746) & (z < 1.422)
    wire |= (x > -.215) & (x < -.091) & (z > .716) & (z < .915) & (y < -.138)
    headset = cups | band | wire
    for group in connected_faces(headset, uses):
        if len(group) < 4:
            headset[group] = False

    candidates = (((x - .012) / .027) ** 2 + ((z - 1.574) / .0072) ** 2 < 1)
    candidates &= (y < -.066) & ~headset
    groups = connected_faces(candidates, uses)
    if not groups:
        raise RuntimeError("Could not locate the scan's lip line.")
    mouth = np.zeros(len(faces), dtype=bool)
    mouth[max(groups, key=len)] = True
    print(f"FP YOUNG cut headset={int(headset.sum())} mouth={int(mouth.sum())}", flush=True)
    return headset, mouth


def cut_loops(uses, kept, omitted):
    directed = set()
    for records in uses.values():
        if not any(omitted[index] for index, _, _ in records):
            continue
        remaining = [(a, b) for i, a, b in records if kept[i]]
        if len(remaining) == 1:
            edge = remaining[0]
            directed.add((edge[1], edge[0]))
    next_by_vertex = defaultdict(list)
    for a, b in sorted(directed):
        next_by_vertex[a].append(b)
    while directed:
        start, at = min(directed)
        directed.remove((start, at))
        chain = [start]
        while at != start and at not in chain:
            chain.append(at)
            choices = [b for b in next_by_vertex[at] if (at, b) in directed]
            if not choices:
                break
            follow = start if start in choices else min(choices)
            directed.remove((at, follow))
            at = follow
        if at == start and len(chain) >= 3:
            yield chain


class Part:
    def __init__(self, points, faces, uvs, selected):
        indices, inverse = np.unique(faces[selected].ravel(), return_inverse=True)
        self.vertices = points[indices].tolist()
        self.triangles = inverse.reshape(-1, 3).tolist()
        mapped = uvs[selected].copy()
        mapped[:, :, 1] = ATLAS_STRIP + (1 - ATLAS_STRIP) * mapped[:, :, 1]
        self.uv = mapped.tolist()
        self.index_map = {int(source): dest for dest, source in enumerate(indices)}
        self.tags = {}
        self.mouth_boundaries = 0

    def vertex(self, point, tag=None):
        index = len(self.vertices)
        self.vertices.append(list(point))
        if tag is not None:
            self.tags[index] = tag
        return index

    def triangle(self, indices, patch):
        a, b, c = np.asarray([self.vertices[i] for i in indices], dtype=np.float32)
        if np.linalg.norm(np.cross(b - a, c - a)) < 1e-8:
            return
        self.triangles.append(tuple(indices))
        self.uv.append([patch_uv(patch, self.vertices[i]) for i in indices])

    def cap(self, source_loop, accessory=False):
        ring = [self.index_map[i] for i in source_loop]
        center = np.average([self.vertices[i] for i in ring], axis=0)
        patch = "mouth" if accessory else "skin" if center[2] > 1.49 else "cloth"
        inner = self.vertex(center)
        for a, b in zip(ring, ring[1:] + ring[:1]):
            self.triangle((a, b, inner), patch)

    def cavity(self, source_loop):
        self.mouth_boundaries += 1
        ring = [self.index_map[i] for i in source_loop]
        center = np.average([self.vertices[i] for i in ring], axis=0)
        center[2] = 1.574
        lip = []
        deep = []
        for outer in ring:
            x, y, z = self.vertices[outer]
            phase = atan2((z - center[2]) / .009, (x - center[0]) / .028)
            vertical = sin(phase)
            lower = float(np.clip(.50 - vertical * .68, 0, 1))
            self.tags[outer] = ("rim", lower)
            position = (center[0] + .0235 * cos(phase), y + .0020, center[2] + .00075 * vertical)
            lip.append(self.vertex(position, ("lip", lower)))
            deep.append(self.vertex((center[0] + .0185 * cos(phase), y + .025,
                                     center[2] + .0145 * vertical), ("cavity", lower)))

        for i, a in enumerate(ring):
            j = (i + 1) % len(ring)
            self.triangle((a, ring[j], lip[j]), "lip")
            self.triangle((a, lip[j], lip[i]), "lip")
            self.triangle((lip[i], lip[j], deep[j]), "mouth")
            self.triangle((lip[i], deep[j], deep[i]), "mouth")
        back = self.vertex((center[0], center[1] + .038, center[2]), ("cavity", .45))
        for a, b in zip(deep, deep[1:] + deep[:1]):
            self.triangle((a, b, back), "mouth")

        self.teeth(center, upper=True)
        self.teeth(center, upper=False)

    def teeth(self, center, upper):
        cx, cy, z = center
        z += .0095 if upper else -.0082
        tag = ("tooth", 0.0 if upper else .88)
        for i in range(8):
            dx = (i - 3.5) * .0049
            y = cy + .014 + abs(dx) * .16
            w, h = .00235, .0028
            base = [self.vertex((cx + dx + tx * w, y + ty * .0024, z + tz * h), tag)
                    for tz in (-1, 1) for tx, ty in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
            for quad in [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]:
                a, b, c, d = [base[j] for j in quad]
                self.triangle((a, b, c), "teeth")
                self.triangle((a, c, d), "teeth")

    def build(self, name, accessory=False):
        mesh = create_mesh(name, self.vertices, self.triangles, self.uv)
        if mesh.validate():
            raise RuntimeError(f"Geometry validation changed {name}.")
        close_boundaries(mesh, accessory)
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.collection.objects.link(obj)
        return obj


def close_boundaries(mesh, accessory):
    work = bmesh.new()
    try:
        work.from_mesh(mesh)
        open_edges = [edge for edge in work.edges if edge.is_boundary]
        if open_edges:
            layer = work.loops.layers.uv.active
            capped = bmesh.ops.holes_fill(work, edges=open_edges, sides=0)["faces"]
            for face in capped:
                z = face.calc_center_median().z
                patch = "mouth" if accessory else "skin" if z > 1.49 else "cloth"
                for loop in face.loops:
                    loop[layer].uv = patch_uv(patch, loop.vert.co)
            bmesh.ops.triangulate(work, faces=capped, ngon_method="BEAUTY")
        remaining = sum(edge.is_boundary for edge in work.edges)
        print(f"FP YOUNG {mesh.name} cap edges {len(open_edges)} remaining {remaining}", flush=True)
        if remaining:
            raise RuntimeError(f"Unclosed surfaces after separating {mesh.name}: {remaining} edges")
        bmesh.ops.recalc_face_normals(work, faces=list(work.faces))
        work.to_mesh(mesh)
    finally:
        work.free()
    mesh.update()


def patch_uv(patch, point):
    center, height = PATCHES[patch]
    return center + max(-.07, min(.07, point[0] * .33)), height


def expand_cloth_repair(headset, points, faces, uses):
    x, _, z = points[faces].mean(axis=1).T
    allowed = (z > 1.378) & (z < 1.556) & (np.abs(x - .010) < .153)
    result = headset.copy()
    for _ in range(3):
        previous = result.copy()
        for records in uses.values():
            if any(previous[index] for index, _, _ in records):
                for index, _, _ in records:
                    if allowed[index]:
                        result[index] = True
    return result


def collar_uv(point):
    x, y, z = point
    neckline = 1.455 + .063 * min(1., abs((x - .012) / .102)) ** 1.7 + .30 * max(0., y - .018)
    distance = min(1., max(0., (z - neckline + .096) / .133))
    return .50 + max(-.20, min(.20, x * 1.37)), PALETTE_STRIP * (.045 + .90 * distance)

def restore_collar(points, faces, expanded, uses):
    """Keep the scan surface continuous beneath the detachable piece."""
    repaired = points.copy()
    masked = np.zeros(len(faces), dtype=bool)
    removed = np.zeros(len(faces), dtype=bool)
    fixed = set(faces[~expanded].ravel().tolist())
    for group in connected_faces(expanded, uses):
        patch = faces[group]
        interior = set(patch.ravel().tolist()) - fixed
        if len(interior) == len(np.unique(patch)):
            removed[group] = True
            continue
        masked[group] = True
        adjacency = defaultdict(set)
        for a, b, c in patch:
            adjacency[a].update((b, c))
            adjacency[b].update((a, c))
            adjacency[c].update((a, b))
        for _ in range(75):
            for i in sorted(interior):
                repaired[i] = repaired[list(adjacency[i])].mean(axis=0)
        for i in interior:
            neck_center = np.asarray([.012, .032, repaired[i][2]])
            repaired[i] = repaired[i] * .956 + neck_center * .044
    return repaired, masked, removed


def bake_collar(body, repaired, faces, keep, patched, uv, palette):
    """Blend the repair into the paint sampled from its surviving boundary."""
    resolution = palette.shape[0]
    cell = 16
    columns = resolution // cell
    first_row = round(PALETTE_STRIP * resolution)
    last_row = round(ATLAS_STRIP * resolution)
    tile_corners = np.asarray([[4.5, 4.5], [11.5, 4.5], [4.5, 11.5]])
    y, x = np.indices((cell, cell))
    right, up = (x - 4.) / 7., (y - 4.) / 7.
    barycentric = np.maximum(0., np.stack((1 - right - up, right, up), axis=-1))
    barycentric /= barycentric.sum(axis=-1, keepdims=True)

    def sample(coordinates):
        x, y = np.clip(np.asarray(coordinates) * resolution, 0, resolution - 1).astype(int).T
        return palette[y, x, :3]

    boundary = defaultdict(list)
    for face, face_uv in zip(faces[keep & ~patched], uv[keep & ~patched]):
        paint_uv = np.array(face_uv)
        paint_uv[:, 1] = ATLAS_STRIP + (1 - ATLAS_STRIP) * paint_uv[:, 1]
        for vertex, color in zip(face, sample(paint_uv)):
            boundary[vertex].append(color)

    tile = 0
    for output, original in enumerate(np.flatnonzero(keep)):
        if not patched[original]:
            continue
        indices = faces[original]
        patch_uv = np.asarray([collar_uv(repaired[index]) for index in indices])
        colors = sample(patch_uv)
        corrections = np.zeros_like(colors)
        for corner, index in enumerate(indices):
            if index in boundary:
                corrections[corner] = np.median(boundary[index], axis=0) - colors[corner]
        start = np.asarray([(tile % columns) * cell, first_row + (tile // columns) * cell])
        left, bottom = start
        if bottom + cell > last_row:
            raise RuntimeError("Collar repair exceeds the atlas space reserved for padded triangles.")
        resolved = (barycentric @ patch_uv).reshape(-1, 2)
        texture = sample(resolved).reshape(cell, cell, 3) + barycentric @ corrections
        palette[bottom:bottom + cell, left:left + cell, :3] = np.clip(texture, 0, 1)
        body.uv[output] = ((tile_corners + start) / resolution).tolist()
        tile += 1


def split_parts(points, faces, uv, color_pixels):
    uses = edge_uses(faces)
    headset, mouth = face_regions(points, faces, uses)
    expanded = expand_cloth_repair(headset, points, faces, uses)
    repaired, patched, removed = restore_collar(points, faces, expanded, uses)
    keep = ~(removed | mouth)
    body = Part(repaired, faces, uv, keep)
    accessory = Part(points, faces, uv, headset)
    bake_collar(body, repaired, faces, keep, patched, uv, color_pixels)
    for loop in cut_loops(uses, headset, ~headset):
        accessory.cap(loop, accessory=True)
    for loop in cut_loops(uses, keep, mouth):
        body.cavity(loop)
    if not body.mouth_boundaries:
        raise RuntimeError("The mouth cut did not produce a closed boundary.")
    return (body.build("Body"), body.tags), accessory.build("Neck_Headphones", accessory=True)
