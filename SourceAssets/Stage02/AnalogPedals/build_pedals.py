#!/usr/bin/env python3
"""Build the two original editable analog pedal pickups and their inventory stamps."""
from pathlib import Path
import random
from math import cos, radians, sin
import re
from uuid import NAMESPACE_URL, uuid5

from PIL import Image, ImageDraw
from keepsakes import EXTRA, model as keepsake_model, icon as keepsake_icon

ROOT = Path(__file__).resolve().parents[3]
MODELS = ROOT / "Assets/_Game/Art/Models/ChildhoodRewards"


def key(name):
    return uuid5(NAMESPACE_URL, "family-portrait/childhood/analog-pedals/" + name).hex


def write_asset(path, text):
    path.write_text(re.sub(r"[ \t]+(?=\n)", "", text))


def copy_meta(source, dest):
    meta = (MODELS / (source + ".meta")).read_text()
    meta = re.sub(r"(?m)^guid: \w+", "guid: " + key(dest), meta)
    write_asset(MODELS / (dest + ".meta"), meta)
    return key(dest)


def inherited_material(part):
    return re.search(r"guid: (\w+)", (MODELS / f"Distortion-{part}.mat.meta").read_text())[1]


def material(model, part, rgb):
    src = f"Distortion-{part}.mat"
    dest = f"{model}-{part}.mat"
    text = (MODELS / src).read_text().replace(f"Distortion-{part}", f"{model}-{part}")
    color = "{r: %.4f, g: %.4f, b: %.4f, a: 1}" % rgb
    text = re.sub(r"(_BaseColor: |(?<= )_Color: )\{[^}]+\}", lambda m: m[1]+color, text)
    write_asset(MODELS / dest, text)
    return copy_meta(src, dest)


def icon(model):
    fuzz = model == "Fuzz"
    im = Image.new("RGBA", (256, 256))
    d = ImageDraw.Draw(im)
    if model in EXTRA:
        keepsake_icon(model,d)
    elif model == "BrokenJaw":
        outline = [(41,119),(49,72),(77,60),(97,79),(99,111),(111,137),
                   (144,141),(156,125),(172,119),(181,70),(207,55),(226,76),
                   (220,139),(190,178),(152,199),(101,198),(65,180)]
        d.polygon([(x+5,y+7) for x,y in outline], fill="#302b27")
        d.polygon(outline,fill="#b68e82",outline="#55443d",width=7)
        for x,y in [(60,86),(75,96),(82,122),(99,149),(122,162),(148,156),(194,96),(205,76)]:
            d.rounded_rectangle((x-8,y-10,x+8,y+7),radius=4,fill="#dcccaa",outline="#79653c",width=2)
        d.line([(147,136),(139,153),(150,171),(144,189)], fill="#3c302c",width=5)
    elif model == "UnstableFrequency":
        d.polygon([(64,97),(89,73),(172,77),(192,99),(187,132),(170,151),(140,153),
                   (142,219),(117,231),(105,218),(108,151),(77,145),(62,126)],
                  fill="#524b33",outline="#28251e",width=6)
        for coords in [[(85,107),(79,45),(86,32),(99,32),(105,102)],
                       [(161,105),(176,65),(189,55),(194,61),(186,102),(169,121)]]:
            d.line(coords,fill="#c9b57a",width=14,joint="curve")
        d.line([(74,121),(93,132),(142,137),(175,121)],fill="#d5aa4e",width=5)
        d.line([(93,175),(108,166),(126,186),(144,168),(164,178)],fill="#a39364",width=5)
    elif model == "UnsentMessage":
        d.rounded_rectangle((64,46,194,225),radius=17,fill="#302a29",outline="#151413",width=7)
        d.rounded_rectangle((62,38,190,215),radius=17,fill="#6a6255",outline="#302b28",width=6)
        d.polygon([(76,54),(177,55),(178,125),(74,125)],fill="#98a388",outline="#313932",width=6)
        d.line([(107,74),(121,83),(114,98),(132,106)],fill="#d2dcc3",width=3)
        for x in (94,118,144):
            d.rectangle((x,104,x+6,111),fill="#3e4a3e")
        for y in (144,166,188):
            for x in (80,112,144):
                d.rounded_rectangle((x,y,x+22,y+12),radius=3,fill="#443c38")
    elif model == "NotGoodEnough":
        d.polygon([(47,45),(205,36),(223,189),(194,219),(56,230)], fill="#473d38")
        d.polygon([(36,35),(199,27),(217,182),(187,212),(47,221)],
                  fill="#d2b88e",outline="#5e4d3e",width=6)
        d.line([(56,72),(164,65)],fill="#665e4e",width=5)
        for y in (99,116,132,153,167,182):
            d.line([(58,y),(176-(y%4)*7,y-7)],fill="#91806a",width=3)
        d.ellipse((111,88,195,147),outline="#963d38",width=6)
        d.line([(122,137),(181,98)],fill="#963d38",width=5)
        d.polygon([(187,182),(217,182),(187,212)],fill="#ad8c68")
    elif model == "WhiteNoise":
        d.line([(147,86),(173,40),(185,29),(198,30)], fill="#aaa498", width=9, joint="curve")
        d.rounded_rectangle((38,83,205,192), radius=13, fill="#46494f",outline="#2a2a31",width=7)
        d.rounded_rectangle((48,92,193,142), radius=7, fill="#8b9196",outline="#3a414c",width=5)
        for i in range(10):
            x=56+i*14
            d.line([(x,101),(x,110+3*(i%3))],fill="#474f58",width=3)
        d.line([(59,130),(75,128),(89,134),(103,121),(115,130),(137,125),(153,135),(174,126)],
               fill="#d2d3cb",width=4)
        for i in range(4):
            d.line([(63,151+8*i),(148,151+8*i)],fill="#20252c",width=4)
        d.ellipse((157,151,179,174),fill="#674f40",outline="#212029",width=4)
    elif model == "ScreamingInside":
        d.rounded_rectangle((72,68,185,210),radius=29,fill="#534446",outline="#30282c",width=7)
        d.polygon([(76,113),(85,94),(169,101),(179,171),(163,197),(97,198),(75,175)],
                  fill="#8c6067",outline="#45373b",width=5)
        d.rounded_rectangle((83,55,175,88),radius=8,fill="#a78958",outline="#635132",width=6)
        d.line([(95,128),(147,118),(160,133),(158,158),(142,169),(107,169),(100,157),(113,143),(136,143)],
               fill="#dfb1a2",width=6,joint="curve")
        d.line([(145,98),(153,114),(142,128)],fill="#b38284",width=3)
    else:
        draw_pedal_icon(d, fuzz)
    rng = random.Random(sum(map(ord, model)))
    for _ in range(90):
        x,y = rng.randrange(45,204),rng.randrange(53,195)
        if im.getpixel((x,y))[3]:
            d.point((x,y),fill=rng.choice(["#aa8884","#4a3e41","#a88067"]))
    im.resize((128,128),Image.Resampling.LANCZOS).save(MODELS / f"{model}-stamp.png")
    return copy_meta("Distortion-stamp.png", f"{model}-stamp.png")


