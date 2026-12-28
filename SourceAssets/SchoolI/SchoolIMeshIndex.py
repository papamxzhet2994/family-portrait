"""Lossless vertex indexing for School I's native single-stream Mesh assets.

Vertex identity is exactly the serialized little-endian float32 position/normal/UV
tuple, including signed zero and every component. Index tables are material-local;
never weld across submeshes, approximate positions, normals, or UV coordinates.
"""
import re
import struct
from dataclasses import dataclass

ROW = struct.Struct("<8f")
STRIDE = ROW.size

def align_winding(vertices, indices):
    """Keep triangle fronts on the side specified by the authored normals.

    School boxes and imported Blender parts have different source windings.
    Work on the actual serialized float32 rows, preserving every UV seam.
    """
    rows = list(ROW.iter_unpack(vertices))
    changed = 0
    for i in range(0,len(indices),3):
        a,b,c = (rows[indices[i+k]] for k in range(3))
        ux,uy,uz = b[0]-a[0], b[1]-a[1], b[2]-a[2]
        vx,vy,vz = c[0]-a[0], c[1]-a[1], c[2]-a[2]
        x,y,z = uy*vz-uz*vy, uz*vx-ux*vz, ux*vy-uy*vx
        facing = x*(a[3]+b[3]+c[3])+y*(a[4]+b[4]+c[4])+z*(a[5]+b[5]+c[5])
        if facing < -1e-12:
            indices[i+1],indices[i+2] = indices[i+2],indices[i+1]
            changed += 1
    return changed

def encode_faces(faces, first_vertex, deduplicate):
    """Return unique serialized rows and the original face-fan index order."""
    rows=[];indices=[];seen={}
    for face in faces:
        corners=[]
        for vertex in face:
            row=ROW.pack(*vertex)
            if deduplicate and row in seen:
                k=seen[row]
            else:
                k=first_vertex+len(rows)
                rows.append(row)
                if deduplicate:seen[row]=k
            corners.append(k)
        for k in range(1,len(corners)-1):
            indices.extend((corners[0],corners[k],corners[k+1]))
    return rows,indices

def vertex_count(faces, indexed):
    if indexed:return len({ROW.pack(*vertex) for face in faces for vertex in face})
    return sum(map(len,faces))

@dataclass(frozen=True)
class Submesh:
    first_byte:int
    index_count:int
    first_vertex:int
    vertex_count:int

@dataclass(frozen=True)
class NativeMesh:
    vertices:bytes
    indices:tuple
    submeshes:tuple

    @property
    def vertex_count(self):
        return len(self.vertices)//STRIDE

    def expanded_submeshes(self):
        """Actual ordered triangle vertex stream, with all eight float32 channels."""
        result=[]
        for sub in self.submeshes:
            first=sub.first_byte//2
            result.append(b"".join(self.vertices[k*STRIDE:(k+1)*STRIDE]
                                   for k in self.indices[first:first+sub.index_count]))
        return tuple(result)

def decode_native_mesh(text):
    """Decode precisely the mesh format used by the School native art and library."""
    assert re.search(r"(?m)^  m_IndexFormat: 0$",text), "expected UInt16 indices"
    n=int(re.search(r"(?m)^    m_VertexCount: (\d+)$",text)[1])
    size=int(re.search(r"(?m)^    m_DataSize: (\d+)$",text)[1])
    vb=bytes.fromhex(re.search(r"(?m)^    _typelessdata: ([\da-f]+)$",text)[1])
    ib=bytes.fromhex(re.search(r"(?m)^  m_IndexBuffer: ([\da-f]+)$",text)[1])
    assert size==len(vb)==n*STRIDE and len(ib)%2==0 and 0<n<65536
    # Pos, normal, UV0 only; a future format change must be audited explicitly,
    # not accidentally treated as a 32-byte row.
    channels=re.search(r"(?s)^    m_Channels:\n(.*?)(?=^    m_DataSize:)",text,re.M)[1]
    ch=[tuple(map(int,c)) for c in re.findall(
        r"    - stream: (\d+)\n      offset: (\d+)\n      format: (\d+)\n      dimension: (\d+)",channels)]
    assert len(ch)>=5 and ch[0]==(0,0,0,3) and ch[1]==(0,12,0,3) and ch[4]==(0,24,0,2)
    assert all(c[3]==0 for i,c in enumerate(ch) if i not in (0,1,4))
    indices=struct.unpack("<"+"H"*(len(ib)//2),ib)
    subs=tuple(Submesh(*map(int,m)) for m in re.findall(
        r"    firstByte: (\d+)\n    indexCount: (\d+)\n    topology: 0\n    baseVertex: 0\n    firstVertex: (\d+)\n    vertexCount: (\d+)",text))
    assert len(subs)>0
    idx_start=vert_start=0
    for sub in subs:
        assert sub.first_byte==idx_start*2 and sub.first_vertex==vert_start
        assert sub.index_count>0 and sub.index_count%3==0 and sub.vertex_count>0
        subset=indices[idx_start:idx_start+sub.index_count]
        assert len(subset)==sub.index_count
        assert min(subset)>=vert_start and max(subset)<vert_start+sub.vertex_count
        # All serialized rows remain referenced, and all material ranges disjoint.
        assert len(set(subset))==sub.vertex_count
        idx_start+=sub.index_count;vert_start+=sub.vertex_count
    assert idx_start==len(indices) and vert_start==n
    return NativeMesh(vb,indices,subs)
