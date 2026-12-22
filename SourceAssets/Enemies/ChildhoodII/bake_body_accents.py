"""Bake the six additive, editable legacy accents for the original floor-II actors.

Run at the repo root (or pass --check). Each joint has four poses: gather,
release, recoil, settle. Rest is identity, not a second bind pose; the base clip
still supplies gait and anatomy. An optional phase offset lets secondary parts
arrive after the hands/torso. No changes to prefabs, importer IDs or combat data.
"""
import argparse
import re
from pathlib import Path

MOTION = Path(__file__).resolve().parents[3] / "Assets/_Game/Floors/ChildhoodII/EnemyActors/Motion"
ZERO = (0, 0, 0)

def j(gather, strike, recoil, settle=ZERO, lag=0):
    return [ZERO, gather, strike, recoil, settle, ZERO], lag

# Local rotation offsets (degrees); the distinct performer roots of Twins are
# both keyed, so the very same clip follows whichever sibling is active.
ACTING = {
    "Puppet": {
        "Puppet/Torso":j((-7,-12,-6),(8,18,6),(4,-4,-5)),
        "Puppet/ArmL":j((14,-11,-13),(-22,19,3),(-7,1,-9)),
        "Puppet/ArmR":j((-18,4,11),(16,-14,-8),(8,5,7)),
        "Puppet/Head":j((4,9,10),(-9,-12,-11),(7,6,9),lag=.035),
        "Puppet/Control bar":j((4,-9,12),(-7,12,-15),(6,-4,9),lag=-.025),
    },
    "Hollow":{
        "Hollow/Torso":j((-10,0,0),(11,0,0),(-6,0,0)),
        "Hollow/ArmL":j((7,-3,-14),(-8,4,15),(8,0,-6)),
        "Hollow/ArmR":j((7,3,14),(-8,-4,-15),(8,0,6)),
        "Hollow/Head":j((-9,0,0),(17,0,0),(-8,0,0),lag=.018),
        "Hollow/Head/Inner glaze":j((6,0,2),(-13,0,-3),(7,0,1),lag=.032),
    },
    "Twins":{
        "TwinLeft/Torso":j((6,-14,8),(10,22,-9),(-4,-6,5)),
        "TwinLeft/ArmL":j((24,-8,-14),(-26,12,8),(-9,2,-4)),
        "TwinLeft/ArmR":j((-10,3,8),(14,-13,-5),(4,6,1)),
        "TwinLeft/Head":j((-4,8,-5),(-8,-18,9),(3,7,-4),lag=.025),
        "TwinRight/Torso":j((-8,11,-4),(-11,-9,13),(6,3,-7)),
        "TwinRight/ArmL":j((8,-3,-10),(-11,7,-19),(4,-2,7)),
        "TwinRight/ArmR":j((-11,9,3),(-17,-8,2),(14,4,5)),
        "TwinRight/ArmR/Receiver bell":j((5,0,-4),(-14,0,6),(12,0,-9),(-3,0,2),lag=.026),
    },
    "Grudge":{
        "Grudge/Torso":j((12,-10,-6),(-16,13,5),(11,-3,-2)),
        "Grudge/ArmL":j((12,-5,-9),(-20,11,7),(9,2,-7)),
        "Grudge/ArmR":j((7,-4,15),(-13,-8,-9),(13,1,7)),
        "Grudge/Head":j((-8,9,3),(10,-12,-3),(-6,4,2),lag=.024),
        "Grudge/Torso/Coat fold":j((-5,0,6),(16,0,-8),(-13,0,5),(5,0,-2),lag=.055),
    },
    "Reflection":{
        "Reflection/Torso":j((2,-12,7),(-8,15,-9),(5,-9,5)),
        "Reflection/Head":j((-6,19,-7),(12,-23,10),(-9,12,-9),lag=.030),
        "Reflection/ArmL":j((-8,2,-8),(15,12,9),(-5,-6,-4)),
        "Reflection/ArmR":j((8,-2,8),(-18,-10,-9),(7,4,4),lag=.018),
        "Reflection/Torso/Lagging shard 1":j((5,5,4),(-7,-6,-8),(6,7,3),lag=.025),
        "Reflection/Torso/Lagging shard 3":j((-8,-6,-5),(6,9,8),(-8,-6,-4),lag=.065),
    },
    "BrokenDoll":{
        "BrokenDoll/Torso":j((11,-9,-8),(-9,16,11),(12,-12,-7)),
        "BrokenDoll/ArmL":j((12,-3,-4),(-13,-5,-16),(7,3,13),lag=.035),
        "BrokenDoll/ArmR":j((8,7,5),(-8,3,22),(11,-4,-16),lag=.050),
        "BrokenDoll/LegL":j((-15,0,-6),(20,0,3),(-15,0,2)),
        "BrokenDoll/LegR":j((-13,0,6),(13,0,-7),(-17,0,4)),
        "BrokenDoll/Head":j((7,-3,6),(-12,10,-16),(9,-8,17),lag=.060),
    },
}

