from pathlib import Path
import re,sys,uuid,subprocess
name='MountedFamilyPhoto';root=Path('Assets/_Game/Resources/ChildhoodIFurniture');s=root/'KitchenRoundTable';o=root/name
def id(n):return uuid.uuid5(uuid.NAMESPACE_URL,'FAMILY PORTRAIT:ChildhoodIFurniture/'+name+'/'+n).hex
def meta(t,n):return re.sub(r'^guid: [0-9a-f]{32}$','guid: '+id(n),t,count=1,flags=re.M)
def orig(f):return re.search(r'^guid: (\w+)$',(s/f).read_text(),re.M)[1]
(root/(name+'.meta')).write_text(meta((root/'KitchenRoundTable.meta').read_text(),'folder'))
for a,b in [('TableVeneer.png.meta','FrameWalnut.png.meta'),('TableSurface.png.meta','FrameSurface.png.meta')]:
 (o/b).write_text(meta((s/a).read_text(),b))
wood='FPR_MountedFamilyPhoto_Wood';pr='FPR_MountedFamilyPhoto_Print'
a=(s/'FPR_KitchenRoundTable.mat').read_text().replace('FPR_KitchenRoundTable',wood)
for a0,b in [('TableVeneer.png.meta','FrameWalnut.png.meta'),('TableSurface.png.meta','FrameSurface.png.meta')]:a=a.replace(orig(a0),id(b))
(o/(wood+'.mat')).write_text(a)
path=Path('Assets/_Game/Art/Environment/Stage04/Stage04 Family Print.mat')
a=path.read_text() if path.exists() else subprocess.check_output(['git','show','HEAD:'+str(path)],text=True)
a=a.replace('m_Name: Stage04 Family Print','m_Name: '+pr).replace('m_ValidKeywords: []','m_ValidKeywords:\n  - _ENVIRONMENTREFLECTIONS_OFF\n  - _SPECULARHIGHLIGHTS_OFF').replace('_EnvironmentReflections: 1','_EnvironmentReflections: 0').replace('_SpecularHighlights: 1','_SpecularHighlights: 0').replace('{r: 0.8784314, g: 0.76862746, b: 0.6, a: 1}','{r: 0.96, g: 0.92, b: 0.84, a: 1}')
(o/(pr+'.mat')).write_text(chr(10).join(line.rstrip() for line in a.splitlines())+chr(10))
for m in (wood,pr):(o/(m+'.mat.meta')).write_text(meta((s/'FPR_KitchenRoundTable.mat.meta').read_text(),m+'.mat'))
a=meta((s/'Model.fbx.meta').read_text(),'Model.fbx')
remaps=''.join('  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: '+n+'\n    second: {fileID: 2100000, guid: '+id(n+'.mat')+', type: 2}\n'for n in (wood,pr))
a=re.sub(r'(?s)  externalObjects:\n.*?  materials:',lambda _:'  externalObjects:\n'+remaps+'  materials:',a)
(o/'Model.fbx.meta').write_text(a)
