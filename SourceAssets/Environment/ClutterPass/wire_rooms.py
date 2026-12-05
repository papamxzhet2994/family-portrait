"""Bake the same Placement.csv into existing Unity RoomDressing prefabs.

For maintainers without Unity installed. Run from the repository root.
A normal Unity build can instead use Family Portrait > Stage 04 > Build Interior and Gallery.
"""
import csv
import json
import math
import re
import sys
import uuid
from collections import defaultdict
from pathlib import Path

ART = Path('Assets/_Game/Art/Environment/Stage04/RoomClutter')
ROOMS = Path('Assets/_Game/Floors/ChildhoodI/Rooms')
IT = lambda path: list(csv.DictReader(path.open(encoding='utf-8')))
SIZES = {r['name']: r for r in IT(ART/'Inventory.csv')}
SLOTS = {'Floor': (2, (4,1.24,3.8)), 'Surface': (3, (1,.95,.65)), 'WallDecoration': (4, (1.7,1.75,.50))}
GO, TF = 919132149155446097, -8679921383154817045
ID = re.compile(r'^--- !u!\d+ &(-?\d+)', re.M)
BLOCK = re.compile(r'(?=^--- !u!)',re.M)

def uid(room,role):
    return int(uuid.uuid5(uuid.NAMESPACE_URL,'family-portrait/room-clutter/'+room+'/'+role).hex,16) % (2**62)+10000000

def vec(values):
    return '{'+', '.join(a+': '+format(b,'.8g') for a,b in zip('xyzw', values))+'}'
def ref(n): return '{fileID: '+str(n)+'}'
def file_id(text): return int(ID.search(text)[1])

def native(g,t,label,parent,children,position=(0,0,0),yaw=0):
    q=(0,math.sin(math.radians(yaw)*.5),0,math.cos(math.radians(yaw)*.5))
    return f'''--- !u!1 &{g}
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
  - component: {ref(t)}
  m_Layer: 0
  m_Name: {json.dumps(label,ensure_ascii=True)}
  m_TagString: Untagged
  m_Icon: {{fileID: 0}}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &{t}
Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {ref(g)}
  serializedVersion: 2
  m_LocalRotation: {vec(q)}
  m_LocalPosition: {vec(position)}
  m_LocalScale: {{x: 1, y: 1, z: 1}}
  m_ConstrainProportionsScale: 0
  m_Children:
{''.join('  - '+ref(ch)+chr(10) for ch in children)}  m_Father: {ref(parent)}
  m_LocalEulerAnglesHint: {{x: 0, y: {yaw}, z: 0}}
'''

def instance(i,t,g,parent,name,scale,guid):
    def source(n): return f'{{fileID: {n}, guid: {guid}, type: 3}}'
    s=f'''--- !u!1001 &{i}
PrefabInstance:
  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_Modification:
    serializedVersion: 3
    m_TransformParent: {ref(parent)}
    m_Modifications:
'''
    props=[(TF,'m_LocalPosition.'+ax,0) for ax in 'xyz']
    props += [(TF,'m_LocalRotation.'+ax,v) for ax,v in zip('xyzw',(-.70710678,0,0,.70710678))]
    props += [(TF,'m_LocalScale.'+ax,scale) for ax in 'xyz' if scale!=1]
    props += [(GO,'m_Name',name),(GO,'m_Layer',9)]
    for target,prop,value in props:
        s+=f'''    - target: {source(target)}
      propertyPath: {prop}
      value: {value}
      objectReference: {{fileID: 0}}
'''
    return s+f'''    m_RemovedComponents: []
    m_RemovedGameObjects: []
    m_AddedGameObjects: []
    m_AddedComponents: []
  m_SourcePrefab: {source(100100000)}
--- !u!4 &{t} stripped
Transform:
  m_CorrespondingSourceObject: {source(TF)}
  m_PrefabInstance: {ref(i)}
  m_PrefabAsset: {{fileID: 0}}
--- !u!1 &{g} stripped
GameObject:
  m_CorrespondingSourceObject: {source(GO)}
  m_PrefabInstance: {ref(i)}
  m_PrefabAsset: {{fileID: 0}}
'''

