"""Rebuild editable School I scenes, materials, and catalog; Python 3, no dependencies.

The settled Childhood door/physics shell and Big Mouth encounter are reused without
changes to their source assets. The school meshes, palette and texture tiles are original
procedural blockout art for this technical milestone, not final school models.
"""
from pathlib import Path
import hashlib
import json
import math
import random
import re
import struct
import zlib

ROOT = Path(__file__).resolve().parents[2] / 'Assets/_Game/Floors/SchoolI'
FLOORS = ROOT.parent
C1 = FLOORS / "ChildhoodI"
C2 = FLOORS / "ChildhoodII"
HEADER = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n"


def guid(path):
    if isinstance(path, Path):
        path = path.relative_to(ROOT).as_posix()
    return hashlib.md5(("FamilyPortrait.SchoolI:" + path).encode()).hexdigest()


def write(path, data, kind, file_id=None):
    path = ROOT / path
    path.parent.mkdir(parents=True, exist_ok=True)
    if isinstance(data, bytes):
        path.write_bytes(data)
    else:
        path.write_text("\n".join(line.rstrip() for line in data.splitlines()) + "\n", encoding="utf-8")
    meta = f"fileFormatVersion: 2\nguid: {guid(path)}\n"
    if kind == "texture":
        source = (C2 / "Materials/Watermarked parquet.png.meta").read_text()
        meta = re.sub(r"(?m)^guid: \w+", f"guid: {guid(path)}", source)
    else:
        meta += f"{kind}:\n  externalObjects: {{}}\n"
        if file_id is not None:
            meta += f"  mainObjectFileID: {file_id}\n"
    path.with_name(path.name + ".meta").write_text(
        "\n".join(line.rstrip() for line in meta.splitlines()) + "\n", encoding="utf-8")


def folder_meta(path):
    if path == ROOT:
        g = guid("root-folder")
    else:
        g = guid(path)
    path.with_name(path.name + ".meta").write_text(
        f"fileFormatVersion: 2\nguid: {g}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n",
        encoding="utf-8",
    )


def fmt(n):
    return f"{n:.6g}" if abs(n) >= 1e-10 else "0"


def vec(xyz):
    return "{" + ", ".join(f"{axis}: {fmt(val)}" for axis, val in zip("xyzw", xyz)) + "}"


def color(rgb):
    return "{" + ", ".join(f"{axis}: {fmt(val)}" for axis, val in zip("rgba", (*rgb, 1))) + "}"


def fref(file_id, asset=None, kind=3):
    return f"{{fileID: {file_id}, guid: {asset}, type: {kind}}}" if asset else f"{{fileID: {file_id}}}"


def palette_tile(name, base, mode):
    """Warm UV wear without photographic sourcing. Smooth, low-contrast 128px repeats."""
    rng = random.Random(name)
    size = 128
    coarse = [[rng.uniform(-1, 1) for _ in range(8)] for _ in range(8)]
    def smooth(x, y):
        X, Y, u, v = x // 16, y // 16, (x % 16)/16, (y % 16)/16
        a, b = coarse[Y][X], coarse[Y][(X+1)%8]
        c, d = coarse[(Y+1)%8][X], coarse[(Y+1)%8][(X+1)%8]
        return (a + (b-a)*u)*(1-v) + (c+(d-c)*u)*v
    pix = bytearray()
    for y in range(size):
        pix.append(0)
        for x in range(size):
            coarse_noise = smooth(x, y)
            val = rng.uniform(-5, 5) + 10*coarse_noise
            if mode == "lino":
                val += (3 if (x//64 + y//64) % 2 == 0 else -3)
                val += -18 if x % 64 == 0 or y % 64 == 0 else 0
                val += -15 if rng.random() < .035 else 0
            elif mode == "wood":
                val += 7*math.sin(y*.34+coarse_noise*2) + 4*math.sin(y*1.25)
            elif mode == "chalk":
                val += (coarse_noise+.6)*7 if y % 11 < 3 else 0
            elif mode == "plaster":
                val += -8 if coarse_noise < -.52 else 0
            pix.extend(max(0, min(255, round(t+val))) for t in base)
    chunk = lambda kind, data: struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind+data))
    png = b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack(">IIBBBBB", size, size, 8, 2, 0, 0, 0))
    png += chunk(b'IDAT', zlib.compress(bytes(pix), 9)) + chunk(b'IEND', b'')
    path = f"Materials/{name}.png"
    write(path, png, "texture")
    return guid(path)


MATERIALS = {
    "lino": ((116, 128, 115), "lino", (1,1,1), (12,12)),
    "wash": ((168, 177, 154), "plaster", (1,1,1), (1,1)),
    "mint": ((90, 133, 116), "plaster", (1,1,1), (1,1)),
    "blue": ((89, 121, 142), "plaster", (1,1,1), (1,1)),
    "chalkboard": ((44, 75, 58), "chalk", (1,1,1), (3,1)),
    "wood": ((149, 108, 73), "wood", (1,1,1), (2,1)),
    "gym": ((142, 106, 75), "wood", (1,1,1), (7,7)),
    "paper": (None, '', (.75,.69,.52), (1,1)),
    "ink": (None, '', (.15,.19,.19), (1,1)),
    "chalk": (None, '', (.66,.73,.60), (1,1)),
    "metal": (None, '', (.28,.36,.33), (1,1)),
    "brick": (None, '', (.44,.27,.25), (1,1)),
    "lamp": (None, '', (.69,.82,.71), (1,1)),
}
MAT_GUIDS = {name: guid(f"Materials/{name}.mat") for name in MATERIALS}


