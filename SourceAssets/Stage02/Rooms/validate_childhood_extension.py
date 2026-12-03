"""Static checks for ChildhoodExtension's committed Unity YAML (requires PyYAML)."""
from pathlib import Path
import math
import re
import yaml

ASSETS=Path('Assets')
P=ASSETS/'_Game/Prefabs/Environment/Stage02/ChildhoodExtension.prefab'
s=P.read_text()
parts=re.split(r'^--- !u!(\d+) &(-?\d+)( stripped)?\n',s,flags=re.M)
assert len(parts)%4==1
byid={}
for cls,i,stripped,raw in zip(parts[1::4],parts[2::4],parts[3::4],parts[4::4]):
    i=int(i)
    assert i not in byid,i
    byid[i]=next(iter(yaml.safe_load(raw).items()))
for ref in map(int,re.findall(r'\{fileID: (-?\d+)\}',s)):
    assert ref==0 or ref in byid,ref
roots=[i for i,(tag,d) in byid.items() if tag=='Transform' and d.get('m_Father')=={'fileID':0}]
assert roots==[400000],roots
metas={}
for f in ASSETS.rglob('*.meta'):
    g=re.search(r'^guid: ([a-f0-9]{32})',f.read_text(errors='replace'),re.M)
    if g: metas[g[1]]=f
for g in set(re.findall(r'guid: ([a-f0-9]{32})',s)):
    assert g=='0000000000000000e000000000000000' or g in metas,g
assert len([i for i,(tag,_) in byid.items() if tag=='PrefabInstance'])>=30

def named(name):
    for i,(tag,d) in byid.items():
        if tag=='GameObject' and d.get('m_Name')==name:
            return byid[d['m_Component'][0]['component']['fileID']][1]
    raise AssertionError(name)
def extents(o,ax):
    return (o['m_LocalPosition'][ax]-o['m_LocalScale'][ax]/2, o['m_LocalPosition'][ax]+o['m_LocalScale'][ax]/2)
h=extents(named('Hall floorboards'),'x')
p=extents(named('Playroom floorboards'),'x')
assert h[1]>=5.91
assert h[0]<=-.6<=p[1]
for n in ('Bedroom entrance','Playroom entrance'):
    one=extents(named(n+' stained jamb 1'),'z')
    other=extents(named(n+' stained jamb -1'),'z')
    assert math.isclose(one[0]-other[1],1.56,abs_tol=.02)
for i,state in [(400014,1),(400015,0)]:
    obj=byid[i][1]
    source=byid[obj['m_PrefabInstance']['fileID']][1]
    assert source['m_SourcePrefab']['guid']=='24e99ced2b0450a48a372862b84d11d5'
    m=source['m_Modification']['m_Modifications']
    assert [int(a['value']) for a in m if a['propertyPath']=='state']==[state]
for i in [400131,400132]:
    assert byid[i][0]=='MonoBehaviour' and byid[i][1]['m_GameObject']=={'fileID':100031}
print(f'Validated {len(byid)} Unity YAML objects; references, doors, threshold clearance, floor continuity, tutorial target.')