def draw_pedal_icon(d, fuzz):
    d.polygon([(49,62),(145,40),(214,83),(213,185),(122,223),(48,180)],
              fill="#302b2f", outline="#161316", width=8)
    d.polygon([(44,57),(145,34),(209,77),(209,172),(121,209),(43,167)],
              fill="#685570" if fuzz else "#764837", outline="#242027", width=6)
    d.line([(46,65),(143,42),(201,80)], fill="#ba98bc" if fuzz else "#ce8e60", width=6)
    if fuzz:
        for x,y in [(98,79),(155,69)]:
            d.ellipse((x-19,y-13,x+19,y+13), fill="#29242d", outline="#b9a2c2", width=4)
            d.line([(x,y-8),(x+8,y+3)], fill="#ebcfab", width=3)
        d.line([(66,140),(88,134),(103,107),(123,151),(141,113),(168,131),(184,117)],
               fill="#dbc2d2", width=8)
        d.ellipse((132,149,164,173), fill="#8f766c", outline="#322833", width=6)
        d.rectangle((66,160,103,170), fill="#795249")
    else:
        d.polygon([(68,102),(158,75),(188,94),(182,138),(90,168),(64,147)],
                  fill="#27242a", outline="#3d3130", width=5)
        for i in range(5):
            d.line([(75,109+i*9),(166,84+i*9)], fill="#665658", width=4)
        d.line([(121,123),(149,101),(149,140),(121,129),(106,131),(106,117),(121,115)],
               fill="#e2bb90", width=5)
        d.line([(158,109),(177,129)], fill="#f3c7a0", width=6)
        d.ellipse((96,170,113,183), fill="#c46149", outline="#2a1e22", width=4)


