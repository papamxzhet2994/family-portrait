#!/usr/bin/env python3
"""Assign stable asset IDs and prepare the editable audio-router prefab."""
from pathlib import Path
import re
import uuid

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / "Assets/_Game/Audio/Stage02"
MENU_CONTACT = re.search(r"^guid: (\w+)$",
    (OUT.parent / "SFX/Menu contact.wav.meta").read_text(), re.M)[1]

def guid(label):
    return uuid.uuid5(uuid.NAMESPACE_URL, f"family-portrait/Stage02/audio/{label}").hex

MIXER='a8ea84508ee3bbe49abae169396d2856'
PREFAB='848358fb26774702ac2bef9d2427f36a'
SCRIPT='29f14cb9b48c44abb4efad5e93be502b'
LOOPS={'Safe Guitar', 'Combat Strings', 'Combat Machinery', 'Bedroom Air'}
HEADER = """fileFormatVersion: 2
guid: {}
"""
BODY="""AudioImporter:
  externalObjects: {{}}
  serializedVersion: 8
  defaultSettings:
    serializedVersion: 2
    loadType: {}
    sampleRateSetting: 0
    sampleRateOverride: 32000
    compressionFormat: {}
    quality: 0.88
    conversionMode: 0
    preloadAudioData: 1
  platformSettingOverrides: {{}}
  forceToMono: 0
  normalize: 0
  loadInBackground: 0
  ambisonic: 0
  3D: {}
  userData: Original temporary Childhood I audio; source in SourceAssets/Stage02/Audio
  assetBundleName: ''
  assetBundleVariant: ''
"""
for wav in sorted(OUT.glob('*.wav')):
    loop=wav.stem in LOOPS
    # Keep PCM edges sample-exact for beat-aligned layers; avoid audio clip latency in frequently used cues.
    wav.with_suffix('.wav.meta').write_text(HEADER.format(guid(wav.stem))+BODY.format(0,0,int(not loop)))
OUT.with_suffix('.meta').write_text(HEADER.format(guid('folder'))+"""folderAsset: yes
DefaultImporter:
  externalObjects: {}
  userData: ''
  assetBundleName: ''
  assetBundleVariant: ''
""")
(OUT/'Stage02Audio.prefab.meta').write_text(HEADER.format(PREFAB)+"""PrefabImporter:
  externalObjects: {}
  userData: ''
  assetBundleName: ''
  assetBundleVariant: ''
""")

def clip(name):
    assert (OUT/(name+'.wav')).is_file()
    return f'{{fileID: 8300000, guid: {guid(name)}, type: 3}}'

def group(index):
    return f'{{fileID: {index}, guid: {MIXER}, type: 2}}'

def arr(field, names):
    return f'  {field}:\n'+'\n'.join('  - '+clip(name) for name in names)+'\n'

text = """%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!1 &100000
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  serializedVersion: 6
  m_Component:
  - component: {fileID: 400000}
  - component: {fileID: 11400000}
  m_Layer: 0
  m_Name: Childhood I Audio
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &400000
Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: 100000}
  serializedVersion: 2
  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}
  m_LocalPosition: {x: 0, y: 0, z: 0}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_ConstrainProportionsScale: 0
  m_Children: []
  m_Father: {fileID: 0}
  m_LocalEulerAnglesHint: {x: 0, y: 0, z: 0}
--- !u!114 &11400000
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: 100000}
  m_Enabled: 1
  m_EditorHideFlags: 0
"""
text += f"""  m_Script: {{fileID: 11500000, guid: {SCRIPT}, type: 3}}
  m_Name:
  m_EditorClassIdentifier:
  musicOutput: {group(6148370071848893034)}
  ambienceOutput: {group(-7832935572325200201)}
  effectsOutput: {group(5598525776328698761)}
  uiOutput: {group(5937176501357904321)}
  beginOnEnable: 0
  voiceCount: 10
  crossfadeTime: 1.15
  safeMusic: {clip("Safe Guitar")}
  combatStrings: {clip("Combat Strings")}
  combatMachinery: {clip("Combat Machinery")}
  bedroomAir: {clip("Bedroom Air")}
  musicGain: 0.31
  ambienceGain: 0.21
"""
text += arr("screams",[f"Scream{i}" for i in range(1,5)])
text += arr("overloadedScreams",[f"Overload{i}" for i in range(1,4)])
text += arr("steps",[f"Step{i}" for i in range(1,5)])
text += f"""  doorOpen: {clip("DoorOpen")}
  doorClose: {clip("DoorClose")}
  hit: {clip("Hit")}
"""
text += arr("enemyTells",["WhisperTell","WatcherTell","ToyTell"])
text += arr("enemyAttacks",["WhisperAttack","WatcherAttack","ToyAttack"])
text += f"""  enemyDeath: {clip("EnemyDeath")}
  pickup: {clip("Pickup")}
  death: {clip("Death")}
  breakable: {clip("Break")}
  uiContact: {{fileID: 8300000, guid: {MENU_CONTACT}, type: 3}}
"""
(OUT/'Stage02Audio.prefab').write_text(text)
