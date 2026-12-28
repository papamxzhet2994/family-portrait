"""Deterministically update only the School visual wall and furniture mesh.
No collateral prefab changes: preserve doors, lights, all colliders, interaction
anchors, contact-ground meshes, render settings, GUIDs and layout. If a changed
material sequence is needed, update just the single baked renderer's slot list.
"""
import re
import SchoolIAuthor as a
import SchoolIRoomFormats as formats
import SchoolIRoomShapes as shapes
from SchoolIMeshIndex import decode_native_mesh
from RebakeSchoolIComposition import docs, materials


def run():
    changed=[]
    counts=[]
    def write(path,data,kind,file_id=None):
        if not path.startswith(('Art/','Rooms/')):return
        target=a.ROOT/path
        old=target.read_text();data='\n'.join(line.rstrip() for line in data.splitlines())+'\n'
        if path.startswith('Art/'):
            mesh=decode_native_mesh(data)
            assert mesh.vertex_count<65536 and len(mesh.indices)//3<=45000 and len(mesh.submeshes)<=36,path
            counts.append((path,mesh.vertex_count,len(mesh.indices)//3))
        else:
            before,after=docs(old),docs(data)
            # Historical collider data is the immutable gameplay contract.
            physical=lambda d:{k:s for k,s in d.items() if 20000<=k<30000}
            assert physical(before)==physical(after),('colliders changed',path)
            # Existing prefab references/objects/lighting/contact geometry unchanged.
            data=old.replace(before[10006],before[10006].replace(materials(before[10006]),materials(after[10006])))
            output=docs(data)
            assert set(before)==set(output) and all(before[k]==output[k] for k in before if k!=10006),path
            mesh=decode_native_mesh((a.ROOT/'Art'/f'{target.stem}.asset').read_text())
            assert len(mesh.submeshes)==len(re.findall(r'fileID: 2100000, guid: (\w+)',materials(output[10006]))),path
        if old!=data:
            target.write_text(data);changed.append(path)
    a.write=write;a.extraction=lambda *args: ''
    for i,(name,_,kind,*_) in enumerate(a.ROOMS):a.art(name,i,kind)
    for name in formats.FORMATS:formats.export(name)
    for name in shapes.CUTOUTS:shapes.export(name)
    print('Room meshes checked',len(counts),'max vertices/triangles',max(c[1] for c in counts),max(c[2] for c in counts))
    print('Changed',len(changed),'files',changed)
if __name__=='__main__':run()