def run():
    data=defaultdict(lambda:defaultdict(list))
    for row in IT(ART/'Placement.csv'):
        data[row['room']][row['group']].append(row)
    for room,groups in data.items():
        path=ROOMS/(room+'.prefab')
        old=path.read_text()
        assert 'm_Name: Stage 04 Interior\n' in old,room
        blocks=BLOCK.split(old)
        root=next(b for b in blocks if b.startswith('--- !u!1 &') and 'm_Name: Stage 04 Interior\n' in b)
        rt=int(re.search(r'^  - component: \{fileID: (\d+)\}',root,re.M)[1])
        structs=[];slots='';children=[]
        for group,props in groups.items():
            gt=uid(room,group+' transform'); children.append(gt)
            anchors=[]
            label='Бытовые детали / '+group
            for n,row in enumerate(props):
                name=row['model']; slot=row['slot']; x,z,y,yaw,scale=(float(row[k]) for k in ('x','z','y','yaw','scale'))
                dim=SIZES[name]; typ,limit=SLOTS[slot]
                sizes=[float(dim[d])*scale for d in ('width','height','depth')]
                assert all(size<=bound for size,bound in zip(sizes,limit)),(room,name,'oversize',sizes,limit)
                r=math.radians(yaw); ex=(abs(math.cos(r))*sizes[0]+abs(math.sin(r))*sizes[2])/2
                ez=(abs(math.sin(r))*sizes[0]+abs(math.cos(r))*sizes[2])/2
                assert abs(x)+ex < 7.98 and abs(z)+ez < 6.01,(room,name,'room boundary')
                assert abs(x)-ex > 1.28,(room,name,'north-south aisle')
                assert abs(z)-ez > 1.28,(room,name,'east-west aisle')
                key=f'{group}/{n}/{name}'
                at=uid(room,key+' at'); it=uid(room,key+' inst'); mt=uid(room,key+' mt'); mg=uid(room,key+' mg')
                anchors.append(at)
                meta=ART/dim['pack']/(name+'.fbx.meta')
                guid=re.search(r'^guid: (\w+)$',meta.read_text(),re.M)[1]
                structs += [native(uid(room,key+' ag'),at,label+' / '+slot+' / '+name,gt,[mt],(x,y,z),yaw),
                            instance(it,mt,mg,at,name,scale,guid)]
                slots+=f'  - kind: {typ}\n    anchor: {ref(at)}\n    limit: {vec(limit)}\n    choices:\n    - {ref(mg)}\n'
            structs += [native(uid(room,group+' object'),gt,label,rt,anchors)]
        pattern=re.compile(r'(^--- !u!4 &'+str(rt)+r'\n[\s\S]*?^  m_Children:\n)',re.M)
        # Repeated runs should be explicit; never append the same layer twice.
        if any(f'&{gt}\n' in old for gt in children):
            raise ValueError(f'{room}: clutter already baked; use Build Interior and Gallery to rebuild.')
        new=pattern.sub(lambda m:m[0]+''.join('  - '+ref(gt)+'\n' for gt in children),old,count=1)
        assert new!=old and '  slots:\n' in old
        new=new.replace('  slots:\n','  slots:\n'+slots,1)+''.join(structs)
        all_ids=ID.findall(new)
        assert len(set(all_ids))==len(all_ids),room
        added=new[len(new)-sum(map(len,structs)):]
        assert all(i=='0' or i in all_ids for i in re.findall(r'\{fileID: (-?\d+)\}',added))
        if '--write' in sys.argv:
            path.write_text(new)
        print(room, sum(map(len,groups.values())), 'decorations')
    print(len(data),'rooms;',sum(len(p) for g in data.values() for p in g.values()),'decorations')

if __name__=='__main__':
    run()
