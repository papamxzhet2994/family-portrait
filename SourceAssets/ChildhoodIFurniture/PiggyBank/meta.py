from pathlib import Path
import uuid,re,sys
source=Path(sys.argv[1]);out=Path(sys.argv[2])
def guid(name):return uuid.uuid5(uuid.NAMESPACE_URL,'FAMILY-PORTRAIT/ChildhoodPiggyBankArt/'+name).hex
mapping={}
for f in source.glob('*.meta'):
    if f.name=='Model.fbx.meta':continue
    old=re.search(r'^guid: ([0-9a-f]{32})$',f.read_text(),re.M)[1]
    name=f.name[:-5].replace('IronChildBed','PiggyCeramicAtlas').replace('BedAlbedo','PiggyAlbedo').replace('BedNormal','PiggyNormal').replace('BedMetallic','PiggyMetallic')
    mapping[old]=guid(name)
for f in list(source.glob('*.meta'))+[source/'FP_IronChildBed.mat']:
    if f.name=='Model.fbx.meta':continue
    data=f.read_text()
    for before,after in mapping.items():data=data.replace(before,after)
    data=data.replace('IronChildBed','PiggyCeramicAtlas').replace('BedAlbedo','PiggyAlbedo').replace('BedNormal','PiggyNormal').replace('BedMetallic','PiggyMetallic')
    filename=f.name.replace('IronChildBed','PiggyCeramicAtlas').replace('BedAlbedo','PiggyAlbedo').replace('BedNormal','PiggyNormal').replace('BedMetallic','PiggyMetallic')
    if filename in ('PiggyAlbedo.png.meta','PiggyNormal.png.meta'):data=data.replace("maxTextureSize: 1024","maxTextureSize: 2048")
    (out/filename).write_bytes(data.encode('utf8'))
for name in ['Intact','Broken','Fracture']:
    data=(source/'Model.fbx.meta').read_text()
    data=re.sub(r'^guid: [0-9a-f]{32}$','guid: '+guid(name+'.fbx'),data,count=1,flags=re.M)
    data=data.replace('FP_IronChildBed','FP_PiggyCeramicAtlas').replace('cd0f9446ada45aca9c2b188b206b57c8',guid('FP_PiggyCeramicAtlas.mat'))
    if name=='Fracture':data=data.replace('isReadable: 0','isReadable: 1')
    (out/(name+'.fbx.meta')).write_bytes(data.encode())
(out.parent/'ChildhoodPiggyBankArt.meta').write_bytes(('fileFormatVersion: 2\nguid: '+guid('folder')+'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n').encode())