def make_materials():
    source = (C2 / "Materials/Faded enamel.mat").read_text()
    for name, (base, mode, rgb, tile) in MATERIALS.items():
        doc = source.replace("m_Name: Faded enamel", "m_Name: "+name)
        doc = re.sub(r"(?m)(- _(?:BaseColor|Color): )[^\n]+",lambda m: m[1]+color(rgb),doc)
        if base:
            tex = palette_tile(name,base,mode)
            doc = re.sub(r"(- _(BaseMap|MainTex):\n        m_Texture: )[^\n]*\n        m_Scale: [^\n]*",
                         lambda m: m[1]+fref(2800000,tex)+f"\n        m_Scale: {vec(tile)}",doc)
        if name == "lamp":
            doc = doc.replace("m_ValidKeywords: []", "m_ValidKeywords:\n  - _EMISSION")
            doc = re.sub(r"(?m)(- _EmissionColor: )[^\n]+",r"\g<1>{r: 0.21, g: 0.27, b: 0.22, a: 1}",doc)
        write(f"Materials/{name}.mat", doc, "NativeFormatImporter", 2100000)


def documents(path):
    chunks = re.split(r"(?m)(?=^--- !u!)", path.read_text())
    return {int(re.search(r"&(-?\d+)",d).group(1)):d for d in chunks[1:]}


BASE_SHELL_GUID = "ca95cc3a1d6ace947b7cdcec2d25c76e"
BASE_SHELL_TRANSFORM = 4433340704318154252
SCHOOL_SHELL_TRANSFORM = 4942198616759332015
SHELL_GUID = guid("Art/School shell.prefab")
BOSS_ORIGIN = 944262979415538592


def make_shell():
    cold = (C2 / "Rooms/Cold apartment shell.prefab").read_text()
    cold = cold.replace("value: Cold apartment shell", "value: School shell")
    cold = cold.replace("56de18c0b70c15e61d127fd02151ed0e",MAT_GUIDS["lino"])
    cold = cold.replace("50f03051342a73575e91412b23b27a1b",MAT_GUIDS["wash"])
    write("Art/School shell.prefab", cold, "PrefabImporter")


def extraction(prefab, seeds, parent_changes=None):
    """Keep transitive local references, including stripped prefab component links."""
    docs = documents(prefab)
    changed = {}
    for idx, (old, new) in (parent_changes or {}).items():
        changed[idx] = docs[idx].replace("m_Father: "+fref(old), "m_Father: "+fref(new))
        assert changed[idx] != docs[idx], idx
    keep, todo = set(), list(seeds)
    while todo:
        n = todo.pop()
        if n in keep:
            continue
        keep.add(n)
        d = changed.get(n, docs[n])
        for raw in re.findall(r"\{fileID: (-?\d+)\}", d):
            ref = int(raw)
            if ref and ref in docs and ref not in keep:
                todo.append(ref)
    return "".join(changed.get(i, d) for i, d in docs.items() if i in keep)


def nest(g, source_transform, parent=10002, inst=18001, child=18002, modifications=""):
    mods = "    m_Modifications:" + ("\n"+modifications if modifications else " []\n")
    return f"""--- !u!1001 &{inst}
PrefabInstance:
  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_Modification:
    serializedVersion: 3
    m_TransformParent: {fref(parent)}
{mods}    m_RemovedComponents: []
    m_RemovedGameObjects: []
    m_AddedGameObjects: []
    m_AddedComponents: []
  m_SourcePrefab: {fref(100100000,g)}
--- !u!4 &{child} stripped
Transform:
  m_CorrespondingSourceObject: {fref(source_transform,g)}
  m_PrefabInstance: {fref(inst)}
  m_PrefabAsset: {{fileID: 0}}
"""


def node(name, go, tr, parent=0, children=(), components=(), pos=(0,0,0), layer=0):
    cmp = "".join(f"  - component: {fref(x)}\n" for x in (tr,*components))
    kids = "\n" + "".join(f"  - {fref(x)}\n" for x in children) if children else " []\n"
    return f"""--- !u!1 &{go}
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
{cmp}  m_Layer: {layer}
  m_Name: {json.dumps(name, ensure_ascii=True)}
  m_TagString: Untagged
  m_Icon: {{fileID: 0}}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &{tr}
Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {fref(go)}
  serializedVersion: 2
  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}
  m_LocalPosition: {vec(pos)}
  m_LocalScale: {{x: 1, y: 1, z: 1}}
  m_ConstrainProportionsScale: 0
  m_Children:{kids}  m_Father: {fref(parent)}
  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}
"""


MESH_EXAMPLE = C2 / "Tableaux/Chipped joint profile.asset"
RENDER_DOCS = documents(C2 / "Rooms/ch2-landing.prefab")


