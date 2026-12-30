"""Generate editable, checked-in Unity prefab hierarchies. Not used in the player.

Use only when regenerating the initial authoring pass; normal edits belong in Unity.
Existing props and the apartment shell remain upstream prefab references.
"""
from pathlib import Path
import hashlib
import io
import json
import math
import random
import re
import subprocess
from PIL import Image, ImageDraw

PROJECT = Path(__file__).resolve().parents[2]
ROOT = PROJECT / "Assets/_Game/Floors/ChildhoodII"
OLD = "Assets/_Game/Floors/ChildhoodI/"
ASSETS = "Assets/_Game/"
HEADER = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n"


def tracked(path):
    existing = PROJECT / path
    if existing.is_file():
        return existing.read_bytes()
    return subprocess.check_output(["git", "show", f"HEAD:{path}"], cwd=PROJECT)


def guid(path):
    return re.search(rb"^guid: (\w{32})$", tracked(path + ".meta"), re.M)[1].decode()


def guid_new(path):
    return hashlib.md5(("FamilyPortrait.ChildhoodII:" + path.relative_to(ROOT).as_posix()).encode()).hexdigest()


def put(rel, data, kind=None):
    path = ROOT / rel
    path.parent.mkdir(parents=True, exist_ok=True)
    for folder in path.parents:
        if folder in ROOT.parents:
            break
        Path(str(folder) + ".meta").write_text(
            f"fileFormatVersion: 2\nguid: {guid_new(folder)}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n"
        )
    if isinstance(data, str):
        path.write_text("\n".join(line.rstrip() for line in data.splitlines()) + "\n", encoding="utf-8")
    else:
        path.write_bytes(data)
    if kind is not None:
        Path(str(path) + ".meta").write_text(f"fileFormatVersion: 2\nguid: {guid_new(path)}\n{kind}")
    return guid_new(path)


def texture(name, mode):
    rng = random.Random(27631 + mode)
    image = Image.new("RGB", (192, 192))
    d = ImageDraw.Draw(image)
    for y in range(192):
        for x in range(192):
            basic = (
                (68, 79, 84) if mode == 0 else
                (124, 132, 127) if mode == 1 else
                (83, 87, 100)
            )
            if mode == 0:
                row = y // 24
                seam = y % 24 in (0, 1) or (x + (row % 3) * 32) % 96 <= 1
                grain = 3.8 * math.sin(y * .88 + math.sin(x * .065) * 1.1)
                wear = -17 if seam else 2.8 * math.sin(row + x * .02)
            elif mode == 1:
                seam = x % 48 <= 1
                grain = 6 * math.cos(x * math.tau / 48) + (y % 48 < 1) * 2
                wear = -13 if seam else 7 * math.sin(x * .043 + y * .065)
            else:
                seam = (x+y) % 24 < 2 or (x-y) % 24 < 2
                grain = 3*math.sin(y*.95 + math.sin(x*.071)) + 6*math.cos((x-y)*.06)
                wear = 13 if seam else 0
            noise = rng.choice((-8,-5,-3,0,1,1,3,5,8)) + grain + wear
            image.putpixel((x,y), tuple(max(0,min(255,round(v+noise))) for v in basic))
    for index in range(48):
        x,y = rng.randrange(2,180),rng.randrange(2,182)
        w,h = rng.randrange(1,11), rng.randrange(1,4)
        if mode == 1 and index % 3 == 0:
            pts = [(x,y),(x+w*2,y+2),(x+w,y+7),(x-2,y+5)]
            d.polygon(pts, fill=rng.choice(((66,79,79),(88,93,90),(143,143,134))))
        else:
            c = rng.choice((39,53,71,91)) + (35 if mode == 1 else 0)
            d.line((x,y,x+w,y+(h if index%4==0 else 0)), fill=(c,c+4,c+7),width=1)
    stream = io.BytesIO()
    image.save(stream, format="PNG", optimize=True)
    return put("Materials/" + name + ".png", stream.getvalue(), """TextureImporter:
  internalIDToNameTable: []
  externalObjects: {}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: 1
  textureSettings:
    serializedVersion: 2
    filterMode: 0
    aniso: 1
    mipBias: 0
    wrapU: 0
    wrapV: 0
    wrapW: 0
  textureType: 0
  textureShape: 1
  maxTextureSize: 256
  textureCompression: 0
  alphaIsTransparency: 0
  isReadable: 0
""")


