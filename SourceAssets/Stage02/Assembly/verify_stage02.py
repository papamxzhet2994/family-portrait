"""Read-only static check; does not compile C#, import assets in Unity, or simulate Play Mode.

Run from repository root with PyYAML. Optionally install tree-sitter and tree-sitter-c-sharp.
"""
from argparse import ArgumentParser
from pathlib import Path
import re, subprocess
import yaml

parser = ArgumentParser(description=__doc__)
parser.add_argument("--baseline", default="HEAD", help="Git revision or tree with the accepted intro and settings")
baseline = parser.parse_args().baseline

A=Path("Assets/_Game")
S=A/"Scripts"
SCENE=A/"Scenes/Childhood.unity"
EXT=A/"Prefabs/Environment/Stage02/ChildhoodExtension.prefab"

def docs(path):
    raw=path.read_text()
    entries={}
    for m in re.finditer(r"^--- !u!(\d+) &(-?\d+)(?: stripped)?\n(.*?)(?=^--- !u!|\Z)", raw, re.M | re.S):
        kind, i, body = m.groups()
        i=int(i)
        assert i not in entries, (path, i)
        entries[i]=(int(kind),next(iter(yaml.safe_load(body).values())))
    assert entries, path
    return entries

guids={}
for meta in Path("Assets").rglob("*.meta"):
    m=re.search(r"^guid: (\w{32})$", meta.read_text(errors="replace"), re.M)
    if m:
        g=m.group(1)
        assert g not in guids, (meta,guids.get(g))
        guids[g]=meta.with_suffix("")

GUID_HEALTH="3801110c8b7b490fab02b5a24ed82001"
GUID_COMBAT="3801110c8b7b490fab02b5a24ed82002"
GUID_POOL="3801110c8b7b490fab02b5a24ed82003"
GUID_ENEMY="a7f22ac3b0554c46bd5ec1539ac804ad"

def group(path,d):
    for i,(kind,body) in d.items():
        def walk(data):
            if isinstance(data,list):
                for v in data: yield from walk(v)
            elif isinstance(data,dict):
                if "fileID" in data:
                    yield int(data["fileID"]),data.get("guid")
                else:
                    for v in data.values():yield from walk(v)
        for id,guid in walk(body):
            if not id: continue
            if guid:
                # The default Unity library and package docs may reference assets outside Assets.
                if path!=SCENE or i >= 980000000 and i < 980003000:
                    assert guid in guids or guid[:20] == "0000000000000000e000", (path, i, id, guid)
            else:
                assert id in d,(path,i,id)
    print("Serialized references:",path,len(d))
for p in (SCENE, EXT, A/"Audio/Stage02/Stage02Audio.prefab",*(A/"Prefabs/Characters/Stage02").glob("*.prefab")):
    group(p,docs(p))

scene={i:body for i,(_,body) in docs(SCENE).items()}
# Both handoff paths still use the same existing scene component.
intro=(S/"Cinematics/IntroSequence.cs").read_text()
arrival=(S/"Cinematics/ChildhoodArrival.cs").read_text()
assert intro.count("destination.GiveControl();")==1 and "SceneManager.SetActiveScene(destination.gameObject.scene)" in intro
assert arrival.count("childhoodRun?.Begin();")==1 and "DressForGameplay()" in arrival
stage=scene[980000002]
assert scene[225105146]["childhoodRun"]["fileID"]==980000002
assert stage["player"]["fileID"]==275874020 and stage["passageEnd"]["fileID"]==1878801141
assert stage["projectiles"]["fileID"]==980000022
assert docs(A/"Audio/Stage02/Stage02Audio.prefab")[11400000][1]["beginOnEnable"]==0
hud_view=scene[stage["hud"]["fileID"]]["viewPrefab"]
assert guids[hud_view["guid"]]==A/"Prefabs/UI/Childhood HUD View.prefab"
view_component=docs(guids[hud_view["guid"]])[hud_view["fileID"]][1]
assert len(view_component["pulseFill"])==12
assert scene[1739926236]["m_Enabled"]==0  # legacy shortcut may not win the Escape race
assert [c["addedObject"]["fileID"] for c in scene[275874016]["m_Modification"]["m_AddedComponents"]][-2:]==[980000071,980000072]
assert scene[980000071]["m_Script"]["guid"]==GUID_HEALTH
assert scene[980000072]["m_Script"]["guid"]==GUID_COMBAT
assert scene[980000022]["m_Script"]["guid"]==GUID_POOL
assert scene[980001013]["m_Modification"]["m_Modifications"][-1]["value"]==0
assert scene[980001003]["m_Modification"]["m_Modifications"][-1]["value"]==0