def prefab(model, item_id, title, description):
    fuzz = model == "Fuzz"
    palette = {part: inherited_material(part) for part in ["Rubber","Steel","Paper","Lamp"]}
    case, accent = {
        "Fuzz": ((.27,.18,.35),(.56,.39,.59)),
        "Mute": ((.49,.245,.144),(.73,.43,.237)),
        "BrokenJaw": ((.50,.28,.24),(.89,.82,.59)),
        "UnstableFrequency": ((.35,.32,.16),(.72,.60,.28)),
        "UnsentMessage": ((.32,.29,.26),(.60,.66,.48)),
        "NotGoodEnough": ((.65,.50,.31),(.53,.15,.13)),
        "WhiteNoise": ((.24,.26,.31),(.66,.68,.67)),
        "ScreamingInside": ((.41,.25,.29),(.69,.46,.49)),
        **{name: (x[3], x[4]) for name,x in EXTRA.items()},
    }[model]
    palette["Cabinet"] = material(model,"Cabinet",case)
    palette["Oxide"] = material(model,"Oxide",accent)
    sprite = icon(model)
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

    if model in EXTRA:
        keepsake_model(model,part)
    elif fuzz:
        part("Folded purple enclosure",(0,-.045,0),(.49,.39,.205),"Cabinet")
        part("Rolled left cheek",(-.251,-.044,.006),(.029,.386,.216),"Oxide")
        part("Rolled right cheek",(.251,-.044,.006),(.029,.386,.216),"Oxide")
        part("Overstamped brushed plate",(0,.051,.108),(.428,.171,.025),"Oxide")
        for idx,x in enumerate((-.111,.111)):
            part(f"Steel drive bushing {idx}",(x,.099,.134),(.107,.022,.107),"Steel",True)
            part(f"Scuffed Bakelite dial {idx}",(x,.099,.162),(.089,.035,.089),"Rubber",True)
            part(f"White pointer {idx}",(x+.016,.114,.203),(.020,.016,.005),"Paper")
        part("Old footswitch plate",(.018,-.131,.109),(.459,.134,.026),"Rubber")
        part("Footswitch collar",(.027,-.116,.143),(.101,.020,.101),"Steel",True)
        part("Footswitch cap",(.027,-.116,.171),(.063,.025,.063),"Steel",True)
        part("Amber blown diode",(-.149,-.109,.145),(.027,.011,.027),"Lamp",True)
        for i,(x,y,angle) in enumerate(((-.16,-.023,8),(-.116,-.014,54),(-.075,-.014,-55),(-.031,-.018,34),
                                         (.013,-.012,-24),(.060,-.023,0),(.095,-.016,25))):
            a=radians(angle)*.5
            part(f"Silkscreen trace {i}",(x,y,.11),(.048,.011,.006),"Paper",rotation=(0,0,sin(a),cos(a)))
        part("Crushed patch plug",(.302,.036,.009),(.14,.059,.059),"Steel",True,rotation=(.5,.5,.5,.5))
        part("Ripped cable end",(.388,.036,.009),(.073,.035,.036),"Rubber",rotation=(0,0,.1045,.9945))
    elif model == "Mute":
        part("Bent rust-red bottom case",(0,-.044,0),(.57,.39,.193),"Cabinet")
        part("Cast tread hinge",(0,.127,.067),(.513,.051,.123),"Steel")
        part("Pressed foot tread",(0,.017,.127),(.484,.245,.067),"Rubber",rotation=(.105,0,0,.9945))
        for i in range(6):
            part(f"Raised non-slip tread {i}",(0,.110-i*.037,.176-i*.007),(.407,.012,.014),"Steel",
                 rotation=(.105,0,0,.9945))
        part("Red fuse recess",(-.185,-.152,.105),(.081,.051,.019),"Rubber")
        part("Orange status bead",(-.185,-.155,.123),(.030,.010,.030),"Lamp",True)
        part("Chipped matte identification plate",(.058,-.154,.114),(.213,.037,.009),"Paper",
             rotation=(0,0,-.055,.998))
        part("First impact mark",(.139,-.143,.127),(.041,.009,.009),"Oxide",rotation=(0,0,.319,.948))
        part("Second impact mark",(.156,-.162,.125),(.033,.009,.009),"Oxide",rotation=(0,0,-.182,.983))
        part("Empty output collar",(-.298,.062,.015),(.060,.066,.059),"Steel",True,rotation=(.5,.5,.5,.5))
        part("Bakelite ring in collar",(-.324,.062,.015),(.034,.031,.034),"Rubber",True,rotation=(.5,.5,.5,.5))
    elif model == "BrokenJaw":
        # Bent vintage wind-up denture jaw with a missing tooth and split mouth guard.
        rim=[(-.25,.04,-.103,-33),(-.21,-.019,-.034,-29),(-.155,-.071,.041,-19),
             (-.077,-.103,.084,-6),(.01,-.106,.084,8),(.158,-.074,.042,22),
             (.219,-.020,-.022,30),(.261,.034,-.096,38)]
        for i,(x,y,z,angle) in enumerate(rim):
            a=radians(angle)*.5
            part(f"Cracked gum segment {i}",(x,y,z),(.102,.062,.105),"Cabinet",rotation=(0,0,sin(a),cos(a)))
            if i != 4:
                part(f"Aged porcelain tooth {i}",(x,y+.050,z),(.065,.065,.067),"Oxide")
        for x in (-.258,.260):
            part("Spring hinge",(x,.086,-.113),(.066,.030,.066),"Steel",True)
        part("Snapped spring",(.054,-.135,.045),(.120,.023,.023),"Steel",rotation=(0,0,.24,.971))
        part("Lead repair staple",(-.145,-.101,.104),(.077,.023,.015),"Steel",rotation=(0,0,-.17,.985))
        part("Rubber wind-up stump",(.15,-.120,-.067),(.13,.050,.075),"Rubber")
    elif model == "UnstableFrequency":
        # Crooked prongs with a portable Bakelite calibration block.
        part("Calibrator base",(0,-.143,0),(.46,.22,.21),"Cabinet")
        part("Dark calibration face",(0,-.134,.115),(.419,.174,.025),"Rubber")
        part("Scale strip",(0,-.103,.134),(.278,.033,.014),"Oxide")
        for i in range(7):
            part(f"Frequency tick {i}",(-.103+i*.035,-.106,.144),(.006,.026,.004),"Paper")
        part("Fault lamp",(.156,-.142,.137),(.027,.014,.028),"Lamp",True)
        part("Brass fork stem",(0,.013,.024),(.061,.192,.054),"Oxide")
        part("Steel bridge",(0,.114,.024),(.260,.065,.055),"Steel")
        part("Straight fork tine",(-.113,.211,.024),(.046,.203,.053),"Oxide")
        part("Bent fork lower tine",(.114,.162,.024),(.051,.117,.056),"Oxide",rotation=(0,0,-.17,.986))
        part("Hooked fork tip",(.169,.244,.024),(.045,.100,.054),"Steel",rotation=(0,0,-.33,.944))
        part("Loose insulating shim",(.239,-.105,.013),(.072,.070,.080),"Rubber",rotation=(0,0,.198,.980))

    elif model == "UnsentMessage":
        part("Softened handset shell",(0,-.013,0),(.337,.559,.162),"Cabinet")
        part("Gasket around old LCD",(0,.099,.082),(.277,.209,.029),"Rubber")
        part("Green unlit pixel display",(0,.100,.102),(.243,.177,.015),"Oxide")
        for i in range(3):
            part(f"Unsent message glyph {i}",(-.073+i*.045,.072,.113),(.015,.016,.005),"Rubber")
        part("Long screen hairline",(.018,.138,.113),(.072,.007,.004),"Paper",rotation=(0,0,.49,.872))
        part("Short screen hairline",(.045,.109,.114),(.039,.005,.004),"Paper",rotation=(0,0,.12,.993))
        for y in (-.039,-.102,-.165,-.226):
            for x in (-.087,0,.087):
                part("Raised soft rubber key",(x,y,.094),(.065,.033,.026),"Rubber")
        part("Broken speaker grille",(0,.233,.084),(.121,.014,.017),"Steel")
        part("Worn carrying loop",(.123,.263,-.019),(.064,.102,.056),"Steel")
    elif model == "NotGoodEnough":
        part("Notebook spine",(-.205,-.002,-.021),(.071,.493,.063),"Cabinet")
        part("Folded grading sheet",(0,-.016,0),(.409,.482,.035),"Paper",rotation=(0,0,.064,.998))
        part("Curled lower edge",(.118,-.209,.013),(.148,.095,.023),"Cabinet",rotation=(0,0,.115,.993))
        part("Dark name line",(-.084,.146,.028),(.156,.012,.006),"Rubber",rotation=(0,0,.045,.999))
        for i,w in enumerate((.234,.252,.219,.248,.179,.214)):
            part(f"School ruled line {i}",(-.035,.089-i*.043,.025),(w,.009,.006),"Cabinet",
                 rotation=(0,0,.055,.998))
        for i,(x,y,angle) in enumerate(((.042,.031,30),(.086,.048,9),(.128,.034,-44),(.132,-.010,-86),
                                        (.095,-.038,-18),(.052,-.030,25),(.042,-.005,77))):
            a=radians(angle)*.5
            part(f"Red grading circle {i}",(x,y,.031),(.058,.011,.005),"Oxide",rotation=(0,0,sin(a),cos(a)))
        part("Red pencil slash",(.091,.011,.034),(.139,.011,.005),"Oxide",rotation=(0,0,.4,.916))

    elif model == "WhiteNoise":
        part("Tarnished radio shell",(0,-.013,0),(.53,.327,.195),"Cabinet")
        part("Raised speaker grille",(0,-.064,.101),(.426,.143,.025),"Rubber")
        for i in range(6):
            part(f"Speaker louver {i}",(-.025,-.111+i*.018,.119),(.323,.009,.009),"Steel")
        part("Silver scale bezel",(0,.080,.110),(.439,.087,.030),"Oxide")
        for i in range(8):
            part(f"Tuner scale mark {i}",(-.159+i*.044,.079,.130),
                 (.006,.019 if i%2 else .033,.006),"Rubber")
        part("Detached pointer",(.092,.077,.136),(.012,.050,.006),"Oxide",rotation=(0,0,.375,.927))
        part("Side dial",(.249,.028,-.010),(.059,.020,.057),"Rubber",True,rotation=(.5,.5,.5,.5))
        part("Antenna hinge",(.151,.169,.003),(.056,.026,.057),"Steel",True)
        part("Folded telescopic antenna",(.212,.218,.001),(.147,.022,.023),"Steel",rotation=(0,0,.370,.929))
        part("Bent stub",(.282,.299,.001),(.082,.017,.017),"Steel",rotation=(0,0,.633,.774))
        part("Missing battery cover",(-.124,-.040,-.103),(.177,.120,.018),"Rubber")
    else:
        # A medicine jar with its throat corked and a paper swirl trapped under twine.
        part("Dusty plum jar",(0,-.035,0),(.277,.394,.277),"Cabinet",True)
        part("Rounded jar shoulder",(0,.125,0),(.250,.097,.252),"Oxide",True)
        part("Darker jar bottom",(0,-.202,0),(.269,.032,.272),"Cabinet",True)
        part("Bottle neck",(0,.186,0),(.153,.105,.155),"Cabinet",True)
        part("Paper seal",(0,.235,0),(.177,.026,.177),"Paper",True)
        part("Dark cork",(0,.257,0),(.136,.032,.136),"Steel",True)
        part("Fraying knot",(.067,.183,.092),(.080,.035,.040),"Paper",rotation=(0,0,.420,.908))
        spiral=[(-.074,.042,0),(-.045,.055,12),(.010,.060,-14),(.056,.030,-39),(.067,-.013,-80),
                (.041,-.052,19),(-.012,-.056,4),(-.053,-.033,35),(-.023,-.010,-12),(.013,-.012,-6)]
        for i,(x,y,angle) in enumerate(spiral):
            a=radians(angle)*.5
            part(f"Scratch spiral {i}",(x,y,.131),(.055,.007,.006),"Oxide",rotation=(0,0,sin(a),cos(a)))
        part("Loose cloth tail",(.123,.130,.086),(.023,.132,.018),"Paper",rotation=(0,0,.32,.948))

    blocks[root] = (1,blocks[root][1].replace("m_Name: Distortion",f"m_Name: {model}"))
    tag,s=blocks[pickup]
    s=s[:s.index("  itemId:")]+(
        f'  itemId: {item_id}\n  title: "{title}"\n'
        f'  description: "{description}"\n'
        f'  icon: {{fileID: 21300000, guid: {sprite}, type: 3}}\n'
    )
    blocks[pickup]=(tag,s)
    tag,s=blocks[visual_transform]
    s=re.sub(r"(?ms)^  m_Children:\n.*?(?=^  m_Father:)",
        "  m_Children:\n"+"".join(f"  - {{fileID: {i}}}\n" for t,i,_ in built if t==4),s)
    blocks[visual_transform]=(tag,s)
    output= [(tag,i,s) for i,(tag,s) in blocks.items() if i in kept]+built
    write_asset(MODELS/f"{model}.prefab", head+"".join(f"--- !u!{tag} &{i}\n{s}" for tag,i,s in output))
    guid=copy_meta("Distortion.prefab",f"{model}.prefab")
    print(f"  {item_id}: {{fileID: {pickup}, guid: {guid}, type: 3}}")


