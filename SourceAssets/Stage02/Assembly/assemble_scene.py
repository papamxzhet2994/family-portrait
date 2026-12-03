"""One-time serialized scene authoring for Stage 02, on top of the published V4.2 scene.

Run from repository root on the clean V4.2 base; do not re-run over hand edits.
Nothing here runs at import time or during the game.
"""
from pathlib import Path
import hashlib, json, re

A = Path("Assets/_Game")
S = A / "Scripts/Childhood"
P = A / "Prefabs/Characters/Stage02"
P.mkdir(parents=True, exist_ok=True)
HEADER = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n"
IDENT = "{x: 0, y: 0, z: 0, w: 1}"
ZERO = "{x: 0, y: 0, z: 0}"
ONE = "{x: 1, y: 1, z: 1}"
C = "FamilyPortrait.Childhood"
ENEMY = "a7f22ac3b0554c46bd5ec1539ac804ad"
COMBAT = "FamilyPortrait.Combat"
HP = "3801110c8b7b490fab02b5a24ed82001"
AUDIO = "848358fb26774702ac2bef9d2427f36a"
AUDIO_MONO = "29f14cb9b48c44abb4efad5e93be502b"
EXTENSION = "3d032db8ec4041f0a573b3843c4aca02"
YOUNG = "cceb6dc978a13ed42b5547ae71011b89"
MODEL = {
    "Whisper": "eed6a5f6285605e023dfe99d6488ab4d",
    "Watcher": "1b99fd47d605a871f66d4d13a4946092",
    "Toy": "00f41450b3439f11ce1ca2bb569292f5",
    "BrokenMicrophone": "241360e82cc58cf2466519b4e39ad911",
}

def stable(path):
    return hashlib.md5(("FamilyPortrait Stage02/" + str(path)).encode()).hexdigest()

def meta(path, tail=""):
    Path(str(path) + ".meta").write_text(f"fileFormatVersion: 2\nguid: {stable(path)}\n{tail}")

def folder(path):
    meta(path, "folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n")

for d in (S, P):
    folder(d)
for f in S.glob("*.cs"):
    meta(f)

sg = lambda name: stable(S / (name + ".cs"))
v = lambda values: "{" + ", ".join(f"{n}: {p}" for n, p in zip("xyz", values)) + "}"
ref = lambda i: "{fileID: " + str(i) + "}"
xref = lambda i, g, t=3: "{fileID: " + str(i) + ", guid: " + g + ", type: " + str(t) + "}"
refzero = ref(0)
def seq(name, ids):
    return f"  {name}:" + ("\n" + "".join(f"  - {ref(i)}\n" for i in ids) if ids else " []\n")

def start(kind, i, name):
    return f"--- !u!{kind} &{i}\n{name}:\n"

def objects(game, tr, name, components=(), parent=0, pos=(0, 0, 0), children=(), active=True, layer=0):
    return start(1, game, "GameObject") + f"""  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {refzero}
  m_PrefabInstance: {refzero}
  m_PrefabAsset: {refzero}
  serializedVersion: 6
  m_Component:
""" + "".join(f"  - component: {ref(i)}\n" for i in (tr, *components)) + f"""  m_Layer: {layer}
  m_Name: {name}
  m_TagString: Untagged
  m_Icon: {refzero}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: {int(active)}
""" + start(4, tr, "Transform") + f"""  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {refzero}
  m_PrefabInstance: {refzero}
  m_PrefabAsset: {refzero}
  m_GameObject: {ref(game)}
  serializedVersion: 2
  m_LocalRotation: {IDENT}
  m_LocalPosition: {v(pos)}
  m_LocalScale: {ONE}
  m_ConstrainProportionsScale: 0
""" + seq("m_Children", children) + f"""  m_Father: {ref(parent)}
  m_LocalEulerAnglesHint: {ZERO}
"""

