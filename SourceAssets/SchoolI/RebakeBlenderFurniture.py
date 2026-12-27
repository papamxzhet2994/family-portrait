"""Non-destructive mesh-only export of refined Blender furniture and baked room art.

No prefab, material, light, collider, layout, encounter, script or GUID changes.
Uses the existing SchoolIAuthor stage recipes; suppresses unrelated full-scene export.
"""
from pathlib import Path
import re
import SchoolIAuthor as a
from SchoolILibrary import make_prop, _blender_furniture
from SchoolIValidate import stats

changed=[]

def write(path,data,kind,file_id=None):
    if not path.endswith('.asset') or not path.startswith(('Art/','Library/Meshes/')):
        return
    target=a.ROOT/path
    assert target.is_file() and target.with_suffix('.asset.meta').is_file(),path
    old=target.read_text()
    normalized='\n'.join(line.rstrip() for line in data.splitlines())+'\n'
    if old==normalized:return
    def slots(s):return re.findall(r"^    indexCount: (\d+)$",s,re.M)
    assert len(slots(old))==len(slots(data)),path
    if path.startswith('Art/'):
        prefab=a.ROOT/'Rooms'/(target.stem+'.prefab')
        s=prefab.read_text()
        # The authored architecture renderer is component 10006.
        b=re.search(r"--- !u!23 &10006\n(.*?)(?=\n--- !u!|\Z)",s,re.S)[1]
    else:
        prefab=a.ROOT/'Library/Prefabs'/(target.stem+'.prefab')
        b=prefab.read_text()
    assert len(re.findall(r"fileID: 2100000, guid: (\w+)",b))==len(slots(data)),path
    target.write_text(normalized)
    changed.append(path)

def run():
    # The generated room prefab already has its own current physics and boss references;
    # only the StageMesh.save() output should cross into the working tree.
    a.write=write
    a.extraction=lambda *args: ""
    for name in sorted(_blender_furniture()):
        m=make_prop(a.StageMesh,name);stats(m);m.save("Library/Meshes/"+name+".asset")
    for i,(name,_,kind,*_) in enumerate(a.ROOMS):
        a.art(name,i,kind)
    print("Modified",len(changed),"mesh assets only",changed)

if __name__=="__main__":run()
