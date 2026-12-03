"""Offline authoring tool for the editable Stage 02 scene prefab. Run from repo root.
Uses the shipped Childhood kit, materials, and RoomDoor prefab; does not execute in Unity.
"""
from pathlib import Path
import math
import re
import hashlib
import random

from PIL import Image, ImageDraw

ASSET = Path('Assets/_Game')
OUTPUT = ASSET / 'Prefabs/Environment/Stage02'
ART = ASSET / 'Art/Environment/Stage02'
ROOT_GUID = '3d032db8ec4041f0a573b3843c4aca02'
HEADER = '%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n'
ZERO_GUID = '0000000000000000e000000000000000'
TEMPLATE = ASSET / 'Scenes/Childhood.unity'
STOCK = ASSET / 'Art/Environment/Childhood/Materials'
INTRO = ASSET / 'Art/Materials/Intro'

def write(path, content):
    path.write_text('\n'.join(line.rstrip() for line in content.split('\n')), encoding='utf-8', newline='\n')

def guid(path):
    return re.search(r'^guid: (\w+)$', Path(str(path) + '.meta').read_text(), re.M)[1]

def deterministic_guid(path):
    return hashlib.md5(('family-portrait-stage02-rooms:' + path.as_posix()).encode()).hexdigest()

def meta(path, contents, fixed=None):
    g = fixed or deterministic_guid(path)
    write(Path(str(path) + '.meta'), f'fileFormatVersion: 2\nguid: {g}\n{contents}')
    return g

for d in [OUTPUT, ART]:
    d.mkdir(exist_ok=True, parents=True)
    meta(d, 'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n')

def vector(seq, axes='xyz'):
    return '{' + ', '.join(f'{axis}: {float(value):.8g}' for axis, value in zip(axes, seq)) + '}'

def rot(yaw=0, pitch=0, roll=0):
    y,x,z=[math.radians(a)/2 for a in (yaw,pitch,roll)]
    a,b,c,d,e,f=math.cos(x),math.cos(y),math.cos(z),math.sin(x),math.sin(y),math.sin(z)
    return (b*d*c+e*a*f, e*a*c-b*d*f, b*a*f-e*d*c, b*a*c+e*d*f)

def paint(name, stock, tint, tile=None):
    path=ART / (name + '.mat')
    contents=stock.read_text()
    contents=re.sub(r'^  m_Name: [^\n]+$', '  m_Name: ' + name, contents, flags=re.M)
    for prop in ['_BaseColor','_Color']:
        contents=re.sub(r'^    - '+prop+r': \{[^}]+\}', f'    - {prop}: ' + vector(tint, 'rgba'),contents,flags=re.M)
    if tile:
        for prop in ['_BaseMap','_MainTex']:
            contents=re.sub(r'(    - '+prop+r':\n        m_Texture: [^\n]+\n        m_Scale:) \{[^}]+\}',r'\1 '+vector(tile, 'xy'),contents)
    write(path,contents)
    return meta(path, 'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n')

