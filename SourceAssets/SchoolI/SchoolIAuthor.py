"""Rebuild editable School I scenes, materials, and catalog; Python 3 with NumPy (Blender bundled Python).

The settled Childhood door/physics shell and Big Mouth encounter are reused without
changes to their source assets. The school meshes, palette and texture tiles are original
mesh and texture art, separate from gameplay and from the Childhood dressing.
"""
from pathlib import Path
import hashlib
import json
import math
import random
import re
import struct

from SchoolILibrary import SurfaceMesh, export
from SchoolIMeshIndex import encode_faces, STRIDE
from SchoolITextures import SURFACES, pixels
from SchoolIFinishes import PROFILES, ROOM_PROFILE, finish, gym_details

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
        path.write_text("\n".join(line.rstrip() for line in data.splitlines()) + "\n", encoding="utf-8", newline="\n")
    meta = f"fileFormatVersion: 2\nguid: {guid(path)}\n"
    if kind == "texture":
        source = (C2 / "Materials/Watermarked parquet.png.meta").read_text()
        meta = re.sub(r"(?m)^guid: \w+", f"guid: {guid(path)}", source)
    else:
        meta += f"{kind}:\n  externalObjects: {{}}\n"
        if file_id is not None:
            meta += f"  mainObjectFileID: {file_id}\n"
    path.with_name(path.name + ".meta").write_text(
        "\n".join(line.rstrip() for line in meta.splitlines()) + "\n", encoding="utf-8", newline="\n")


def folder_meta(path):
    if path == ROOT:
        g = guid("root-folder")
    else:
        g = guid(path)
    path.with_name(path.name + ".meta").write_text(
        f"fileFormatVersion: 2\nguid: {g}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n",
        encoding="utf-8", newline="\n",
    )


def fmt(n):
    return f"{n:.6g}" if abs(n) >= 1e-10 else "0"


def vec(xyz):
    return "{" + ", ".join(f"{axis}: {fmt(val)}" for axis, val in zip("xyzw", xyz)) + "}"


def color(rgb):
    return "{" + ", ".join(f"{axis}: {fmt(val)}" for axis, val in zip("rgba", (*rgb, 1))) + "}"


def fref(file_id, asset=None, kind=3):
    return f"{{fileID: {file_id}, guid: {asset}, type: {kind}}}" if asset else f"{{fileID: {file_id}}}"


MATERIALS = {**SURFACES, "gymBulb": (None, '', (1,.79,.48), (1,1))}
MAT_GUIDS = {name: guid(f"Materials/{name}.mat") for name in MATERIALS}


def make_materials():
    source = (C2 / "Materials/Faded enamel.mat").read_text()
    for name, (base, mode, rgb, tile) in MATERIALS.items():
        doc = source.replace("m_Name: Faded enamel", "m_Name: "+name)
        doc = re.sub(r"(?m)(- _(?:BaseColor|Color): )[^\n]+",lambda m: m[1]+color(rgb),doc)
        if base:
            tex_path = f"Materials/{name}.png"
            write(tex_path, pixels(name,base,mode), "texture")
            tex = guid(tex_path)
            doc = re.sub(r"(- _(BaseMap|MainTex):\n        m_Texture: )[^\n]*\n        m_Scale: [^\n]*",
                         lambda m: m[1]+fref(2800000,tex)+f"\n        m_Scale: {vec(tile)}",doc)
        if name == "lamp":
            doc = doc.replace("m_ValidKeywords: []", "m_ValidKeywords:\n  - _EMISSION")
            doc = re.sub(r"(?m)(- _EmissionColor: )[^\n]+",r"\g<1>{r: 0.21, g: 0.27, b: 0.22, a: 1}",doc)
        if name == "gymBulb":
            doc = doc.replace("m_ValidKeywords: []", "m_ValidKeywords:\n  - _EMISSION")
            doc = doc.replace("m_LightmapFlags: 4", "m_LightmapFlags: 2")
            doc = re.sub(r"(?m)(- _EmissionColor: )[^\n]+",r"\g<1>{r: 1.65, g: 0.78, b: 0.24, a: 1}",doc)
        write(f"Materials/{name}.mat", doc, "NativeFormatImporter", 2100000)
    # Strengthen original surface maps without altering any mesh vertex streams.
    import SchoolIPBR
    SchoolIPBR.run()
    # Replace the legacy base maps with the complete original V2 school set.
    from RegenerateSchoolTexturesV2 import run as regenerate_v2
    regenerate_v2(ROOT / 'Materials')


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


