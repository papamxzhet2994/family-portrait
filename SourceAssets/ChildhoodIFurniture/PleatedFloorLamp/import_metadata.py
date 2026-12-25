"""Generate stable URP material/texture/importer metadata from existing furniture convention."""
from pathlib import Path
import re,sys,uuid
root=Path(sys.argv[1])/'Assets/_Game/Resources/ChildhoodIFurniture';src=root/'DrawerChest';dst=root/'PleatedFloorLamp'
dst.mkdir(parents=True,exist_ok=True)
g={}
for p in [root/'DrawerChest.meta',*src.glob('*.meta')]:
    a=re.search(r'^guid: (\w+)',p.read_text(),re.M).group(1)
    g[a]=uuid.uuid5(uuid.NAMESPACE_URL,'FAMILY PORTRAIT:ChildhoodIFurniture/PleatedFloorLamp/'+p.name).hex
for p in [root/'DrawerChest.meta',*src.glob('*.meta'),src/'FPR_DrawerChest.mat']:
    s=p.read_text()
    for a,b in g.items():s=s.replace(a,b)
    s=s.replace('DrawerChest','PleatedFloorLamp').replace('WalnutAlbedo','LampAlbedo').replace('WalnutSurface','LampSurface')
    q=root/'PleatedFloorLamp.meta' if p.parent==root else dst/p.name.replace('DrawerChest','PleatedFloorLamp').replace('WalnutAlbedo','LampAlbedo').replace('WalnutSurface','LampSurface')
    if 'png.meta' in q.name:s=s.replace('maxTextureSize: 1024','maxTextureSize: 2048')
    q.write_text(s)
