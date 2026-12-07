"""Reproduce the alternate Unity assets from the legacy arena shell and authored CRT exports."""
import hashlib
from pathlib import Path
import re
root=Path('Assets/_Game')
art=root/'Art/Boss/Resources/NoSignal'
audio=root/'Audio/Boss/NoSignal'
floor=root/'Floors/ChildhoodI'
scripts=root/'Scripts'
guid_prefix='b3354709e35f440bb6f56cde41000'
def g(i):return guid_prefix+f'{i:03x}'
def write_meta(path, guid, tail=''):
    assert len(guid)==32
    Path(str(path)+'.meta').write_text('fileFormatVersion: 2\nguid: '+guid+'\n'+tail)
def directory(path):
    guid=hashlib.md5(('NoSignal '+str(path)).encode()).hexdigest()
    write_meta(path,guid,'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n')
for path in [art.parent, art, audio, scripts/'Enemies/NoSignal']:directory(path)
for i,path in enumerate([
    scripts/'Childhood/BossEncounter.cs',scripts/'Childhood/NoSignalEncounter.cs',
    scripts/'Enemies/NoSignal/NoSignalBoss.cs',scripts/'Enemies/NoSignal/NoSignalCue.cs',
    scripts/'Enemies/NoSignal/NoSignalPattern.cs'],start=0x508):
    write_meta(path,g(i))
audio_template=(root/'Audio/Boss/BigMouthPhase.wav.meta').read_text().split('AudioImporter:',1)[1]
sounds=['ChannelTurn','StaticCharge','Broadcast','CableStrike','PowerDown']
for i,name in enumerate(sounds,start=0x520):
    write_meta(audio/(name+'.wav'),g(i),'AudioImporter:'+audio_template.replace('Temporary original Foley, SourceAssets/Boss','Original CRT Foley, SourceAssets/Boss/NoSignal'))
# Material remapping follows the imported FBX names; the shell has explicit standard URP materials.
colors=[
('Cabinet',(.18,.075,.035),0,.30),('Bakelite',(.041,.035,.030),0,.43),('Brass',(.28,.19,.085),.25,.52),
('Paper',(.47,.36,.25),0,.25),('Glass',(1.,1.,1.),0,.47),('Copper',(.36,.134,.067),.22,.36),
('Flesh',(.46,.17,.12),0,.28),('Veins',(.135,.070,.080),0,.23),('Bone',(.49,.38,.245),0,.34),
('Wire',(.033,.035,.032),0,.42)]
texture_guid=g(0x513);model_guid=g(0x505)
t=(root/'Art/Boss/BigMouth_Atlas.png.meta').read_text().split('TextureImporter:',1)[1]
write_meta(art/'NoSignal_Screen.png',texture_guid,'TextureImporter:'+t.replace('maxTextureSize: 256','maxTextureSize: 512'))
mat_base=(root/'Art/Boss/BigMouth_FadedSkin.mat').read_text()
maps=[]
for i,(label,rgb,metal,gloss) in enumerate(colors,start=0x540):
    p=art/('NOS_'+label+'.mat')
    tex='{fileID: 2800000, guid: '+texture_guid+', type: 3}' if label=='Glass' else '{fileID: 0}'
    src=mat_base.replace('BigMouth_FadedSkin','NOS_'+label)
    src=src.replace('{fileID: 2800000, guid: 08954503767621c67c0831d6a5dc72e7, type: 3}',tex)
    for k,color in [('_BaseColor',rgb),('_Color',rgb),('_EmissionColor',(.51,.68,.62) if label=='Glass' else (0.,0.,0.))]:
        src=re.sub(r'(- '+k+r': )\{[^}]+\}',lambda m:m.group(1)+f'{{r: {color[0]}, g: {color[1]}, b: {color[2]}, a: 1}}',src)
    src=re.sub(r'- _Smoothness: .*',f'- _Smoothness: {gloss}',src)
    src=re.sub(r'- _Metallic: .*',f'- _Metallic: {metal}',src)
    if label=='Glass':
        src=src.replace('  m_ValidKeywords: []','  m_ValidKeywords:\n  - _EMISSION')
        src=re.sub(r'(- _EmissionMap:\n        m_Texture: )\{fileID: 0\}',lambda m:m.group(1)+tex,src)
    p.write_text('\n'.join(line.rstrip() for line in src.splitlines())+'\n')
    write_meta(p,g(i),'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n')
    maps.append((p.stem,g(i)))
