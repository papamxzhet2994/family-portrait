from pathlib import Path
import uuid,re,sys
source=Path(sys.argv[1]);out=Path(sys.argv[2])
def guid(name):return uuid.uuid5(uuid.NAMESPACE_URL,'FAMILY-PORTRAIT/ChildhoodIFurniture/TapeEditingConsole/'+name).hex
files=list(source.glob('*.meta'));mapping={}
for f in files:
    old=re.search(r'^guid: ([0-9a-f]{32})$',f.read_text(),re.M)[1]
    mapping[old]=guid(f.name[:-5].replace('IronChildBed','TapeEditingConsole').replace('BedAlbedo','ConsoleAlbedo').replace('BedNormal','ConsoleNormal').replace('BedMetallic','ConsoleMetallic'))
for f in files+[source/'FP_IronChildBed.mat']:
    data=f.read_text().replace('IronChildBed','TapeEditingConsole').replace('BedAlbedo','ConsoleAlbedo').replace('BedNormal','ConsoleNormal').replace('BedMetallic','ConsoleMetallic')
    for old,new in mapping.items():data=data.replace(old,new)
    if f.name in ("BedAlbedo.png.meta","BedNormal.png.meta"):data=data.replace("maxTextureSize: 1024","maxTextureSize: 2048")
    (out/f.name.replace('IronChildBed','TapeEditingConsole').replace('BedAlbedo','ConsoleAlbedo').replace('BedNormal','ConsoleNormal').replace('BedMetallic','ConsoleMetallic')).write_text(data)
(out.parent/'TapeEditingConsole.meta').write_text('fileFormatVersion: 2\nguid: '+guid('folder')+'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