def mono(i, go, guid, classname, fields, instance=0, source=0, src_guid=None):
    if src_guid:
        return f"""--- !u!114 &{i} stripped
MonoBehaviour:
  m_CorrespondingSourceObject: {xref(source, src_guid)}
  m_PrefabInstance: {ref(instance)}
  m_PrefabAsset: {refzero}
  m_GameObject: {ref(go)}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {xref(11500000, guid)}
  m_Name:
  m_EditorClassIdentifier: Assembly-CSharp::{classname}
"""
    return start(114, i, "MonoBehaviour") + f"""  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {refzero}
  m_PrefabInstance: {refzero}
  m_PrefabAsset: {refzero}
  m_GameObject: {ref(go)}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {xref(11500000, guid)}
  m_Name:
  m_EditorClassIdentifier: Assembly-CSharp::{classname}
""" + fields

def stripped(kind, i, prefab, source, instance):
    return f"""--- !u!{kind} &{i} stripped
{'GameObject' if kind == 1 else 'Transform'}:
  m_CorrespondingSourceObject: {xref(source, prefab)}
  m_PrefabInstance: {ref(instance)}
  m_PrefabAsset: {refzero}
"""

def nested(i, prefab, source, transform, parent=0, pos=(0, 0, 0), extras=()):
    changes = [(source, "m_LocalPosition." + key, str(value), 0) for key, value in zip("xyz", pos)]
    changes += [(source, "m_LocalRotation." + key, "1" if key == "w" else "0", 0) for key in "xyzw"]
    changes += list(extras)
    return start(1001, i, "PrefabInstance") + f"""  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_Modification:
    serializedVersion: 3
    m_TransformParent: {ref(parent)}
    m_Modifications:
""" + "".join(f"""    - target: {xref(target, prefab)}
      propertyPath: {prop}
      value:{' ' + value if value else ''}
      objectReference: {ref(other)}
""" for target, prop, value, other in changes) + f"""    m_RemovedComponents: []
    m_RemovedGameObjects: []
    m_AddedGameObjects: []
    m_AddedComponents: []
  m_SourcePrefab: {xref(100100000, prefab)}
""" + stripped(4, transform, prefab, source, i)

def controller(i, go, height, radius):
    return start(143, i, "CharacterController") + f"""  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {refzero}
  m_PrefabInstance: {refzero}
  m_PrefabAsset: {refzero}
  m_GameObject: {ref(go)}
  m_Material: {refzero}
  m_IncludeLayers:
    serializedVersion: 2
    m_Bits: 0
  m_ExcludeLayers:
    serializedVersion: 2
    m_Bits: 0
  m_LayerOverridePriority: 0
  m_ProvidesContacts: 0
  m_Enabled: 1
  serializedVersion: 3
  m_Height: {height}
  m_Radius: {radius}
  m_SlopeLimit: 45
  m_StepOffset: 0.075
  m_SkinWidth: 0.035
  m_MinMoveDistance: 0
  m_Center: {v((0, height/2, 0))}
"""

# Each enemy is an editable root with nested visual FBX, a separate collision capsule, and an attack origin.
for order, (name, height, radius, shot_y, shot_z) in enumerate((
    ("Whisper", 1.42, .28, .96, .22), ("Watcher", 1.39, .32, 1.10, .48), ("Toy", 1.10, .30, .71, .22),
)):
    p = P / (name + ".prefab")
    text = HEADER + objects(100000, 400000, name, (143000, 114002, 114001), children=(400010, 400020), active=False)
    text += objects(100010, 400010, "Visual", parent=400000, children=(400011,))
    text += objects(100020, 400020, "Attack origin", parent=400000, pos=(0, shot_y, shot_z))
    text += nested(100101, MODEL[name], -8679921383154817045, 400011, parent=400010)
    text += controller(143000, 100000, height, radius)
    text += mono(114002, 100000, HP, COMBAT + ".Health", "  maximum: 7\n  invulnerability: 0.05\n")
    text += mono(114001, 100000, ENEMY, "FamilyPortrait.Enemies.Stage02Enemy", f"""  archetype: {order}
  visual: {ref(400010)}
  animator: {refzero}
  legacyAnimation: {refzero}
  visualYaw: 0
  health: {ref(114002)}
  projectiles: {refzero}
  offenseOrigin: {ref(400020)}
  obstacleMask:
    serializedVersion: 2
    m_Bits: 3329
  overrideTuning: 0
""")
    p.write_text(text)
    meta(p, "PrefabImporter:\n  externalObjects: {}\n")

