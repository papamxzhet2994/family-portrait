#!/usr/bin/env python3
"""Author the OldBackpack pedal prefab from Unity's native editable box/dial blocks."""
from pathlib import Path
import random
import re
from uuid import NAMESPACE_URL, uuid5

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[3]
MODELS = ROOT / "Assets/_Game/Art/Models/ChildhoodRewards"


def key(name):
    return uuid5(NAMESPACE_URL, "family-portrait/childhood/old_backpack/" + name).hex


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
    dest = f"OldBackpack-{part}.mat"
    text = (MODELS / src).read_text().replace(f"Distortion-{part}", f"OldBackpack-{part}")
    color = "{r: %.4f, g: %.4f, b: %.4f, a: 1}" % rgb
    text = re.sub(r"(_BaseColor: |(?<= )_Color: )\{[^}]+\}", lambda m: m[1]+color, text)
    write_asset(MODELS / dest, text)
    return copy_meta(src, dest)


def icon():
    # Frayed canvas pack, leather lash tabs and a crooked repair patch.
    im = Image.new("RGBA", (256, 256))
    d = ImageDraw.Draw(im)
    d.arc((87,27,157,86),176,360,fill="#423126",width=15)
    outline = [(65,68),(90,49),(137,48),(167,63),(187,112),(193,193),
               (177,219),(74,226),(49,204),(47,133)]
    d.polygon([(x+5,y+7) for x,y in outline], fill="#282824")
    d.polygon(outline,fill="#736f55",outline="#d5bf89",width=5)
    d.polygon([(63,75),(91,58),(141,55),(168,71),(173,120),(151,137),(75,133),(57,108)],
              fill="#8b8262",outline="#534939",width=5)
    d.polygon([(72,153),(159,146),(172,166),(169,200),(76,207),(60,186)],
              fill="#645c42",outline="#ae9c70",width=4)
    for x in (93,144):
        d.line((x,72,x+4,157),fill="#5d4834",width=12)
        d.rounded_rectangle((x-5,118,x+14,139),radius=4,outline="#c4b58a",width=4)
    d.polygon([(114,163),(157,155),(158,183),(118,189)],fill="#986958",outline="#4c3b33",width=3)
    for x in range(120,156,6):
        d.line((x,164,x+2,166),fill="#cca88d",width=2)
    rng = random.Random(261)
    for _ in range(230):
        x,y = rng.randrange(46,195),rng.randrange(49,224)
        if im.getpixel((x,y))[3]:
            d.point((x,y),fill=rng.choice(["#91896b","#5e5e48","#a69a73"]))
    im.resize((128,128),Image.Resampling.LANCZOS).save(MODELS / "OldBackpack-stamp.png")
    return copy_meta("Distortion-stamp.png", "OldBackpack-stamp.png")


def prefab():
    palette = {part: inherited_material(part) for part in ["Rubber","Steel","Paper","Lamp"]}
    palette["Cabinet"] = material("Cabinet",(.40,.38,.27))
    palette["Oxide"] = material("Oxide",(.34,.23,.17))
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

    part("Scuffed packed canvas",(0,-.013,-.009),(.46,.51,.25),"Cabinet")
    part("Pinched canvas shoulder left",(-.185,.186,.012),(.143,.153,.22),"Cabinet",rotation=(0,0,.235,.972))
    part("Pinched canvas shoulder right",(.185,.186,.012),(.143,.153,.22),"Cabinet",rotation=(0,0,-.235,.972))
    part("Canvas bottom reinforcement",(0,-.236,.003),(.458,.082,.256),"Oxide")
    part("Sagging flap",(0,.121,.121),(.463,.225,.070),"Cabinet",rotation=(0,0,-.025,.9997))
    part("Buttoned front pocket",(.004,-.126,.135),(.396,.193,.085),"Cabinet",rotation=(0,0,.034,.9994))
    part("Crooked repaired patch",(.092,-.129,.185),(.152,.091,.012),"Paper",rotation=(0,0,.09,.996))
    part("Webbing haul handle",(0,.273,-.033),(.177,.035,.048),"Oxide")
    for x in (-.11,.11):
        part("Leather flap strap "+str(x),(x,.069,.174),(.042,.206,.029),"Oxide")
        part("Oxidized buckle "+str(x),(x,.020,.193),(.073,.057,.014),"Steel")
        part("Buckle opening "+str(x),(x,.020,.202),(.040,.027,.009),"Rubber")
        part("Curved worn shoulder strap "+str(x),(x,-.011,-.163),(.065,.388,.058),"Oxide",rotation=(.052,0,.03,.998))
    for j in range(4):
        part(f"Thread repair {j}",(.044+j*.029,-.086,.199),(.018,.006,.007),"Rubber")

    blocks[root] = (1,blocks[root][1].replace("m_Name: Distortion","m_Name: OldBackpack"))
    tag,s=blocks[pickup]
    s=s[:s.index("  itemId:")]+(
        '  itemId: old_backpack\n  title: "Старый рюкзак"\n'
        '  description: "Возвращает до 0,5 ОЗ за обычную зачистку. На Hard — за каждую вторую"\n'
        f'  icon: {{fileID: 21300000, guid: {sprite}, type: 3}}\n'
    )
    blocks[pickup]=(tag,s)
    tag,s=blocks[visual_transform]
    s=re.sub(r"(?ms)^  m_Children:\n.*?(?=^  m_Father:)",
        "  m_Children:\n"+"".join(f"  - {{fileID: {i}}}\n" for t,i,_ in built if t==4),s)
    blocks[visual_transform]=(tag,s)
    output= [(tag,i,s) for i,(tag,s) in blocks.items() if i in kept]+built
    write_asset(MODELS/"OldBackpack.prefab", head+"".join(f"--- !u!{tag} &{i}\n{s}" for tag,i,s in output))
    guid=copy_meta("Distortion.prefab","OldBackpack.prefab")
    print(f"  old_backpack: {{fileID: {pickup}, guid: {guid}, type: 3}}")


if __name__=="__main__":
    prefab()