base=(root/'Art/Boss/BigMouth.fbx.meta').read_text().split('ModelImporter:',1)[1]
remap='\n'.join(f'''  - first:
      type: UnityEngine:Material
      assembly: UnityEngine.CoreModule
      name: {n}
    second: {{fileID: 2100000, guid: {u}, type: 2}}''' for n,u in maps)
base=re.sub(r'  externalObjects:\n.*?(?=  materials:)', '  externalObjects:\n'+remap+'\n',base,flags=re.S)
base=re.sub(r'    clipAnimations:\n.*?(?=  meshes:)','    clipAnimations: []\n',base,flags=re.S)
base=re.sub(r'^  importAnimation: .*$', '  importAnimation: 0',base,flags=re.M)
base=re.sub(r'^  animationType: .*$', '  animationType: 0',base,flags=re.M)
base=re.sub(r'^  avatarSetup: .*$', '  avatarSetup: 0',base,flags=re.M)
write_meta(art/'NoSignal.fbx',model_guid,'ModelImporter:'+base)

room_source=floor/'Rooms/dinner-arena.prefab'
room=room_source.read_text()
header=room[:room.index('---')]
docs=re.split(r'(?=^--- !u!)', room[len(header):],flags=re.M)
remove={'1822357011426229700','4953593586799208095','6088795591300212875'}
room=''.join(d for d in docs if d and re.match(r'^--- !u!\d+ &(-?\d+)',d).group(1) not in remove)
room=room.replace('value: dinner-arena','value: no-signal-arena')
room=room.replace('Stage 04 Interior','Transmission Room Interior')
room=re.sub(r'  m_Name: "BIG MOUTH .*?\n', '  m_Name: NO SIGNAL / encounter and exit\n',room)
room=room.replace('f8ba08a911541774692727ee895c7f05',g(0x509)).replace('FamilyPortrait.Childhood.BigMouthEncounter','FamilyPortrait.Childhood.NoSignalEncounter')
room=room.replace('introDuration: 2.85','introDuration: 2.45').replace('introPitch: 32','introPitch: 34')
# Preserve lighting coverage, but cool the dominant practical in the alternate room.
room=room.replace('m_Color: {r: 1, g: 0.79, b: 0.62, a: 1}', 'm_Color: {r: 0.68, g: 0.79, b: 0.87, a: 1}')
room=room.replace('m_Color: {r: 0.57, g: 0.84, b: 0.83, a: 1}', 'm_Color: {r: 0.63, g: 0.73, b: 1, a: 1}')
# Shared tailored shell remains a redressable prefab, old encounter is not nested.
room=room.replace('  - {fileID: 6088795591300212875}\n','  - {fileID: 6088795591300212875}\n  - {fileID: 8063210334567111751}\n')
old_visual=(root/'Prefabs/Characters/BigMouth.prefab').read_text()
controller=re.search(r'^--- !u!143 &6401638919029933827\n.*?(?=^---)',old_visual,re.M|re.S).group(0)
controller=controller.replace('2319960363628715578','8063210334567111750').replace('m_Height: 2.85','m_Height: 2.65').replace('m_Radius: 1.12','m_Radius: 1.06').replace('y: 1.425','y: 1.325')
wave=(root/'Art/VFX/Hero Voice Pulse.prefab').read_text()
filter_part=re.search(r'^--- !u!33 &578678863459796467\n.*?(?=^---)',wave,re.M|re.S).group(0).replace('578678863459796467','8063210334567111752').replace('4654734951217998262','8063210334567111753')
render_part=re.search(r'^--- !u!23 &2258276434873294038\n.*?(?=^---)',wave,re.M|re.S).group(0).replace('2258276434873294038','8063210334567111754').replace('4654734951217998262','8063210334567111753')
def object_def(id,tr,name,extras):
    return f'''--- !u!1 &{id}
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
  - component: {{fileID: {tr}}}
'''+''.join(f'  - component: {{fileID: {key}}}\n' for key in extras)+f'''  m_Layer: 0
  m_Name: {name}
  m_TagString: Untagged
  m_Icon: {{fileID: 0}}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
'''
def transform_def(id,go,p,parent,r='{x: 0, y: 0, z: 0, w: 1}'):
    return f'''--- !u!4 &{id}
Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
  serializedVersion: 2
  m_LocalRotation: {r}
  m_LocalPosition: {p}
  m_LocalScale: {{x: 1, y: 1, z: 1}}
  m_ConstrainProportionsScale: 0
  m_Children: []
  m_Father: {{fileID: {parent}}}
  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}
'''
def component_def(id,go,guid,cls,fields):
    return f'''--- !u!114 &{id}
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {guid}, type: 3}}
  m_Name:
  m_EditorClassIdentifier: Assembly-CSharp::{cls}
{fields}'''
boss=8063210334567111750; cue=8063210334567111753
room+=object_def(boss,6088795591300212875,'NO SIGNAL', [6401638919029933827,1672244935615970668,4953593586799208095])
room+=transform_def(6088795591300212875,boss,'{x: 0, y: 0.03, z: 0}',944262979415538592,'{x: 0, y: 1, z: 0, w: 0}')
room+=controller
room+=component_def(1672244935615970668,boss,'3801110c8b7b490fab02b5a24ed82001','FamilyPortrait.Combat.Health','  maximum: 208\n  invulnerability: 0.04\n')
fields=f'  model: {{fileID: 919132149155446097, guid: {model_guid}, type: 3}}\n  cue: {{fileID: 8063210334567111755}}\n'
for i,slot in enumerate(['tuning','staticCharge','broadcast','cable','powerOff'],start=0x520):
    fields+=f'  {slot}: {{fileID: 8300000, guid: {g(i)}, type: 3}}\n'
