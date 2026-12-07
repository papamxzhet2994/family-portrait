#!/usr/bin/env python3
"""Author the Resonance pedal prefab from Unity's native editable box/dial blocks."""
from pathlib import Path
import random
import re
from uuid import NAMESPACE_URL, uuid5

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[3]
MODELS = ROOT / "Assets/_Game/Art/Models/ChildhoodRewards"


def key(name):
    return uuid5(NAMESPACE_URL, "family-portrait/childhood/resonance/" + name).hex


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
    dest = f"Resonance-{part}.mat"
    text = (MODELS / src).read_text().replace(f"Distortion-{part}", f"Resonance-{part}")
    color = "{r: %.4f, g: %.4f, b: %.4f, a: 1}" % rgb
    text = re.sub(r"(_BaseColor: |(?<= )_Color: )\{[^}]+\}", lambda m: m[1]+color, text)
    write_asset(MODELS / dest, text)
    return copy_meta(src, dest)


def icon():
    # Brass tuning fork on the lid of a worn school-lab case.
    im = Image.new("RGBA", (256, 256))
    d = ImageDraw.Draw(im)
    d.polygon([(29,149),(178,113),(237,154),(235,192),(78,234),(24,198)], fill="#22231f")
    d.polygon([(24,141),(174,109),(228,143),(225,179),(72,217),(19,185)], fill="#685041", outline="#c1ab79", width=5)
    d.polygon([(28,145),(174,115),(215,141),(71,178)], fill="#816a4d")
    d.polygon([(130,175),(158,168),(157,185),(127,192)], fill="#bfb187", outline="#393227", width=3)
    d.polygon([(35,166),(44,173),(44,205),(34,200)], fill="#443329")
    pts=[(101,163),(134,130),(117,106),(72,67),(60,50),(68,41),(80,48),(94,66),(131,100),
         (148,110),(160,103),(154,83),(116,37),(110,23),(121,16),(135,25),(178,78),(184,104),(169,126),
         (150,132),(113,171),(103,173)]
    d.polygon(pts, fill="#453e32", outline="#292a25", width=8)
    d.polygon([(x-2,y-5) for x,y in pts], fill="#b69a57", outline="#e3c88a", width=4)
    d.line([(64,46),(90,72),(124,102),(143,116)], fill="#8d713e", width=4)
    d.line([(116,21),(145,56),(170,91),(162,108)], fill="#f3d9a0", width=5)
    d.line([(104,157),(124,138),(146,117)], fill="#f0c484", width=6)
    rng = random.Random(217)
    for _ in range(90):
        x,y = rng.randrange(26,230),rng.randrange(31,218)
        if im.getpixel((x,y))[3]:
            tone=rng.choice(["#a68b66","#69573f","#c4ac75"])
            d.point((x,y),fill=tone)
    im.resize((128,128),Image.Resampling.LANCZOS).save(MODELS / "Resonance-stamp.png")
    return copy_meta("Distortion-stamp.png", "Resonance-stamp.png")


def prefab():
    palette = {part: inherited_material(part) for part in ["Rubber","Steel","Paper","Lamp"]}
    palette["Cabinet"] = material("Cabinet",(.32,.23,.16))
    palette["Oxide"] = material("Oxide",(.60,.46,.25))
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

    # Long axis is horizontal so the silhouette reads from the fixed game camera.
    part("Stained oak instrument case", (0,-.153,0),(.66,.16,.37),"Cabinet")
    part("Laid velvet tray", (0,-.068,0),(.60,.026,.32),"Rubber")
    part("Worn brass latch",(.087,-.130,.195),(.092,.055,.025),"Oxide")
    part("Numbered paper strip",(-.105,-.051,.105),(.205,.012,.056),"Paper")
    for x in (-.287,.287):
        part("Brass case foot "+str(x),(x,-.240,.105),(.060,.035,.077),"Steel")
        part("Hinge casing "+str(x),(x,-.113,-.188),(.074,.057,.032),"Steel")
    part("Tuning fork oval grip",(-.172,.006,0),(.245,.047,.049),"Oxide")
    part("Fork lower yoke",(-.055,.006,0),(.060,.047,.162),"Oxide")
    for i,z in enumerate((-.065,.065)):
        part(f"Brass prong {i}",(.102,.006,z),(.278,.045,.051),"Oxide")
        part(f"Rounded prong end {i}",(.242,.006,z),(.052,.020,.051),"Oxide",True,
            rotation=(0,0,0,1))
        part(f"Polished contact face {i}",(.088,.032,z),(.224,.008,.031),"Steel")
    part("Tin pitch plate",(.184,-.052,.124),(.128,.012,.052),"Paper")

    blocks[root] = (1,blocks[root][1].replace("m_Name: Distortion","m_Name: Resonance"))
    tag,s=blocks[pickup]
    s=s[:s.index("  itemId:")]+(
        '  itemId: resonance\n  title: "Резонанс"\n'
        '  description: "Передаёт 45% нанесённого криком урона одному соседнему врагу"\n'
        f'  icon: {{fileID: 21300000, guid: {sprite}, type: 3}}\n'
    )
    blocks[pickup]=(tag,s)
    tag,s=blocks[visual_transform]
    s=re.sub(r"(?ms)^  m_Children:\n.*?(?=^  m_Father:)",
        "  m_Children:\n"+"".join(f"  - {{fileID: {i}}}\n" for t,i,_ in built if t==4),s)
    blocks[visual_transform]=(tag,s)
    output= [(tag,i,s) for i,(tag,s) in blocks.items() if i in kept]+built
    write_asset(MODELS/"Resonance.prefab", head+"".join(f"--- !u!{tag} &{i}\n{s}" for tag,i,s in output))
    guid=copy_meta("Distortion.prefab","Resonance.prefab")
    print(f"  resonance: {{fileID: {pickup}, guid: {guid}, type: 3}}")


if __name__=="__main__":
    prefab()