MAT_SRC = tracked(ASSETS + "Art/Materials/Family Photograph A.mat").decode()
MATPHOTO_A = guid(ASSETS + "Art/Materials/Family Photograph A.mat")
MATPHOTO_B = guid(ASSETS + "Art/Materials/Family Photograph B.mat")


def color(values):
    return "{r: %g, g: %g, b: %g, a: 1}" % tuple(values)


def material(name, tint, tex=None):
    t = MAT_SRC.replace("  m_Name: Family Photograph A\n", f"  m_Name: {name}\n")
    texture_ref = f"{{fileID: 2800000, guid: {tex}, type: 3}}" if tex else "{fileID: 0}"
    t = t.replace("{fileID: 2800000, guid: 4b2468ea837e92e4b8b850521cd6aced, type: 3}", texture_ref)
    t = re.sub(r"- (_BaseColor|_Color): \{[^}]+\}", lambda m:f"- {m[1]}: {color(tint)}", t)
    return put(f"Materials/{name}.mat", t, "NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n")


m = {
    "floor": material("Watermarked parquet",(.91,.97,.99),texture("Watermarked parquet",0)),
    "wall": material("Torn silver wallpaper",(.86,.95,1),texture("Torn silver wallpaper",1)),
    "cloth": material("Moth-eaten rug",(.76,.80,.83),texture("Moth-eaten rug",2)),
    "wood": material("Swollen mahogany",(.256,.211,.203)),
    "rough": material("Bare split wood",(.43,.34,.30)),
    "enamel": material("Faded enamel",(.51,.61,.62)),
    "porcelain": material("Cracked porcelain",(.71,.71,.66)),
    "paper": material("Dead photograph paper",(.61,.55,.44)),
    "rust": material("Rust under paint",(.36,.22,.178)),
    "iron": material("Cold cast iron",(.19,.235,.252)),
    "frost": material("Window silver",(.54,.67,.73)),
    "black": material("Tarnished black",(.128,.14,.146)),
    "photoA": MATPHOTO_A,
    "photoB": MATPHOTO_B,
}

# One prefab variant holds surface refinishing for all new authored rooms. The unchanged shell
# owns Ground/Obstacle layers, passage colliders and four RoomOpening references.
shell_src = tracked(OLD + "Rooms/photographs-wall.prefab").decode()
old_shell_guid = guid(OLD + "Apartment shell.prefab")
blocks = shell_src.split("\n--- ")
shell_block = next(b for b in blocks if f"m_SourcePrefab: {{fileID: 100100000, guid: {old_shell_guid}," in b)
def clean_material_guid(guid_old, replacement, src):
    return src.replace(guid_old, m[replacement])
shell_block = clean_material_guid("7b4bd79acb1c6474f85c90b426609555", "floor", shell_block)
shell_block = clean_material_guid("c08fd6dc6b2bb4a41baa907661b2ab44", "wall", shell_block)
shell_block = shell_block.replace("      value: photographs-wall\n", "      value: Cold apartment shell\n")
shell_block = re.sub(r"    m_AddedGameObjects:\n(?:.*\n){3}", "    m_AddedGameObjects: []\n", shell_block)
shell_root = next(b for b in blocks if b.startswith("!u!4 &4942198616759332015 stripped"))
SHELL_TRANSFORM, SHELL_GO = 4942198616759332015, 9086461140600370541 ^ 8723565475943156387
SHELL_GUID = put("Rooms/Cold apartment shell.prefab", HEADER + "--- " + shell_block + "\n--- " + shell_root + "\n",
                 "PrefabImporter:\n  externalObjects: {}\n")


def vec(values):
    return "{x: %g, y: %g, z: %g}" % tuple(values)


def quat(rx,ry,rz):
    x,y,z = [math.radians(v)/2 for v in (rx,ry,rz)]
    c1,c2,c3 = math.cos(x),math.cos(y),math.cos(z)
    s1,s2,s3 = math.sin(x),math.sin(y),math.sin(z)
    # Unity's euler convention: Z, X, Y.
    return (c2*s1*c3+s2*c1*s3, s2*c1*c3-c2*s1*s3, c2*c1*s3-s2*s1*c3, c2*c1*c3+s2*s1*s3)


TRANS = (0,0,0)
UNIT = (1,1,1)
IDQUAT = (0,0,0,1)


def qr(q):
    return "{x: %.9g, y: %.9g, z: %.9g, w: %.9g}" % tuple(q)


def ustr(value):
    return json.dumps(value, ensure_ascii=True)


