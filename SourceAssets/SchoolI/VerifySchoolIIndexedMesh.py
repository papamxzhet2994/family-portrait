"""Lossless optimization audit against pre-indexing room meshes.

Run after RebakeBlenderFurniture.py. Proves ordered triangle-expanded row bytes,
material boundaries, bounds, GUIDs and every other serialized field are unchanged.
"""
import hashlib
import json
import re
import subprocess
import sys
from pathlib import Path
from SchoolIMeshIndex import decode_native_mesh, encode_faces, ROW, STRIDE
from SchoolIAuthor import StageMesh, ROOMS, ROOT, MAT_GUIDS
import SchoolIAuthor as a
from SchoolIValidate import stats

BASE=sys.argv[1] if len(sys.argv)>1 else '9d34c382a6d7c580d8d0f1c4a71b77f91bc476a6'
REPO=ROOT.parents[3]

def old(path):
    return subprocess.check_output(['git','show',BASE+':'+path.relative_to(REPO).as_posix()],cwd=REPO)

def static_fields(text):
    # Only buffer content, contiguous vertex ranges and vertex counts can change.
    return re.sub(r"(?m)^(    (?:firstVertex|vertexCount|m_VertexCount|m_DataSize|_typelessdata):|  m_IndexBuffer:) .+$",
                  r"\1 <indexed>",text)

def test_indexer():
    # Match exact float32 bits. Preserve signed zero, normal discontinuities, UV seams,
    # material boundaries, and source order even when raw Python doubles differ.
    x=(1.0,0.0,0.0,0.0,1.0,0.0,0.0,0.0)
    rounded=(1.0+1e-10,*x[1:])
    negzero=(*x[:1],-0.0,*x[2:])
    uv=(*x[:6],1.0,x[7])
    normal=(*x[:3],0.0,-1.0,0.0,*x[6:])
    faces=[(x,uv,normal),(rounded,normal,negzero),(x,negzero,uv,normal)]
    rows,indices=encode_faces(faces,7,True)
    base,unwelded=encode_faces(faces,7,False)
    assert len(rows)==4 and len(base)==10
    assert b''.join(rows[i-7] for i in indices)==b''.join(base[i-7] for i in unwelded)
    assert len(indices)==12 and max(indices)==10
    assert ROW.pack(*x)==ROW.pack(*rounded) and ROW.pack(*x)!=ROW.pack(*negzero)
    # A separate material always gets its own vertex range, even identical rows.
    other,idx=encode_faces(faces,7+len(rows),True)
    assert other==rows and min(idx)>=7+len(rows)

test_indexer()
rooms=[]
for name,*_ in ROOMS:
    path=ROOT/'Art'/f'school1-{name}.asset'
    before=old(path);after=path.read_bytes()
    b=decode_native_mesh(before.decode());c=decode_native_mesh(after.decode())
    assert len(c.submeshes)==len(b.submeshes)
    assert [s.index_count for s in c.submeshes]==[s.index_count for s in b.submeshes]
    assert [s.first_byte for s in c.submeshes]==[s.first_byte for s in b.submeshes]
    assert static_fields(before.decode())==static_fields(after.decode()),name
    # Compare actual full expanded triangle stream, not just a bounding box or hash.
    b_exp=b.expanded_submeshes();c_exp=c.expanded_submeshes()
    assert b_exp==c_exp,(name,"triangle-expanded p/n/uv changed")
    for sub in c.submeshes:
        rows=[c.vertices[i*STRIDE:(i+1)*STRIDE] for i in range(sub.first_vertex,sub.first_vertex+sub.vertex_count)]
        assert len(rows)==len(set(rows)),(name,"not material-local deduplicated")
    assert old(path.with_suffix('.asset.meta'))==path.with_suffix('.asset.meta').read_bytes(),name
    prefab=ROOT/'Rooms'/(path.stem+'.prefab')
    assert old(prefab)==prefab.read_bytes(),name
    s=hashlib.sha256()
    for piece in c_exp:s.update(piece)
    assert c.vertex_count<=b.vertex_count
    rooms.append(dict(room=name,old_vertices=b.vertex_count,vertices=c.vertex_count,
        triangles=len(c.indices)//3,materials=len(c.submeshes),max_index=max(c.indices),
        old_serialized_bytes=len(before),serialized_bytes=len(after),
        original_render_bytes=len(b.vertices)+len(b.indices)*2,
        indexed_render_bytes=len(c.vertices)+len(c.indices)*2,
        expanded_triangle_sha256=s.hexdigest()))

# Compare source author output against checked-in optimized assets, including material
# order, exact serialized geometry, and prior collision/fixture composition entry point.
saved=[]
def write(path,data,kind,file_id=None):
    if not path.startswith('Art/') or not path.endswith('.asset'):return
    file=ROOT/path
    normalized='\n'.join(line.rstrip() for line in data.splitlines())+'\n'
    assert file.read_text()==normalized,("author output differs from stored asset",path)
    saved.append(path)
a.write=write;a.extraction=lambda *args: ""
for i,(room,_,kind,*_) in enumerate(ROOMS):a.art(room,i,kind)
assert len(saved)==len(rooms)==29

# No other Unity asset or scene content changes in this dedicated optimization.
changed=subprocess.check_output(['git','diff','--name-only',BASE],cwd=REPO,text=True).splitlines()
allowed={str((ROOT/'Art'/f"school1-{x['room']}.asset").relative_to(REPO)) for x in rooms}
assert set(x for x in changed if x.startswith('Assets/'))==allowed,changed
assert not any(x.startswith('ProjectSettings/') or x.startswith('Packages/') for x in changed),changed

totals={key:sum(x[key] for x in rooms) for key in ('old_vertices','vertices','triangles','old_serialized_bytes',
    'serialized_bytes','original_render_bytes','indexed_render_bytes')}
totals['vertices_saved']=totals['old_vertices']-totals['vertices']
totals['vertex_reduction_pct']=round(100*totals['vertices_saved']/totals['old_vertices'],3)
totals['serialized_bytes_saved']=totals['old_serialized_bytes']-totals['serialized_bytes']
totals['render_buffer_bytes_saved']=totals['original_render_bytes']-totals['indexed_render_bytes']
totals['peak_old_vertices']=max(x['old_vertices'] for x in rooms)
totals['peak_indexed_vertices']=max(x['vertices'] for x in rooms)
totals['minimum_vertex_reserve']=65535-totals['peak_indexed_vertices']
print(json.dumps(dict(baseline=BASE,rooms=rooms,totals=totals,models=79,
    exact_triangle_streams=True,static_fields_preserved=True,guid_and_prefab_preserved=True,
    source_reproducibility=True),indent=2))
