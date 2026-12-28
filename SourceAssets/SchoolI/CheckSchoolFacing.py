"""Audit School I faces and floor layers. --fix changes only triangle winding."""
from pathlib import Path
import argparse
import re
import struct
from SchoolIMeshIndex import ROW, align_winding, decode_native_mesh

ROOT = Path(__file__).resolve().parents[2] / "Assets/_Game/Floors/SchoolI"

def check_floor_layers(path, mesh):
    """Reject coplanar paint, trim and rugs of different materials, allowing shared edges."""
    rows = list(ROW.iter_unpack(mesh.vertices))
    planes = {}
    for material, sub in enumerate(mesh.submeshes):
        first = sub.first_byte // 2
        for i in range(first, first + sub.index_count, 3):
            points = [rows[k] for k in mesh.indices[i:i+3]]
            y = points[0][1]
            if not (0 <= y <= .09 and all(p[4] > .999 and abs(p[1]-y) < 1e-6 for p in points)):
                continue
            tri = [(p[0],p[2]) for p in points]
            plane = planes.setdefault(round(y,5), [])
            for other, previous in plane:
                if material != other and overlaps(tri, previous):
                    raise ValueError(f"{path.name}: submeshes {other}, {material} overlap at {y:.5f} m")
            plane.append((material, tri))

def overlaps(a, b):
    # Separating axes of the two triangles, with 0.1 mm tolerance for seams.
    for tri in (a,b):
        for i, (x,z) in enumerate(tri):
            dx, dz = x - tri[i-1][0], z - tri[i-1][1]
            tolerance = .0001 * (dx*dx + dz*dz)**.5
            pa = [u*dz - v*dx for u,v in a]
            pb = [u*dz - v*dx for u,v in b]
            if min(max(pa),max(pb)) - max(min(pa),min(pb)) <= tolerance:
                return False
    return True

def check(folder, fix):
    paths = sorted((ROOT / folder).glob("*.asset"))
    changed = count = 0
    for path in paths:
        raw = path.read_bytes()
        mesh = decode_native_mesh(raw.decode().replace("\r\n","\n"))
        if folder == "Art":
            check_floor_layers(path, mesh)
        indices = list(mesh.indices)
        corrected = align_winding(mesh.vertices, indices)
        if not corrected:
            continue
        changed += 1
        count += corrected
        if fix:
            data = struct.pack("<%dH"%len(indices), *indices).hex().encode()
            out,n = re.subn(rb"(m_IndexBuffer: )[0-9a-f]+",lambda m:m[1]+data, raw)
            assert n == 1 and len(raw)==len(out)
            assert align_winding(mesh.vertices,indices)==0
            path.write_bytes(out)
    print(f"{folder}: {changed}/{len(paths)} meshes, {count} reversed triangles")
    if not fix and changed:
        raise SystemExit(1)

if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--fix",action="store_true")
    args = parser.parse_args()
    for folder in ("Art","Library/Meshes"):
        check(folder,args.fix)