def art_texture(name, illustration):
    w,h=512,352
    rng=random.Random(name)
    image=Image.new('RGB',(w,h))
    image.putdata([(int(205+s),int(184+s),int(149+s)) for s in (rng.gauss(0,4)+7*(math.sin(x/57)+math.cos(y/91)) for y in range(h) for x in range(w))])
    d=ImageDraw.Draw(image)
    for i in range(225):
        x,y=rng.randint(0,w-1),rng.randint(0,h-1)
        d.line((x,y,x+rng.choice([-2,-1,1,2]),y+2),fill=(191,168,139),width=1)
    def scribble(points,color,width=6):
        for i in range(4):
            path=[(x+rng.randint(-3,3),y+rng.randint(-3,3)) for x,y in points]
            d.line(path,fill=color,width=max(1,width+i-2),joint='curve')
    def key(x,y,strokes):
        pencil=(62,58,52)
        scribble([(x-29,y-27),(x+31,y-27),(x+31,y+27),(x-31,y+27),(x-29,y-27)],pencil,3)
        for stroke in strokes: scribble([(x+a,y+b) for a,b in stroke],pencil,4)
    rust=(128,53,46); pencil=(53,52,48)
    if illustration=='move':
        key(256,112, [[(-17,-17),(-10,16),(0,-5),(9,15),(16,-17)]])
        key(180,184, [[(-14,17),(0,-18),(13,17)],[(-8,6),(8,6)]])
        key(256,184, [[(13,-15),(-13,-15),(-14,0),(12,1),(13,15),(-14,16)]])
        key(332,184, [[(-11,16),(-11,-15),(4,-15),(15,-6),(15,6),(4,16),(-11,16)]])
        scribble([(149,266),(372,263),(338,242),(372,263),(337,283)],rust)
    elif illustration=='aim':
        scribble([(172,243),(146,215),(150,138),(174,102),(216,97),(256,118),(272,162),(263,229),(228,255),(197,255),(172,243)],pencil)
        scribble([(211,99),(211,166)],pencil)
        scribble([(167,172),(260,172)],pencil)
        scribble([(199,95),(190,70),(207,45),(245,47)],pencil,4)
        ellipse=[(354+40*math.cos(i*math.tau/24),174+40*math.sin(i*math.tau/24)) for i in range(25)]
        scribble(ellipse,rust)
        scribble([(298,174),(410,174)],rust,4);scribble([(354,121),(354,228)],rust,4)
    else:
        scribble([(96,217),(122,189),(142,191),(182,159),(211,139),(238,143),(257,168),(301,170)],pencil)
        scribble([(301,170),(261,196),(240,221),(193,235),(145,231),(96,217)],pencil)
        scribble([(148,220),(200,223),(233,204),(265,188)],pencil,4)
        for x,y in [(309,180),(345,176),(384,172)]:
            scribble([(x,y-34),(x+17,y-14),(x+20,y+4),(x+8,y+27)],rust,5)
        scribble([(240,119),(254,91),(290,78),(318,88)],pencil,4)
        scribble([(301,71),(319,88),(298,105)],pencil,4)
    path=ART/(name+'.png');image.save(path,optimize=True)
    tex=meta(path,'TextureImporter:\n  serializedVersion: 13\n  mipmaps:\n    enableMipMap: 1\n    sRGBTexture: 1\n  isReadable: 0\n  maxTextureSize: 512\n  textureSettings:\n    filterMode: 1\n    wrapU: 1\n    wrapV: 1\n  textureCompression: 1\n')
    mat=ART/(name+'.mat')
    template=(STOCK/'Wallpaper.mat').read_text()
    template=template.replace('  m_Name: Wallpaper','  m_Name: '+name)
    template=template.replace(guid(ASSET/'Art/Environment/Childhood/Textures/Wallpaper.png'),tex)
    write(mat,template)
    return meta(mat,'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n')

floor_h=paint('Hall Scuffed Floorboards',STOCK/'Floorboards.mat',(.52,.46,.39,1),(4,2))
floor_p=paint('Playroom Cold Floorboards',STOCK/'Floorboards.mat',(.61,.57,.53,1),(5,4))
paper_h=paint('Hall Nicotine Wallpaper',STOCK/'Wallpaper.mat',(.75,.68,.52,1),(4,1))
paper_p=paint('Playroom Pale Wallpaper',STOCK/'Wallpaper.mat',(.60,.74,.72,1),(4,1))
trim=guid(INTRO/'Bedroom · Dark bedroom molding.mat')
blue=guid(INTRO/'Bedroom · Blue paint.mat')
plaster=guid(INTRO/'Dark passage · damp plaster.mat')
cap=guid(INTRO/'Bedroom · Aged blonde trim.mat')
tut_mats=[art_texture('Pencil '+name.title(),name) for name in ['move','aim','scream']]

scene=TEMPLATE.read_text()
light_template=re.search(r'^--- !u!108 &88006647\n([\s\S]*?)(?=^---)',scene,re.M)[1]

