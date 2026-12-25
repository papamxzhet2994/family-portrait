"""Generate Unity metadata deterministically from the game's already imported URP examples.
Run from repository root after paint.py and build.py.
"""
from pathlib import Path
import subprocess,re,uuid
d=Path('Assets/_Game/Resources/ChildhoodIFurniture/IronChildBed')
def guid(path):return uuid.uuid5(uuid.NAMESPACE_URL,'FAMILY-PORTRAIT/ChildhoodIFurniture/IronChildBed/'+path).hex
def source(p):return subprocess.check_output(['git','show','61a48e2:'+p],text=True)
def withguid(txt,new):return re.sub(r'^guid: [0-9a-f]{32}$','guid: '+new,txt,count=1,flags=re.M)
sweater='Assets/_Game/Resources/RewardModels/mothers_sweater/'
satchel='Assets/_Game/Resources/RewardModels/old_backpack/'
# root shared folder metadata supplied by integration.
(d.parent/'IronChildBed.meta').write_text('fileFormatVersion: 2\nguid: '+guid('folder')+'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
ma=source(sweater+'FP_Sweater_Wool.mat').replace('FP_Sweater_Wool','FP_IronChildBed').replace('e4d224a45cd951009b1739aa6f054c20',guid('BedAlbedo.png')).replace('e7f723b74e415127b1c2b857d1a0429b',guid('BedNormal.png')).replace('m_EnableInstancingVariants: 0','m_EnableInstancingVariants: 1').replace('- _BumpScale: 1','- _BumpScale: 0.65').replace('- _Smoothness: 0.08','- _Smoothness: 0.22')
ma=ma.replace('  - _NORMALMAP','  - _METALLICSPECGLOSSMAP\n  - _NORMALMAP').replace('    - _MetallicGlossMap:\n        m_Texture: {fileID: 0}','    - _MetallicGlossMap:\n        m_Texture: {fileID: 2800000, guid: '+guid('BedMetallic.png')+', type: 3}').replace('_Smoothness: 0.22','_Smoothness: 1')
(d/'FP_IronChildBed.mat').write_text(ma)
(d/'FP_IronChildBed.mat.meta').write_text(withguid(source(sweater+'FP_Sweater_Wool.mat.meta'),guid('FP_IronChildBed.mat')))
for file,orig in [('BedAlbedo.png','Wool.png'),('BedNormal.png','Yarn_Normal.png')]:
    meta=withguid(source(sweater+orig+'.meta'),guid(file)).replace('maxTextureSize: 512','maxTextureSize: 1024')
    (d/(file+'.meta')).write_text(meta)
metal=withguid(source(sweater+'Wool.png.meta'),guid('BedMetallic.png')).replace('sRGBTexture: 1','sRGBTexture: 0').replace('alphaUsage: 0','alphaUsage: 1')
(d/'BedMetallic.png.meta').write_text(metal)
meta=withguid(source(satchel+'Model.fbx.meta'),guid('Model.fbx')).replace('name: FPR_Satchel','name: FP_IronChildBed').replace('79b668d0dc6c59e89cec9e51b948176b',guid('FP_IronChildBed.mat'))
(d/'Model.fbx.meta').write_text(meta)