def mesh_renderer(go, filter_id, renderer_id, mesh_path, mats):
    filter_def = RENDER_DOCS[10010].replace("&10010",f"&{filter_id}",1)
    filter_def = filter_def.replace("m_GameObject: "+fref(10008), "m_GameObject: "+fref(go))
    filter_def = re.sub(r"m_Mesh: .*",f"m_Mesh: {fref(4300000,guid(mesh_path),2)}",filter_def)
    renderer = RENDER_DOCS[10011].replace("&10011",f"&{renderer_id}",1)
    renderer = renderer.replace("m_GameObject: "+fref(10008), "m_GameObject: "+fref(go))
    renderer = re.sub(r"(?<=m_Materials:\n)(?:  - \{[^\n]+\}\n)+",
                      "".join(f"  - {fref(2100000,MAT_GUIDS[n],2)}\n" for n in mats), renderer)
    return filter_def + renderer


def collider(go, cmp, size):
    return f"""--- !u!65 &{cmp}
BoxCollider:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {fref(go)}
  m_Material: {{fileID: 0}}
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
  m_Size: {vec(size)}
  m_Center: {{x: 0, y: 0, z: 0}}
"""


class StageMesh:
    """Static school silhouettes grouped in one editable mesh per room.

    Collision is deliberately represented by separate small authoring colliders.
    Frame contact, door trigger and collider logic remain the tested shared prefabs.
    """
    def __init__(self):
        self.by_material = {}
        self.colliders = []

    def box(self, material,x,y,z,w,h,d,yaw=0):
        self.beam(material,(x,y,z),(w,h,d),yaw)

    def beam(self, material, center, size, yaw=0):
        angle = math.radians(yaw)
        c,s = math.cos(angle),math.sin(angle)
        R = lambda r: (c*r[0]+s*r[2],r[1],-s*r[0]+c*r[2])
        face_specs = [
            ((1,0,0), (0,0,1), (0,1,0)), ((-1,0,0), (0,0,-1), (0,1,0)),
            ((0,1,0), (1,0,0), (0,0,1)), ((0,-1,0), (1,0,0), (0,0,-1)),
            ((0,0,1), (-1,0,0), (0,1,0)), ((0,0,-1), (1,0,0), (0,1,0)),
        ]
        for n,u,v in face_specs:
            face=[]
            for U,V in ((0,0),(1,0),(1,1),(0,1)):
                pos=R(tuple((n[i]*.5+(U-.5)*u[i]+(V-.5)*v[i])*size[i] for i in range(3)))
                face.append((*[x+y for x,y in zip(center,pos)], *R(n), U,V))
            self.by_material.setdefault(material,[]).append(face)

    def cylinder(self, material, x,y,z, radius, height, count=10):
        arr = self.by_material.setdefault(material, [])
        top = [(x+radius*math.cos(2*math.pi*i/count), y+height/2, z+radius*math.sin(2*math.pi*i/count)) for i in range(count)]
        bot = [(X, y-height/2, Z) for X,_,Z in top]
        for i in range(count):
            j=(i+1)%count
            t=math.pi*(2*i+1)/count
            norm=(math.cos(t),0,math.sin(t))
            arr.append([(*bot[i],*norm,0,0),(*bot[j],*norm,1,0),(*top[j],*norm,1,1),(*top[i],*norm,0,1)])
            arr.append([(x,y+height/2,z,0,1,0,.5,.5),(*top[i],0,1,0,0,0),(*top[j],0,1,0,1,0)])
            arr.append([(x,y-height/2,z,0,-1,0,.5,.5),(*bot[j],0,-1,0,0,0),(*bot[i],0,-1,0,1,0)])

    def solid(self,name,x,y,z,w,h,d):
        self.colliders.append((name,(x,y,z),(w,h,d)))

    def save(self,path):
        original=MESH_EXAMPLE.read_text()
        vertex,index,sub=[],[],[]
        for material, faces in self.by_material.items():
            first, idx_start=len(vertex),len(index)
            for face in faces:
                start=len(vertex)
                vertex.extend(face)
                for k in range(1,len(face)-1):
                    index.extend((start,start+k,start+k+1))
            points = vertex[first:]
            bounds = self.bounds(points)
            sub.append(f"""  - serializedVersion: 2
    firstByte: {idx_start*2}
    indexCount: {len(index)-idx_start}
    topology: 0
    baseVertex: 0
    firstVertex: {first}
    vertexCount: {len(vertex)-first}
    localAABB:
{bounds}""")
        assert len(vertex)<65536
        data = struct.pack("<" + "H"*len(index), *index).hex()
        vdata = b"".join(struct.pack("<8f",*v) for v in vertex).hex()
        original = original.replace("m_Name: Chipped joint profile", "m_Name: " + Path(path).stem)
        original = re.sub(r"(?s)(  m_SubMeshes:\n).*?(?=  m_Shapes:)", lambda m:m[1]+"".join(sub), original)
        original = re.sub(r"(?m)(  m_IndexBuffer: ).*", lambda m:m[1]+data, original)
        original = re.sub(r"(?m)(    m_VertexCount: )\d+",lambda m:m[1]+str(len(vertex)),original)
        original = re.sub(r"(?m)(    m_DataSize: )\d+",lambda m:m[1]+str(len(vertex)*32),original)
        original = re.sub(r"(?m)(    _typelessdata: ).*",lambda m:m[1]+vdata,original)
        original = re.sub(r"(?m)(^  m_LocalAABB:\n)(    m_Center: .*\n    m_Extent: .*\n)",
                          lambda m:m[1]+self.bounds(vertex).replace("      m_","    m_"),original)
        write(path, original, "NativeFormatImporter", 4300000)

    @staticmethod
    def bounds(vertices):
        mins=[min(v[k] for v in vertices) for k in range(3)]
        maxs=[max(v[k] for v in vertices) for k in range(3)]
        return "      m_Center: "+vec(tuple((a+b)*.5 for a,b in zip(mins,maxs)))+"\n      m_Extent: "+vec(
            tuple((b-a)*.5 for a,b in zip(mins,maxs)))+"\n"