def face_mark(jaw=False):
    art = MODELS.parent / "AdamMutations"
    source = art / "DistortionJawTape.prefab"
    text = source.read_text()
    head, body = text.split("--- !u!",1)
    blocks = [(int(m[1]),m[2],m[3]) for m in re.finditer(
        r"(?ms)^--- !u!(\d+) &(\d+)\n(.*?)(?=^--- !u!|\Z)", "--- !u!"+body)]
    retained = set()
    name = "BrokenJawBrace" if jaw else "FuzzCharcoalMark"
    rename = {"DistortionJawTape":name, "Cheek tape":"Band along lower cheek" if jaw else "Matte trace",
              "Stitch above jaw":"Jaw end bracket" if jaw else "Broken edge"}
    for kind, ident, data in blocks:
        if kind == 1 and any(f"\n  m_Name: {name}\n" in data for name in rename):
            retained.update([ident, *re.findall(r"component: \{fileID: (\d+)\}",data)])
    graphite = re.search(r"guid: (\w+)",(art/"Graphite.mat.meta").read_text())[1]
    worn = re.search(r"guid: (\w+)",(art/"Abraded tape.mat.meta").read_text())[1] if jaw else graphite
    result = []
    for kind, ident, data in blocks:
        if ident not in retained:
            continue
        if kind == 1:
            for a,b in rename.items():
                data = data.replace(f"m_Name: {a}\n", f"m_Name: {b}\n")
        if kind == 4:
            data = re.sub(r"(?m)^  - \{fileID: (\d+)\}\n",
                          lambda match: match[0] if match[1] in retained else "",data)
            # Reuse the checked-in face mount and keep the marks much thinner than tape.
            data = data.replace("{x: 0.041, y: 0.087, z: 0.015}",
                                "{x: 0.035, y: 0.096, z: 0.010}" if jaw else "{x: 0.023, y: 0.055, z: 0.005}")
            data = data.replace("{x: 0.028, y: 0.012, z: 0.007}",
                                "{x: 0.036, y: 0.018, z: 0.009}" if jaw else "{x: 0.018, y: 0.009, z: 0.004}")
            if jaw:
                data = data.replace("{x: -0.006, y: 0.009, z: 0}", "{x: -0.006, y: -0.012, z: 0.003}")
        if kind == 23:
            data = re.sub(r"(fileID: 2100000, guid: )\w+",lambda match: match[1]+(worn if ident=="637392744182538345" else graphite),data)
        result.append(f"--- !u!{kind} &{ident}\n{data}")
    dst = f"{name}.prefab"
    write_asset(art/dst,head+"".join(result))
    write_asset(art/(dst+".meta"), re.sub(r"(?m)^guid: \w+", "guid: " + key(dst),
                                          (art/(source.name+".meta")).read_text()))


