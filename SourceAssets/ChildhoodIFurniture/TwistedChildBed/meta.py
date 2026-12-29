from pathlib import Path
import uuid,re,sys
source=Path(sys.argv[1]);out=Path(sys.argv[2])
def guid(name):return uuid.uuid5(uuid.NAMESPACE_URL,'FAMILY-PORTRAIT/ChildhoodIFurniture/TwistedChildBed/'+name).hex
files=list(source.glob('*.meta'));mapping={}
for f in files:
    old=re.search(r'^guid: ([0-9a-f]{32})$',f.read_text(),re.M)[1]
    mapping[old]=guid(f.name[:-5].replace('IronChildBed','TwistedChildBed').replace('BedAlbedo','TwistedBedAlbedo').replace('BedNormal','TwistedBedNormal').replace('BedMetallic','TwistedBedMetallic'))
for f in files+[source/'FP_IronChildBed.mat']:
    data=f.read_text().replace('IronChildBed','TwistedChildBed').replace('BedAlbedo','TwistedBedAlbedo').replace('BedNormal','TwistedBedNormal').replace('BedMetallic','TwistedBedMetallic')
    for old,new in mapping.items():data=data.replace(old,new)
    (out/f.name.replace('IronChildBed','TwistedChildBed').replace('BedAlbedo','TwistedBedAlbedo').replace('BedNormal','TwistedBedNormal').replace('BedMetallic','TwistedBedMetallic')).write_text(data)
(out.parent/'TwistedChildBed.meta').write_text('fileFormatVersion: 2\nguid: '+guid('folder')+'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
