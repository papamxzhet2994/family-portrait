"""Apply the authored Family Album artwork to existing Unity UI.

Bakes inspectable uGUI elements without replacing gameplay scripts or scene wiring.
Run from the root of the repository on pre-album Unity assets.
"""
import json
import math
import re
import uuid
from pathlib import Path
import yaml

BASE=Path('Assets/_Game')
FOLDER=BASE/'Art/UI/FamilyAlbum'
SCENES=BASE/'Scenes'
BUTTON=BASE/'Prefabs/UI/Walnut Button.prefab'
HUD=BASE/'Prefabs/UI/Childhood HUD View.prefab'
FONT=FOLDER/'Caveat-Bold.ttf'
INK='#322923'
RED='#8B382F'
DIM='#665043'
LIGHT='#F7E5BC'
WHITE='#FFFFFF'

def q(s):return json.dumps(s,ensure_ascii=True)
def stable(s):return uuid.uuid5(uuid.NAMESPACE_URL,'family-portrait/album/'+str(s)).hex
def ref(fid):return f'{{fileID: {fid}}}'
def asset(name,fid=21300000):
 p=FONT if name=='Font' else FOLDER/(name+'.png')
 return f'{{fileID: {fid}, guid: {stable(p)}, type: 3}}'
def num(x):return f'{float(x):.6g}'
def value(xs, keys='xyzw'):return '{'+', '.join(k+': '+num(x) for k,x in zip(keys,xs))+'}'
def color(c,alpha=1):
 return value([int(c[i:i+2],16)/255 for i in (1,3,5)]+[alpha],'rgba')

def asset_meta():
 template=(BASE/'Art/Environment/Childhood/Textures/Household.png.meta').read_text()
 tex=template[template.index('TextureImporter:'):]
 tex=re.sub(r'  - serializedVersion: 4\n    buildTarget: Standalone.*?(?=  spriteSheet:)', '',tex,flags=re.S)
 tex=tex.replace('enableMipMap: 1','enableMipMap: 0').replace('spriteMode: 0','spriteMode: 1')
 tex=tex.replace('textureType: 0','textureType: 8').replace('filterMode: 2','filterMode: 1')
 tex=tex.replace('alphaUsage: 0','alphaUsage: 1').replace('alphaIsTransparency: 0','alphaIsTransparency: 1')
 tex=tex.replace('spriteGenerateFallbackPhysicsShape: 1','spriteGenerateFallbackPhysicsShape: 0')
 tex=tex.replace('textureCompression: 1','textureCompression: 0').replace('nPOTScale: 1','nPOTScale: 0')
 for path in FOLDER.glob('*.png'):
  body=tex.replace('    spriteID: ','    spriteID: '+stable(path.stem+' asset'))
  path.with_name(path.name+'.meta').write_text('fileFormatVersion: 2\nguid: '+stable(path)+'\n'+'\n'.join(x.rstrip() for x in body.splitlines())+'\n')
 for path in (FOLDER.parent,FOLDER):
  path.with_name(path.name+'.meta').write_text('fileFormatVersion: 2\nguid: '+stable(path)+'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n')
 FONT.with_name(FONT.name+'.meta').write_text(f'''fileFormatVersion: 2
guid: {stable(FONT)}
TrueTypeFontImporter:
  externalObjects: {{}}
  serializedVersion: 4
  fontSize: 24
  forceTextureCase: -2
  characterSpacing: 0
  characterPadding: 1
  includeFontData: 1
  fontNames:
  - Caveat
  fallbackFontReferences: []
  customCharacters:
  fontRenderingMode: 0
  ascentCalculationMode: 1
  useLegacyBoundsCalculation: 0
  shouldRoundAdvanceValue: 1
  userData:
  assetBundleName:
  assetBundleVariant:
''')