class StageMesh(SurfaceMesh):
    """Static school silhouettes grouped in one editable mesh per room.

    Collision is deliberately represented by separate small authoring colliders.
    Frame contact, door trigger and collider logic remain the tested shared prefabs.
    """
    def __init__(self):
        self.by_material = {}
        self.colliders = []
        self.fixture_colliders = []
        self.placements = []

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

    def fixture_solid(self,name,x,y,z,w,h,d):
        # Append these architecture-only blockers after existing furniture IDs.
        self.fixture_colliders.append((name,(x,y,z),(w,h,d)))

    def save(self,path):
        original=MESH_EXAMPLE.read_text()
        vertex,index,sub=[],[],[]
        # Only runtime room bakes are deduplicated. Both exports need outward faces.
        deduplicate=path.startswith("Art/")
        source_points=[]
        for material, faces in self.by_material.items():
            first, idx_start=len(vertex),len(index)
            rows,indices=encode_faces(faces,first,deduplicate)
            vertex.extend(rows)
            index.extend(indices)
            points=[point for face in faces for point in face]
            source_points.extend(points)
            bounds=self.bounds(points)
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
        from SchoolIMeshIndex import align_winding
        align_winding(b"".join(vertex),index)
        data = struct.pack("<" + "H"*len(index), *index).hex()
        vdata = b"".join(vertex).hex()
        original = original.replace("m_Name: Chipped joint profile", "m_Name: " + Path(path).stem)
        original = re.sub(r"(?s)(  m_SubMeshes:\n).*?(?=  m_Shapes:)", lambda m:m[1]+"".join(sub), original)
        original = re.sub(r"(?m)(  m_IndexBuffer: ).*", lambda m:m[1]+data, original)
        original = re.sub(r"(?m)(    m_VertexCount: )\d+",lambda m:m[1]+str(len(vertex)),original)
        original = re.sub(r"(?m)(    m_DataSize: )\d+",lambda m:m[1]+str(len(vertex)*STRIDE),original)
        original = re.sub(r"(?m)(    _typelessdata: ).*",lambda m:m[1]+vdata,original)
        original = re.sub(r"(?m)(^  m_LocalAABB:\n)(    m_Center: .*\n    m_Extent: .*\n)",
                          lambda m:m[1]+self.bounds(source_points).replace("      m_","    m_"),original)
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


def lane_inlay(m, x,z,w,d, material="blue", lift=0):
    # Mats sit above the painted lines they cover. Keep the bottom embedded.
    m.box(material,x,.036+lift*.5,z,w,.018+lift,d)


def wall_details(m, variant, panel):
    from SchoolIWallBands import dado, spans
    # The inherited camera-facing walls are South/East cutaways (.431m),
    # North/West are full-height. Attach the finish to the actual inner face.
    for sign in (-1, 1):
        for offset,length in spans(8):
            material = "blue" if panel == "mint" and (variant+sign)%3 == 0 else panel
            dado(m, 'x', sign*6, -sign, offset, length, sign>0, material, 'metal', 'chalk')
        for offset,length in spans(6):
            material = "blue" if panel == "mint" and variant%2 else panel
            dado(m, 'z', sign*8, -sign, offset, length, sign<0, material, 'metal', 'metal')
    # A fixture cannot hang from the absent upper half of the east wall.
    # Retain the western pair and seat their rear envelopes at x=-8.
    m.prop("wall-tube-light", -7.87, -3.23, y=2.06, yaw=90, scale=1.30)
    m.prop("ceiling-panel-strip", -7.6725, 3.35, y=2.77, yaw=90)



