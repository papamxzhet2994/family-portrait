"""Generate Unity metadata deterministically from the game's already imported URP examples.
Run from repository root after paint.py and build.py.
"""
from pathlib import Path
import subprocess,re,uuid
d=Path('Assets/_Game/Resources/ChildhoodIFurniture/LowDivan')
def guid(path):return uuid.uuid5(uuid.NAMESPACE_URL,'FAMILY-PORTRAIT/ChildhoodIFurniture/LowDivan/'+path).hex
def source(p):return subprocess.check_output(['git','show','61a48e2:'+p],text=True)
def withguid(txt,new):return re.sub(r'^guid: [0-9a-f]{32}$','guid: '+new,txt,count=1,flags=re.M)
sweater='Assets/_Game/Resources/RewardModels/mothers_sweater/'
satchel='Assets/_Game/Resources/RewardModels/old_backpack/'
# root shared folder metadata supplied by integration.
(d.parent/'LowDivan.meta').write_text('fileFormatVersion: 2\nguid: '+guid('folder')+'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
ma=source(sweater+'FP_Sweater_Wool.mat').replace('FP_Sweater_Wool','FP_LowDivan').replace('e4d224a45cd951009b1739aa6f054c20',guid('DivanAlbedo.png')).replace('e7f723b74e415127b1c2b857d1a0429b',guid('DivanNormal.png')).replace('m_EnableInstancingVariants: 0','m_EnableInstancingVariants: 1').replace('- _BumpScale: 1','- _BumpScale: 0.65').replace('- _Smoothness: 0.08','- _Smoothness: 0.18')
(d/'FP_LowDivan.mat').write_text(ma)
(d/'FP_LowDivan.mat.meta').write_text(withguid(source(sweater+'FP_Sweater_Wool.mat.meta'),guid('FP_LowDivan.mat')))
for file,orig in [('DivanAlbedo.png','Wool.png'),('DivanNormal.png','Yarn_Normal.png')]:
    meta=withguid(source(sweater+orig+'.meta'),guid(file)).replace('maxTextureSize: 512','maxTextureSize: 1024')
    (d/(file+'.meta')).write_text(meta)
meta=withguid(source(satchel+'Model.fbx.meta'),guid('Model.fbx')).replace('name: FPR_Satchel','name: FP_LowDivan').replace('79b668d0dc6c59e89cec9e51b948176b',guid('FP_LowDivan.mat'))
(d/'Model.fbx.meta').write_text(meta)