class Layout:
 def __init__(self,path):
  self.path=path
  data=path.read_text()
  assert 'Album / Cover paper' not in data and 'Album / Pause settings paper' not in data
  items=re.split(r'(?=^--- !u!)',data,flags=re.M)
  self.head=items.pop(0)
  self.blocks={}
  self.tags={}
  self.natives={}
  self.bygo={}
  self.byname={}
  self.transforms={}
  for block in items:
   tag,i=map(int,re.match(r'--- !u!(\d+) &(-?\d+)',block).groups())
   self.blocks[i]=block;self.tags[i]=tag
   if tag not in (1,114,224) or ' stripped\n' in block[:120]:continue
   if tag==1:
    name=yaml.safe_load(block.split('\n',1)[1]).get('GameObject',{}).get('m_Name')
    if name:
     self.byname.setdefault(name,[]).append(i);self.natives[i]=name
   else:
    game=re.search(r'^  m_GameObject: \{fileID: (\d+)\}',block,re.M)
    if game:
     g=int(game[1]); self.bygo.setdefault(g,[]).append(i)
     if tag==224:self.transforms[g]=i
 def pathof(self,go):
  t=self.transforms[go]
  parent=int(re.search(r'^  m_Father: \{fileID: (\d+)\}',self.blocks[t],re.M)[1])
  g=next((key for key,v in self.transforms.items() if v==parent),None)
  return [self.natives[go]]+([] if not g else self.pathof(g))
 def get(self,g,key):
  return next((i for i in self.bygo.get(g,[]) if key in self.blocks[i]),None)
 def change(self,i,key,val):
  if i is None:return
  pattern='^([ ]+'+re.escape(key)+r':).*?$'
  self.blocks[i],n=re.subn(pattern,lambda m:m[1]+' '+val,self.blocks[i],count=1,flags=re.M)
  if n!=1: raise ValueError(f'{self.path.name} / {i} has no {key}')
 def remove_leaf(self,g):
  transform=self.transforms[g]
  assert '  m_Children: []\n' in self.blocks[transform]
  parent=int(re.search(r'^  m_Father: \{fileID: (\d+)\}',self.blocks[transform],re.M)[1])
  self.blocks[parent]=self.blocks[parent].replace(f'  - {ref(transform)}\n','')
  components=re.findall(r'^  - component: \{fileID: (\d+)\}',self.blocks[g],re.M)
  ids=[g,*map(int,components)]
  for i in ids:del self.blocks[i]
  for i in ids:assert not any(f"fileID: {i}}}" in block for block in self.blocks.values())
  self.natives.pop(g)
  self.transforms.pop(g)
 def enabled(self,g,active):
  self.change(g,'m_IsActive',str(int(active)))
 def transform(self,g,**options):
  i=self.transforms[g]
  for k,v in options.items():self.change(i,k,value(v))
 def text(self,g,tone=INK,hand=False,size=None,text=None,best=None,alignment=None,vertical_overflow=False):
  idx=self.get(g,'UnityEngine.UI::UnityEngine.UI.Text')
  if idx is None:return
  self.change(idx,'m_Color',color(tone))
  if hand:
   self.change(idx,'m_Font',asset('Font',12800000))
   self.change(idx,'m_FontStyle','0')
  if size:self.change(idx,'m_FontSize',str(size))
  if text is not None:
   self.blocks[idx]=re.sub(r'^  m_Text:.*?(?=^  \w|\Z)',lambda _:f'  m_Text: {q(text)}\n',self.blocks[idx],flags=re.M|re.S)
  if best:
   self.change(idx,'m_BestFit','1');self.change(idx,'m_MinSize',str(best[0]));self.change(idx,'m_MaxSize',str(best[1]))
  if alignment is not None:self.change(idx,'m_Alignment',str(alignment))
  if vertical_overflow:self.change(idx,'m_VerticalOverflow','1')
  for i in self.bygo.get(g,[]):
   if '::UnityEngine.UI.Shadow' in self.blocks[i] or '::UnityEngine.UI.Outline' in self.blocks[i]:
    self.change(i,'m_Enabled','0')
 def image(self,g,sprite=None,tint=None,alpha=1):
  idx=self.get(g,'UnityEngine.UI::UnityEngine.UI.Image')
  if idx is None:return
  if sprite:self.change(idx,'m_Sprite',asset(sprite))
  if tint:self.change(idx,'m_Color',color(tint,alpha))
 def control(self,g,palette):
  idx=self.get(g,'  m_Transition:')
  if idx is None:return
  for key,val,alpha in zip(('m_NormalColor','m_HighlightedColor','m_SelectedColor','m_PressedColor','m_DisabledColor'),
     palette,(.8,.93,.95,1,.43)):
   self.change(idx,key,color(val,alpha))
 def add(self,parent,label,pos,size,sprite=None,tint=WHITE,text=None,font=16,ink=INK,
         pivot=(.5,.5),anchor=(.5,.5),yaw=0,behind=False,opacity=1,hand=False):
  # Asset identities are stable and cannot collide with existing scene bindings.
  def oid(s):return int(stable(self.path.name+label+str(parent)+s),16) % (2**60)+10**15
  g,tid,renderer,gra=[oid(s) for s in ('game','rect','renderer','graphic')]
  assert not any(i in self.blocks for i in (g,tid,renderer,gra))
  rt=self.transforms[parent]
  if '  m_Children: []\n' in self.blocks[rt]:
   self.blocks[rt]=self.blocks[rt].replace('  m_Children: []\n','  m_Children:\n',1)
  if behind:
   self.blocks[rt]=self.blocks[rt].replace('  m_Children:\n',f'  m_Children:\n  - {ref(tid)}\n',1)
  else:
   self.blocks[rt]=self.blocks[rt].replace('  m_Father:',f'  - {ref(tid)}\n  m_Father:',1)
  self.blocks[g]=f'''--- !u!1 &{g}
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
  - component: {ref(tid)}
  - component: {ref(renderer)}
  - component: {ref(gra)}
  m_Layer: 5
  m_Name: {q(label)}
  m_TagString: Untagged
  m_Icon: {{fileID: 0}}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
'''
  self.blocks[tid]=f'''--- !u!224 &{tid}
RectTransform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {ref(g)}
  m_LocalRotation: {value((0,0,math.sin(math.radians(yaw)/2),math.cos(math.radians(yaw)/2)))}
  m_LocalPosition: {{x: 0, y: 0, z: 0}}
  m_LocalScale: {{x: 1, y: 1, z: 1}}
  m_ConstrainProportionsScale: 0
  m_Children: []
  m_Father: {ref(rt)}
  m_LocalEulerAnglesHint: {value((0,0,yaw))}
  m_AnchorMin: {value(anchor)}
  m_AnchorMax: {value(anchor)}
  m_AnchoredPosition: {value(pos)}
  m_SizeDelta: {value(size)}
  m_Pivot: {value(pivot)}
'''
  self.blocks[renderer]=f'''--- !u!222 &{renderer}
CanvasRenderer:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {ref(g)}
  m_CullTransparentMesh: 1
'''
  class_name,sg=('Text','5f7201a12d95ffc409449d95f23cf332') if text is not None else ('Image','fe87c0e1cc204ed48ad3b37840f39efc')
  self.blocks[gra]=f'''--- !u!114 &{gra}
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {ref(g)}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {sg}, type: 3}}
  m_Name:
  m_EditorClassIdentifier: UnityEngine.UI::UnityEngine.UI.{class_name}
  m_Material: {{fileID: 0}}
  m_Color: {color(ink if text is not None else tint,opacity)}
  m_RaycastTarget: 0
  m_RaycastPadding: {{x: 0, y: 0, z: 0, w: 0}}
  m_Maskable: 1
  m_OnCullStateChanged:
    m_PersistentCalls:
      m_Calls: []
'''
  if text is not None:
   f=asset('Font',12800000) if hand else '{fileID: 10102, guid: 0000000000000000e000000000000000, type: 0}'
   self.blocks[gra]+=f'''  m_FontData:
    m_Font: {f}
    m_FontSize: {font}
    m_FontStyle: 0
    m_BestFit: 0
    m_MinSize: 10
    m_MaxSize: {font}
    m_Alignment: 3
    m_AlignByGeometry: 0
    m_RichText: 0
    m_HorizontalOverflow: 0
    m_VerticalOverflow: 0
    m_LineSpacing: 1
  m_Text: {q(text)}
'''
  else:self.blocks[gra]+=f'''  m_Sprite: {asset(sprite)}
  m_Type: 0
  m_PreserveAspect: 0
  m_FillCenter: 1
  m_FillMethod: 4
  m_FillAmount: 1
  m_FillClockwise: 1
  m_FillOrigin: 0
  m_UseSpriteMesh: 0
  m_PixelsPerUnitMultiplier: 1
'''
 def save(self):
  self.path.write_text(self.head+''.join(self.blocks.values()))

