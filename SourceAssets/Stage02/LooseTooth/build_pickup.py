#!/usr/bin/env python3
"""Author the LooseTooth pedal prefab from Unity's native editable box/dial blocks."""
from pathlib import Path
import random
import re
from uuid import NAMESPACE_URL, uuid5

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[3]
MODELS = ROOT / "Assets/_Game/Art/Models/ChildhoodRewards"


def key(name):
    return uuid5(NAMESPACE_URL, "family-portrait/childhood/loose_tooth/" + name).hex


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
    dest = f"LooseTooth-{part}.mat"
    text = (MODELS / src).read_text().replace(f"Distortion-{part}", f"LooseTooth-{part}")
    color = "{r: %.4f, g: %.4f, b: %.4f, a: 1}" % rgb
    text = re.sub(r"(_BaseColor: |(?<= )_Color: )\{[^}]+\}", lambda m: m[1]+color, text)
    write_asset(MODELS / dest, text)
    return copy_meta(src, dest)


def icon():
    # Small milk tooth on folded wax paper. The silhouette stays simple at HUD scale.
    im = Image.new("RGBA", (256, 256))
    d = ImageDraw.Draw(im)
    d.polygon([(49,78),(175,57),(229,120),(200,208),(75,224),(25,154)],
              fill="#5a5143", outline="#2b2721", width=8)
    d.polygon([(44,67),(171,48),(223,116),(195,193),(68,212),(19,146)],
              fill="#baaa81", outline="#332f26", width=5)
    d.polygon([(44,67),(113,96),(171,48)],fill="#d7c6a0")
    d.polygon([(68,212),(110,156),(195,193)],fill="#a79877")
    d.line([(19,146),(111,112),(223,116)],fill="#8d7b5f",width=4)
    outline = [(87,87),(93,61),(119,53),(134,65),(156,53),(173,67),(179,90),
               (170,118),(157,139),(150,178),(138,190),(129,184),(120,151),
               (110,146),(102,169),(92,165),(84,144),(79,115)]
    d.polygon([(x+7,y+6) for x,y in outline], fill="#60513e")
    d.polygon(outline,fill="#e8dcc0",outline="#625547",width=5)
    d.line([(93,83),(106,69),(121,77),(136,81),(152,70),(171,76)],fill="#fff2d6",width=6)
    d.line([(94,115),(111,126),(125,123),(149,128),(169,116)],fill="#bb9e82",width=4)
    d.line([(129,149),(141,172)],fill="#cfb99a",width=4)
    rng = random.Random(183)
    for _ in range(110):
        x,y = rng.randrange(26,220),rng.randrange(52,204)
        if im.getpixel((x,y))[3]:
            d.point((x,y),fill=rng.choice(["#bcaa88","#887b60","#c3b598"]))
    im.resize((128,128),Image.Resampling.LANCZOS).save(MODELS / "LooseTooth-stamp.png")
    return copy_meta("Distortion-stamp.png", "LooseTooth-stamp.png")


def prefab():
    palette = {part: inherited_material(part) for part in ["Rubber","Steel","Paper","Lamp"]}
    palette["Cabinet"] = material("Cabinet",(.80,.72,.56))
    palette["Oxide"] = material("Oxide",(.59,.43,.33))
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

    part("Crumpled paper envelope",(0,-.116,0),(.57,.054,.43),"Paper",rotation=(0,.10,0,.995))
    part("Tucked folded paper corner",(-.190,-.079,-.106),(.231,.039,.159),"Paper",rotation=(0,.31,0,.951))
    part("Pencil marks on paper",(.091,-.083,.126),(.150,.008,.037),"Oxide",rotation=(0,-.08,0,.997))
    part("Uneven enamel crown",(0,.094,.023),(.224,.161,.163),"Cabinet",True,rotation=(0,0,.159,.987))
    part("Cusp left",(-.047,.204,.031),(.129,.043,.125),"Cabinet",True,rotation=(0,0,-.147,.989))
    part("Cusp right",(.040,.193,.018),(.119,.047,.118),"Cabinet",True,rotation=(0,0,.135,.991))
    part("Narrow neck of tooth",(0,-.023,.022),(.116,.059,.095),"Oxide",True,rotation=(0,0,-.067,.998))
    part("First worn root",(-.037,-.044,.021),(.052,.049,.052),"Cabinet",True,rotation=(0,0,-.258,.966))
    part("Second worn root",(.038,-.051,.021),(.055,.058,.052),"Cabinet",True,rotation=(0,0,.21,.978))

    blocks[root] = (1,blocks[root][1].replace("m_Name: Distortion","m_Name: LooseTooth"))
    tag,s=blocks[pickup]
    s=s[:s.index("  itemId:")]+(
        '  itemId: loose_tooth\n  title: "Шатающийся зуб"\n'
        '  description: "Каждое третье несмертельное попадание центральной волны даёт повтор на 40% урона"\n'
        f'  icon: {{fileID: 21300000, guid: {sprite}, type: 3}}\n'
    )
    blocks[pickup]=(tag,s)
    tag,s=blocks[visual_transform]
    s=re.sub(r"(?ms)^  m_Children:\n.*?(?=^  m_Father:)",
        "  m_Children:\n"+"".join(f"  - {{fileID: {i}}}\n" for t,i,_ in built if t==4),s)
    blocks[visual_transform]=(tag,s)
    output= [(tag,i,s) for i,(tag,s) in blocks.items() if i in kept]+built
    write_asset(MODELS/"LooseTooth.prefab", head+"".join(f"--- !u!{tag} &{i}\n{s}" for tag,i,s in output))
    guid=copy_meta("Distortion.prefab","LooseTooth.prefab")
    print(f"  loose_tooth: {{fileID: {pickup}, guid: {guid}, type: 3}}")


if __name__=="__main__":
    prefab()