def fluorescent(m, x,z,axis=0,h=2.62,length=1.5):
    m.box("metal",x,h,z,.24,.13,length,axis)
    for shift in (-.062,.062):
        a=math.radians(axis)
        m.box("lamp",x+math.cos(a)*shift,h-.077,z-math.sin(a)*shift,.046,.054,length*.92,axis)


def bench(m,x,z,width=1.9,turn=0):
    a=math.radians(turn)
    m.box("wood",x,.46,z,width,.09,.43,turn)
    for k in (-width*.38,width*.38):
        X,Z=x+k*math.cos(a),z-k*math.sin(a)
        m.box("metal",X,.23,Z,.085,.45,.32,turn)


def desk(m,x,z,turn=0,width=1.42,tall=0):
    a=math.radians(turn)
    def element(kind,ox,y,oz,w,h,d):
        m.box(kind,x+ox*math.cos(a)+oz*math.sin(a),y+tall,z+oz*math.cos(a)-ox*math.sin(a),w,h,d,turn)
    element("wood",0,.77,0,width,.075,.72)
    element("mint",0,.61,.29,width-.12,.19,.075)
    for X in (-width*.40,width*.40):
        for Z in (-.22,.22):
            element("metal",X,.36-tall*.5,Z,.064,.70+tall,.061)
    element("wood",.12,.43,-.86,.52,.06,.42)
    element("wood",.12,.70,-1.03,.50,.30,.055)
    for X in (-.06,.30):
        for Z in (-.73,-1.00):
            element("metal",X,.21-tall*.5,Z,.05,.40+tall,.055)
    element("paper",.23,.818,-.12,.27,.014,.19)
    element("brick",-.26,.82,.16,.17,.014,.017)
    if not turn:
        m.solid("Desk collision",x,.44,z,width-.08,.84,.68)
        m.solid("Chair collision",x+.12,.29,z-.86,.49,.59,.42)
    elif abs(turn)==90:
        m.solid("Desk collision",x,.44,z,.69,.84,width-.08)


def segmented(m, numbers, x, y, z, scale=.18):
    """Digit stencil, carved into the silhouette (not a font dependency)."""
    masks = (0x3f,0x06,0x5b,0x4f,0x66,0x6d,0x7d,0x07,0x7f,0x6f)
    shapes = [(0,.86,.54,.07),(.30,.66,.07,.37),(.30,.21,.07,.37),
              (0,0,.54,.07),(-.30,.21,.07,.37),(-.30,.66,.07,.37),(0,.43,.54,.07)]
    for i, digit in enumerate(numbers):
        for k, (ox,oy,w,h) in enumerate(shapes):
            if masks[int(digit)] & (1<<k):
                m.box("ink",x+(i*.86+ox)*scale,y+oy*scale,z,w*scale,h*scale,.012)


def plate(m, number, x,z=5.66, y=2.27):
    m.box("paper",x,y+.11,z,.58,.32,.045)
    segmented(m,number,x-.18,y,z-.03,.21)


def chalkboard(m,x,z=5.55,width=3.45,height=.96,y=1.96):
    m.box("wood",x,y,z,width,height,.137)
    m.box("chalkboard",x,y,z-.076,width-.15,height-.14,.035)
    m.box("wood",x,y-height*.49,z-.103,width,.06,.16)
    for i in range(5):
        m.box("chalk",x-.78+i*.33,y+.14,z-.097,.21,.017,.007)
        m.box("chalk",x-.74+i*.33,y-.035,z-.098,.12 if i%2 else .21,.015,.007)
    for i in range(4):
        m.box("chalk",x+.42+i*.18,y-.17,z-.098,.06,.014,.007)
    # One correctly placed tray stick, one suspended by memory above it.
    m.box("chalk",x+.2,y-height*.43,z-.14,.13,.025,.02)
    return y


def locker(m,x,z, idx=0):
    material=("blue","mint","metal")[idx%3]
    m.box("metal",x,1.02,z,.80,2.0,.62)
    m.box(material,x,1.03,z-.32,.74,1.92,.09)
    m.box("ink",x+.225,1.01,z-.376,.082,.14,.054)
    m.box("paper",x,1.72,z-.37,.23,.13,.015)
    for i in range(4):
        m.box("ink",x,1.47+i*.047,z-.368,.29,.014,.014)
    m.solid("Locker collision",x,1.01,z,.78,2.01,.70)


def glass_case(m,x,z,width=2.4):
    m.box("wood",x,1.61,z,width,.98,.18)
    m.box("blue",x,1.61,z-.106,width-.13,.84,.035)
    for i in range(4):
        X=x+(i-1.5)*width*.19
        m.box("paper",X,1.68-(i%2)*.155,z-.131,.34,.44,.015)
        for k in range(4):
            m.box("ink",X-.02,1.78-(i%2)*.155-k*.053,z-.145,.21-(k==3)*.07,.009,.009)