class Scene:
    def __init__(self):
        self.nodes={}
        self.fixed=set()
        self.docs=[]
        self.counter=510000

    def fixed_id(self, fx=None):
        if fx is None:
            self.counter+=10;fx=self.counter
        if fx in self.fixed:
            raise ValueError(f'Transform ID {fx} reused')
        self.fixed.add(fx)
        return fx

    def group(self,name,parent=0,pos=(0,0,0),scale=(1,1,1),rotation=(0,0,0,1),layer=0,active=True,fileid=None):
        i=self.fixed_id(fileid)
        self.nodes[i]=dict(name=name,parent=parent,pos=pos,scale=scale,rotation=rotation,layer=layer,active=active,children=[],comps=[])
        if parent: self.nodes[parent]['children'].append(i)
        return i

    def contract(self,i):
        return i-300000

    def comp(self,num,i,offset,content):
        self.nodes[i]['comps'].append(i+offset)
        self.docs.append(f'--- !u!{num} &{i+offset}\n'+content)

    def script(self,i,offset,script,fields):
        self.comp(114,i,offset,f'''MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {self.contract(i)}}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {script}, type: 3}}
  m_Name:
  m_EditorClassIdentifier:
{fields}''')

    def mesh(self, name, parent, p, s, mat, *, solid=False, visible=True, primitive=10202, layer=None, rotation=(0,0,0,1)):
        i=self.group(name,parent,p,s,rotation,layer=(8 if solid else 9) if layer is None else layer)
        if solid:
            self.comp(65,i,1,f'''BoxCollider:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {self.contract(i)}}}
  m_Material: {{fileID: 0}}
  m_IncludeLayers: {{serializedVersion: 2, m_Bits: 0}}
  m_ExcludeLayers: {{serializedVersion: 2, m_Bits: 0}}
  m_IsTrigger: 0
  m_ProvidesContacts: 0
  m_Enabled: 1
  serializedVersion: 3
  m_Size: {{x: 1, y: 1, z: 1}}
  m_Center: {{x: 0, y: 0, z: 0}}
''')
        if not visible: return i
        self.comp(33,i,2,f'''MeshFilter:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {self.contract(i)}}}
  m_Mesh: {{fileID: {primitive}, guid: {ZERO_GUID}, type: 0}}
''')
        self.comp(23,i,3,f'''MeshRenderer:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {self.contract(i)}}}
  m_Enabled: 1
  m_CastShadows: 0
  m_ReceiveShadows: 1
  m_DynamicOccludee: 1
  m_StaticShadowCaster: 0
  m_MotionVectors: 1
  m_LightProbeUsage: 1
  m_ReflectionProbeUsage: 1
  m_RenderingLayerMask: 1
  m_RendererPriority: 0
  m_Materials:
  - {{fileID: 2100000, guid: {mat}, type: 2}}
  m_StaticBatchInfo: {{firstSubMesh: 0, subMeshCount: 0}}
  m_StaticBatchRoot: {{fileID: 0}}
  m_ProbeAnchor: {{fileID: 0}}
  m_LightProbeVolumeOverride: {{fileID: 0}}
  m_SortingLayerID: 0
  m_SortingLayer: 0
  m_SortingOrder: 0
  m_AdditionalVertexStreams: {{fileID: 0}}
''')
        return i

    def prefab(self,path,name,parent,pos,angles=(0,0,0),scale=(1,1,1),fileid=None,door_state=None):
        path=ASSET/'Prefabs/Environment'/path
        s=path.read_text(); g=guid(path)
        root=re.search(r'^--- !u!4 &(-?\d+)\nTransform:\n([\s\S]*?)^  m_Father: \{fileID: 0\}', s,re.M)
        assert root, path
        # Find document independently; start of regex may include other transforms in a prefab.
        docs=re.findall(r'^--- !u!4 &(-?\d+)\nTransform:\n((?:(?!^---).+\n|\n)*)',s,re.M)
        src_t,src_body=next((doc,body) for doc,body in docs if re.search(r'^  m_Father: \{fileID: 0\}$',body,re.M))
        src_g=re.search(r'm_GameObject: \{fileID: (-?\d+)\}',src_body)[1]
        idx=self.fixed_id(fileid)
        inst=idx+2000000
        self.nodes[parent]['children'].append(idx)
        mods=[]
        def override(component,prop,value):
            mods.append(f'''    - target: {{fileID: {component}, guid: {g}, type: 3}}
      propertyPath: {prop}
      value: {value}
      objectReference: {{fileID: 0}}\n''')
        override(src_g,'m_Name',name)
        for field,values,keys in [('m_LocalPosition',pos,'xyz'),('m_LocalRotation',rot(*angles),'xyzw'),('m_LocalScale',scale,'xyz')]:
            for key, value in zip(keys,values):
                override(src_t, f'{field}.{key}', f'{value:.8g}')
        if door_state is not None:
            override(548242417800676738,'state',door_state)
            for key, value in zip('xyzw',rot(102 if door_state==1 else 0)):
                override(2622790305081008287,f'm_LocalRotation.{key}',f'{value:.8g}')
        self.docs.append(f'''--- !u!1001 &{inst}
PrefabInstance:
  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_Modification:
    serializedVersion: 3
    m_TransformParent: {{fileID: {parent}}}
    m_Modifications:
{''.join(mods)}    m_RemovedComponents: []
    m_RemovedGameObjects: []
    m_AddedGameObjects: []
    m_AddedComponents: []
  m_SourcePrefab: {{fileID: 100100000, guid: {g}, type: 3}}
--- !u!4 &{idx} stripped
Transform:
  m_CorrespondingSourceObject: {{fileID: {src_t}, guid: {g}, type: 3}}
  m_PrefabInstance: {{fileID: {inst}}}
  m_PrefabAsset: {{fileID: 0}}
''')
        return idx

    def light(self,name,parent,p,color,power,r):
        i=self.group(name,parent,p)
        cfg=re.sub(r'  m_GameObject: \{fileID: \d+\}',f'  m_GameObject: {{fileID: {self.contract(i)}}}',light_template)
        cfg=re.sub(r'  m_Color: \{[^}]+\}', '  m_Color: '+vector((*color,1),'rgba'),cfg)
        cfg=re.sub(r'  m_Intensity: [^\n]+', f'  m_Intensity: {power}',cfg)
        cfg=re.sub(r'  m_Range: [^\n]+',f'  m_Range: {r}',cfg)
        self.comp(108,i,1,cfg)
        return i

    def export(self):
        for i,n in self.nodes.items():
            kids='\n'+''.join(f'  - {{fileID: {x}}}\n' for x in n['children']) if n['children'] else ' []\n'
            c=''.join(f'  - component: {{fileID: {x}}}\n' for x in [i]+n['comps'])
            self.docs.append(f'''--- !u!1 &{self.contract(i)}
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
{c}  m_Layer: {n["layer"]}
  m_Name: {n["name"]}
  m_TagString: Untagged
  m_Icon: {{fileID: 0}}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: {int(n["active"])}
--- !u!4 &{i}
Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {self.contract(i)}}}
  serializedVersion: 2
  m_LocalRotation: {vector(n["rotation"],"xyzw")}
  m_LocalPosition: {vector(n["pos"])}
  m_LocalScale: {vector(n["scale"])}
  m_ConstrainProportionsScale: 0
  m_Children:{kids}  m_Father: {{fileID: {n["parent"]}}}
  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}
''')
        p=OUTPUT/'ChildhoodExtension.prefab'
        write(p,HEADER+''.join(self.docs))
        meta(p,'PrefabImporter:\n  externalObjects: {}\n',ROOT_GUID)