def srcids(path):
    src = tracked(path).decode()
    for doc in src.split("\n--- "):
        if doc.startswith("!u!4") and "\n  m_Father: {fileID: 0}\n" in doc:
            tr = int(re.match(r"!u!4 &(-?\d+)", doc)[1])
            go = int(re.search(r"m_GameObject: \{fileID: (-?\d+)\}",doc)[1])
            return tr,go,guid(path)
    raise RuntimeError(f"No root in {path}")


def base(component, ident, go):
    return f"""--- !u!{component[0]} &{ident}
{component[1]}:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
"""


class Room:
    def __init__(self,id):
        self.id=id
        self.n=10000  # local fileIDs may repeat across different assets, never within one.
        self.nodes=[]
        self.docs=[]
        self.root=self.group(id)
        self.nested((SHELL_TRANSFORM, SHELL_GO, SHELL_GUID), "Cold apartment shell")
        self.sets=self.group("Authoring · Distorted furnishings")
        self.debris=self.group("Authoring · Scars and floor traces")

    def alloc(self):
        self.n += 1
        return self.n

    def group(self,name,at=TRANS,r=TRANS,s=UNIT,parent=None,collide=False):
        if parent is None and self.nodes:
            parent=self.root
        g,t=self.alloc(),self.alloc()
        item={"go":g,"tr":t,"name":name,"at":at,"s":s,"r":r,"parent":parent,"layer":8 if collide else 0,"children":[],"components":[t]}
        if parent is not None:
            parent["children"].append(t)
        self.nodes.append(item)
        return item

    def nested(self,src,name,at=TRANS,rot=TRANS,size=UNIT,parent=None):
        target,target_go,ref=src
        parent=parent or self.root
        inst=self.alloc()
        tr=abs(target ^ inst)
        parent["children"].append(tr)
        mods=[]
        def prop(file,key,val):
            mods.append(f"""    - target: {{fileID: {file}, guid: {ref}, type: 3}}
      propertyPath: {key}
      value: {val}
      objectReference: {{fileID: 0}}
""")
        for label, sequence in (("Position",at),("Rotation",quat(*rot)),("Scale",size)):
            for axis,v in zip("xyzw",sequence):
                prop(target, "m_Local"+label+"."+axis, f"{v:.9g}")
        prop(target_go,"m_Name",ustr(name))
        self.docs.append(f"""--- !u!1001 &{inst}
PrefabInstance:
  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_Modification:
    serializedVersion: 3
    m_TransformParent: {{fileID: {parent["tr"]}}}
    m_Modifications:
{''.join(mods)}    m_RemovedComponents: []
    m_RemovedGameObjects: []
    m_AddedGameObjects: []
    m_AddedComponents: []
  m_SourcePrefab: {{fileID: 100100000, guid: {ref}, type: 3}}
--- !u!4 &{tr} stripped
Transform:
  m_CorrespondingSourceObject: {{fileID: {target}, guid: {ref}, type: 3}}
  m_PrefabInstance: {{fileID: {inst}}}
  m_PrefabAsset: {{fileID: 0}}
""")

    def prop(self,key,name,at,rot=TRANS,size=UNIT,parent=None):
        self.nested(srcids(ASSETS+"Prefabs/Environment/Props/"+key+".prefab"), name, at, rot, size,parent or self.sets)

    def cube(self,name,at,size,mat,rot=TRANS,parent=None,collide=False,mesh_guid=None,extra_material=None,material_guids=None):
        n = self.group(name,at,rot,size,parent or self.sets,collide)
        mf,mr=self.alloc(),self.alloc()
        n["components"] += [mf,mr]
        mesh_ref = f"{{fileID: 4300000, guid: {mesh_guid}, type: 2}}" if mesh_guid else "{fileID: 10202, guid: 0000000000000000e000000000000000, type: 0}"
        material_refs = f"  - {{fileID: 2100000, guid: {m[mat]}, type: 2}}\n"
        if extra_material:
            material_refs += f"  - {{fileID: 2100000, guid: {extra_material}, type: 2}}\n"
        if material_guids is not None:
            material_refs = "".join(f"  - {{fileID: 2100000, guid: {g}, type: 2}}\n" for g in material_guids)
        self.docs.append(base((33,"MeshFilter"),mf,n["go"]) + f"  m_Mesh: {mesh_ref}\n")
        self.docs.append(base((23,"MeshRenderer"),mr,n["go"])+f"""  m_Enabled: 1
  m_CastShadows: 1
  m_ReceiveShadows: 1
  m_DynamicOccludee: 1
  m_StaticShadowCaster: 0
  m_MotionVectors: 1
  m_LightProbeUsage: 1
  m_ReflectionProbeUsage: 1
  m_RayTracingMode: 2
  m_RayTraceProcedural: 0
  m_RenderingLayerMask: 1
  m_RendererPriority: 0
  m_Materials:
{material_refs}  m_StaticBatchInfo:
    firstSubMesh: 0
    subMeshCount: 0
  m_StaticBatchRoot: {{fileID: 0}}
  m_ProbeAnchor: {{fileID: 0}}
  m_LightProbeVolumeOverride: {{fileID: 0}}
  m_ScaleInLightmap: 1
  m_ReceiveGI: 1
  m_PreserveUVs: 0
  m_IgnoreNormalsForChartDetection: 0
  m_ImportantGI: 0
  m_StitchLightmapSeams: 0
  m_SelectedEditorRenderState: 3
  m_MinimumChartSize: 4
  m_AutoUVMaxDistance: 0.5
  m_AutoUVMaxAngle: 89
  m_LightmapParameters: {{fileID: 0}}
  m_SortingLayerID: 0
  m_SortingLayer: 0
  m_SortingOrder: 0
  m_AdditionalVertexStreams: {{fileID: 0}}
""")
        if collide:
            box=self.alloc()
            n["components"].append(box)
            self.docs.append(base((65,"BoxCollider"),box,n["go"])+"""  m_Material: {fileID: 0}
  m_IncludeLayers:
    serializedVersion: 2
    m_Bits: 0
  m_ExcludeLayers:
    serializedVersion: 2
    m_Bits: 0
  m_LayerOverridePriority: 0
  m_IsTrigger: 0
  m_ProvidesContacts: 0
  m_Enabled: 1
  serializedVersion: 3
  m_Size: {x: 1, y: 1, z: 1}
  m_Center: {x: 0, y: 0, z: 0}
""")
        return n

    def trace(self,name,a,b,width,color="rough",height=.018):
        dx,dz=b[0]-a[0], b[1]-a[1]
        q=((a[0]+b[0])/2,height,(a[1]+b[1])/2)
        return self.cube(name,q,(math.hypot(dx,dz),.011,width),color,(0,-math.degrees(math.atan2(dz,dx)),0),self.debris)

    def portrait(self,tag,at,size,slant=0,floor=False,alt=False):
        # Portraits sit face-downstage on the north walls; floor portraits are turned up to camera.
        p=self.group(tag,at,(90,0,slant) if floor else (0,0,slant),(size,size,size),self.sets)
        profile_path = ASSETS + "Floors/ChildhoodII/RoomSurfaces/PhotoFrameProfiles/"
        profile = "FrameProfileB" if alt else "FrameProfileA"
        self.cube("Warped dark backing", (0,0,0), (.74,.94,.062), "wood",(0,0,-1),p,
                  mesh_guid=guid(profile_path+profile+".asset"), extra_material=guid(profile_path+profile+".mat"))
        self.cube("Paper border", (.007,.015,-.039), (.655,.84,.022), "paper",parent=p)
        self.cube("Existing family print", (.009,.033,-.054), (.56,.68,.009), "photoB" if alt else "photoA",parent=p)
        self.cube("Tear through the print", (-.06,.018,-.064), (.596,.039,.009), "black",(0,0,-28),p)
        self.cube("Print missing at edge", (.201,-.22,-.065), (.188,.24,.011), "paper",(0,0,11),p)
        for loc,angle in [((-.16,.12,-.067),36),((.066,-.036,-.067),65),((.076,.26,-.068),-49)]:
            self.cube("Glass fracture",loc,(.175,.012,.007),"frost",(0,0,angle),p)

    def render(self):
        docs=[]
        for n in self.nodes:
            parent=n["parent"]["tr"] if n["parent"] else 0
            cc=f'\n' + ''.join(f'  - {{fileID: {c}}}\n' for c in n["children"]) if n["children"] else " []\n"
            comps=''.join(f'  - component: {{fileID: {c}}}\n' for c in n["components"])
            docs.append(f"""--- !u!1 &{n["go"]}
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
{comps}  m_Layer: {n["layer"]}
  m_Name: {ustr(n["name"])}
  m_TagString: Untagged
  m_Icon: {{fileID: 0}}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
""")
            docs.append(base((4,"Transform"),n["tr"],n["go"])+f"""  serializedVersion: 2
  m_LocalRotation: {qr(quat(*n["r"]))}
  m_LocalPosition: {vec(n["at"])}
  m_LocalScale: {vec(n["s"])}
  m_ConstrainProportionsScale: 0
  m_Children:{cc}  m_Father: {{fileID: {parent}}}
  m_LocalEulerAnglesHint: {vec(n["r"])}
""")
        return HEADER+"".join(docs+self.docs)

    def save(self,title,kinds,weight,difficulty=0,spawns=(),reward=(0,0,0),palette=(.63,.76,.93)):
        p=put(f"Rooms/{self.id}.prefab",self.render(),"PrefabImporter:\n  externalObjects: {}\n")
        src=tracked(OLD+"Layout/photographs-wall.asset").decode()
        src=re.sub(r"(  m_Name: |  identifier: )photographs-wall",rf"\g<1>{self.id}",src)
        src=re.sub(r"^  title: .*$","  title: "+ustr(title).replace("\\","\\\\"),src,flags=re.M)
        src=re.sub(r"^  environment: .*",f"  environment: {{fileID: {self.root['go']}, guid: {p}, type: 3}}",src,flags=re.M)
        fields={"roomKinds":kinds,"supportedExits":8 if kinds==1 else 15,"difficulty":difficulty,"weight":weight,
                "rewardPoint":vec(reward),"fillColor":color(palette)}
        for a,b in fields.items():
            src=re.sub(rf"^  {a}: .*$",f"  {a}: {b}",src,flags=re.M)
        listing="\n"+"\n".join("  - "+vec((x,.03,z)) for x,z in spawns) if spawns else " []"
        src=re.sub(r"^  enemySpawns:\n(?:  - .*\n)+","  enemySpawns:"+listing+"\n",src,flags=re.M)
        return put(f"Layout/{self.id}.asset",src,"NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n")


