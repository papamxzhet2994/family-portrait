"""Generate stable URP material/texture/importer metadata from existing furniture convention."""
from pathlib import Path
import re,sys,uuid
root=Path(sys.argv[1])/'Assets/_Game/Resources/ChildhoodIFurniture';src=root/'DrawerChest';dst=root/'BraidedRoundMat'
dst.mkdir(parents=True,exist_ok=True)
g={}
for p in [root/'DrawerChest.meta',*src.glob('*.meta')]:
    a=re.search(r'^guid: (\w+)',p.read_text(),re.M).group(1)
    g[a]=uuid.uuid5(uuid.NAMESPACE_URL,'FAMILY PORTRAIT:ChildhoodIFurniture/BraidedRoundMat/'+p.name).hex
for p in [root/'DrawerChest.meta',*src.glob('*.meta'),src/'FPR_DrawerChest.mat']:
    s=p.read_text()
    for a,b in g.items():s=s.replace(a,b)
    s=s.replace('DrawerChest','BraidedRoundMat').replace('WalnutAlbedo','MatAlbedo').replace('WalnutSurface','MatSurface')
    q=root/'BraidedRoundMat.meta' if p.parent==root else dst/p.name.replace('DrawerChest','BraidedRoundMat').replace('WalnutAlbedo','MatAlbedo').replace('WalnutSurface','MatSurface')
    if 'Surface.png.meta' in q.name:s=s.replace('maxTextureSize: 1024','maxTextureSize: 512')
    q.write_text(s)

# Real tangent-space normal map (no height-to-normal import conversion).
normalGuid=uuid.uuid5(uuid.NAMESPACE_URL,'FAMILY PORTRAIT:ChildhoodIFurniture/BraidedRoundMat/MatNormal.png.meta').hex
normalMeta=(dst/'MatSurface.png.meta').read_text()
normalMeta=re.sub(r'^guid: [0-9a-f]+','guid: '+normalGuid,normalMeta,flags=re.M).replace('textureType: 0','textureType: 1').replace('alphaUsage: 1','alphaUsage: 0').replace('maxTextureSize: 512','maxTextureSize: 1024')
(dst/'MatNormal.png.meta').write_text(normalMeta)
mat=dst/'FPR_BraidedRoundMat.mat'
s=mat.read_text().replace('  - _METALLICSPECGLOSSMAP','  - _METALLICSPECGLOSSMAP\n  - _NORMALMAP')
s=s.replace('    - _BumpMap:\n        m_Texture: {fileID: 0}','    - _BumpMap:\n        m_Texture: {fileID: 2800000, guid: '+normalGuid+', type: 3}')
mat.write_text(s)
