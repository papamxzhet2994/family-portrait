"""Perspective storage silhouettes: surgical School I native mesh update.

Only the nine existing north/west storage props below are made taller. Match
the exact serialized faces of the authored prop, never approximate coordinates.
No prefab, position, yaw, horizontal footprint, UV, index, collider, draw count,
interaction anchor or unrelated source vertex changes. Re-run after a room rebake.

Usage:
    python SourceAssets/SchoolI/TallStorageComposition.py --repo-root . --out ./CompositionOutput
Apply the output Assets paths to the project only after the reported audits pass.
"""
from pathlib import Path
import argparse
import math
import re
import sys

# Existing positions from SchoolICompositions.py / SchoolICompositionPolish.py
# / SchoolIRoomShapes.py. Do not lift near-camera southern furniture.
PLACEMENTS = {
    "reading-room": (
        ("library-shelf", -6.12, 3.61, 90, 1, 1.22),
        ("library-shelf", 6.12, 3.61, -90, 1, 1.22),
        ("library-shelf", -3.35, 5.20, 0, .96, 1.18),
    ),
    "locked-library": (
        ("library-shelf", -6.12, 3.61, 90, 1, 1.22),
        ("library-shelf", 6.12, 3.61, -90, 1, 1.22),
        ("library-shelf", -3.35, 5.20, 0, .96, 1.18),
        ("glass-cupboard", 5.84, 4.43, 2, 1.05, 1.16),
    ),
    "reading-room-shape": (
        ("library-shelf", 6.27, 3.72, -90, 1, 1.22),
        ("glass-cupboard", 5.80, 5.40, 0, 1, 1.16),
    ),
}

def transformed(row, scale):
    x,y,z,nx,ny,nz,u,v = row
    if y == 0 and ny == 0:
        return row
    # Inverse transpose of the Y-only affine stretch for real lighting.
    normal = (nx,ny/scale,nz)
    n = math.sqrt(sum(c*c for c in normal))
    assert n > 1e-8
    return (x,y*scale,z,*(c/n for c in normal),u,v)

