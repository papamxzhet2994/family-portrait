"""Generate stable Unity metadata for two separate mesh renderers and URP materials."""
from pathlib import Path
import uuid,re,sys
root=Path(sys.argv[1]);out=root/'Assets/_Game/Resources/ChildhoodIFurniture/CornerDisplayCabinet';old=out.parent/'KitchenRoundTable'
def id(n):return uuid.uuid5(uuid.NAMESPACE_URL,'FAMILY PORTRAIT:ChildhoodIFurniture/CornerDisplayCabinet/'+n).hex
def remeta(text,name):return re.sub(r'^guid: [0-9a-f]{32}$','guid: '+id(name),text,count=1,flags=re.M)
def flag(s,key,v):return re.sub(r'(?m)(^    - '+re.escape(key)+r': ).*$',lambda m:m[1]+str(v),s)
def name(s,n):return re.sub(r'(?m)^  m_Name: FPR_KitchenRoundTable$',f'  m_Name: {n}',s)
(out.parent/'CornerDisplayCabinet.meta').write_text(remeta((out.parent/'KitchenRoundTable.meta').read_text(),'folder'))
for src,dst in [('TableVeneer.png.meta','WalnutAlbedo.png.meta'),('TableSurface.png.meta','WalnutSurface.png.meta')]:
 (out/dst).write_text(remeta((old/src).read_text(),dst))
base=(old/'FPR_KitchenRoundTable.mat').read_text()
w='FPR_CornerDisplayCabinet_Wood';g='FPR_CornerDisplayCabinet_Glass'
a=name(base,w)
for src,dst in [('TableVeneer.png.meta','WalnutAlbedo.png.meta'),('TableSurface.png.meta','WalnutSurface.png.meta')]:
 gu=re.search(r'^guid: (\w+)$',(old/src).read_text(),re.M)[1];a=a.replace(gu,id(dst))
(out/(w+'.mat')).write_text(a)
# Explicit URP premultiplied-alpha blend, no depth writes/shadow caster, single-sided
# face culling to prevent a doubled top-and-bottom opacity on thick closed glass.
a=name(base,g);a=re.sub(r'  m_ValidKeywords:\n  - _METALLICSPECGLOSSMAP','  m_ValidKeywords:\n  - _ALPHAPREMULTIPLY_ON\n  - _SURFACE_TYPE_TRANSPARENT',a)
a=a.replace('m_CustomRenderQueue: -1','m_CustomRenderQueue: 3000').replace('RenderType: Opaque','RenderType: Transparent').replace('  - MOTIONVECTORS\n','  - MOTIONVECTORS\n  - SHADOWCASTER\n  - DepthOnly\n')
a=re.sub(r'm_Texture: \{fileID: 2800000, guid: [0-9a-f]{32}, type: 3\}','m_Texture: {fileID: 0}',a)
for k,v in [('_Surface',1),('_Blend',0),('_ZWrite',0),('_SrcBlend',1),('_DstBlend',10),('_SrcBlendAlpha',1),('_DstBlendAlpha',10),('_Cull',2),('_Metallic',0),('_Smoothness',.69),('_BlendModePreserveSpecular',1),('_ReceiveShadows',0)]:a=flag(a,k,v)
a=a.replace('- _BaseColor: {r: 1, g: 1, b: 1, a: 1}','- _BaseColor: {r: 0.24, g: 0.39, b: 0.33, a: 0.10}').replace('- _Color: {r: 1, g: 1, b: 1, a: 1}','- _Color: {r: 0.24, g: 0.39, b: 0.33, a: 0.10}')
(out/(g+'.mat')).write_text(a)
for n in (w,g):
 (out/(n+'.mat.meta')).write_text(remeta((old/'FPR_KitchenRoundTable.mat.meta').read_text(),n+'.mat.meta'))
m=remeta((old/'Model.fbx.meta').read_text(),'Model.fbx.meta')
remaps=''.join('  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: '+n+'\n    second: {fileID: 2100000, guid: '+id(n+'.mat.meta')+', type: 2}\n' for n in (w,g))
m=re.sub(r'(?s)  externalObjects:\n.*?  materials:',lambda _: '  externalObjects:\n'+remaps+'  materials:',m);(out/'Model.fbx.meta').write_text(m)
