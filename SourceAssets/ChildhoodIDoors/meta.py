from pathlib import Path
import uuid,re,sys
source=Path(sys.argv[1]);legacy=Path(sys.argv[2]);out=Path(sys.argv[3])
def guid(name):return uuid.uuid5(uuid.NAMESPACE_URL,'FAMILY-PORTRAIT/ChildhoodIDoors/'+name).hex
def replace_file(f,filename):
    data=f.read_text()
    for before,after in mapping.items():data=data.replace(before,after)
    data=data.replace('IronChildBed','ChildhoodDoorAtlas').replace('BedAlbedo','DoorAlbedo').replace('BedNormal','DoorNormal').replace('BedMetallic','DoorMetallic')
    if filename in ('DoorAlbedo.png.meta','DoorNormal.png.meta'):data=data.replace("maxTextureSize: 1024","maxTextureSize: 2048")
    (out/filename).write_bytes(data.encode('utf8'))
mapping={}
for f in source.glob('*.meta'):
    if f.name=='Model.fbx.meta':continue
    old=re.search(r'^guid: ([0-9a-f]{32})$',f.read_text(),re.M)[1]
    target=f.name[:-5].replace('IronChildBed','ChildhoodDoorAtlas').replace('BedAlbedo','DoorAlbedo').replace('BedNormal','DoorNormal').replace('BedMetallic','DoorMetallic')
    mapping[old]=guid(target)
for f in list(source.glob('*.meta'))+[source/'FP_IronChildBed.mat']:
    if f.name=='Model.fbx.meta':continue
    name=f.name.replace('IronChildBed','ChildhoodDoorAtlas').replace('BedAlbedo','DoorAlbedo').replace('BedNormal','DoorNormal').replace('BedMetallic','DoorMetallic')
    replace_file(f,name)
def folder(f,name):
    f.write_bytes(('fileFormatVersion: 2\nguid: '+guid(name)+'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n').encode())
folder(out.parent/'ChildhoodIDoors.meta','folder')
for kind in ['Ordinary','Boss','Shop','Treasure']:
    folder(out/(kind+'.meta'),kind+'/folder')
    for name in ['Leaf','LeafCut','Frame','FrameCut']:
        oldname={'Leaf':'Door','LeafCut':'DoorCut','Frame':'DoorFrame','FrameCut':'DoorFrameCut'}[name]
        data=(legacy/(oldname+'.fbx.meta')).read_text()
        data=re.sub(r'^guid: [0-9a-f]{32}$','guid: '+guid(kind+'/'+name),data,count=1,flags=re.M)
        data=data.replace('Childhood Household','FP_ChildhoodDoorAtlas').replace('2ec5ee0e74a03c944aca1b56c28e3655',guid('FP_ChildhoodDoorAtlas.mat'))
        (out/kind/(name+'.fbx.meta')).write_bytes(data.encode())