def transform(room, root, source, decode, row_type):
    rel = Path("Assets/_Game/Floors/SchoolI")
    art=rel / "Art" / f"school1-{room}.asset"
    prefab=rel / "Rooms" / f"school1-{room}.prefab"
    old = (root/art).read_text(encoding="utf-8")
    native=decode(old)
    text=(root/prefab).read_text(encoding="utf-8")
    # Match the actual material ordering on the existing room's native mesh,
    # whose renderer has only the original material slots.
    material_lists=re.search(r"(?m)^  m_Materials:\n((?:  - \{[^\n]+\}\n)+)",text)
    assert material_lists, prefab
    guids=re.findall(r"guid: (\w+)",material_lists[1])
    material_names={v:k for k,v in source.MAT_GUIDS.items()}
    materials=[material_names[g] for g in guids]
    assert len(materials)==len(native.submeshes)
    originals=list(row_type.iter_unpack(native.vertices))
    slots={name:{row_type.pack(*r):i+sub.first_vertex for i,r in enumerate(
        originals[sub.first_vertex:sub.first_vertex+sub.vertex_count])} for name,sub in zip(materials,native.submeshes)}
    changes={}
    for name,x,z,yaw,scale,height in PLACEMENTS[room]:
        assert z>3 and abs(x)>2.7
        model=source.StageMesh()
        model.prop(name,x,z,yaw=yaw,scale=scale,solid=True)
        picked=set()
        changed=0
        high=0
        for mat,faces in model.by_material.items():
            raw={row_type.pack(*v) for f in faces for v in f}
            lookup=slots[mat]
            # Exact match avoids selecting any secondary objects by bounding box.
            assert raw <= lookup.keys(), (room,name,x,z,mat,len(raw-lookup.keys()))
            for before in raw:
                i=lookup[before]
                picked.add(i)
                after=row_type.pack(*transformed(originals[i],height))
                y=row_type.unpack(after)[1]
                high=max(high,y)
                assert y<=2.25 and y>=-.005, (room,name,y)
                if i in changes:
                    raise ValueError(f"{room}: overlapping source vertices")
                if before!=after:
                    changes[i]=after
                    changed+=1
        # Every triangle that contains one selected vertex belongs wholly to
        # that prop; protect adjacent architecture and neighboring objects.
        tri_count=0
        for i in range(0,len(native.indices),3):
            mass=sum(k in picked for k in native.indices[i:i+3])
            assert mass in (0,3),(room,name,"foreign triangle",i)
            tri_count+=mass==3
        assert changed>500 and tri_count>100,(room,name,changed,tri_count)
        print(f"{room:24} {name:16} {x:5.2f},{z:4.2f} {len(picked)} exact vertices; high {high:.3f}m; {tri_count} complete triangles")
    # Stable row indices and positions in plan view. Recompute only the
    # native material AABB height, keeping all other geometry and metadata.
    packed=bytearray(native.vertices)
    for i,after in changes.items():
        before=packed[i*row_type.size:(i+1)*row_type.size]
        assert before[:4]==after[:4] and before[8:12]==after[8:12] and before[24:]==after[24:]
        packed[i*row_type.size:(i+1)*row_type.size]=after
    result=re.sub(r"(?m)^    _typelessdata: [\da-f]+$", "    _typelessdata: "+packed.hex(),old,count=1)
    final_rows=list(row_type.iter_unpack(packed))
    count=0
    def aabb(match):
        nonlocal count
        sub=native.submeshes[count]
        count+=1
        s=match[0]
        if not any(i in changes for i in range(sub.first_vertex,sub.first_vertex+sub.vertex_count)):
            return s
        rows=final_rows[sub.first_vertex:sub.first_vertex+sub.vertex_count]
        low=min(r[1] for r in rows); high=max(r[1] for r in rows)
        def y(line,val):
            # Add 1mm to the serialized extent to retain all rounded float rows.
            return re.sub(r"y: [^,]+",f"y: {val:.8g}",line,count=1)
        lines=s.splitlines(keepends=True)
        lines[1]=y(lines[1],(low+high)*.5)
        lines[2]=y(lines[2],(high-low)*.5+.001)
        return "".join(lines)
    result=re.sub(r"(?m)^    localAABB:\n      m_Center: \{[^\n]+\}\n      m_Extent: \{[^\n]+\}\n",aabb,result)
    assert count==len(native.submeshes), count
    final=decode(result)
    assert final.indices==native.indices and final.submeshes==native.submeshes
    assert len(final.vertices)==len(native.vertices)
    for i,before in enumerate(originals):
        after=final_rows[i]
        assert before[0]==after[0] and before[2]==after[2] and before[6:]==after[6:]
        if i not in changes:
            assert before==after
    print(f"{room}: {len(changes)} changed rows; complete original {len(native.indices)//3} triangles; prefab unchanged")
    return art,result

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repo-root",type=Path,required=True)
    parser.add_argument("--out",type=Path,required=True,help="A separate output directory")
    args=parser.parse_args()
    root=args.repo_root.resolve()
    out=args.out.resolve()
    assert root!=out, "Use a separate output directory for review."
    sys.path.insert(0,str(root/"SourceAssets/SchoolI"))
    import SchoolIAuthor as source
    from SchoolIMeshIndex import decode_native_mesh, ROW
    results=[transform(room,root,source,decode_native_mesh,ROW) for room in PLACEMENTS]
    for path,result in results:
        target=out/path
        target.parent.mkdir(parents=True,exist_ok=True)
        target.write_text(result,encoding="utf-8",newline="\n")
    print("All 3 meshes passed: height-only storage perspective pass in isolated output.")

if __name__=="__main__":
    main()