def scars(r,points,width=.04):
    for a,b in zip(points,points[1:]):
        r.trace("Seam in the parquet",a,b,width,"black")


def runner(r,center,width,depth,rot):
    r.cube("Frayed runner", (center[0],.014,center[1]),(width,.019,depth),"cloth",(0,rot,0),r.debris)
    for i in range(-2,3):
        q = math.radians(rot)
        start=(center[0]+math.cos(q)*i*width*.16 + math.sin(q)*depth*.51,
               center[1]-math.sin(q)*i*width*.16 + math.cos(q)*depth*.51)
        end=(start[0]+math.sin(q)*.15,start[1]+math.cos(q)*.15)
        r.trace("Frayed edge thread",start,end,.016,"paper",height=.029)


def pipes(r,x,z,run=2):
    for i in range(3):
        r.cube("Painted supply pipe", (x-i*.12,1.3,z), (.065,2.4,.067), "iron",(0,0,i*3))
        r.cube("Old pipe collar", (x-i*.12,1+i*.11,z), (.105,.07,.111), "rust")
    r.cube("Low pipe return", (x+run*.48,.18,z), (run,.087,.082), "iron",(0,0,2))


entries=[]
r=Room("ch2-landing")
runner(r,(.55,-.26),1.25,4.2,-85)
for i in range(6):
    r.cube("Compressed landing tread",(4.6+i*.39,.10+i*.10,2.65),(1.6,.18+i*.2,1.36),"enamel",(0,-11,0),collide=True)
