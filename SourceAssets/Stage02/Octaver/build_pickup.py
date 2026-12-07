#!/usr/bin/env python3
"""Author the Octaver pedal prefab from Unity's native editable box/dial blocks."""
from pathlib import Path
import random
import re
from uuid import NAMESPACE_URL, uuid5

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[3]
MODELS = ROOT / "Assets/_Game/Art/Models/ChildhoodRewards"


def key(name):
    return uuid5(NAMESPACE_URL, "family-portrait/childhood/octaver/" + name).hex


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
    dest = f"Octaver-{part}.mat"
    text = (MODELS / src).read_text().replace(f"Distortion-{part}", f"Octaver-{part}")
    color = "{r: %.4f, g: %.4f, b: %.4f, a: 1}" % rgb
    text = re.sub(r"(_BaseColor: |(?<= )_Color: )\{[^}]+\}", lambda m: m[1]+color, text)
    write_asset(MODELS / dest, text)
    return copy_meta(src, dest)


def icon():
    # Silhouette and two descending frequencies remain legible on a small HUD.
    im = Image.new("RGBA", (256, 256))
    d = ImageDraw.Draw(im)
    d.polygon([(49,41),(165,22),(223,74),(210,208),(69,235),(34,200)], fill="#222529")
    d.polygon([(43,36),(164,17),(215,62),(199,192),(63,224),(31,190)], fill="#5a798d", outline="#ccb991", width=5)
    d.polygon([(64,91),(182,69),(176,150),(58,176)], fill="#202830", outline="#92a4a7", width=4)
    for x, y, r in [(84,71,13),(163,55,14)]:
        d.ellipse((x-r,y-r,x+r,y+r), fill="#a2aaa0", outline="#282e30", width=4)
        d.line((x,y-8,x+4,y-2), fill="#394951", width=4)
    d.line([(72,113),(84,102),(98,117),(111,100),(124,113),(141,94),(159,103)],
           fill="#e1be73", width=6, joint="curve")
    d.line([(70,143),(88,134),(103,145),(125,127),(143,134),(160,120)],
           fill="#9abac1", width=7, joint="curve")
    d.polygon([(69,183),(160,163),(175,183),(84,206)], fill="#2b3030", outline="#a29c8c", width=3)
    rng = random.Random(104)
    for _ in range(125):
        x,y = rng.randrange(37,214),rng.randrange(24,222)
        if im.getpixel((x,y))[3] and x > 2 and x < 252:
            d.line((x,y,x+rng.choice([1,2,3]),y), fill=rng.choice(["#789092","#45525a","#c4b799"]),width=1)
    im.resize((128,128),Image.Resampling.LANCZOS).save(MODELS / "Octaver-stamp.png")
    return copy_meta("Distortion-stamp.png", "Octaver-stamp.png")


def prefab():
    palette = {part: inherited_material(part) for part in ["Rubber","Steel","Paper","Lamp"]}
    palette["Cabinet"] = material("Cabinet",(.27,.40,.48))
    palette["Oxide"] = material("Oxide",(.13,.21,.27))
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

    part("Stamped steel case", (0,0,0),(.62,.47,.29),"Cabinet")
    part("Screwed back plate", (0,0,-.139),(.593,.445,.038),"Oxide")
    part("Raised silver rim", (0,.021,.143),(.583,.414,.028),"Steel")
    part("Recessed face plate", (0,.027,.161),(.555,.388,.024),"Oxide")
    part("Slanted grip", (0,-.138,.183),(.52,.130,.036),"Rubber")
    for x in (-.18, -.09, 0, .09, .18):
        part("Moulded rubber rib "+str(x),(x,-.142,.207),(.022,.095,.013),"Oxide")
    for i,x in enumerate((-.171,.171)):
        part(f"Grooved knob {i}",(x,.132,.197),(.090,.022,.090),"Rubber",True)
        part(f"Knob cap {i}",(x,.132,.220),(.058,.008,.058),"Steel",True)
        part(f"Etched index {i}",(x+.008,.144,.228),(.022,.009,.006),"Paper")
    for i,y in enumerate((.036,-.018)):
        part(f"Descending band plate {i}",(0,y,.178),(.293,.043,.018),"Rubber")
        for j in range(6):
            h=((5,8,7,5,4,3) if i==0 else (3,4,5,6,6,5))[j]*.003
            part(f"Signal window {i}-{j}",(-.113+j*.045,y,.192),(.027,h,.012),"Lamp" if i==0 else "Cabinet")
    for i,x in enumerate((-.252,.252)):
        for j,y in enumerate((-.134,.173)):
            part(f"Recess screw {i}-{j}",(x,y,.179),(.026,.005,.026),"Steel",True)
    part("Socket mounting flange",(.325,.063,-.015),(.053,.081,.081),"Steel")
    part("Recessed jack",(.352,.063,-.015),(.019,.046,.046),"Rubber")
    part("Torn masking tape",(.024,-.085,-.163),(.302,.081,.009),"Paper")

    blocks[root] = (1,blocks[root][1].replace("m_Name: Distortion","m_Name: Octaver"))
    tag,s=blocks[pickup]
    s=s[:s.index("  itemId:")]+(
        '  itemId: octaver\n  title: "Октавер"\n'
        '  description: "Крик выпускает вторую, низкую волну. Она летит ближе и сильнее отбрасывает врагов"\n'
        f'  icon: {{fileID: 21300000, guid: {sprite}, type: 3}}\n'
    )
    blocks[pickup]=(tag,s)
    tag,s=blocks[visual_transform]
    s=re.sub(r"(?ms)^  m_Children:\n.*?(?=^  m_Father:)",
        "  m_Children:\n"+"".join(f"  - {{fileID: {i}}}\n" for t,i,_ in built if t==4),s)
    blocks[visual_transform]=(tag,s)
    output= [(tag,i,s) for i,(tag,s) in blocks.items() if i in kept]+built
    write_asset(MODELS/"Octaver.prefab", head+"".join(f"--- !u!{tag} &{i}\n{s}" for tag,i,s in output))
    guid=copy_meta("Distortion.prefab","Octaver.prefab")
    print(f"  octaver: {{fileID: {pickup}, guid: {guid}, type: 3}}")


if __name__=="__main__":
    prefab()
