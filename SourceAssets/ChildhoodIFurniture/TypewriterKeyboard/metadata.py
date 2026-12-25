from pathlib import Path
import re,sys,uuid
name=sys.argv[1]
root=Path('Assets/_Game/Resources/ChildhoodIFurniture')
s=root/'KitchenRoundTable';o=root/name
def id(n):return uuid.uuid5(uuid.NAMESPACE_URL,'FAMILY PORTRAIT:ChildhoodIFurniture/'+name+'/'+n).hex
def meta(t,n):return re.sub(r'^guid: [0-9a-f]{32}$','guid: '+id(n),t,count=1,flags=re.M)
def orig(f):return re.search(r'^guid: (\w+)$',(s/f).read_text(),re.M)[1]
(root/(name+'.meta')).write_text(meta((root/'KitchenRoundTable.meta').read_text(),'folder'))
(o/'ABSAtlas.png.meta').write_text(meta((s/'TableVeneer.png.meta').read_text(),'ABSAtlas.png'))
m='FPR_'+name
a=(s/'FPR_KitchenRoundTable.mat').read_text().replace('FPR_KitchenRoundTable',m).replace(orig('TableVeneer.png.meta'),id('ABSAtlas.png')).replace('{fileID: 2800000, guid: '+orig('TableSurface.png.meta')+', type: 3}','{fileID: 0}').replace('  - _METALLICSPECGLOSSMAP\n','').replace('m_ValidKeywords:\n  m_InvalidKeywords:', 'm_ValidKeywords: []\n  m_InvalidKeywords:')
a=re.sub(r'(?m)^    - _Smoothness: .*$', '    - _Smoothness: 0.35',a)
(o/(m+'.mat')).write_text(a)
(o/(m+'.mat.meta')).write_text(meta((s/'FPR_KitchenRoundTable.mat.meta').read_text(),m+'.mat'))
a=meta((s/'Model.fbx.meta').read_text(),'Model.fbx').replace('FPR_KitchenRoundTable',m).replace(orig('FPR_KitchenRoundTable.mat.meta'),id(m+'.mat'))
(o/'Model.fbx.meta').write_text(a)
