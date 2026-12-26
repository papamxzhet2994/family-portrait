from pathlib import Path
import re,uuid
root=Path.cwd()/'Assets/_Game/Resources/ChildhoodIFurniture'
source='DeskSwivelChair';target='FamilyAlbum'
src=root/source;dst=root/target
pairs={'Model.fbx.meta':'Model.fbx.meta', 'SwivelChairCloth.png.meta':'AlbumShell.png.meta','SwivelChairNormal.png.meta':'AlbumNormal.png.meta',f'FP_{source}_Cloth.mat':f'FP_{target}_Cloth.mat',f'FP_{source}_Cloth.mat.meta':f'FP_{target}_Cloth.mat.meta'}
mapping={}
for a,b in pairs.items():
 if a.endswith('.meta'):
  g=re.search(r'^guid: (\w+)',(src/a).read_text(),re.M).group(1)
  mapping[g]=uuid.uuid5(uuid.NAMESPACE_URL,'family-portrait/ChildhoodIFurniture/FamilyAlbum/'+b[:-5]).hex
for a,b in pairs.items():
 s=(src/a).read_text().replace(source,target)
 if a=='Model.fbx.meta':s=re.sub(r'  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: FP_FamilyAlbum_Hardware\n    second: \{[^}]+\}\n','',s)
 for old,new in mapping.items():s=s.replace(old,new)
 (dst/b).write_text(s)
s=(root/(source+'.meta')).read_text();s=re.sub(r'^guid: \w+', 'guid: '+uuid.uuid5(uuid.NAMESPACE_URL,'family-portrait/ChildhoodIFurniture/FamilyAlbum').hex,s,flags=re.M)
(root/(target+'.meta')).write_text(s)
# Open alternate uses the same material remaps, unique importer GUID.
s=(dst/'Model.fbx.meta').read_text()
s=re.sub(r'^guid: \w+', 'guid: '+uuid.uuid5(uuid.NAMESPACE_URL,'family-portrait/ChildhoodIFurniture/FamilyAlbum/Open.fbx').hex,s,flags=re.M)
(dst/'Open.fbx.meta').write_text(s)