for i in range(4):
    r.cube("Bent stair baluster",(4.53+i*.56,.66+i*.12,3.35),(.066,1.0,.068),"iron",(0,0,-10))
r.cube("Handrail out of line",(5.46,1.34,3.35),(2.55,.085,.081),"iron",(0,0,13))
r.prop("Chair","Chair turned away",(-4.65,.018,3.46),(0,36,0),(.86,1.38,.85))
r.prop("ToyRabbit","One toy left on the landing",(-4.2,.02,3.18),(0,44,-14),(1,.92,1))
r.prop("Radiator","Dry radiator",(-3.9,.05,5.08),(0,178,0),(.98,1.23,1))
r.portrait("Print with its middle torn out",(-3.42,1.75,5.49),1.30,7)
r.portrait("Frame below the handrail",(5.8,.10,1.6),.82,-22,True,True)
pipes(r,6.45,5.43,-1.7)
scars(r,[(-6.3,1.7),(-3.6,1.6),(-2.2,.83),(.2,1.1),(2.3,.57),(5.62,1.49)],.065)
entries.append(r.save("Площадка без окон",1,15,palette=(.78,.87,1.0)))

r=Room("ch2-crooked-gallery")
runner(r,(-.2,.15),2.02,6.0,66)
for x,y,s,tilt in [(-6.5,1.57,1.06,15),(-5.28,1.72,.92,-9),(-4.01,2.02,1.4,6),(-2.68,1.42,.84,-15),(2.4,2.0,.92,13),(3.68,1.52,1.51,-5),(5.24,2.00,1.12,-17),(6.37,1.36,.68,11)]:
    r.portrait("Torn family photograph",(x,y,5.52),s,tilt,alt=x>0)