s=Scene()
root=s.group('Childhood Extension',fileid=400000)
hall=s.group('Hall',root,fileid=400010)
arena=s.group('Playroom',root,fileid=400020)
tut=s.group('Tutorial',root,fileid=400030)
for parent, idx, name, p in [
    (hall,400011,'Hall entry',(4.38,0,0)),
    (hall,400012,'Hall frame',(2.65,0,0)),
    (hall,400013,'Whisper spawn',(1.35,0,.62)),
    (arena,400021,'Playroom entry',(-2.05,0,0)),
    (arena,400022,'Playroom frame',(-5.1,0,0)),
    (arena,400023,'Playroom Whisper spawn',(-5.55,0,-1.80)),
    (arena,400024,'Watcher spawn',(-7.85,0,1.05)),
    (arena,400025,'Toy spawn',(-5.65,0,1.75)),
    (arena,400026,'Reward mount',(-7.65,0,-.7)),
    (tut,400031,'Practice target',(9.65,0,1.22)),
]:
    s.group(name,parent,p,fileid=idx)

s.prefab('Modules/Door.prefab','Hall east gate',hall,(5.91,0,0),(90,0,0),fileid=400014,door_state=1)
s.prefab('Modules/Door.prefab','Hall west gate',hall,(-.60,0,0),(-90,0,0),fileid=400015,door_state=0)

def box(name, parent, p, dims, mat, solid=False, visible=True):
    return s.mesh(name,parent,p,dims,mat,solid=solid,visible=visible)

