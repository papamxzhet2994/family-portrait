#!/usr/bin/env python3
"""Author the MothersSweater pedal prefab from Unity's native editable box/dial blocks."""
from pathlib import Path
import random
import re
from uuid import NAMESPACE_URL, uuid5

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[3]
MODELS = ROOT / "Assets/_Game/Art/Models/ChildhoodRewards"


def key(name):
    return uuid5(NAMESPACE_URL, "family-portrait/childhood/mothers_sweater/" + name).hex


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
    dest = f"MothersSweater-{part}.mat"
    text = (MODELS / src).read_text().replace(f"Distortion-{part}", f"MothersSweater-{part}")
    color = "{r: %.4f, g: %.4f, b: %.4f, a: 1}" % rgb
    text = re.sub(r"(_BaseColor: |(?<= )_Color: )\{[^}]+\}", lambda m: m[1]+color, text)
    write_asset(MODELS / dest, text)
    return copy_meta(src, dest)


def icon():
    # Faded wool, squared sleeves and a single repaired elbow.
    im = Image.new("RGBA", (256, 256))
    d = ImageDraw.Draw(im)
    outline = [(64,67),(96,49),(113,61),(139,61),(155,47),(190,64),(226,132),(199,152),
               (174,118),(177,207),(156,221),(95,218),(78,205),(82,116),(55,159),(24,144)]
    d.polygon([(x+3,y+8) for x,y in outline], fill="#232520")
    d.polygon(outline,fill="#645d4b",outline="#d5c293",width=5)
    d.polygon([(76,80),(102,57),(114,73),(139,72),(153,55),(180,70),(171,113),
               (171,195),(87,193),(89,114)],fill="#71755e", outline="#393b32",width=4)
    d.arc((98,45,158,92),0,180,fill="#b1a47d",width=10)
    d.line([(89,197),(108,205),(150,205),(169,199)],fill="#a9a27a",width=7)
    d.line([(83,130),(104,120),(123,129),(145,115),(168,127)],fill="#bfb38b",width=6)
    d.line([(87,147),(107,136),(129,147),(148,133),(170,145)],fill="#9a9272",width=5)
    d.polygon([(191,105),(211,122),(200,140),(182,121)],fill="#925a55",outline="#4c3b33",width=3)
    d.line([(188,122),(200,120),(201,131)],fill="#bf9b85",width=3)
    rng = random.Random(801)
    for _ in range(330):
        x,y = rng.randrange(25,226),rng.randrange(47,218)
        if im.getpixel((x,y))[3] and x > 2 and x < 252:
            d.line((x,y,x+1,y+1),fill=rng.choice(["#91896b","#5b604a","#ad9e77"]),width=1)
    im.resize((128,128),Image.Resampling.LANCZOS).save(MODELS / "MothersSweater-stamp.png")
    return copy_meta("Distortion-stamp.png", "MothersSweater-stamp.png")


def prefab():
    palette = {part: inherited_material(part) for part in ["Rubber","Steel","Paper","Lamp"]}
    palette["Cabinet"] = material("Cabinet",(.36,.39,.28))
    palette["Oxide"] = material("Oxide",(.53,.43,.32))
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

    part("Worn folded wool body",(0,-.013,-.009),(.405,.442,.164),"Cabinet")
    part("Soft right shoulder",(.179,.169,.012),(.136,.117,.137),"Cabinet",
        rotation=(0,0,-.166,.986))
    part("Soft left shoulder",(-.179,.169,.012),(.136,.117,.137),"Cabinet",
        rotation=(0,0,.166,.986))
    part("Sleeve folded across body",(-.079,-.027,.092),(.358,.107,.079),"Cabinet",
        rotation=(0,0,-.307,.952))
    part("Second folded sleeve",(.075,.019,.143),(.364,.117,.067),"Cabinet",
        rotation=(0,0,.310,.951))
    part("Ribbed waist band",(0,-.204,.016),(.405,.055,.162),"Oxide")
    part("Stretched scoop neck",(0,.173,.077),(.190,.079,.047),"Rubber")
    part("Rolled neckline left",(-.081,.169,.109),(.080,.041,.045),"Oxide",
        rotation=(0,0,-.307,.952))
    part("Rolled neckline right",(.081,.169,.109),(.080,.041,.045),"Oxide",
        rotation=(0,0,.307,.952))
    part("Mended elbow patch",(.145,.074,.183),(.087,.070,.012),"Oxide",
        rotation=(0,0,.310,.951))
    for j in range(6):
        part(f"Knitted cuff ridge {j}",(-.153+j*.052,-.207,.099),(.015,.042,.008),"Cabinet")
    for j in range(3):
        part(f"Hand-sewn patch stitch {j}",(.124+j*.021,.078,.193),(.012,.009,.006),"Paper")

    blocks[root] = (1,blocks[root][1].replace("m_Name: Distortion","m_Name: MothersSweater"))
    tag,s=blocks[pickup]
    s=s[:s.index("  itemId:")]+(
        '  itemId: mothers_sweater\n  title: "Мамин свитер"\n'
        '  description: "На 22% меньше урона от попаданий, но скорость передвижения на 9% ниже"\n'
        f'  icon: {{fileID: 21300000, guid: {sprite}, type: 3}}\n'
    )
    blocks[pickup]=(tag,s)
    tag,s=blocks[visual_transform]
    s=re.sub(r"(?ms)^  m_Children:\n.*?(?=^  m_Father:)",
        "  m_Children:\n"+"".join(f"  - {{fileID: {i}}}\n" for t,i,_ in built if t==4),s)
    blocks[visual_transform]=(tag,s)
    output= [(tag,i,s) for i,(tag,s) in blocks.items() if i in kept]+built
    write_asset(MODELS/"MothersSweater.prefab", head+"".join(f"--- !u!{tag} &{i}\n{s}" for tag,i,s in output))
    guid=copy_meta("Distortion.prefab","MothersSweater.prefab")
    print(f"  mothers_sweater: {{fileID: {pickup}, guid: {guid}, type: 3}}")


if __name__=="__main__":
    prefab()
