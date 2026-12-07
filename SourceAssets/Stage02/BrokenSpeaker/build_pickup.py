#!/usr/bin/env python3
"""Author the BrokenSpeaker pedal prefab from Unity's native editable box/dial blocks."""
from pathlib import Path
import math
import random
import re
from uuid import NAMESPACE_URL, uuid5

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[3]
MODELS = ROOT / "Assets/_Game/Art/Models/ChildhoodRewards"


def key(name):
    return uuid5(NAMESPACE_URL, "family-portrait/childhood/broken_speaker/" + name).hex


def write_asset(path, text):
    path.write_text(re.sub(r"[ \t]+(?=\n)", "", text))


def copy_meta(source, dest):
    meta = (MODELS / (source + ".meta")).read_text()
    meta = re.sub(r"(?m)^guid: \w+", "guid: " + key(dest), meta)
    write_asset(MODELS / (dest + ".meta"), meta)
    return key(dest)


def inherited_material(part):
    return re.search(r"guid: (\w+)", (MODELS / f"Distortion-{part}.mat.meta").read_text())[1]


def material(part, rgb):
    src = f"Distortion-{part}.mat"
    dest = f"BrokenSpeaker-{part}.mat"
    text = (MODELS / src).read_text().replace(f"Distortion-{part}", f"BrokenSpeaker-{part}")
    color = "{r: %.4f, g: %.4f, b: %.4f, a: 1}" % rgb
    text = re.sub(r"(_BaseColor: |(?<= )_Color: )\{[^}]+\}", lambda m: m[1]+color, text)
    write_asset(MODELS / dest, text)
    return copy_meta(src, dest)


def icon():
    # Torn paper cone, exposed copper and a trailing speaker wire.
    im = Image.new("RGBA", (256, 256))
    d = ImageDraw.Draw(im)
    d.line([(170,164),(215,176),(230,194),(214,214),(174,219),(158,237)], fill="#262b2b", width=14, joint="curve")
    d.line([(169,160),(212,171),(224,191),(210,208),(170,214),(156,229)], fill="#9c574c", width=7, joint="curve")
    d.line([(155,229),(153,241)], fill="#d0a16b", width=5)
    d.polygon([(49,49),(137,23),(202,53),(220,140),(186,195),(107,214),(47,171),(31,101)],
              fill="#261e19", outline="#ad9877", width=6)
    d.polygon([(42,52),(127,19),(191,44),(213,127),(176,182),(97,202),(41,158),(25,99)],
              fill="#7b6661", outline="#cbb889", width=5)
    d.ellipse((41,42,187,172), fill="#271f20", outline="#b49772", width=6)
    d.ellipse((54,52,174,156), fill="#5a4946", outline="#1c1c1c", width=5)
    d.ellipse((82,74,144,126), fill="#303036", outline="#aa8061", width=5)
    d.polygon([(128,48),(111,75),(128,82),(102,100),(125,109),(105,133),(128,144),(114,166),
               (149,140),(128,126),(150,102),(134,96),(155,77),(133,68),(148,48)],
              fill="#211e1d", outline="#bb9276", width=3)
    for x,y in [(47,66),(153,43),(48,144),(172,147)]:
        d.ellipse((x-6,y-6,x+6,y+6),fill="#aaa18a",outline="#423c33",width=3)
    rng = random.Random(901)
    for _ in range(95):
        x,y = rng.randrange(30,214),rng.randrange(29,190)
        if im.getpixel((x,y))[3]:
            d.point((x,y),fill=rng.choice(["#75635c","#a88770","#544943"]))
    im.resize((128,128),Image.Resampling.LANCZOS).save(MODELS / "BrokenSpeaker-stamp.png")
    return copy_meta("Distortion-stamp.png", "BrokenSpeaker-stamp.png")