def wall(label,parent,x,z,length,axis,mat,cut=False,height=2.55,trim_follow=True):
    if axis=='x':
        width,depth=length,.185
        loc=lambda y,edge:(x,y,z+edge)
        side=-1 if z>0 else 1
        molding=(length,.14,.035)
        dado=(length,.72,.020)
    else:
        width,depth=.185,length
        loc=lambda y,edge:(x+edge,y,z)
        side=-1 if x>2.65 or x==-.60 and parent==arena else 1
        molding=(.035,.14,length)
        dado=(.020,.72,length)
    if cut:
        box(label+' collision',parent,(x,height/2,z),(width,height,depth),mat,True,False)
        box(label+' cutaway skirting',parent,(x,.15,z),(width,.30,depth),trim)
    else:
        box(label,parent,(x,height/2,z),(width,height,depth),mat,True)
        if trim_follow:
            box(label+' lower paint',parent,loc(.46,side*.098),dado,blue if parent==arena else trim)
            box(label+' wood cap',parent,loc(.83,side*.119),(molding[0],.065,molding[2]),cap)
            box(label+' skirting',parent,loc(.079,side*.11),molding,trim)

# Floorboards meet at the existing dark passage's exact end and at the playroom threshold.
box('Hall floorboards',hall,(2.648,-.10,0),(6.525,.20,3.22),floor_h,True)
wall('Hall photo wall',hall,2.655,1.69,6.51,'x',paper_h)
wall('Hall south cutaway',hall,2.655,-1.69,6.51,'x',paper_h,cut=True)
for label,x in [('Bedroom entrance',5.91),('Playroom entrance',-.60)]:
    for side in (-1,1):
        segment=(1.68-.80);z=side*(.80+segment/2)
        wall(label+(' south return' if side<0 else ' north return'),hall,x,z,segment,'z',paper_h,cut=side<0)
    # Projectiles and movement use narrow full-height jamb colliders, preserving a 1.55 m clear opening.
    for side in (-1,1):
        z=side*.815
        box(label+' stained jamb '+str(side),hall,(x,1.04,z),(.315,2.08,.070),trim,True)
    box(label+' threshold',hall,(x,.011,0),(.27,.022,1.56),trim)
    # Do not place a camera-side lintel above the clear lane.

# Narrow hall: arrangement uses several actual childhood prints, with stains and overpaint.
for i,(x,y,zz,scale,yaw,roll) in enumerate([(5.2,1.46,1.582,1.00,0,-9),(4.34,1.74,1.58,.85,0,5),(3.46,1.33,1.58,1.57,0,-6),(2.42,1.64,1.582,1.15,0,7),(1.54,1.43,1.58,.88,0,-9),(.45,1.66,1.581,.93,0,4)]):
    s.prefab('Props/'+('PictureFamily' if i in (0,2,4) else 'PictureHall')+'.prefab',f'School photographs {i+1}',hall,(x,y,zz),(yaw,0,roll),(scale,)*3)
for i,x in enumerate((4.78,1.19)):
    s.prefab('Props/PlasterPeel.prefab',f'Peeling corner {i+1}',hall,(x,2.21,1.596),(0,0,-8),(1.25,1.25,1.25))
s.prefab('Props/Radiator.prefab','Cold hallway radiator',hall,(2.0,0,1.48),(0,0,0),(.65,)*3)
s.prefab('Props/ToyTruck.prefab','Abandoned truck near wall',hall,(4.79,.018,.93),(121,0,0),(.68,)*3)
s.prefab('Props/WallClock.prefab','Hall clock without hands',hall,(.02,2.15,1.575),(0,0,-3),(.64,)*3)
s.light('Hall dull tungsten',hall,(3.80,2.16,-.44),(1,.75,.49),2.02,4.35)
s.light('Hall broken green spill',hall,(.14,2.33,.75),(.60,.85,.77),2.28,3.65)

box('Playroom floorboards',arena,(-5.111,-.10,0),(9.022,.20,6.86),floor_p,True)
wall('Playroom north wallpaper',arena,-5.1,3.48,9.0,'x',paper_p)
wall('Playroom low south edge',arena,-5.1,-3.48,9.0,'x',paper_p,cut=True)
wall('Playroom west cabinet wall',arena,-9.69,0,6.98,'z',paper_p,cut=True)
# The east boundary is the full side of the arena, but preserve the connecting hall opening.
for side in [-1,1]:
    a=1.68;b=3.48
    wall('Playroom east extension '+str(side),arena,-.60,side*((a+b)/2),b-a,'z',paper_p,cut=side<0)

