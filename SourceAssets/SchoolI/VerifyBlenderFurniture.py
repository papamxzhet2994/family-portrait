"""Audit exact prop bounds, ordered material slots, changed room bakes and budgets."""
from pathlib import Path
import collections, gzip, json, math, re, struct, subprocess, sys
import numpy as np
import SchoolIAuthor as a
from SchoolILibrary import _blender_furniture,make_prop,_catalog
from SchoolIValidate import stats,asset_metrics
from SchoolIMeshIndex import decode_native_mesh

BASE=sys.argv[1] if len(sys.argv)>1 else 'b2c36986f6b2bca8cf8f9629888e1d0d0525da17'
TARGET=set(_blender_furniture())
if len(sys.argv)>2:
    with gzip.open(Path(__file__).with_name(sys.argv[2]),'rt') as source:
        TARGET=set(json.load(source))
    assert TARGET and TARGET<=set(_blender_furniture())
def old(p):
    rel=p.relative_to(a.ROOT.parents[3])
    return subprocess.check_output(['git','show',BASE+':'+rel.as_posix()],cwd=a.ROOT.parents[3],text=True)
def points(t):
    return np.frombuffer(bytes.fromhex(re.search(r'_typelessdata: ([0-9a-f]+)',t)[1]),'<f4').reshape(-1,8)
def material_ids(prefab,room=False):
    s=prefab.read_text()
    if room:s=re.search(r'--- !u!23 &10006\n(.*?)(?=\n--- !u!|\Z)',s,re.S)[1]
    return re.findall(r'fileID: 2100000, guid: (\w+)',s)
props=[]
for name in sorted(TARGET):
    m=make_prop(a.StageMesh,name);n,t,_=stats(m)
    file=a.ROOT/'Library/Meshes'/f'{name}.asset';prefab=a.ROOT/'Library/Prefabs'/f'{name}.prefab'
    previous=points(old(file));current=points(file.read_text())
    err=max(np.max(abs(previous[:,:3].min(0)-current[:,:3].min(0))),np.max(abs(previous[:,:3].max(0)-current[:,:3].max(0))))
    assert err<2e-6,(name,err)
    assert np.isfinite(current).all()
    assert np.max(abs(np.linalg.norm(current[:,3:6],axis=1)-1))<.00005,(name,err)
    assert [a.MAT_GUIDS[n] for n in m.by_material]==material_ids(prefab)
    assert old(prefab)==prefab.read_text()
    assert old(file.with_suffix('.asset.meta'))==file.with_suffix('.asset.meta').read_text()
    props.append(dict(name=name,old_vertices=len(previous),vertices=n,triangles=t,max_bounds_error_m=float(err)))
room_report=[]
def verify_save(mesh,path):
    if not path.startswith('Art/'):return
    file=a.ROOT/path;prefab=a.ROOT/'Rooms'/(file.stem+'.prefab')
    assert [a.MAT_GUIDS[n] for n in mesh.by_material]==material_ids(prefab,True),(file.stem,list(mesh.by_material))
    n,t,_=stats(mesh,indexed=True);n0,t0,s=asset_metrics(file)
    assert (n,t,len(mesh.by_material))==(n0,t0,s) and n<65536 and t<45000
    old_s=old(file);changed=(decode_native_mesh(old_s).expanded_submeshes()!=
        decode_native_mesh(file.read_text()).expanded_submeshes())
    counts=collections.Counter(p for p in mesh.placements if p in TARGET)
    assert changed==bool(counts),path
    assert old(file.with_suffix('.asset.meta'))==file.with_suffix('.asset.meta').read_text()
    # The current incremental pass must not touch any room prefab.
    if len(sys.argv)>2:assert old(prefab)==prefab.read_text(),prefab
    room_report.append(dict(room=file.stem,vertices=n,triangles=t,slots=s,changed=changed,refined=counts))
a.StageMesh.save=verify_save
a.write=lambda *args:None
a.extraction=lambda *args:""
for i,(room,_,kind,*_) in enumerate(a.ROOMS):a.art(room,i,kind)
assert len(room_report)==29
print(json.dumps(dict(props=props,rooms=room_report,changed_runtime_rooms=sum(x['changed'] for x in room_report),
    refined_placements=sum(sum(x['refined'].values()) for x in room_report),max_vertices=max(x['vertices'] for x in room_report),
    max_triangles=max(x['triangles'] for x in room_report),max_material_slots=max(x['slots'] for x in room_report)),indent=2))