def architecture(m, kind, x, z, number=None, yaw=0, scale=1):
    """False perspective and room-built fixtures; never install fake doors on door lanes."""
    if kind == "door":
        m.box("wood",x,1.06*scale,z,.91*scale,2.12*scale,.075,yaw)
        for offset in (-.48,.48):
            m.box("metal",x+offset*scale,1.10*scale,z,.071,2.2*scale,.13)
        m.box("metal",x,2.20*scale,z,1.02*scale,.075,.13)
        face_z = z+(.05 if yaw==180 else -.05)
        # Signs at the left wall read from the side of play, not through the faux door.
        if yaw==180:
            m.box("enamel",x,2.31*scale,face_z,.35,.15,.035)
        else:
            plate(m,number,x,face_z,2.31*scale)
        handle_x=x+(.32*scale if yaw==180 else -.32*scale)
        m.box("chrome",handle_x,1.05*scale,face_z,.105,.032,.066)
        # This is a fixed decorative panel, never a traversable RoomOpening.
        # Its face is nearly .4m in front of the inherited shell wall.
        m.fixture_solid("Fixed false door panel",x,1.10*scale,z,1.02*scale,2.20*scale,.13)
    elif kind == "steps":
        for i in range(5):
            m.box("floorTile",x,.055*(i+1),z+i*.29,1.60,.11*(i+1),.29)
            m.box("metal",x,.111*(i+1),z+i*.29-.112,1.60,.018,.036)
        for dx in (-.79,.79):
            for dz in (0,1.13):
                m.box("metal",x+dx,.51+dz*.23,z+dz,.052,.90,.056)
        m.solid("False stair and rail",x,.55,z+.57,1.60,1.10,1.45)
    elif kind == "coat":
        a=math.radians(yaw)
        c,s=math.cos(a),math.sin(a)
        def panel(material, dx,y,dz,w,h,d):
            m.box(material,x+(c*dx+s*dz)*scale,y*scale,z+(-s*dx+c*dz)*scale,
                w*scale,h*scale,d*scale,yaw)
        panel("varnish",0,.89,.145,1.02,1.78,.075)
        panel("metal",0,1.38,.074,.93,.056,.061)
        for i,dx in enumerate((-.34,0,.34)):
            panel("chrome",dx,1.34,.005,.041,.11,.14)
            if i!=1:
                panel("fabric" if i==0 else "rustRed",dx,.97,-.058,.227,.54,.11)
                panel("felt",dx,.78,-.079,.091,.18,.023)
    elif kind == "toilet":
        # Glazed ceramic bowl with an open, shaded ring and exposed cistern pipe.
        m.box("ceramic",x,.68,z+.21,.38,.32,.165)
        m.box("chrome",x,.37,z+.21,.048,.31,.043)
        m.box("ceramic",x,.12,z,.215,.24,.25)
        m.box("ceramic",x,.255,z,.32,.085,.38)
        m.box("ink",x,.303,z-.015,.22,.021,.25)
        for dx in (-.127,.127):
            m.box("ceramic",x+dx,.319,z-.014,.055,.038,.34)
        for dz in (-.155,.145):
            m.box("ceramic",x,.319,z+dz,.24,.038,.053)
    elif kind == "partition":
        m.box("mint",x,1.04,z,1.15,1.94,.075)
        for offset in (-.53,.53):
            m.box("metal",x+offset,.93,z,.065,1.86,.09)
        m.fixture_solid("Fixed toilet partition",x,1.04,z,1.15,1.94,.09)
    elif kind == "grille":
        for i in range(8):
            m.box("metal",x+.12*i,.99,z,.026,1.83,.026)
        for h in (.18,1.76):
            m.box("metal",x+.42,h,z,.91,.041,.039)
        m.fixture_solid("Fixed archive grille",x+.42,.99,z,.91,1.83,.08)
    elif kind == "dais":
        m.box("varnish",x,.12,z,2.14,.24,1.42)
        m.box("rustRed",x,.105,z-.71,2.14,.21,.062)
        m.solid("Side of assembly stage",x,.12,z,2.14,.24,1.42)
    elif kind == "crate":
        m.box("wood",x,.18,z,.83,.36,.51)
        m.box("metal",x,.376,z,.86,.032,.54)
        for dx in (-.24,.24):
            m.box("metal",x+dx,.19,z-.266,.041,.34,.036)
    elif kind == "mirror":
        m.box("wood",x,1.04,z,1.02,1.79,.12)
        m.box("glassGreen",x,.99,z-.068,.87,1.56,.027,-2)
        m.box("ink",x+.14,1.58,z-.089,.113,.22,.025,11)
        # The offer interaction remains in front of the glass, where Adam can stand.
        m.fixture_solid("Fixed mirror back",x,1.04,z,1.02,1.79,.15)
    else:
        raise ValueError(f"Unknown architecture fixture {kind}")


