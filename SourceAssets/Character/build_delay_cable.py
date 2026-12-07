"""Author the reversible Delay headphone attachment from native editable Unity wire pieces."""
from math import sqrt
from pathlib import Path
import re
from uuid import NAMESPACE_URL, uuid5

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / "Assets/_Game/Art/Models/AdamMutations"
PARTS = (
    ("Outer cable", "Oxide insulation", .0085,
     ((.123,.174,-.038),(.159,.153,-.065),(.178,.115,-.056),
      (.177,.076,-.023),(.160,.049,.004),(.135,.063,.029),(.127,.094,.035))),
    ("Short winding", "Graphite", .0065,
     ((.123,.158,-.073),(.153,.138,-.092),(.169,.103,-.081),
      (.166,.074,-.057),(.143,.069,-.041))),
    ("Repair sleeve", "Tarnished nickel", .010,
     ((.175,.101,-.044),(.176,.086,-.031))),
)


def number(n):
    return f"{n:.7f}".rstrip("0").rstrip(".") if abs(n) > 1e-8 else "0"


def q_for_unit_direction(x, y, z):
    length = sqrt(z*z+x*x+(1+y)**2)
    if length <= 1e-8:
        return (1,0,0,0)
    return (z/length,0,-x/length,(1+y)/length)


def box(field, values):
    return "{"+", ".join(f"{axis}: {number(n)}" for axis,n in zip("xyzw",values))+"}"


def build():
    template = ART / "MicResonator.prefab"
    head, body = template.read_text().split("--- !u!",1)
    records = {m[2]:(int(m[1]),m[3]) for m in re.finditer(
        r"(?ms)^--- !u!(\d+) &(\d+)\n(.*?)(?=^--- !u!|\Z)", "--- !u!"+body)}

    def find(name):
        return next(i for i,(tag,s) in records.items() if tag==1 and f"m_Name: {name}\n" in s)

    def components(i):
        return re.findall(r"component: \{fileID: (\d+)\}",records[i][1])

    old_root = find("MicResonator")
    root_id = str(771179724415000000)
    tr_id = str(771179724415000001)
    old_tr, = components(old_root)
    root = records[old_root][1].replace(old_tr,tr_id).replace("MicResonator","DelayHeadphoneWire")
    tr = records[old_tr][1].replace(old_root,root_id)
    for field,v in (("m_LocalPosition",(0,0,0)),("m_LocalRotation",(0,0,0,1)),("m_LocalScale",(1,1,1))):
        tr = re.sub(r"(?m)^(  "+field+r": )\{[^}]+\}",lambda m:m[1]+box(field,v),tr)

    source_wire = find("Red cable 1")
    source_ids = [source_wire,*components(source_wire)]
    blocks = []
    transform_refs = []
    count = 0
    for name, material, width, path in PARTS:
        guid = re.search(r"^guid: (\w+)$",(ART/f"{material}.mat.meta").read_text(),re.M)[1]
        for j,(a,b) in enumerate(zip(path,path[1:]),1):
            delta = [y-x for x,y in zip(a,b)]
            length = sqrt(sum(x*x for x in delta))
            q = q_for_unit_direction(*(z/length for z in delta))
            coords = (
                ("m_LocalPosition",tuple((x+y)*.5 for x,y in zip(a,b))),
                ("m_LocalRotation",q),
                ("m_LocalScale",(width,length*.53,width)))
            base = 771179724415000100 + count*4
            count += 1
            new_ids = [str(base+i) for i in range(4)]
            for old,new in zip(source_ids,new_ids):
                tag,text = records[old]
                for x,y in zip(source_ids,new_ids):
                    text = text.replace(f"{{fileID: {x}}}",f"{{fileID: {y}}}")
                if tag==1:
                    text = text.replace("m_Name: Red cable 1", f"m_Name: {name} {j}")
                elif tag==4:
                    text = text.replace(f"{{fileID: {old_tr}}}",f"{{fileID: {tr_id}}}")
                    for field,value in coords:
                        text = re.sub(r"(?m)^(  "+field+r": )\{[^}]+\}",lambda m:m[1]+box(field,value),text)
                    transform_refs.append(new)
                elif tag==23:
                    text = re.sub(r"(fileID: 2100000, guid: )\w+",lambda m:m[1]+guid,text)
                blocks.append(f"--- !u!{tag} &{new}\n{text}")
    tr = re.sub(r"(?ms)^  m_Children:\n.*?(?=^  m_Father:)",
                "  m_Children:\n"+"".join(f"  - {{fileID: {i}}}\n" for i in transform_refs),tr)
    dst = ART / "DelayHeadphoneWire.prefab"
    content = head+f"--- !u!1 &{root_id}\n{root}--- !u!4 &{tr_id}\n{tr}"+"".join(blocks)
    dst.write_text(re.sub(r"[ \t]+(?=\n)","",content))
    guid = uuid5(NAMESPACE_URL,"family-portrait/adam-mutations/delay-headphone-wire").hex
    meta = template.with_suffix(".prefab.meta").read_text()
    meta = re.sub(r"(?m)^guid: \w+","guid: "+guid,meta)
    dst.with_suffix(".prefab.meta").write_text(re.sub(r"[ \t]+(?=\n)","",meta))
    print(root_id, guid)


if __name__ == "__main__":
    build()
