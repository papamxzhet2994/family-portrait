"""Blend Adam's hip, ankle and sleeve seams once after merging the donor geometry.

Run with Blender 5.2 from the project root, with the original merged FBX
and a distinct output file as arguments after --. Only Body clusters change.
"""
from pathlib import Path
import sys

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
from merge_geometry import Asset, child, enc, encode_bin, prop


def blend(points, polygon, weights):
    # Join coincident vertices across UV seams. Use short edges preferentially
    # so the transfer of motion across dense folds is continuous.
    _, indices, weld = np.unique(points.round(5), axis=0, return_index=True, return_inverse=True)
    weld = weld.reshape(-1)
    ends, = np.where(polygon < 0)
    corners = weld[np.where(polygon < 0, ~polygon, polygon)]
    following = np.roll(corners, -1)
    following[ends] = corners[np.r_[0, ends[:-1]+1]]
    edges = np.sort(np.stack((corners, following), axis=1), axis=1)
    a, b = np.unique(edges, axis=0).T
    length = np.linalg.norm(points[indices[a]] - points[indices[b]], axis=1)
    strength = (1 / np.maximum(length, .012)**2)[:, None]
    height = points[indices, 2]
    hips = (height > .49) & (height < .89)
    sleeves = (height > 1.035) & (height < 1.375)
    ankles = (height > .096) & (height < .214)
    live = weights[indices].copy()
    for iteration in range(20):
        active = hips | sleeves if iteration < 12 else hips
        if iteration < 4:
            active = active | ankles
        neighbours = np.zeros_like(live)
        np.add.at(neighbours, a, strength * live[b])
        np.add.at(neighbours, b, strength * live[a])
        average = neighbours[active]
        average /= np.maximum(average.sum(axis=1, keepdims=True), 1.e-10)
        live[active] = .35 * live[active] + .65 * average
    # Preserve the original bindings outside the joint bands, including the face.
    result = weights.copy()
    region = (hips | sleeves | ankles)[weld]
    updated = live[weld[region]]
    keep = np.argsort(-updated, axis=1)[:, :4]
    sparse = np.zeros_like(updated)
    np.put_along_axis(sparse, keep, np.take_along_axis(updated, keep, axis=1), axis=1)
    result[region] = sparse / sparse.sum(axis=1, keepdims=True)
    assert np.allclose(result.sum(axis=1), 1., atol=.00001)
    assert np.max(np.count_nonzero(result, axis=1)) <= 4
    return result


def refine(source, output):
    assert source.resolve() != output.resolve()
    asset = Asset(source)
    model = asset.one(b'Model', b'Body', b'Mesh')
    geometry, = asset.incoming(model, b'Geometry', b'Mesh')
    skin, = asset.incoming(geometry, b'Deformer', b'Skin')
    clusters = [c for c in asset.incoming(skin, b'Deformer', b'Cluster')
                if any(e.id == b'Indexes' for e in c.elems)]
    points = np.array(prop(geometry, b'Vertices')).reshape(-1, 3)
    weights = np.zeros((len(points), len(clusters)))
    for i, cluster in enumerate(clusters):
        weights[prop(cluster, b'Indexes'), i] = prop(cluster, b'Weights')
    updated = blend(points, np.array(prop(geometry, b'PolygonVertexIndex')), weights)
    for i, cluster in enumerate(clusters):
        indices, = np.nonzero(updated[:, i])
        child(cluster, b'Indexes').props[0] = indices.astype(np.int32)
        child(cluster, b'Weights').props[0] = updated[indices, i]
    encode_bin.write(str(output), enc(asset.r), asset.v)
    check = Asset(output)
    assert all(check.index[obj.props[0]] == obj for obj in asset.objects if obj not in clusters)
    assert check.conns == asset.conns


if __name__ == '__main__':
    refine(*map(Path, sys.argv[sys.argv.index('--')+1:]))