fields+='  hitPoints: 208\n  dimmedPracticalLight: 0.73\n  cableWidth: 0.58\n'
room+=component_def(4953593586799208095,boss,g(0x50a),'FamilyPortrait.Enemies.NoSignalBoss',fields)
room+=object_def(cue,8063210334567111751,'Static tiles and cable warnings',[8063210334567111752,8063210334567111754,8063210334567111755])
room+=transform_def(8063210334567111751,cue,'{x: 0, y: 0, z: 0}',944262979415538592)
room+=filter_part+render_part
room+=component_def(8063210334567111755,cue,g(0x50b),'FamilyPortrait.Enemies.NoSignalCue',
    '  ribbon: {fileID: 2100000, guid: 95b32eb6bd8592247ae6920c5fdc1c82, type: 2}\n')
room+='''--- !u!1 &426379968270049532 stripped
GameObject:
  m_CorrespondingSourceObject: {fileID: 9086461140600370541, guid: ca95cc3a1d6ace947b7cdcec2d25c76e, type: 3}
  m_PrefabInstance: {fileID: 8931577119485728145}
  m_PrefabAsset: {fileID: 0}
'''
room_out=floor/'Rooms/no-signal-arena.prefab'
room_out.write_text(header+'\n'.join(line.rstrip() for line in room.splitlines())+'\n')
write_meta(room_out,g(0x502),'PrefabImporter:\n  externalObjects: {}\n')
template=floor/'Layout/no-signal-arena.asset'
src=(floor/'Layout/dinner-arena.asset').read_text().replace('dinner-arena','no-signal-arena').replace('54d31f2e103db9f4aac2c1b784ea1a24',g(0x502))
src=re.sub(r'  title: .*','  title: Комната без сигнала',src)
src=src.replace('  weight: 10','  weight: 5').replace('r: 0.8666667, g: 0.6745098, b: 0.5686275','r: 0.61, g: 0.72, b: 0.73')
template.write_text(src)
write_meta(template,g(0x503),'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n')
