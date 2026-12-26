from pathlib import Path
import re,uuid
root=Path.cwd()/'Assets/_Game/Resources/ChildhoodIFurniture'
source='DeskSwivelChair';target='EntryRunner'
src=root/source;dst=root/target
pairs={'Model.fbx.meta':'Model.fbx.meta', 'SwivelChairCloth.png.meta':'RunnerShell.png.meta','SwivelChairNormal.png.meta':'RunnerNormal.png.meta',f'FP_{source}_Cloth.mat':f'FP_{target}_Cloth.mat',f'FP_{source}_Cloth.mat.meta':f'FP_{target}_Cloth.mat.meta'}
mapping={}
for a,b in pairs.items():
 if a.endswith('.meta'):
  g=re.search(r'^guid: (\w+)',(src/a).read_text(),re.M).group(1)
  mapping[g]=uuid.uuid5(uuid.NAMESPACE_URL,'family-portrait/ChildhoodIFurniture/EntryRunner/'+b[:-5]).hex
for a,b in pairs.items():
 s=(src/a).read_text().replace(source,target)
 if a=='Model.fbx.meta':s=re.sub(r'  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: FP_EntryRunner_Hardware\n    second: \{[^}]+\}\n','',s)
 for old,new in mapping.items():s=s.replace(old,new)
 (dst/b).write_text(s)
s=(root/(source+'.meta')).read_text();s=re.sub(r'^guid: \w+', 'guid: '+uuid.uuid5(uuid.NAMESPACE_URL,'family-portrait/ChildhoodIFurniture/EntryRunner').hex,s,flags=re.M)
(root/(target+'.meta')).write_text(s)
for name in ['RunnerShell.png.meta','RunnerNormal.png.meta']:
 p=dst/name;p.write_text(p.read_text().replace('maxTextureSize: 1024','maxTextureSize: 2048'))