def val(v):
    if isinstance(v,tuple):
        return "{" + ", ".join(f"{ax}: {n:g}" for ax,n in zip("xyz",v)) + "}"
    return f"{v:g}"

def curve(t,v,vector):
    # Flat tangents make each deliberate snap ease in/out; the stagger comes
    # from different keys, not overshoot or stepped interpolation.
    z=ZERO if vector else 0
    weight="{x: 0.33333334, y: 0.33333334, z: 0.33333334}" if vector else "0.33333334"
    keys="".join(f"""      - serializedVersion: 3
        time: {ti:.4f}
        value: {val(p)}
        inSlope: {val(z)}
        outSlope: {val(z)}
        tangentMode: 0
        weightedMode: 0
        inWeight: {weight}
        outWeight: {weight}
""" for ti,p in zip(t,v))
    return f"""      serializedVersion: 2
      m_Curve:
{keys}      m_PreInfinity: 2
      m_PostInfinity: 2
      m_RotationOrder: 4
"""

def editor(path,attr,c,flag):
    return f"""  - serializedVersion: 2
    curve:
{c}    attribute: {attr}
    path: {path}
    classID: 4
    script: {{fileID: 0}}
    flags: {flag}
"""

def bake(name,parts):
    src=(MOTION/(name+" Attack.anim")).read_text()
    head=src.split("  m_EulerCurves:")[0].replace("m_Name: Attack","m_Name: Body accent")
    mid=src[src.index("  m_FloatCurves:"):src.index("  m_EditorCurves:")]
    mid=re.sub(r"m_StopTime: [^\n]+","m_StopTime: 1",mid)
    runtime=""; editable=""; placeholders=""
    empty="      serializedVersion: 2\n      m_Curve: []\n      m_PreInfinity: 2\n      m_PostInfinity: 2\n      m_RotationOrder: 4\n"
    base_paths=set(re.findall(r"^    path: (.*)$",src,re.M))
    for part,(values,lag) in parts.items():
        path="Acting root/"+part
        assert path in base_paths,path
        times=[0,.30+lag,.50+lag,.68+lag,.84+lag,1]
        assert all(t1<t2 for t1,t2 in zip(times,times[1:]))
        assert values[0]==values[-1]==ZERO and max(abs(n) for v in values for n in v)<=28
        runtime+="  - curve:\n"+curve(times,values,True)+f"    path: {path}\n"
        for axis,key in enumerate("xyz"):
            editable+=editor(path,"localEulerAnglesRaw."+key,curve(times,[v[axis] for v in values],False),16)
            placeholders+=editor(path,"m_LocalEulerAngles."+key,empty,0)
    return (head+"  m_EulerCurves:\n"+runtime+"  m_PositionCurves: []\n  m_ScaleCurves: []\n"+mid+
            "  m_EditorCurves:\n"+editable+"  m_EulerEditorCurves:\n"+placeholders+
            src[src.index("  m_HasGenericRootTransform:"):])

if __name__=="__main__":
    p=argparse.ArgumentParser(description=__doc__);p.add_argument("--check",action="store_true");args=p.parse_args()
    for name,parts in ACTING.items():
        path=MOTION/(name+" Body accent.anim")
        content=bake(name,parts)
        if args.check:
            if not path.exists() or path.read_text()!=content:
                raise SystemExit(f"stale or missing clip: {path}")
        else:
            path.write_text(content)
    print(f"{len(ACTING)} clips; {sum(map(len,ACTING.values()))} validated animated joints")