for x,z,s,slant in [(-2.1,2.45,.58,-31),(2.1,-2.16,.83,26),(4.65,3.02,1.09,-13)]:
    r.portrait("Picture fallen onto floor",(x,.035,z),s,slant,True,True)
r.prop("Desk","Hooped hall table",(-5.55,.03,3.05),(0,6,-5),(1.23,1.16,.82))
r.prop("Chair","Over-tall side chair",(4.35,.025,-3.35),(0,130,0),(.75,1.56,1.03))
r.nested(srcids(ASSETS+"Floors/ChildhoodII/RoomSurfaces/StoppedWallClockArt/StoppedWallClock.prefab"),"Stopped wall clock",(6.3,2.6,5.38),(0,180,-14),(.76,1.33,.81),r.sets)
scars(r,[(-5.9,-2.68),(-3.2,-2.27),(-1.88,-1.78),(-.03,-.83),(1.65,-1.4),(4.86,-1.18),(6.53,-2.25)],.065)
entries.append(r.save("Сбитая галерея",2,13,2,[(-3,1.9),(3,2.8),(-2.9,-2.5),(2.3,-1.94),(4.58,2.1)],palette=(.68,.78,.96)))

r=Room("ch2-nursery-after")
runner(r,(-.42,.53),3.12,3.7,23)
r.prop("Bed","Narrow and too long",(-4.65,.005,3.81),(0,14,0),(.69,1.54,1.11))
r.prop("StorageTrunk","Upright toy trunk",(4.55,.32,3.4),(0,21,0),(.92,1.45,.8))
r.prop("ToyRabbit","Rag rabbit fallen over",(-2.2,.07,2.15),(-12,133,66),(1.3,1.46,1.13))
r.prop("ToyTruck","Truck whose wheels don't touch",(-4.7,.76,3.56),(0,66,-15),(1.1,.64,1.24))
r.prop("ToyTruck","Left behind at the rug",(4.6,.013,-2.55),(0,18,0),(.91,1.0,.78))
r.prop("ToyRabbit","Face to the wall",(5.36,.01,4.96),(0,174,-20),(.88,.9,.88))
r.prop("DrawingHouse","Drawn house torn off the wall",(3.65,.08,-2.8),(90,0,18),(1.02,1,1))
r.portrait("Small frame under the bed",(-3.34,.024,2.79),.68,-25,True)
for i,(x,z) in enumerate([(2.95,2.1),(3.72,2.48),(4.52,1.97),(5.34,2.43),(4.54,2.57),(5.25,3.04),(-3.47,1.59),(-3.92,1.63)]):
    r.cube("Split toy block", (x,.13+(i%3)*.035,z),(.23,.26,.31),"rough" if i%2 else "rust",(0,i*23,i*8),r.debris)
scars(r,[(-5.5,-2.1),(-2.4,-1.83),(-.6,-2.24),(1.33,-2.61),(2.6,-3.41)],.08)
entries.append(r.save("Детская без игрушечного шума",2,12,2,[(-3.1,-1.92),(3.5,-2.5),(2.91,2.62),(-2.58,2.08),(3.24,.15)],palette=(.71,.76,.98)))

r=Room("ch2-linen-canyon")
for x,z,ang,s in [(-4.75,3.08,-26,(1.28,1.55,1.02)),(-5.59,-2.77,29,(.93,1.48,.9)),(4.4,3.1,154,(.92,1.77,.8)),(4.69,-3.35,209,(1.02,1.1,1.33))]:
    r.prop("Wardrobe","Swollen wardrobe",(x,.012,z),(0,ang,0),s)