def prefab():
    palette = {part: inherited_material(part) for part in ["Rubber","Steel","Paper","Lamp"]}
    palette["Cabinet"] = material("Cabinet",(.27,.18,.16))
    palette["Oxide"] = material("Oxide",(.46,.29,.21))
    sprite = icon()
    head, body = (MODELS / "Distortion.prefab").read_text().split("--- !u!",1)
    blocks = {"".join(m.group(2)): (int(m[1]),m[3]) for m in re.finditer(
        r"(?ms)^--- !u!(\d+) &(\d+)\n(.*?)(?=^--- !u!|\Z)", "--- !u!"+body)}

    def find(name):
        return next(i for i,(tag,s) in blocks.items() if tag==1 and f"\n  m_Name: {name}\n" in s)

    def children(go):
        return re.findall(r"component: \{fileID: (\d+)\}",blocks[go][1])

    root = find("Distortion")
    visual = find("Floating instrument")
    root_transform, pickup = children(root)
    visual_transform, = children(visual)
    kept = {root,root_transform,pickup,visual,visual_transform}
    for name in ("Plywood pickup marker","Faded paper mat"):
        go = find(name)
        kept.update([go,*children(go)])
    box = find("Black grip")
    dial = find("Control knob 0")
    built = []

    def transform(s,field,value):
        pos = "{"+", ".join(f"{axis}: {number}" for axis,number in zip("xyzw",value))+"}"
        return re.sub(r"(?m)^  "+field+r": \{[^}]+\}", f"  {field}: {pos}", s)

    def part(name,pos,scale,mat,round_knob=False,rotation=None):
        source = dial if round_knob else box
        old_ids = [source,*children(source)]
        first = 600000000000000000 + len(built)*4
        new_ids = [str(first+i) for i in range(4)]
        for old,new in zip(old_ids,new_ids):
            tag,s = blocks[old]
            for a,b in zip(old_ids,new_ids):
                s = s.replace(f"{{fileID: {a}}}", f"{{fileID: {b}}}")
            if tag==1:
                s=re.sub(r"(?m)^  m_Name: .*",f"  m_Name: {name}",s)
            elif tag==4:
                s=transform(transform(s,"m_LocalPosition",pos),"m_LocalScale",scale)
                if rotation is not None:
                    s=transform(s,"m_LocalRotation",rotation)
            elif tag==23:
                s=re.sub(r"(fileID: 2100000, guid: )\w+",lambda m:m[1]+palette[mat],s)
            built.append((tag,new,s))

    part("Dent in back of the speaker cage",(0,0,-.116),(.55,.53,.18),"Cabinet")
    part("Stamped square flange",(0,0,-.022),(.63,.60,.071),"Steel")
    part("Oxidized steel ring",(0,0,.022),(.508,.027,.508),"Oxide",True)
    part("Crumbled rubber surround",(0,0,.046),(.477,.017,.477),"Rubber",True)
    part("Pressed paper cone",(0,0,.063),(.413,.021,.413),"Cabinet",True)
    part("Faded crown of dust cap",(0,0,.084),(.174,.019,.174),"Rubber",True)
    for i,(x,y,angle) in enumerate(((.048,.079,-34),(.069,.034,29),(.072,-.021,-21),(.063,-.062,28),(.057,-.107,-25))):
        rad=math.radians(angle)/2
        part(f"Split in the cone {i}",(x,y,.089),(.101,.021,.012),"Rubber",
            rotation=(0,0,math.sin(rad),math.cos(rad)))
    for i,x in enumerate((-.258,.258)):
        for j,y in enumerate((-.238,.238)):
            part(f"Flange screw {i}-{j}",(x,y,.018),(.057,.009,.057),"Paper",True)
    part("Copper winding visible in tear",(.115,-.020,.088),(.071,.018,.012),"Oxide")
    part("Paper speaker rating",(.126,.202,-.222),(.24,.066,.007),"Paper")
    part("Bent terminal bracket",(.222,-.226,-.193),(.113,.074,.102),"Steel")
    part("Two-inch copper stub",(.282,-.286,-.148),(.026,.124,.026),"Oxide",
        rotation=(0,0,.2164,.9763))

    blocks[root] = (1,blocks[root][1].replace("m_Name: Distortion","m_Name: BrokenSpeaker"))
    tag,s=blocks[pickup]
    s=s[:s.index("  itemId:")]+(
        '  itemId: broken_speaker\n  title: "Сломанный динамик"\n'
        '  description: "Центральная волна ранит врагов рядом с целью"\n'
        f'  icon: {{fileID: 21300000, guid: {sprite}, type: 3}}\n'
    )
    blocks[pickup]=(tag,s)
    tag,s=blocks[visual_transform]
    s=re.sub(r"(?ms)^  m_Children:\n.*?(?=^  m_Father:)",
        "  m_Children:\n"+"".join(f"  - {{fileID: {i}}}\n" for t,i,_ in built if t==4),s)
    blocks[visual_transform]=(tag,s)
    output= [(tag,i,s) for i,(tag,s) in blocks.items() if i in kept]+built
    write_asset(MODELS/"BrokenSpeaker.prefab", head+"".join(f"--- !u!{tag} &{i}\n{s}" for tag,i,s in output))
    guid=copy_meta("Distortion.prefab","BrokenSpeaker.prefab")
    print(f"  broken_speaker: {{fileID: {pickup}, guid: {guid}, type: 3}}")


if __name__=="__main__":
    prefab()
