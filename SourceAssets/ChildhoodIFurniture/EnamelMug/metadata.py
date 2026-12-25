from pathlib import Path
import re,sys,uuid
name="EnamelMug"
root=Path('Assets/_Game/Resources/ChildhoodIFurniture');s=root/'KitchenRoundTable';o=root/name
def id(n):return uuid.uuid5(uuid.NAMESPACE_URL,'FAMILY PORTRAIT:ChildhoodIFurniture/'+name+'/'+n).hex
def meta(t,n):return re.sub(r'^guid: [0-9a-f]{32}$','guid: '+id(n),t,count=1,flags=re.M)
def orig(f):return re.search(r'^guid: (\w+)$',(s/f).read_text(),re.M)[1]
(root/(name+'.meta')).write_text(meta((root/'KitchenRoundTable.meta').read_text(),'folder'))
for a,b in [('TableVeneer.png.meta','EnamelColor.png.meta'),('TableSurface.png.meta','EnamelSurface.png.meta')]:
 (o/b).write_text(meta((s/a).read_text(),b))
m='FPR_'+name
a=(s/'FPR_KitchenRoundTable.mat').read_text().replace('FPR_KitchenRoundTable',m)
for a0,b in [('TableVeneer.png.meta','EnamelColor.png.meta'),('TableSurface.png.meta','EnamelSurface.png.meta')]:a=a.replace(orig(a0),id(b))
(o/(m+'.mat')).write_text(a)
(o/(m+'.mat.meta')).write_text(meta((s/'FPR_KitchenRoundTable.mat.meta').read_text(),m+'.mat'))
a=meta((s/'Model.fbx.meta').read_text(),'Model.fbx').replace('FPR_KitchenRoundTable',m).replace(orig('FPR_KitchenRoundTable.mat.meta'),id(m+'.mat'))
(o/'Model.fbx.meta').write_text(a)