def settings_style(scene,ancestor):
 for g,name in scene.natives.items():
  if g not in scene.transforms or ancestor not in scene.pathof(g):continue
  if name=='Heading':
   scene.text(g,RED,True,58,alignment=3,vertical_overflow=True)
  elif name=='Rust rule':
   scene.image(g,'ScratchUnderline',RED)
   scene.transform(g,m_AnchoredPosition=(1,185),m_SizeDelta=(112,8))
  elif name=='Track':scene.image(g,'PencilSelection','#665043',.5)
  elif name=='Fill':scene.image(g,'PencilSelection',RED)
  elif name=='Handle':
   scene.image(g,'ThreadStitch',RED)
   scene.transform(g,m_SizeDelta=(20,21))
   scene.change(scene.get(g,'m_Sprite:'),'m_PreserveAspect','1')
  elif name in ('Полноэкранный режим','Ослабить вспышки'):
   if scene.get(g,'  m_Transition:'):
    scene.image(g,'PencilSelection','#AC8867',.56)
    scene.control(g,('#C29974','#F3B781','#E7AB71','#9B5948','#887866'))
  elif name=='State':scene.text(g,RED,True,22)
  elif name=='Caption':scene.text(g,INK,True,32)
  else:scene.text(g,INK)

def menu():
 s=Layout(SCENES/'MainMenu.unity')
 home=s.byname['Home'][0];opts=s.byname['Settings'][0];credits=s.byname['Credits'][0]
 for parent,label in ((home,'Cover'),(opts,'Settings'),(credits,'Credits')):
  s.add(parent,'Album / '+label+' paper',(-35,3),(488,602),'AlbumCover',
        pivot=(0,.5),yaw=-1.05,behind=True)
 s.add(home,'Album / Red headphones',(343,-113),(142,151),'RedHeadphones',yaw=9)
 for g,name in list(s.natives.items()):
  if g not in s.transforms:continue
  where=s.pathof(g)
  if name=='Title line 1':
   s.text(g,INK,True,96,vertical_overflow=True)
   s.transform(g,m_AnchoredPosition=(0,192),m_SizeDelta=(427,140))
  elif name=='Title line 2':
   s.text(g,RED,True,98,vertical_overflow=True)
   s.transform(g,m_AnchoredPosition=(-2,107),m_SizeDelta=(426,140))
  elif name=='Tagline':
   s.text(g,DIM,True,27)
   s.transform(g,m_AnchoredPosition=(5,47),m_SizeDelta=(422,39))
  elif name=='Rust rule' and 'Home' in where:
   s.image(g,'ScratchUnderline',RED)
   s.transform(g,m_AnchoredPosition=(4,27),m_SizeDelta=(176,10))
  elif name=='Heading' and 'Credits' in where:
   s.text(g,RED,True,58,vertical_overflow=True)
  elif name=='Project':
   s.text(g,INK,True,35)
  elif name=='Prototype credits':
   s.remove_leaf(g)
  elif name=='Aged photographic paper':
   s.image(g,'LabelPaper',WHITE)
  elif name=='Tape':
   s.image(g,'PencilSelection','#C09B62',.78)
  if name=='Family print':
   s.transform(g,m_AnchoredPosition=(-250,216))
 s.add(credits,'Album / Attribution',(0,29),(398,108),
       text='Окружение: GameDevDeck, Flipperside, Kenney\nPSX Everyday Clutter Free: heyheythere · CC BY 4.0\nШрифт: Caveat · SIL OFL',font=14,ink=DIM,pivot=(0,.5))
 settings_style(s,'Settings')
 for i,b in list(s.blocks.items()):
  if '::FamilyPortrait.UI.MenuButtonFX\n' in b:
   for key,c,a in [('backgroundIdle','#996B51',.08),('backgroundActive','#B46B43',.49),
                    ('captionIdle',INK,.91),('captionActive','#351C1D',1),('accentIdle',RED,.51),('accentActive',RED,1)]:
    s.change(i,key,color(c,a))
   s.change(i,'captionShift','9');s.change(i,'duration','0.17')
  if '::FamilyPortrait.UI.MenuPanel\n' in b:
   s.change(i,'startDelay','0.10');s.change(i,'stagger','0.045');s.change(i,'itemSeconds','0.34')
  if s.tags.get(i)==1001 and f'm_TransformParent: {ref(s.transforms[credits])}' in b:
   s.blocks[i]=b.replace('propertyPath: m_AnchoredPosition.y\n      value: -83',
                        'propertyPath: m_AnchoredPosition.y\n      value: -186')
 s.save()