scene = A / "Scenes/Childhood.unity"
base = scene.read_text()
assert "First playable rooms" not in base, "Refusing to overwrite an integrated or manually edited Stage 02 scene"
assert base.count("  m_RequiresOpaqueTextureOption: 2\n") == 1, "Expected the original Childhood camera"
base = base.replace("  m_RequiresOpaqueTextureOption: 2\n", "  m_RequiresOpaqueTextureOption: 1\n")
frame, player, transition, shadow = 124903783, 275874020, 417953783, 1878801141
room_components = (980000031, 980000041, 980000051)
run, hud, pool = 980000002, 980000012, 980000022
geometry_go, geometry_tr, geometry_inst = 980001001, 980001002, 980001003
audio_go, audio_tr, audio_inst, audio_mono = 980001011, 980001012, 980001013, 980001014
reward_go, reward_tr, reward_mono = 980000060, 980000061, 980000062
room_root = 980000004
enemy_monos, enemy_roots, enemy_text = [], [], ""
for j, (name, pos) in enumerate((
    ("Whisper", (1.35, 0, .62)), ("Whisper", (-5.55, 0, -1.80)),
    ("Watcher", (-7.85, 0, 1.05)), ("Toy", (-5.65, 0, 1.75)),
)):
    i = 980002000 + j * 10
    prefab = stable(P / (name + ".prefab"))
    enemy_text += nested(i, prefab, 400000, i + 1, parent=room_root, pos=pos,
        extras=((114001, "projectiles", "", pool),))
    enemy_text += stripped(1, i + 2, prefab, 100000, i)
    enemy_text += mono(i + 3, i + 2, ENEMY, "FamilyPortrait.Enemies.Stage02Enemy", "", instance=i, source=114001, src_guid=prefab)
    enemy_monos.append(i + 3)
    enemy_roots.append(i + 1)
text = objects(980000001, room_root, "First playable rooms", (run,),
               children=(980000011, 980000021, 980000030, 980000040, 980000050, reward_tr, geometry_tr, audio_tr, *enemy_roots))
text += mono(run, 980000001, sg("Stage02Run"), C + ".Stage02Run", f"""  player: {ref(player)}
  frame: {ref(frame)}
{seq('rooms', room_components)}  transition: {ref(transition)}
  hud: {ref(hud)}
  microphone: {ref(reward_mono)}
  extension: {ref(geometry_go)}
  passageEnd: {ref(shadow)}
  stageAudio: {ref(audio_mono)}
  projectiles: {ref(pool)}
  musicDelay: 0.9
  deathDelay: 1.05
""")
text += objects(980000010, 980000011, "Childhood HUD", (hud,), parent=room_root, active=False)
text += mono(hud, 980000010, sg("Stage02Hud"), C + ".Stage02Hud", f"""  run: {ref(run)}
  photograph: {xref(2800000, '4b2468ea837e92e4b8b850521cd6aced')}
  debugView: 0
  viewPrefab: {xref(7155069293288768073, stable(A / 'Prefabs/UI/Childhood HUD View.prefab'))}
""")
text += objects(980000020, 980000021, "Shared impulse pool", (pool,), parent=room_root)
text += mono(pool, 980000020, "3801110c8b7b490fab02b5a24ed82003", COMBAT + ".ProjectilePool", f"""  ribbonMaterial: {xref(2100000, '641f68256a3e4fd3ba7af0418b6a2350', 2)}
  blockingMask:
    serializedVersion: 2
    m_Bits: 1281
  capacity: 40
""")
for j, (name, title, pos, size, gate, enemies, reward) in enumerate((
    ("Bedroom progress", "СПАЛЬНЯ", (9.42, 1.25, 0), (6.98, 2.50, 4.51), (5.99, 12.98), (), 0),
    ("Corridor progress", "КОРИДОР", (2.65, 1.05, 0), (6.52, 2.10, 3.2), (-.60, 4.38), enemy_monos[:1], 0),
    ("Playroom progress", "ИГРОВАЯ", (-5.10, 1.10, 0), (9.02, 2.20, 6.8), (-9.68, -2.05), enemy_monos[1:], reward_go),
)):
    i = 980000030 + j * 10
    text += objects(i+2, i, name, (i+1,), parent=room_root, pos=pos)
    text += mono(i+1, i+2, sg("Stage02Room"), C + ".Stage02Room", f"""  title: {json.dumps(title, ensure_ascii=True)}
  size: {v(size)}
  focusOffset: {ZERO}
  entranceX: {v(gate)}
  cameraPadding: 0.35
  doors: []
{seq('enemies', enemies)}  reward: {ref(reward)}
""")
text += objects(reward_go, reward_tr, "Broken Microphone reward", (reward_mono,), parent=room_root,
                pos=(-7.65, 0, -.7), children=(980000063,), active=False)