# Identity, Russian minimap title, RoomKind flags, difficulty, weight
ROOMS = [
    ("vestibule", "Вестибюль после звонка", 1, 0, 15),
    ("long-corridor", "Коридор с одинаковыми дверями", 2, 1, 16),
    ("returning-corridor", "Коридор, который возвращается", 2, 2, 13),
    ("classroom", "Класс 204", 2, 1, 16),
    ("two-blackboards", "Класс с двумя досками", 2, 2, 13),
    ("cloakroom", "Раздевалка", 2, 1, 14),
    ("canteen", "Столовая после перемены", 2, 2, 14),
    ("gym", "Спортзал без свистка", 2, 3, 14),
    ("service-closet", "Подсобка", 2, 2, 15),
    ("records-cage", "Архив за решёткой", 2, 3, 14),
    ("locked-library", "Школьная библиотека", 4, 0, 12),
    ("counter", "Буфет", 8, 0, 12),
    ("supply-trunk", "Кладовая с чемоданом", 16|2048, 0, 11),
    ("yearbook", "Архив класса", 32|512, 0, 10),
    ("gym-trial", "Малый спортивный зал", 128, 2, 11),
    ("mirror", "Кривое зеркало у учительской", 256, 0, 9),
    ("assembly-hall", "Актовый зал", 64, 3, 10),
    ("computer-lab", "Кабинет информатики", 2, 2, 13),
    ("chemistry", "Кабинет химии", 2, 3, 12),
    ("biology", "Кабинет биологии", 2, 2, 13),
    ("medical", "Медкабинет", 2, 2, 10),
    ("principal", "Кабинет директора", 2, 3, 9),
    ("staff-room", "Учительская", 2, 2, 10),
    ("toilets", "Туалет у лестницы", 2, 1, 11),
    ("workshop", "Кабинет труда", 2, 2, 13),
    ("back-stairs", "Чёрная лестница", 2, 2, 10),
    ("glass-corridor", "Галерея грамот", 2, 1, 12),
    ("janitor-annex", "Хозяйственный блок", 2, 2, 11),
    ("reading-room", "Читальный зал", 2, 1, 12),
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


def art(id_, serial, kind):
    stage=StageMesh()
    panel,_,spill_colors,spill_strength = PROFILES[ROOM_PROFILE[id_]]
    wall_details(stage,serial,panel)
    finish(stage,id_)
    import SchoolICompositions
    import SchoolICompositionPolish
    SchoolICompositionPolish.finishes(stage,id_,ROOM_PROFILE[id_])

    SchoolICompositions.build(id_, stage.prop,
        lambda *args: lane_inlay(stage, *args),
        lambda *args: architecture(stage, *args))
    SchoolICompositionPolish.stage(stage,id_)
    if id_ == 'gym':
        gym_details(stage, wide=False)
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
    path=f"Art/school1-{id_}.asset"
    stage.save(path)
    stage.colliders.extend(stage.fixture_colliders)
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
        light = re.sub(r"(?m)(m_Color: ).+",lambda m: m[1]+color(spill_colors[i]),light)
        prefab += light.replace("m_Intensity: 2.2",f"m_Intensity: {spill_strength[i]}").replace("m_Range: 5.1","m_Range: 5.2")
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
    import SchoolIRoomFormats
    import SchoolIRoomShapes
    for i,(id_,label,kind,difficulty,weight) in enumerate(ROOMS):
        art(id_,i,kind)
        if id_ in SchoolIRoomFormats.FORMATS:
            SchoolIRoomFormats.export(id_)
        if id_ in SchoolIRoomShapes.CUTOUTS:
            SchoolIRoomShapes.export(id_)
        ident="school1-"+id_
        template=re.sub("(?m)^  m_Name: .+","  m_Name: "+ident,base)
        template=re.sub("(?m)^  identifier: .+","  identifier: "+ident,template)
        template=re.sub("(?m)^  title: .+",lambda _: "  title: "+json.dumps(label,ensure_ascii=True),template)
        template=re.sub("(?m)^  environment: .+","  environment: "+fref(10001,guid("Rooms/"+ident+".prefab")),template)
        if id_ in SchoolIRoomFormats.FORMATS:
            w,d=SchoolIRoomFormats.FORMATS[id_]
            template=re.sub(r"(?m)^  environment: .+$",lambda m:m[0]+"\n  schoolFormatEnvironment: "+fref(10001,guid("Rooms/"+ident+"-format.prefab"))+"\n  schoolFormatSize: "+vec((w,d)),template)
        if id_ in SchoolIRoomShapes.CUTOUTS:
            template=re.sub(r"(?m)^  environment: .+$",lambda m:m[0]+SchoolIRoomShapes.shape_field(id_),template)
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
    export(StageMesh, mesh_renderer, node, write, HEADER)
    make_config(templates())
    for directory in (ROOT,*sorted(p for p in ROOT.rglob("*") if p.is_dir())):
        folder_meta(directory)
    print(f"Generated {len(ROOMS)} School I templates and room prefabs.")