for x,y,z,ang in [(-3.4,1.37,3.03,-33),(3.45,1.45,2.61,64),(3.9,.88,-4.58,36)]:
    r.cube("Pulled-off wardrobe door",(x,y,z),(.06,1.92,.91),"rough",(19,ang,18),
           mesh_guid=guid(ASSETS+"Floors/ChildhoodII/RoomSurfaces/WardrobeFragments/PulledOffWardrobeDoor.asset"),
           material_guids=[guid(ASSETS+"Floors/ChildhoodII/RoomSurfaces/WardrobeFragments/FPR_CH2_DetachedOakLeaf.mat")])
r.prop("CardboardBoxes","Crushed storage boxes",(-3.28,.012,-2.3),(0,4,0),(1.0,.64,1.25))
r.portrait("Last frame on the shelf",(3.77,1.48,2.08),.67,-22)
r.portrait("Reverse print",(-3.65,.03,1.98),.65,43,True,True)
runner(r,(0,.02),.97,6.21,-11)
scars(r,[(-2.7,-4.72),(-1.73,-3.33),(-2.20,-1.32),(-.83,.14),(-1.11,2.05),(-.74,4.59)],.08)
entries.append(r.save("Каньон платяных шкафов",2,11,3,[(-2.9,1.83),(2.85,1.86),(-1.92,-2.8),(2.58,-2.88),(1.8,3.56)],palette=(.59,.78,.91)))

# The native bake preserves Unity's actual imported submesh order, not Blender's author slots.
_kitchen_manifest = json.loads((PROJECT / "SourceAssets/Environment/ChildhoodII/native-visual-manifest.json").read_text(encoding="utf-8"))["rows"]
_kitchen_native = {Path(row["source"]).stem: row for row in _kitchen_manifest if "/SidewaysKitchen/" in row["source"]}
def kitchen_mesh(name):
    row = _kitchen_native[name]
    return {"mesh_guid": guid(row["native"]), "material_guids": row["materialGuids"]}
r=Room("ch2-sideways-kitchen")
for i in range(5):
    r.cube("Warped cabinet carcass",(-6.1+i*.82,1.10+i*.11,4.45),(.78,2.19+i*.22,.91),"enamel",(0,-11+i*5,-3),collide=True,**kitchen_mesh(f"WarpedKitchenCarcass_{i:02}"))
    r.cube("Loose enamel door",(-6.1+i*.82,1.10+i*.11,3.93),(.68,1.81+i*.16,.07),"porcelain",(0,-25+i*11,-3),**kitchen_mesh(f"LooseEnamelDoor_{i:02}"))
    r.cube("Pull handle",(-5.92+i*.82,1.46+i*.11,3.85),(.067,.23,.076),"iron",(0,0,-3))
r.prop("Chair","Chair with the wrong proportions",(4.15,.016,3.45),(0,198,0),(1.68,.73,1.06))
r.prop("Chair","Chair at the far end of the ceiling",(-4.45,2.48,4.2),(173,138,3),(.89,1.46,.8))
r.prop("Desk","Table like a high shelf",(5.25,.04,-3.14),(0,25,-2),(1.1,1.34,.82))
r.prop("ToyTruck","Toy on the high table",(5.15,.99,-3.12),(0,12,0),(1.3,.75,1.3))
for x,z,angle in [(2.8,2.57,-13),(3.2,-2.64,8),(-4.36,-2.57,46),(-4.8,2.28,-21)]:
    r.cube("Oil cloth remnant",(x,.024,z),(.98,.017,.57),"cloth",(0,angle,0),r.debris)
pipes(r,5.74,5.44,-1.75)
r.portrait("Magnet holding a scratched photo",(-5.96,2.08,3.83),.54,-8,alt=True)
scars(r,[(-5.7,-2.8),(-4.3,-3.43),(-2.9,-3.03),(-1.06,-3.24),(1.83,-2.6),(3.89,-3.18),(5.7,-2.48)],.10)
entries.append(r.save("Кухня набок",2,11,2,[(-2.8,1.75),(2.85,2.52),(-3.16,-2.62),(2.43,-2.41),(3.56,.74)],palette=(.66,.84,.93)))

r=Room("ch2-television-tide")
r.prop("TVStand","Shelf under a swollen television",(-4.57,.013,3.68),(0,182,0),(1.14,1.22,1.05))
r.prop("Television","Tall CRT",(-4.5,.69,3.66),(0,175,0),(1,1.62,1.0))
r.prop("Television","Smaller set facing the wall",(5.25,.19,3.72),(0,23,0),(.77,.94,1.42))
r.prop("TVStand","Split level shelf",(5.16,.01,3.67),(0,0,0),(1.36,.44,.84))
r.prop("Chair","Waiting chair",(-4.36,.017,-3.46),(0,46,-7),(1.16,.76,.99))
for i in range(4):
    r.cube("Scrap of floor lifted by damp",(3.8+i*.55,.018+i*.009,-2.45+(i%2)*.38),(.65,.035,.15),"rough",(0,43+i*7,0),r.debris)