text += nested(980000064, MODEL["BrokenMicrophone"], -8679921383154817045, 980000063, parent=reward_tr, pos=(0,.32,0))
text += mono(reward_mono, reward_go, sg("BrokenMicrophone"), C + ".BrokenMicrophone", f"""  interactionRadius: 1.4
  visual: {ref(980000063)}
""")
text += nested(geometry_inst, EXTENSION, 400000, geometry_tr, parent=room_root, extras=((100000, "m_IsActive", "0", 0),))
text += stripped(1, geometry_go, EXTENSION, 100000, geometry_inst)
text += nested(audio_inst, AUDIO, 400000, audio_tr, parent=room_root, extras=((100000, "m_IsActive", "0", 0),))
text += stripped(1, audio_go, AUDIO, 100000, audio_inst)
text += mono(audio_mono, audio_go, AUDIO_MONO, "FamilyPortrait.Audio.Stage02Audio", "", instance=audio_inst, source=11400000, src_guid=AUDIO)
text += enemy_text

# Apply new components as overrides on the actual YoungManGameplay scene instance.
player_health, player_combat = 980000071, 980000072
text += mono(player_health, player, HP, COMBAT + ".Health", """  maximum: 6
  invulnerability: 0.8
""")
text += mono(player_combat, player, "3801110c8b7b490fab02b5a24ed82002", COMBAT + ".PlayerCombat", f"""  stats: {xref(11400000, '3801110c8b7b490fab02b5a24ed82006', 2)}
  aimCamera: {ref(124903785)}
  projectilePool: {ref(pool)}
  fireBinding: {refzero}
  blockingMask:
    serializedVersion: 2
    m_Bits: 1281
  allowControl: 1
  hero: {refzero}
""")
anchor = f"  m_SourcePrefab: {xref(100100000, YOUNG)}"
for i in (player_health, player_combat):
    assert base.count(anchor) == 1
    base = base.replace(anchor, f"""    - targetCorrespondingSourceObject: {xref(324628909153009112, YOUNG)}
      insertIndex: -1
      addedObject: {ref(i)}
""" + anchor)

# Keep the existing transition canvas, but retire its prototype Escape-to-menu shortcut/button.
base, count = re.subn(r"(--- !u!114 &1739926236\n.*?m_Enabled: )1", r"\g<1>0", base, count=1, flags=re.S)
assert count == 1
p0 = base.index('      objectReference: {fileID: 1739926236}')
first = base.rindex("  m_Modification:", 0, p0)
insert = base.index("    m_RemovedComponents:", p0)
mod = f"""    - target: {xref(2526407896464242789, '23ebce49ae6456f47806f072d3d5cf87')}
      propertyPath: m_IsActive
      value: 0
      objectReference: {refzero}
"""
assert first < insert
base = base[:insert] + mod + base[insert:]
anchor = '  bedroom: {fileID: 744674593}\n'
assert base.count(anchor) == 1
base = base.replace(anchor, anchor + f"  childhoodRun: {ref(run)}\n")
anchor = "--- !u!1660057539 &9223372036854775807\nSceneRoots:\n  m_ObjectHideFlags: 0\n  m_Roots:\n"
assert base.count(anchor) == 1
base = base.replace(anchor, text + anchor + f"  - {ref(room_root)}\n")
scene.write_text(base)
