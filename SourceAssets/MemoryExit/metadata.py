"""Generate stable Unity meta mappings and URP material assets from the existing project templates."""
from pathlib import Path
import re, uuid, subprocess, json
root=Path(__file__).resolve().parents[2]
p=root/'Assets/_Game/Resources/MemoryExit'
def guid(name): return uuid.uuid5(uuid.NAMESPACE_URL,'family-portrait/memory-exit/'+name).hex
def meta(path,contents):
 Path(str(path)+'.meta').write_text(contents,encoding='utf-8')
def repo(rel):
 path=root/rel
 if path.exists():return path.read_text(encoding='utf-8')
 return subprocess.check_output(['git','-C',str(root),'show','HEAD:'+rel],text=True)
base='Assets/_Game/Resources/ChildhoodIFurniture/WallCoatRack/'
for folder in [p,p/'Frames']:
 meta(folder,f'fileFormatVersion: 2\nguid: {guid(folder.name)}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
# Use the exact project texture importer for albedo and packed metallic/smoothness map.
for png in [p/'ProjectorAlbedo.png',p/'ProjectorSurface.png',*sorted((p/'Frames').glob('*.png'))]:
 template=repo(base+('RackSurface.png.meta' if png.name=='ProjectorSurface.png' else 'RackAlbedo.png.meta'))
 template=re.sub(r'^guid: [0-9a-f]{32}',f'guid: {guid(png.name)}',template,flags=re.M)
 if png.name in ('ProjectorAlbedo.png','ProjectorSurface.png'):
  template=template.replace('maxTextureSize: 1024','maxTextureSize: 2048')
 meta(png,template)
for name in ['ProjectorBeam.shader','ProjectorScreen.shader']:
 meta(p/name,f'fileFormatVersion: 2\nguid: {guid(name)}\nShaderImporter:\n  externalObjects: {{}}\n  defaultTextures: []\n  nonModifiableTextures: []\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
mat_template=repo(base+'FPR_WallCoatRack.mat')
mat_meta=repo(base+'FPR_WallCoatRack.mat.meta')
def mat_file(name,text):
 dest=p/(name+'.mat');dest.write_text(text,encoding='utf-8')
 meta(dest,re.sub(r'^guid: [0-9a-f]{32}',f'guid: {guid(dest.name)}',mat_meta,flags=re.M))
surface=mat_template.replace('FPR_WallCoatRack','MemoryExitSurface').replace('e5993b99ebfa55ecb50464a8dc996a78',guid('ProjectorAlbedo.png')).replace('537e31320ec75b388c04346cda9c7d4b',guid('ProjectorSurface.png'))
mat_file('MemoryExitSurface',surface)
lens=mat_template.replace('FPR_WallCoatRack','MemoryExitLens')
lens=re.sub(r'\{fileID: 2800000, guid: (e5993b99ebfa55ecb50464a8dc996a78|537e31320ec75b388c04346cda9c7d4b), type: 3\}','{fileID: 0}',lens)
lens=lens.replace('- _METALLICSPECGLOSSMAP','- _EMISSION').replace('- _Metallic: 1','- _Metallic: 0.3').replace('- _Smoothness: 1','- _Smoothness: 0.84')
lens=lens.replace('_BaseColor: {r: 1, g: 1, b: 1, a: 1}','_BaseColor: {r: 0.08, g: 0.13, b: 0.11, a: 1}').replace('_Color: {r: 1, g: 1, b: 1, a: 1}','_Color: {r: 0.08, g: 0.13, b: 0.11, a: 1}').replace('_EmissionColor: {r: 0, g: 0, b: 0, a: 1}','_EmissionColor: {r: 0.6, g: 0.32, b: 0.08, a: 1}')
mat_file('MemoryExitLens',lens)
def custom(name,shader,tex='',floats='',colors=''):
 data=f'''%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!21 &2100000
Material:
  serializedVersion: 8
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: {name}
  m_Shader: {{fileID: 4800000, guid: {guid(shader)}, type: 3}}
  m_Parent: {{fileID: 0}}
  m_ModifiedSerializedProperties: 0
  m_ValidKeywords: []
  m_InvalidKeywords: []
  m_LightmapFlags: 4
  m_EnableInstancingVariants: 0
  m_DoubleSidedGI: 0
  m_CustomRenderQueue: -1
  stringTagMap: {{}}
  disabledShaderPasses: []
  m_LockedProperties:
  m_SavedProperties:
    serializedVersion: 3
    m_TexEnvs:{tex or ' []'}
    m_Ints: []
    m_Floats:{floats or ' []'}
    m_Colors:{colors or ' []'}
  m_BuildTextureStacks: []
  m_AllowLocking: 1
'''
 mat_file(name,data)
custom('MemoryExitProjection','ProjectorScreen.shader',tex='''
    - _MainTex:
        m_Texture: {fileID: 2800000, guid: f1f25cb900385a66924399113054bb7e, type: 3}
        m_Scale: {x: 1, y: 1}
        m_Offset: {x: 0, y: 0}''',floats='''
    - _Glow: 1
    - _ImageAspect: 1.4545
    - _ScreenAspect: 1.4545''')
custom('MemoryExitBeam','ProjectorBeam.shader',floats='\n    - _Intensity: 0.09',colors='\n    - _Color: {r: 1, g: 0.73, b: 0.38, a: 1}')
# Importer template has no physics or animation. Replace one material mapping by four explicit slots.
fbx_meta=repo(base+'Model.fbx.meta')
fbx_meta=re.sub(r'^guid: [0-9a-f]{32}',f'guid: {guid("ProjectorAssembly.fbx")}',fbx_meta,flags=re.M)
mapping='  externalObjects:\n'
for name in ['MemoryExitSurface','MemoryExitProjection','MemoryExitLens','MemoryExitBeam']:
 mapping+=f'  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: {name}\n    second: {{fileID: 2100000, guid: {guid(name+".mat")}, type: 2}}\n'
fbx_meta=re.sub(r'  externalObjects:\n.*?(?=  materials:)',mapping,fbx_meta,flags=re.S)
meta(p/'ProjectorAssembly.fbx',fbx_meta)