for prop,name,p,rotations,scale in [
    ('Rug','Ruined nursery rug',(-5.45,.013,-.40),(11,0,0),(1.75,1,1.60)),
    ('TVStand','Tall TV stand',(-8.64,.005,2.70),(-17,0,0),(1.08,1.20,1.10)),
    ('Television','Glassless tube television',(-8.64,1.06,2.60),(-17,0,0),(1.32,)*3),
    ('CardboardBoxes','Crushed toy boxes',(-4.20,0,.85),(23,0,0),(1.15,)*3),
    ('StorageTrunk','Trunk barricade',(-6.76,0,-1.72),(36,0,0),(1.20,1.10,1.18)),
    ('CardboardBoxes','Torn boxes against wall',(-2.75,0,2.7),(12,0,0),(.81,)*3),
    ('ToyRabbit','Threadbare rabbit',(-2.75,.026,-2.16),(-44,0,18),(.86,)*3),
    ('ToyTruck','Damaged rubber truck',(-5.09,.027,2.51),(132,15,0),(.84,)*3),
    ('Books','Oversized storybooks',(-7.2,.018,2.73),(11,0,0),(1.12,)*3),
    ('Chair','Chair facing the wall',(-7.55,0,2.04),(129,0,0),(.86,)*3),
    ('DrawingPeople','Childrens drawing of two',(-3.92,1.62,3.367),(0,0,-12),(1.3,)*3),
    ('DrawingHouse','Crayon house sketch',(-5.07,1.94,3.371),(0,0,7),(1.38,)*3),
    ('DrawingPeople','Smudged paper figures',(-6.02,1.48,3.366),(0,0,-6),(.98,)*3),
    ('Poster','Half-torn alphabet picture',(-2.05,1.57,3.367),(0,0,4),(.77,)*3),
    ('LooseWire','Kinked CRT lead',(-8.16,.02,2.25),(-64,0,0),(.84,)*3),
    ('PlasterPeel','Plaster circles above television',(-8.36,2.22,3.375),(0,0,2),(1.01,)*3),
]:
    s.prefab('Props/'+prop+'.prefab',name,arena,p,rotations,scale)

s.light('Playroom slate overhead',arena,(-4.9,3.0,.62),(.83,.88,1),3.25,5.75)
s.light('Playroom indigo CRT spill',arena,(-8.16,1.55,1.89),(.60,.77,1),2.36,4.15)
s.light('Playroom low amber fill',arena,(-5.85,2.52,-2.37),(1,.66,.45),2.61,4.95)
s.light('Threshold borrowed hall light',arena,(-1.28,2.1,0),(1,.82,.59),1.72,3.05)

for i,(x,z,theta) in enumerate([(10.84,-.43,7),(10.05,-.35,-4),(9.24,-.26,5)]):
    s.mesh(['Paper WASD','Paper aim','Paper scream'][i],tut,(x,.011,z),(.55,.38,1),tut_mats[i],primitive=10210,rotation=rot(theta,90,0))
intact=s.group('Intact carton and collision',400031)
s.prefab('Props/CardboardBoxes.prefab','Practice cardboard stack',intact,(0,0,0),(27,0,0),(.77,1.18,.77))
wreck=s.group('Split cardboard faces',400031,active=False)
paper_frag=paint('Carton Fluted Board',INTRO/'Bedroom · Muted cover stock.mat',(.46,.29,.16,1))
for i,(x,y,z,yaw,pitch) in enumerate([(-.27,.048,-.18,-29,12),(.23,.042,.25,18,-7),(.26,.061,-.19,40,-14),(-.15,.053,.29,-8,15),(0,.018,0,25,-2)]):
    s.mesh('Folded cardboard panel '+str(i+1),wreck,(x,y,z),(.32,.021,.41),paper_frag,rotation=rot(yaw,pitch,2))
s.script(400031,100,'3801110c8b7b490fab02b5a24ed82001','  maximum: 3.5\n  invulnerability: 0\n')
s.script(400031,101,'3801110c8b7b490fab02b5a24ed82008',f'  intact: {{fileID: {s.contract(intact)}}}\n  broken: {{fileID: {s.contract(wreck)}}}\n  obstruction: {{fileID: 0}}\n')
s.export()