if __name__=="__main__":
    prefab("Fuzz", "fuzz", "Фузз", "+15% к урону. Каждая волна меняет размер и слегка отклоняется")
    prefab("Mute", "mute", "Мьют", "+80% к урону, +26% к отбросу. Темп атаки ниже на 42%")
    prefab("BrokenJaw", "broken_jaw", "Сломанная челюсть", "Крик на 50% шире, но теряет 30% дальности")
    prefab("UnstableFrequency", "unstable_frequency", "Нестабильная частота", "Крик петляет. При первом ударе о стену от основной волны расходятся две боковые по 45% урона")
    prefab("UnsentMessage", "unsent_message", "Неотправленное сообщение", "Отпусти атаку на 1,8 с: следующий крик на 55% сильнее")
    prefab("NotGoodEnough", "not_good_enough", "Недостаточно хорош", "При трети здоровья или ниже: +25% к урону и +12% к темпу атаки")
    prefab("WhiteNoise", "white_noise", "Белый шум", "Каждые 4,5 с боя крик даёт 6 малых волн. С «Криком внутри» они могут выйти раньше")
    prefab("ScreamingInside", "screaming_inside", "Крик внутри", "За 1 потерянное ОЗ следующий крик получает +20% урона, до +60%. С «Белым шумом» гасит снаряды рядом")
    for name,(item_id,title,description,_,__) in EXTRA.items():
        prefab(name,item_id,title,description)
    face_mark()
    face_mark(jaw=True)