def buttons():
 s=Layout(BUTTON)
 s.image(s.byname['Walnut Button'][0],'PencilSelection','#B08A67',.55)
 s.control(s.byname['Walnut Button'][0],('#AC8867','#E8B585','#E3AD77','#BC7457','#957F6A'))
 s.text(s.byname['Caption'][0],INK,True,34)
 inset=next(g for g,n in s.natives.items() if n.startswith('Inset'))
 s.image(inset,'ThreadStitch',RED)
 s.transform(inset,m_AnchoredPosition=(7,0),m_SizeDelta=(18,21))
 s.save()

def hud():
 s=Layout(HUD)
 opts=s.byname['Pause settings'][0]
 s.add(opts,'Album / Pause settings paper',(-31,5),(414,592),'AlbumCover',pivot=(0,.5),yaw=1.1,behind=True)
 settings_style(s,'Pause settings')
 for g,name in list(s.natives.items()):
  if g not in s.transforms:continue
  where=s.pathof(g)
  if 'Pause settings' in where:continue
  if name in ('Pulse plate','Room tab','Equipped item','Pickup prompt','Item toast'):
   s.image(g,'LabelPaper',WHITE,.97)
  if name=='Overlay card':
   s.image(g,'NotePaper',WHITE)
   s.transform(g,m_SizeDelta=(368,270))
  elif name=='Pause and death':s.image(g,tint='#1B1517',alpha=.81)
  elif name.startswith('Pulse cell'):
   s.image(g,'ThreadStitch','#8A6C58',.71)
   s.transform(g,m_SizeDelta=(18,17))
  elif name=='Fill' and any(x.startswith('Pulse cell') for x in where):
   s.image(g,'ThreadStitch',RED)
   image=s.get(g,'m_Sprite:')
   s.change(image,'m_Type','3')
   s.change(image,'m_FillMethod','0')
  elif name in ('Pulse accent','Room accent','Item marker','Selection rail'):
   s.image(g,'ThreadStitch',RED,.93)
  elif name in ('Pulse underline','Item top rule','Divider'):
   s.image(g,'ScratchUnderline',RED,.82)
  elif name=='Key cap':
   s.image(g,'PencilSelection','#B28760',.61)
  elif name in ('Продолжить  [Esc]','Настройки','Начать заново','В главное меню'):
   s.image(g,'PencilSelection','#AC8867',.64)
   s.control(g,('#C29974','#F3B781','#EDB87C','#B46D52','#887866'))
  elif name=='Portrait paper':
   s.image(g,'LabelPaper',WHITE)
   s.change(s.get(g,'UnityEngine.UI::UnityEngine.UI.LayoutElement'),'m_PreferredHeight','176')
  elif name=='Family photograph':
   s.transform(g,m_AnchoredPosition=(0,2),m_SizeDelta=(-17,-19))
  elif name=='Microphone emblem':s.image(g,'PencilSelection','#9C7654',.52)
  elif name in ('Grip','Mesh grille','Crack','Cable'):s.image(g,tint=RED,alpha=.94)
  elif name=='State title':s.text(g,RED,True,47,text='Пауза',best=(28,47))
  elif name=='Chapter':s.text(g,DIM,size=15,text='CHILDHOOD I')
  elif name=='Room name':s.text(g,INK,True,28)
  elif name=='Room state':s.text(g,RED,size=12,text='')
  elif name=='Pulse label':s.remove_leaf(g)
  elif name=='Hit points':
   s.text(g,INK,size=16,alignment=4)
   s.transform(g,m_AnchorMin=(.5,1),m_AnchorMax=(.5,1),m_Pivot=(.5,1),m_AnchoredPosition=(0,-7))
  elif name=='Button label':s.text(g,INK,True,30,best=(21,30))
  elif name=='Item name':s.text(g,RED,True,30)
  elif name=='Key':
   s.text(g,INK,True,22,best=(12,22))
  elif name not in ('Diagnostics','Diagnostics plate'):s.text(g,INK)
 s.save()