bed, hall, play = [scene[r["fileID"]] for r in stage["rooms"]]
assert [len(r["enemies"]) for r in (bed,hall,play)]==[0,1,3]
assert (bed["entranceX"]["x"],hall["entranceX"]["y"],play["entranceX"]["y"])==(5.99,4.38,-2.05)
assert play["reward"]["fileID"]==980000060 and scene[980000060]["m_IsActive"]==0
assert scene[980002023]["m_Script"]["guid"]==GUID_ENEMY
assert scene[980002020]["m_Modification"]["m_Modifications"][-1]["objectReference"]["fileID"]==980000022
d=docs(EXT)
assert d[400011][1]["m_LocalPosition"]["x"] == hall["entranceX"]["y"]
assert d[400021][1]["m_LocalPosition"]["x"] == play["entranceX"]["y"]
assert d[400026][1]["m_LocalPosition"] == scene[980000061]["m_LocalPosition"]
for name,order in [("Whisper",0),("Watcher",1),("Toy",2)]:
    prefab=docs(A/f"Prefabs/Characters/Stage02/{name}.prefab")
    assert prefab[114001][1]["archetype"]==order
    assert prefab[114002][1]["m_Script"]["guid"]==GUID_HEALTH
    assert prefab[143000][0]==143 and prefab[100000][1]["m_IsActive"]==0
    fbx=A/f"Art/Stage02/{name}.fbx"
    assert fbx.read_bytes().startswith(b"Kaydara FBX Binary")
    md=yaml.safe_load(Path(str(fbx)+".meta").read_text())["ModelImporter"]
    assert md["animationType"]==1
    assert {x["name"] for x in md["animations"]["clipAnimations"]}=={"Idle","Chase","Telegraph","Attack","Recovery","Hurt","Death"}
stats=docs(S/"Combat/Default Player Stats.asset")[11400000][1]["values"]
for prop,expected in dict(MaxHealth=6,MoveSpeed=3.25,Damage=3.5,FireRate=2.2,ProjectileSpeed=10,Range=8,Impulses=1,Invulnerability=.8).items():
    assert stats[prop]==expected,prop
assert (S/"Combat/PlayerCombat.cs").read_text().count("DamageRatio += .2f")>=1
assert ((S/"Combat/BreakableTarget.cs").read_text().count("PlayBreak("))==1

# Protect the approved scene and the software versions from unintended edits.
protected=("Assets/_Game/Scenes/Intro.unity","Assets/_Game/Cinematics/Intro","Packages","ProjectSettings")
subprocess.run(["git","diff","--quiet",baseline,"--",*protected],check=True)
print("PASS: handoff references, room thresholds, enemy prefab setup, item gate, base stats, unchanged V4 scene and dependencies")

try:
    from tree_sitter import Language, Parser
    import tree_sitter_c_sharp
except ImportError:
    print("SKIP C# parsing: install tree-sitter and tree-sitter-c-sharp to enable")
else:
    csharp_parser=Parser(Language(tree_sitter_c_sharp.language()))
    paths=subprocess.check_output(["git","diff","--name-only",baseline],text=True).splitlines()
    paths+=subprocess.check_output(["git","ls-files","--others","--exclude-standard"],text=True).splitlines()
    cs={Path(p) for p in paths if p.endswith(".cs")}
    for p in cs:
        assert not csharp_parser.parse(p.read_bytes()).root_node.has_error, p
    print("PASS: C# syntax for",len(cs),"changed source files (not Unity compilation)")