def door_face(m,x,z,w=.97,height=2.3):
    m.box("wood",x,height*.5,z,w,height,.105)
    m.box("mint",x,height*.53,z-.061,w-.20,height-.24,.024)
    m.box("ink",x+.29,height*.41,z-.097,.12,.064,.056)


def lane_inlay(m, x,z,w,d, material="blue"):
    m.box(material,x,.036,z,w,.018,d)


def wall_details(m, variant):
    # Lower painted panel, against the perimeter, kept outside all four opening widths.
    for sign in (-1, 1):
        for offset in (-4.65,4.65):
            material = "mint" if (variant+sign)%3 else "blue"
            m.box(material,offset,.62,sign*5.81,5.75,1.22,.08)
            m.box("metal",offset,.067,sign*5.72,5.75,.13,.07)
            m.box("chalk",offset,1.23,sign*5.74,5.75,.054,.064)
        for offset in (-3.5, 3.5):
            material = "blue" if variant%2 else "mint"
            m.box(material,sign*7.79,.62,offset,.08,1.22,3.55)
            m.box("metal",sign*7.73,.064,offset,.07,.13,3.55)
    for j in range(4):
        # Florid tube fixtures sit over the side lane, not in the camera-to-player corridor.
        if j != variant%4:
            fluorescent(m,-5.7 if j<2 else 5.7,-2.76 if j%2 else 2.76, 0,
                        h=2.49+variant%3*.13,length=1.50+(j%2)*.20)


def vestibule(m):
    lane_inlay(m,0,0,2.1,10.6)
    glass_case(m,3.45,5.64,2.7)
    plate(m,"101",3.42,5.59)
    for x in (-5.85,-4.96,-4.07,5.11,6.0):
        locker(m,x,4.96,int(x)%3)
    for z in (-2.72,2.55):
        bench(m,6.35,z,1.45,90)
    for x in (-4.5,-3.3,3.35,4.55):
        lane_inlay(m,x,-4.36,1.08,.56,"metal")
    # Visitor pass is neatly waiting; tiny shoes don't have a corresponding coat.
    m.box("paper",3.31,.021,-2.96,.29,.018,.20)
    for x in (4.72,5.01):
        m.box("ink",x,.09,-4.02,.16,.17,.44)


def hallway(m, skew=0):
    for x in (-2.56,2.56):
        lane_inlay(m,x,0,.09,10.7)
        for j in range(5):
            lane_inlay(m,x+(j%2)*.12,-4.52+j*2.15,.42,.12,"paper")
    for x in (-6.36,-4.98,-3.56,3.35,4.76,6.20):
        door_face(m,x,5.63,w=.97,height=2.15+.09*abs(x)+(.38 if skew and x>0 else 0))
        plate(m, "204" if x<0 or skew else "203", x, 5.29, 2.21+.11*abs(x))
    for z in (-3.7,-2.1,2.1,3.7):
        x=-6.66 if z<0 else 6.66
        m.box("paper",x,1.38,z,.43,.68,.028,90)
        bench(m,x,z,1.10,90)
    for z in (-4.52,-2.88,-1.30,1.30,2.88,4.52):
        fluorescent(m,0,z,90,h=2.63+(z+4.52)*.062,length=1.12-.052*(z+4.52))
    if skew:
        glass_case(m,-4.63,-4.98, 3.14)
        # Exit stripe folds *around* a locked painted door, not through an actual doorway.
        lane_inlay(m,5.19,3.36,.71,2.57,"paper")
        lane_inlay(m,4.65,4.71,1.79,.12,"paper")


def classroom(m, reversed_=False):
    if reversed_:
        chalkboard(m,-3.7,5.43,4.7,1.31,1.89)
        chalkboard(m,3.7,5.43,4.7,1.31,1.89)
    else:
        chalkboard(m,-4.62,5.49,4.76,1.37,1.91)
        glass_case(m,4.32,5.46,2.6)
        plate(m,"204",4.29,5.49,2.31)
    for X in (-5.15,5.15):
        for Z in (-2.83,2.61):
            desk(m,X,Z,tall=.26 if reversed_ and X>0 else 0)
    if not reversed_:
        desk(m,4.92,4.46,width=1.87)
    for j, X in enumerate((-5.1,-3.9,3.9,5.1)):
        m.box("paper",X,.017,-4.55+(j%2)*.27,.25,.018,.30,15*j)
        lane_inlay(m, X, 3.5,.90,.075, "chalk")
    # Wrong silhouette at the teacher's station: every chair faces the blackboard save one.
    if reversed_:
        bench(m,0,-3.04,1.25, 180)


def cloakroom(m):
    for x in (-6.6,-5.6,-4.6,-3.6,3.6,4.6,5.6,6.6):
        locker(m,x,4.95,int(abs(x)))
    for x in (-5.4,5.4):
        m.box("metal",x,1.63,-4.48,2.78,.075,.22)
        bench(m,x,-3.79,2.62)
        m.solid("Long bench collision",x,.25,-3.79,2.62,.49,.42)
        for i in range(6):
            X=x-1.2+i*.48
            m.box("ink",X,1.51,-4.37,.049,.26,.048)
            if i%3 != 1:
                h=.53+i*.018
                m.box("brick" if i%2 else "blue",X,1.25,-4.34,.32,h,.08,3*i)
                m.box("wood",X, .07,-4.18,.18,.13,.34, -6*i)
    for x in (-4.47, 4.47):
        lane_inlay(m,x,1.20,1.60,1.45,"metal")