def intro():
 s=Layout(SCENES/'Intro.unity')
 name=s.byname
 s.image(name['Subtitles'][0],'LabelPaper',WHITE,.97)
 s.text(name['Subtitle label'][0],INK,best=(19,26),size=24)
 s.text(name['Hold to skip'][0],LIGHT,True,22,text='Удерживай Esc / Menu, чтобы пропустить')
 s.image(name['Hold track'][0],'PencilSelection','#7E5749',.85)
 s.transform(name['Hold track'][0],m_SizeDelta=(170,5))
 s.image(name['Hold progress'][0],tint='#F1CF8C')
 for label in ('Top edge','Bottom edge','Left edge','Right edge'):
  if name.get(label):s.image(name[label][0],'LabelPaper','#C2A578')
 s.save()

def prototype():
 s=Layout(SCENES/'GameplayPrototype.unity')
 root=s.byname['Test room UI'][0]
 s.add(root,'Album / Prototype note',(30,-30),(415,80),'LabelPaper',pivot=(0,1),anchor=(0,1),behind=True)
 s.add(root,'Album / Prototype controls',(30,97),(620,79),'LabelPaper',pivot=(0,0),anchor=(0,0),behind=True)
 for g,name in list(s.natives.items()):
  if g not in s.transforms or 'Test room UI' not in s.pathof(g):continue
  if name=='Room caption':
   s.text(g,RED,True,37)
  elif s.get(g,'UnityEngine.UI::UnityEngine.UI.Text'):
   s.text(g,INK)
 s.save()

if __name__=='__main__':
 asset_meta();menu();buttons();hud();intro();prototype()
