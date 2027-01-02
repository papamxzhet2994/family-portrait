"""FAMILY PORTRAIT. Мастерская печати. Автономная сборка в Blender из корня проекта."""
from pathlib import Path
from math import sin, cos, pi
import bpy
import sys
import re
import uuid

here = Path(__file__).resolve().parent
sys.dont_write_bytecode = True
sys.path.insert(0, str(here.parent / 'EverydayDetails'))
import models as m
from models import box, rod, ring, tube, wood, paint, pale, iron, ivory, steel, brass, red, slate, letter

m.reset()
out = m.art.parent/'PrintWorkshop'
out.mkdir(exist_ok=True)
def metadata(path, example):
    target = Path(str(path)+'.meta')
    if not target.exists():
        guid = uuid.uuid5(uuid.NAMESPACE_URL,'FamilyPortrait/PrintWorkshop/'+path.name).hex
        s = Path(str(example)+'.meta').read_text(encoding='utf8')
        target.write_text(re.sub(r'guid: \w+', 'guid: '+guid, s, count=1),encoding='utf8')

metadata(out,m.art)

def start(name):
    i=len(m.groups)
    m.begin(name,i%4,i//4)
    m.slot='Geometry'
    m.offset=m.identity

def thin_box(name,tile,p,size):
    box(name,tile,p,size,0)

def foot(x,z,h):
    box('Tapered leg',wood,(x,h/2+.014,z),(.054,h-.028,.059),.005)
    box('Ferrule',iron,(x,.031,z),(.065,.062,.07),.004)

# Each of the three wash basins stands on its own slatted module.
for high in (False,True):
    start('WashBenchTall' if high else 'WashBench')
    for s in [-1,1]:
        for z in [-.056,.512]: foot(s*.313,z,1.115)
        box('Lower stretcher',pale,(s*.306,.23,.228),(.054,.078,.592))
        for y in [.273,1.14]:
            box('Slatted shelf',wood if y<1 else pale,(0,y,.23+s*.163),(.762,.080 if y>1 else .043,.317),.009)
        for z in [-.042,.504]:
            rod(brass,(s*.309,1.054,z),(s*.309,1.054,z+.025),.012,8)
    box('Front apron',paint,(0,1.033,.504),(.631,.127,.056))
    box('Under shelf',wood,(0,.982,.23),(.62,.041,.533))
    for k in range(3 if high else 2):
        x=-.19+k*.18
        h=[.24,.33,.2][k]
        y=.298
        rod(iron,(x,y,.296),(x,y+h,.296),.067,14,'Amber chemical bottle')
        rod(ivory,(x,y+.035,.296),(x,y+h-.045,.296),.069,14,'Blotter label')
        rod(red,(x,y+h,.296),(x,y+h+.056,.296),.042,12,'Stopper')
    if high:
        tube('Gooseneck tap',steel,[(0,1.162,-.05),(0,1.49,-.05),(0,1.56,-.02),(0,1.592,.04),
            (0,1.592,.128),(0,1.56,.166),(0,1.506,.174)],.021,12)
        rod(brass,(0,1.18,-.05),(0,1.304,-.05),.038)
        rod(steel,(-.072,1.256,-.05),(.072,1.256,-.05),.014)

start('EnamelBath')
# Hollow rounded rectangle with flared sides, a rolled enamel return and a dark water plane.
def rim(y,w,d,r):
    return [(cx+r*cos(a),y,cz+r*sin(a))
            for j,(cx,cz) in enumerate([(w-r,d-r),(-w+r,d-r),(-w+r,-d+r),(w-r,-d+r)])
            for a in [j*pi/2+i*pi/8 for i in range(5)]]
profiles=[(0,.307,.234,.046),(.012,.316,.242,.05),(.124,.354,.283,.06),
          (.131,.36,.29,.066),(.141,.36,.29,.066),(.145,.349,.279,.055),
          (.142,.332,.265,.051),(.126,.331,.262,.05),(.025,.298,.226,.041)]
verts=sum((rim(*p) for p in profiles),[])
faces=[tuple(range(20)),tuple(reversed(range(len(verts)-20,len(verts))))]
for j in range(len(profiles)-1):
    for i in range(20):
        a,b=j*20+i,j*20+(i+1)%20
        faces.append((a,b,b+20,a+20))
m.emit('Glazed basin',ivory,verts,faces,smooth=True)
tube('Enamel lip',paint,rim(.139,.358,.289,.065),.006,6,True)
thin_box('Dark bath',slate,(0,.101,0),(.63,.012,.482))
for s in [-1,1]:
    box('Side grip',iron,(s*.359,.123,0),(.033,.035,.134))

# The old five suspended cylinders become adjacent grounded archive drawers.
start('WetCabinet')
m.offset=m.pose(0,-.28,0)
for s in [-1,1]:
    for z in [-.191,.191]: foot(s*.152,z,.225)
    box('Vertical stile',wood,(s*.178,.568,0),(.046,.788,.49))
box('Carcass',iron,(0,.559,-.064),(.353,.756,.329))
box('Top edge',pale,(0,.973,0),(.408,.063,.563),.009)
box('Bottom rail',paint,(0,.176,0),(.393,.065,.515))
for i in range(3):
    y=.322+i*.244
    box('Drawer front',paint if i%2 else wood,(0,y,.201),(.306,.222,.073),.008)
    thin_box('Brass frame',brass,(0,y+.031,.242),(.149,.067,.012))
    thin_box('Card slip',ivory,(0,y+.032,.249),(.123,.045,.004))
    tube('Bail',brass,[(-.07,y-.028,.234),(-.079,y-.039,.264),(-.059,y-.068,.279),
                         (.059,y-.068,.279),(.079,y-.039,.264),(.07,y-.028,.234)],.009,7)
# A different set of bottles and piled film boxes can be swapped independently.
for i in range(3):
    start('Chemicals'+str(i))
    if i!=1:
        for j in range(2):
            x=-.085+.174*j
            h=.222+.071*((i+j)%3)
            rod(iron,(x,0,0),(x,h,0),.067,14,'Bottle')
            rod(pale,(x,.036,0),(x,h-.045,0),.069,14,'Label')
            rod(red if j else brass,(x,h,0),(x,h+.062,0),.039,12,'Stopper')
    else:
        for j in range(3):
            box('Film box', [slate,red,ivory][j],(0,.036+.071*j,0),(.293,.071,.247),.005,11*j-8)

# Floor stands for the two large mounted prints, with different heights.
for index,(w,h,y) in enumerate([(1,1.32,1.30),(1.04,1.37,1.48)]):
    start('ProofStand'+str(index))
    for s in [-1,1]:
        x=s*w*.387
        box('Skid',iron,(x,-y+.027,-.058),(.093,.054,.4),.01)
        box('Leg',wood,(x,-y*.5,-.057),(.06,y-.05,.06))
        box('Beaded stile',pale,(s*(w*.5+.002),0,-.029),(.043,h+.058,.065))
        box('Cap',wood,(0,s*(h*.5+.01),-.029),(w+.047,.046,.069))
        rod(brass,(x,h*.5+.02,-.023),(x,h*.5+.02,.024),.014)
    thin_box('Back',iron,(0,0,-.038),(w,h,.026))
    box('Crossbar',wood,(0,-.91,-.054),(.81,.057,.048))
# Arms are anchored to the rear wall, the television housing, or the front of the mirror boards.
# Endpoints and radius in metres. The finished line is horizontal in its parent's local space.
for label,length,depth in [('LongLine',3.01,.59),('UpperLine',2.35,.53),('LowerLine',1.92,.65),
                            ('ShopLine',1.76,.57),('MirrorLine',2.25,.33),('TicketLine',.25,.39)]:
    start(label)
    radius=.012
    rod(iron,(-length/2-.022,0,0),(length/2+.022,0,0),radius,8,'Tensioned cord')
    for s in [-1,1]:
        x=s*length/2
        rod(brass,(x-.032,0,0),(x+.032,0,0),.026,10,'Ferrule')
        tube('Hook',steel,[(x,0,0),(x,.055,-.046),(x,.055,-depth)],.017,8)
        box('Bracket',wood,(x,.051,-depth+.018),(.081,.138,.046),.004)

start('SpringClip')
for z,s in [(0,1),(.038,-1)]:
    box('Beech',pale,(0,-.041,z),(.041,.177,.024),.004,0,0,-s*6)
rod(iron,(-.031,-.032,.019),(.031,-.032,.019),.015,10,'Hinge pin')
for j in (-1,1):
    pts=[(j*.021,-.08,-.013),(j*.021,-.03,.003),(j*.021,-.03,.035),(j*.021,-.08,.054)]
    for a,b in zip(pts,pts[1:]): rod(brass,a,b,.005,6,'Spring')
start('Receipt')
m.sheet('Stamped receipt',letter,lambda u,v:(.5-u,v-.5,.012*sin(pi*u)+.014*(1-v)**3),10,10)
m.sheet('Front copy',letter,lambda u,v:(u-.5,v-.5,.012*sin(pi*u)+.014*(1-v)**3),10,10)

start('Aerial')
rod(iron,(0,0,0),(0,.061,0),.124,24,'Bakelite plinth')
rod(brass,(0,.059,0),(0,.081,0),.088,20,'Selector ring')
for s in [-1,1]:
    def tip(t):
        return (s*(.047+.29*t), .083+t*(.486 if s<0 else .397), -.068*t)
    rod(steel,tip(0),tip(.53),.017,10,'Outer tube')
    rod(iron,tip(.51),tip(1),.01,8,'Telescopic aerial')
    rod(brass,tip(.976),tip(1.05),.022,10,'Cap')
    rod(iron,(s*.047,.07,-.04),(s*.047,.07,.04),.037,12,'Hinge')

for i in range(3):
    start('MaskPost'+str(i))
    h=.68+.17*i
    box('Stage foot',wood,(0,.039,0),(.368,.078,.297),.016)
    box('Foot moulding',pale,(0,.091,0),(.286,.029,.233))
    rod(wood,(0,.103,0),(0,h+.179,0),.043,14,'Carved post')
    for y in (.142,.186,h-.201):
        rod(brass,(0,y-.022,0),(0,y+.021,0),.059)
    box('Shoulders',red,(0,h,.067),(.375,.11,.08),.018)
    rod(steel,(0,h,0),(0,h,.15),.041)
    start('StageMask'+str(i))
    # Bowed papier-mache, eyelids and a hand-sewn mouth. Faces point into the room.
    def face(u,v):
        x,y=u-.5,v-.5
        a=pi*(.027+.946*v)
        return (x*(sin(a)**.43)*(.835+.225*v), y, .122*sin(pi*u)*sin(a)+.045)
    m.sheet('Painted shell',[ivory,pale,paint][i],face,18,18,True)
    for s in [-1,1]:
        x=s*.175
        rod(iron,(x,.055,.12),(x,.055,.155),.068,18,'Blank eye')
        rod(ivory,(x-.018,.07,.152),(x-.018,.07,.159),.016,10,'Glint')
        tube('Brow',wood,[(x-s*.082,.159,.149),(x,.194-.034*i,.131),(x+s*.084,.157,.111)],.018,7)
        rod(red,(s*.246,-.07,.108),(s*.246,-.07,.139),.049,12,'Faded blush')
    rod(red,(0,-.044,.14),(0,-.04,.205),.054,14,'Moulded nose')
    tube('Thread mouth',iron,[(k*.032,-.197+(.003 if i==0 else -.002 if i==1 else 0)*k*k,
                              .158-.002*k*k) for k in range(-4,5)],.012,7)
    for k in [-2,0,2]:
        rod(wood,(k*.032,-.218,.156-.002*k*k),(k*.032,-.173,.156-.002*k*k),.008,6)

# Individual silver-gelatin prints. Give each side independent normals so they light correctly.
photos=bpy.data.materials.new('FP_ContactPrint')
photos.use_nodes=True
tex=photos.node_tree.nodes.new('ShaderNodeTexImage')
tex.image=bpy.data.images.load(str(out/'ContactStrip.png'))
photos.node_tree.links.new(tex.outputs[0],photos.node_tree.nodes['Principled BSDF'].inputs['Base Color'])
for i in range(4):
    start('Print'+str(i))
    w,h=12,14
    uv=[(x/w,y/h) for y in range(h+1) for x in range(w+1)]
    vertices=[(u-.5,v-.5+.019*(1-v)**9*abs(sin(22*u+3*i)),
              .024*(1-v)**2*sin(5*u+.76*i)+.013*sin(pi*u)*sin(pi*v)+.002)
              for u,v in uv]
    faces=[(a,a+1,a+w+2,a+w+1) for j in range(h) for k in range(w) for a in [j*(w+1)+k]]
    for sign in [1,-1]:
        m.emit('Print',0,vertices,[f[::sign] for f in faces],smooth=True,uv=uv,closed=False)
        mesh=m.group[m.slot][-1]
        mesh.materials[0]=photos
        for loop in mesh.loops:
            u,v=uv[loop.vertex_index]
            mesh.uv_layers.active.data[loop.index].uv=((i%2+.013+.974*u)*.5,(1-i//2+.013+.974*v)*.5)

for name,parts in m.groups.items():
    path=out/(name+'.asset')
    m.export(path,parts['Geometry'])
    metadata(path,m.art/'DampEdge.asset')
bpy.ops.file.pack_all()
bpy.ops.wm.save_as_mainfile(filepath=str(here/'PrintWorkshop.blend'),compress=True)