def canteen(m, quiet=False):
    for x in (-4.67,4.67):
        for z in (-2.1,2.34):
            m.box("mint",x,.82,z,2.48,.085,1.12)
            for shift in (-.93,.93):
                m.box("metal",x+shift,.42,z,.115,.83,.80)
            m.solid("Canteen table collision",x,.42,z,2.42,.84,1.08)
            bench(m,x,z-.86,2.33)
            bench(m,x,z+.86,2.33)
            for seat in (-.86,.86):
                m.solid("Canteen bench collision",x,.24,z+seat,2.30,.48,.41)
            for j in range(3):
                X=x+(j-1)*.65
                m.box("metal",X,.873,z,.46,.017,.37)
                m.cylinder("paper",X,.892,z,.126,.024)
                if j==1:
                    m.cylinder("brick",X+.12,.932,z+.11,.054,.10)
    for x in (-4.80, 4.80):
        m.box("blue", x,.49,5.10,3.60,.98,.68)
        m.box("metal", x,1.02,5.10,3.67,.075,.79)
        m.solid("Serving counter collision", x,.52,5.10,3.65,1.04,.77)
    for x in (-2.24,2.24):
        lane_inlay(m,x,0,.18,10.48,"paper")
    if quiet:
        glass_case(m,3.90,5.54,2.45)
        for x in (-5.60,-5.05,-4.50):
            m.cylinder("paper",x,1.23,5.11,.16,.09)


def gym(m, late=False):
    lane_inlay(m,0,0,15.1,10.95,"gym")
    for z in (-4.23,4.23):
        m.box("chalk",0,.061,z,12.05,.011,.072)
    for x in (-6.02,6.02):
        m.box("chalk",x,.061,0,.072,.011,8.52)
    m.box("chalk",0,.061,0,12.08,.011,.075)
    for j in range(24):
        a=math.tau*j/24
        m.box("chalk",1.24*math.sin(a),.061,1.24*math.cos(a),.34,.011,.064,
              360*j/24)
    for X in (-6.08,6.08):
        for x in (X-.37,X+.37):
            m.box("wood",x,1.38,4.86,.09,2.76,.154)
        for i in range(11):
            m.box("wood",X,.19+i*.231,4.82,.76,.063,.078)
        bench(m,X,-3.73,2.43,90)
        for z in (-.9,1):
            m.box("brick",X,.078,z,.71,.13,1.42, 0)
    for x in (-4.94,4.94):
        m.box("paper",x,2.27,5.40,1.25,.78,.062)
        m.box("brick",x,2.11,5.35,.49,.26,.024)
    if late:
        for x in (-3.62,3.62):
            m.box("ink",x,.63,3.46,.81,1.24,.64)
            m.box("wood",x,1.28,3.46,.89,.075,.75)
            m.solid("Exercise plinth collision",x,.63,3.46,.83,1.27,.70)
        for dz in (-.21,.21):
            m.box("brick",0,.018,-2.35+dz,2.43,.011,.042)


def service(m, records=False):
    for x in (-5.55,5.55):
        for z in (-2.91,2.61):
            m.box("metal",x,1.02,z,2.34,2.04,.68)
            m.solid("Shelving collision",x,1.02,z,2.31,2.04,.67)
            for shelf in range(4):
                y=shelf*.48+.19
                m.box("wood",x,y,z-.34,2.24,.058,.14)
                for slot in range(5):
                    X=x+(.42*(slot-2))
                    if (shelf+slot)%4==3:
                        continue
                    m.box("paper" if (shelf+slot)%3 else "blue",X,y+.17,z-.40,.30,.28,.11)
                    if records:
                        m.box("ink",X,y+.18,z-.458,.13,.032,.009)
        for z in (-4.89,4.89):
            m.box("metal",x,1.55,z,.075,.075,1.41)
            m.box("metal",x-.18,.40,z,.075,.75,.075)
    if records:
        glass_case(m,-4.27,5.60,3.58)
    else:
        # Loose pipe presents the scale of a child's corridor rather than industrial horror.
        for x in (-6.82,6.82):
            m.box("mint",x,1.37,4.93,.16,2.74,.17)
            m.box("metal",x,2.61,4.33,.16,.16,1.24)
            for y in (.39,1.47,2.42):
                m.box("metal",x,y,4.94,.27,.079,.26)


def library(m, kind):
    service(m,True)
    if kind == "choice":
        for x in (-1.12,1.12):
            lane_inlay(m,x,.49,.70,.70,"mint")
    if kind == "treasure":
        lane_inlay(m,0,.30,2.58,1.19,"blue")
        lane_inlay(m,1.70,.57,.70,.93,"chalk")
    if kind == "secret":
        m.box("wood",0,.44,2.78,1.16,.85,.66)
        m.box("metal",0,.90,2.79,1.18,.07,.68)
        lane_inlay(m,0,2.16,1.22,.16,"paper")
    if kind == "mirror":
        m.box("wood", -2.42,.93,2.28,1.07,1.85,.22)
        m.box("blue", -2.42,1.06,2.14,.91,1.40,.065)
        m.box("chalk", -2.53,1.20,2.090,.035,1.04,.006,0)
        m.solid("Mirror backing", -2.42,.84,2.27,1.0,1.68,.22)


