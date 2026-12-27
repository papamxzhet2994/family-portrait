"""Targeted room Art/Prefab rebake. Retain all non-art and historical collider
components; copy only generated material bindings and appended physical props.
"""
from pathlib import Path
import re
import SchoolIAuthor as a
from SchoolIMeshIndex import decode_native_mesh
DOC=re.compile(r'(?m)^--- !u!\d+ &(\d+)(?: stripped)?\n')
def docs(s):
    m=list(DOC.finditer(s));return {int(x[1]):s[x.start():m[i+1].start() if i+1<len(m) else len(s)] for i,x in enumerate(m)}
def materials(s):
    return re.search(r'(?<=  m_Materials:\n)(?:  - \{[^\n]+\}\n)+',s)[0]
def children(s):
    return re.search(r'(?<=  m_Children:\n)(?:  - \{fileID: \d+\}\n)+',s)[0]
changed=[]
def write(path,data,kind,file_id=None):
    if not path.startswith(('Art/','Rooms/')):return
    target=a.ROOT/path
    old=target.read_text();data='\n'.join(line.rstrip() for line in data.splitlines())+'\n'
    if path.startswith('Art/'):
        m=decode_native_mesh(data)
        assert len(m.indices)//3<=45000 and len(m.submeshes)<=36,path
    else:
        before,after=docs(old),docs(data)
        # Append new box collider GameObject/Transform/BoxCollider documents;
        # all previous references, light settings, and boss/interaction anchors
        # remain as in the actual published prefab (not regenerated).
        new=set(after)-set(before)
        assert all(20000<=k<30000 for k in new),path
        assert all(k in after for k in before if 20000<=k<30000),path
        for k in before.keys() & after.keys():
            if 20000<=k<30000:assert before[k]==after[k],(path,k)
        new_roots=[k for k in new if (k-20001)%3==0]
        ch=children(before[10002]); updated=ch+''.join(f'  - {{fileID: {k}}}\n' for k in sorted(new_roots))
        data=old.replace(before[10002],before[10002].replace(ch,updated))
        data=data.replace(before[10006],before[10006].replace(materials(before[10006]),materials(after[10006])))
        data+=''.join(after[k] for k in sorted(new))
        output=docs(data)
        assert set(output)==set(before)|new,path
        assert all(output[k]==before[k] for k in before if k not in (10002,10006)),path
        mesh=decode_native_mesh((a.ROOT/'Art'/f'{target.stem}.asset').read_text())
        assert len(mesh.submeshes)==len(re.findall(r'fileID: 2100000, guid: (\w+)',materials(output[10006]))),path
    if old!=data:
        target.write_text(data);changed.append(path)
def run():
    a.write=write;a.extraction=lambda *args: ''
    for i,(name,_,kind,*_) in enumerate(a.ROOMS):a.art(name,i,kind)
    print('Modified',len(changed),'room Art/Prefab files')
if __name__=='__main__':run()