for x in (-5.85,-3.45,3.85,5.44):
    r.cube("Waterline on the wall",(x,.63+(x%2)*.04,5.57),(1.6,.19,.015),"rust",(0,0,1+(x%2)*2),r.debris)
for x,z,drift in [(-4.42,2.53,-1),(5.20,2.90,1)]:
    scars(r,[(x,z),(x+.65*drift,z-.5),(x+.43*drift,z-1.39),(x-1.06*drift,z-1.8),(x-1.56*drift,z-3)],.06)
r.portrait("Frame half a metre under the watermark",(4.46,1.50,5.54),1.2,-11,alt=True)
r.portrait("Crumpled print next to the chair",(-3.92,.021,-2.88),.68,-28,True)
entries.append(r.save("След воды вдоль стены",2,11,2,[(-3.3,1.82),(3.17,2.44),(-2.57,-2.77),(2.45,-2.31),(3.68,.9)],palette=(.58,.81,.94)))

r=Room("ch2-unclaimed-gifts")
runner(r,(.01,.50),3.18,2.84,-5)
r.prop("Desk","Desk with crooked legs",(-4.06,.02,3.77),(0,-26,0),(1.24,.87,1.22))
r.prop("ToyRabbit","Birthday toy under the frame",(-3.72,.70,3.63),(0,25,-10),(1.11,1.05,1.2))
r.prop("StorageTrunk","Closed swollen chest",(4.79,.018,3.42),(0,36,0),(1.01,1.10,.99))
r.prop("Chair","Child chair alone",(4.25,.01,-3.23),(0,226,0),(.69,1.32,.68))
for i,(x,y) in enumerate([(-4.97,2.20),(-3.44,1.62),(-2.54,1.25),(3.1,1.5),(4.45,1.83)]):
    r.portrait("Print from the same sitting",(x,y,5.50),.76+(i%3)*.21,i*13-20,alt=i%2==0)
for i,(x,z) in enumerate([(-2.13,1.83),(2.31,1.12),(-2.37,-2.15),(3.18,-.78)]):
    r.cube("Gift wrapping folded inward",(x,.04,z),(.52,.05,.38),"paper",(0,i*45-22,5),r.debris)
scars(r,[(-5.4,-3.55),(-2.6,-3.12),(-.38,-2.44),(1.11,-2.79),(3.76,-3.25)],.06)
entries.append(r.save("Подарки, которые оставили",516,15,0,reward=(0,0,.4),palette=(.73,.80,.98)))

base_config=tracked(ASSETS+"Settings/Childhood I Floor.asset").decode()
base_config=re.sub(r"  templates:[\s\S]+","",base_config)
floor_fields={"m_Name":"Childhood II Floor","minRooms":"9","maxRooms":"13","minimumBossDistance":"5","generationAttempts":"32",
              "shopChance":"56","secretChance":"63","eventChance":"28","challengeChance":"24","curseChance":"55","choiceChance":"70",
              "sonyaChance":"22","abandonedChance":"54","earlyBudget":"3","lateBudget":"7","crampedBudget":"4","specialChance":"70",
              "eliteChance":"25","maxSpecialRooms":"3","entryClearance":"3","waveDelay":"1.45","ambushDelay":"0.92","attackGap":"0.34"}
for field,value in floor_fields.items():
    base_config=re.sub(fr"^(\s+){field}: [^\n]+$",rf"\g<1>{field}: {value}",base_config,flags=re.M)
# Reuse behavior-bearing special rooms and arenas without copying them. The mandatory combat
# loop, floor entrance and treasure/choice floor use the new authored catalog.
shared=[guid(OLD+"Layout/"+name+".asset") for name in
        ("exchange","lost-corner","photo-event","challenge-rehearsal","curse-faded-mirror","sonya-window",
         "dinner-arena","no-signal-arena","mr-cuddles-arena")]
config=base_config+"  rareRewardChance: 18\n  templates:\n"+"".join(f"  - {{fileID: 11400000, guid: {g}, type: 2}}\n" for g in entries+shared)
put("Resources/ChildhoodII/ChildhoodIIFloor.asset",config,"NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n")