def assembly(m):
    # Seating bank compresses into the perimeter; the live boss/loot/exit remain unobstructed.
    for x in (-5.47,5.47):
        for z in (-3.32,2.62,3.77):
            bench(m,x,z,1.85)
    for i in range(4):
        for sign in (-1,1):
            x=sign*(3.52+i*.72)
            m.box("brick",x,1.62,5.53,.65,2.45,.113)
            m.box("ink",x-.28,1.62,5.46,.065,2.45,.055)
    for x in (-6.54,6.54):
        m.box("wood",x,.40,4.42,.91,.80,.83)
        m.box("ink",x,.53,4.02,.72,.36,.065)
    lane_inlay(m,0,3.74,6.25,1.41,"wood")
    lane_inlay(m,0,2.98,6.25,.09,"chalk")
    for shift in (-2.5,2.5):
        lane_inlay(m,shift,-.22,.09,6.0,"brick")
    glass_case(m,-3.26,5.38,2.72)

# Identity, Russian minimap title, RoomKind flags, layout art, difficulty, weight
ROOMS = [
    ("vestibule", "Вестибюль после звонка", 1, vestibule, 0, 15),
    ("long-corridor", "Коридор с одинаковыми дверями", 2, hallway, 1, 16),
    ("returning-corridor", "Коридор, который возвращается", 2, lambda m:hallway(m,1), 2, 13),
    ("classroom", "Класс 204", 2, classroom, 1, 16),
    ("two-blackboards", "Класс с двумя досками", 2, lambda m:classroom(m,True), 2, 13),
    ("cloakroom", "Раздевалка", 2, cloakroom, 1, 14),
    ("canteen", "Столовая после перемены", 2, canteen, 2, 14),
    ("gym", "Спортзал без свистка", 2, gym, 3, 14),
    ("service-closet", "Подсобка", 2, service, 2, 15),
    ("records-cage", "Архив за решёткой", 2, lambda m:service(m,True), 3, 14),
    ("locked-library", "Школьная библиотека", 4, lambda m:library(m,"treasure"), 0, 12),
    ("counter", "Буфет", 8, lambda m:canteen(m,True), 0, 12),
    ("supply-trunk", "Кладовая с чемоданом", 16|2048, lambda m:library(m,"secret"), 0, 11),
    ("yearbook", "Архив класса", 32|512, lambda m:library(m,"choice"), 0, 10),
    ("gym-trial", "Малый спортивный зал", 128, lambda m:gym(m,True), 2, 11),
    ("mirror", "Кривое зеркало у учительской", 256, lambda m:library(m,"mirror"), 0, 9),
    ("assembly-hall", "Актовый зал", 64, assembly, 3, 10),
]


def special(go, cmp, script_guid, class_name, fields):
    return f"""--- !u!114 &{cmp}
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {fref(go)}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fref(11500000,script_guid)}
  m_Name:
  m_EditorClassIdentifier: Assembly-CSharp::FamilyPortrait.Childhood.{class_name}
{fields}"""


def art(id_, painter, serial, kind):
    stage=StageMesh()
    wall_details(stage,serial)
    painter(stage)
    resources_anchor=None
    component=None
    if id_ == "counter":
        resources_anchor=("KitchenRoundTable",(4.84,0,4.55))
    elif id_ == "supply-trunk":
        resources_anchor=("HardshellSuitcase",(0,0,2.47))
    elif id_ == "gym-trial":
        resources_anchor=("Physical education hand bell",(-.93,0,2.42))
        stage.cylinder("wood",-.93,.36,2.42,.32,.69)
        stage.cylinder("metal",-.93,.74,2.42,.18,.15)
        stage.cylinder("lamp",-.93,.835,2.42,.065,.09)
        component=("7156fac2b9934e41a127552c07974aba","ChallengeBell","  interactionRadius: 1.65\n  lamp: {fileID: 0}\n")
    elif id_ == "mirror":
        resources_anchor=("Mirror offer area",(-2.42,0,1.82))
        component=("ca087b0abd8946f6ac0d69a689565739","CurseMirror","  interactionRadius: 1.65\n  price: 2\n  offerLight: {fileID: 0}\n")
    elif id_ == "yearbook":
        # Ordinary Event / choice room shares art but avoids bedroom-specific text and rewards.
        glass_case(stage,3.8,5.49,3.5)
    path=f"Art/school1-{id_}.asset"
    stage.save(path)
    shell_mod=""
    nested = nest(SHELL_GUID,SCHOOL_SHELL_TRANSFORM, modifications=shell_mod)
    children = [18002,10004,31001,31004] + [20001+3*i for i in range(len(stage.colliders))]
    if resources_anchor:
        children.append(30002)
    if kind==64:
        children.append(BOSS_ORIGIN)
    prefab = HEADER+node("school1-"+id_,10001,10002,children=children)+nested
    prefab += node("School architecture and furniture",10003,10004,10002,components=(10005,10006),layer=9)
    prefab += mesh_renderer(10003,10005,10006,path,stage.by_material)
    for i, pos in enumerate(((-5.3,2.33,2.78),(5.3,2.33,-2.74))):
        go=31000+i*3
        prefab += node("Fluorescent spill",go,go+1,10002,components=(go+2,),pos=pos)
        light = RENDER_DOCS[4917660671222547892].replace("&4917660671222547892", f"&{go+2}",1)
        light = light.replace(fref(7956956046281097063),fref(go))
        light = re.sub(r"(?m)(m_Color: ).+",r"\g<1>{r: 0.72, g: 0.88, b: 0.83, a: 1}",light)
        prefab += light.replace("m_Intensity: 2.2","m_Intensity: 1.65").replace("m_Range: 5.1","m_Range: 4.65")
    for i,(name, pos, size) in enumerate(stage.colliders):
        go=20000+3*i
        prefab += node(name,go,go+1,10002,components=(go+2,),pos=pos,layer=8)
        prefab += collider(go,go+2,size)
    if resources_anchor:
        name, pos=resources_anchor
        prefab += node(name,30001,30002,10002,components=(30003,) if component else (),pos=pos)
        if component:
            prefab += special(30001,30003,*component)
    if kind==64:
        prefab += extraction(C1 / "Rooms/dinner-arena.prefab",[BOSS_ORIGIN],{BOSS_ORIGIN:(5077023460574491549,10002)})
    write(f"Rooms/school1-{id_}.prefab",prefab,"PrefabImporter")


ENTRIES = [(0,.03,4.65),(6.65,.03,0),(0,.03,-4.65),(-6.65,.03,0)]
SPAWNS = [(-2.66,.03,2.54),(2.66,.03,2.54),(-2.66,.03,-2.54),(2.66,.03,-2.54),(0,.03,0)]


def templates():
    base=(C2 / "Layout/ch2-stretched-hall.asset").read_text()
    out=[]
    for i,(id_,label,kind,painter,difficulty,weight) in enumerate(ROOMS):
        art(id_, painter,i,kind)
        ident="school1-"+id_
        template=re.sub("(?m)^  m_Name: .+","  m_Name: "+ident,base)
        template=re.sub("(?m)^  identifier: .+","  identifier: "+ident,template)
        template=re.sub("(?m)^  title: .+",lambda _: "  title: "+json.dumps(label,ensure_ascii=True),template)
        template=re.sub("(?m)^  environment: .+","  environment: "+fref(10001,guid("Rooms/"+ident+".prefab")),template)
        template=re.sub("(?m)^  roomKinds: .+","  roomKinds: "+str(kind),template)
        template=re.sub("(?m)^  supportedExits: .+","  supportedExits: "+str(8 if kind==1 else 15),template)
        template=re.sub("(?m)^  difficulty: .+","  difficulty: "+str(difficulty),template)
        template=re.sub("(?m)^  weight: .+","  weight: "+str(weight),template)
        spawns=SPAWNS if kind==2 or kind==128 else [(0,.03,0)] if kind==64 else []
        template=re.sub(r"(?s)  enemySpawns:.*?(?=  rewardPoint:)",
            lambda _:"  enemySpawns:" + ("\n"+"".join("  - "+vec(p)+"\n" for p in spawns) if spawns else " []\n"),template)
        prize=(-1.85,.025,-.95) if kind==64 else (0,.025,.33)
        template=re.sub("(?m)^  rewardPoint: .+","  rewardPoint: "+vec(prize),template)
        fill=[(.72,.83,.77),(.67,.77,.84),(.78,.82,.68),(.73,.82,.83)][i%4]
        template=re.sub("(?m)^  fillColor: .+","  fillColor: "+color(fill),template)
        path=f"Layout/{ident}.asset"
        write(path,template,"NativeFormatImporter",11400000)
        out.append(guid(path))
    return out


def make_config(guids):
    base=(C2 / "Resources/ChildhoodII/ChildhoodIIFloor.asset").read_text()
    settings={
        "m_Name":"SchoolIFloor", "minRooms":9,"maxRooms":13,"minimumBossDistance":5,
        "shopChance":57,"secretChance":55,"eventChance":50,"challengeChance":40,"curseChance":29,
        "choiceChance":80,"sonyaChance":0,"abandonedChance":27,
        "rareRewardChance":18,"campaignRareRewardChance":29,
        "earlyBudget":3,"lateBudget":7,"crampedBudget":4,"specialChance":67,"eliteChance":22,
        "entryClearance":3.10,"waveDelay":1.45,"ambushDelay":0.92,"attackGap":.34
    }
    for k,v in settings.items():
        base=re.sub(fr"(?m)^( +{k}: ).+",lambda m:m[1]+str(v),base)
    base=re.sub(r"(?s)  templates:.*?(?=  preferDistinctCombatTemplates:)","  templates:\n"+"".join(
        "  - "+fref(11400000,g,2)+"\n" for g in guids),base)
    base=re.sub(r"(?s)  sonyaReplacementTemplates:.*$", "  sonyaReplacementTemplates: []\n",base)
    write("Resources/SchoolI/SchoolIFloor.asset",base,"NativeFormatImporter",11400000)


if __name__ == "__main__":
    make_materials()
    make_shell()
    make_config(templates())
    for directory in (ROOT,*sorted(p for p in ROOT.rglob("*") if p.is_dir())):
        folder_meta(directory)
    print(f"Generated {len(ROOMS)} School I templates and room prefabs.")
