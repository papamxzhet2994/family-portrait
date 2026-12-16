"""Rebuild six CHILDHOOD I creatures and their original fabric and skin wear map."""

import math
import random
import struct
import sys
import zlib
from pathlib import Path

sys.path.insert(0, str(Path(__file__).parent))
import bpy
import build_models as art
from build_models import begin, combine, loft, orb, panel, path, rig, shaft


art.PALETTES.update({
    'Crawler': {
        'Hide': (.36, .29, .19), 'Bruise': (.23, .102, .08), 'Tape': (.64, .48, .24),
        'Socket': (.025, .014, .012), 'Eye': (.75, .65, .41), 'Metal': (.35, .29, .23),
    },
    'Mockery': {
        'Mask': (.53, .42, .32), 'Gum': (.34, .12, .14), 'Enamel': (.71, .59, .46),
        'Velvet': (.22, .095, .14), 'Felt': (.13, .075, .12), 'Socket': (.031, .014, .022),
    },
    'Tantrum': {
        'Dough': (.46, .28, .18), 'Rash': (.43, .14, .11), 'Sweater': (.20, .33, .32),
        'Trim': (.36, .46, .42), 'Tin': (.61, .47, .28), 'Socket': (.038, .019, .012),
    },
})


def crawler():
    begin('Crawler')
    root = rig((.04,-.05,.34),(0,.14,.27),((-.13,.27,.25),(.16,.29,.22)),
               ((-.20,.045,.30),(.21,.03,.29)),(.05,-.13,.28))
    loft('Compressed rib cage',[(.02,.16,.085,.19,.28),(-.012,.11,.21,.28,.35),
         (.02,.13,.35,.252,.31),(.018,.21,.43,.126,.19)],'Hide','Chest',11)
    loft('Collapsed head',[(.04,-.16,.19,.12,.08),(.013,-.201,.275,.204,.154),
         (.034,-.151,.39,.188,.19),(.113,-.101,.464,.080,.104)],'Bruise','Head',9)
    path('Open jaw edge',[(-.147,-.228,.25),(-.092,-.325,.208),(.035,-.372,.19),
         (.137,-.304,.193),(.201,-.232,.244)],.033,'Hide','Jaw',5)
    path('Mouth fissure',[(-.127,-.254,.275),(-.056,-.348,.252),(.064,-.36,.239),
         (.176,-.275,.267)],.031,'Socket','Head',5)
    for x,z in [(-.075,.325),(.117,.371)]:
        orb('Blocked brow socket',(x,-.303,z),(.062,.025,.038),'Socket','Head',8,5)
        orb('Unpaired eye',(x+.012,-.321,z+.002),(.024,.012,.014),'Eye','Head',7,4)
    for i in range(5):
        y=.404-i*.091
        path('Tendon across back',[(-.169,y,.26),(-.059,y-.026,.396),
             (.072,y+.011,.388),(.198,y-.012,.258)],.018,'Bruise','Chest',5)
    for side,k in [(-1,'L'),(1,'R')]:
        elbow=(side*(.425+.035*(side>0)),.18,.157)
        wrist=(side*(.51+.055*(side<0)),-.239-.11*(side>0),.078)
        shaft('Bent upper arm',(side*.17,.052,.283),elbow,.089,.065,'Bruise','Arm_'+k,7)
        shaft('Ground-hugging forearm',elbow,wrist,.069,.056,'Hide','Arm_'+k,7)
        for i in range(3):
            x=wrist[0]+side*(.025+i*.032)
            path('Knuckle finger',[(x-side*.052,wrist[1]+.045,.082),
                (x,wrist[1]-.047,.055),(x+side*.037,wrist[1]-.106,.027)],
                .019-.003*i,'Tape','Arm_'+k,5)
        shaft('Tucked shank',(side*.11,.306,.23),(side*.222,.512,.077),.084,.055,'Hide','Leg_'+k,7)
        path('Rolled foot',[(side*.22,.503,.085),(side*.238,.586,.041),
            (side*.198,.644,.036)],.038,'Bruise','Leg_'+k,5)
    path('Twisted wire stitch',[(-.108,-.157,.399),(-.105,-.162,.45),
         (-.066,-.118,.466),(-.018,-.133,.425)],.012,'Metal','Head',4)
    return root,combine(root)


def mockery():
    begin('Mockery')
    root = rig((0,.015,1.20),(.024,.03,.62),((-.115,.032,.42),(.136,.04,.45)),
               ((-.245,.013,1.0),(.238,.038,1.0)),(.01,-.14,1.273))
    loft('Swollen velvet coat',[(-.062,.018,.213,.24,.14),(-.011,.036,.50,.29,.19),
        (.029,.03,.76,.211,.157),(.025,.056,1.03,.30,.15),
        (.034,.052,1.124,.198,.108)],'Velvet','Chest',10)
    loft('Paper face',[(.053,-.011,1.162,.224,.135),(.011,-.064,1.342,.36,.25),
        (-.032,-.059,1.552,.348,.227),(-.117,-.01,1.726,.212,.150),
        (-.18,.055,1.79,.075,.070)],'Mask','Head',12)
    loft('Drooping chin',[(.095,-.193,1.10,.082,.043),(.073,-.207,1.144,.188,.112),
        (.008,-.206,1.225,.290,.127),(-.012,-.179,1.281,.253,.086)],'Gum','Jaw',10)
    orb('Recess behind grin',(.007,-.262,1.298),(.313,.07,.131),'Socket','Head',12,6,rot=-.13)
    path('Fixed upper smile',[(-.326,-.224,1.416),(-.227,-.304,1.345),
        (-.088,-.335,1.306),(.078,-.330,1.318),(.219,-.29,1.38),(.313,-.224,1.446)],
        .027,'Gum','Head',6)
    for i in range(11):
        x=-.267+i*.048
        z=1.327+x*x*1.25
        y=-.341+x*x*.9
        shaft('Porcelain tile tooth',(x,y,z),(x+.008,y-.004,z-.038-.014*math.sin(i*2)),
              .023,.016,'Enamel','Head',5)
        if i%2==0:
            shaft('Lower chipped tile',(x,y+.006,z-.134),(x+.008,y,z-.084),
                  .019,.013,'Enamel','Jaw',5)
    for x,z in [(-.158,1.58),(.121,1.611)]:
        path('Painted eye slash',[(x-.065,-.246,z-.023),(x,-.288,z+.022),
            (x+.061,-.270,z+.006)],.021,'Socket','Head',5)
        path('Split paint under eye',[(x,-.292,z-.009),(x-.013,-.303,z-.057),
            (x+.022,-.293,z-.096)],.009,'Gum','Head',4)
    for side,k in [(-1,'L'),(1,'R')]:
        shaft('Hanging coat arm',(side*.235,.047,1.026),(side*.337,-.031,.699),.091,.055,'Felt','Arm_'+k,7)
        shaft('Empty sleeve',(side*.337,-.031,.699),(side*.357,-.12,.469+.10*(side>0)),
              .057,.083,'Velvet','Arm_'+k,7)
        shaft('Crooked ankle',(side*.139,.05,.391),(side*.172,.096,.083),.079,.042,'Felt','Leg_'+k,7)
        path('Folded dress shoe',[(side*.174,.10,.079),(side*.187,-.089,.055),
            (side*.192,-.158,.032)],.047,'Felt','Leg_'+k,5)
    path('Twisted theatre collar',[(-.23,-.062,1.079),(-.081,-.169,.966),
         (.083,-.137,1.005),(.26,-.041,1.113)],.036,'Enamel','Chest',5)
    return root,combine(root)


def tantrum():
    begin('Tantrum')
    root = rig((.04,.002,.68),(0,.05,.42),((-.108,.032,.29),(.098,.044,.29)),
               ((-.17,.048,.563),(.171,.043,.54)),(.052,-.15,.792))
    loft('Shapeless sweater',[(.036,.025,.22,.175,.123),(.03,.026,.384,.223,.171),
        (-.037,.04,.54,.215,.145),(-.012,.048,.629,.145,.096)],'Sweater','Chest',10)
    loft('Top heavy head',[(.027,-.03,.682,.165,.161),(.072,-.089,.84,.30,.242),
        (.089,-.018,1.05,.407,.286),(.028,.064,1.268,.376,.267),
        (-.054,.097,1.405,.235,.185),(-.106,.102,1.417,.12,.093)],'Dough','Head',12)
    loft('Off-center jaw',[(.113,-.102,.67,.092,.084),(.080,-.182,.72,.166,.134),
       (.044,-.168,.819,.185,.144)],'Rash','Jaw',8)
    orb('Sulking mouth',(.035,-.294,.835),(.170,.072,.089),'Socket','Head',9,6,rot=.09)
    path('Lip chewed through',[(.211,-.246,.867),(.131,-.333,.83),(.046,-.359,.822),
        (-.051,-.325,.793),(-.111,-.276,.875)],.026,'Dough','Jaw',5)
    for x,z in [(-.081,1.026),(.230,1.075)]:
        orb('Bruised lower lids',(x,-.235,z),(.083,.055,.064),'Rash','Head',9,5,rot=x)
        orb('Pressed metal iris',(x,-.272,z+.007),(.045,.024,.041),'Tin','Head',8,4)
        orb('Sunken pupil',(x+.007,-.293,z+.009),(.021,.012,.026),'Socket','Head',7,4)
    for i in range(6):
        x=-.216+i*.057
        path('Scalp seam',[(x,-.196,1.24+.023*i),(x+.014,-.212,1.305+.015*i),
            (x+.018,-.168,1.369+.007*i)],.008,'Rash','Head',4)
    for side,k in [(-1,'L'),(1,'R')]:
        wrist=(side*(.24+.035*(side>0)),-.09,.287)
        shaft('Sleeve cuff',(side*.168,.045,.546),wrist,.081,.055,'Trim','Arm_'+k,7)
        orb('Clenched fist',wrist,(.070,.064,.066),'Dough','Arm_'+k,7,5)
        shaft('Socked knee',(side*.095,.048,.292),(side*.15,.057,.085),
              .079,.04,'Sweater','Leg_'+k,7)
        orb('Too-small shoe',(side*.147,-.019,.051),(.081,.128,.052),'Tin','Leg_'+k,7,5)
    panel('Flaking sweater label',(-.045,-.128,.425),(.082,.009,.023),'Tin','Chest',(0,.30,.05))
    return root,combine(root)


def garnish(root):
    """Top-facing silhouette landmarks. Attach to the original deform rig."""
    name = art.TITLE
    if name == 'Whisper':
        loft('Raised split hood crown', [(-.12,.025,1.30,.133,.122),(-.172,.042,1.47,.102,.107),(-.255,.084,1.59,.035,.038)],'Canvas','Head',9)
        path('Pale burst seam',[(-.245,.085,1.608),(-.192,.052,1.535),(-.136,-.025,1.488),(-.093,-.126,1.461)],.019,'Stitch','Head',6)
        for side in (-1, 1):
            loft('Moth eaten shoulder scarf',[(side*.155,.065,.69,.08,.105),(side*.199,.054,.805,.099,.098),(side*.171,.048,.908,.053,.077)],'Frayed','Chest',8)
            path('Split rag tails',[(side*.192,.132,.808),(side*.270,.274,.648),(side*.326,.294,.533+(.05 if side>0 else 0))],.032,'Canvas','Chest',5)
    elif name == 'Watcher':
        for side in (-1,1):
            path('Ivory cracked orbital crown',[(side*.318,-.072,1.161),(side*.373,.013,1.235),(side*.354,.133,1.37),(side*.248,.230,1.398)],.033,'Ivory','Head',6)
            shaft('Horn with worn cap',(side*.267,.153,1.224),(side*.319,.274,1.438),.068,.010,'Thorn','Head',7)
        path('Tendon arch behind eye',[(-.301,.165,1.246),(-.203,.258,1.326),(-.062,.279,1.365),(.096,.272,1.324),(.243,.199,1.272)],.023,'Vein','Head',6)
    elif name == 'Toy':
        loft('Split cloth ear', [(-.239,.012,1.012,.059,.067),(-.294,.047,1.159,.073,.047),(-.273,.024,1.266,.057,.029),(-.307,.015,1.34,.017,.024)],'Blue','Head',8)
        path('Raised seam along ear',[(-.299,.009,1.328),(-.261,-.02,1.254),(-.287,-.008,1.194),(-.268,-.026,1.079)],.014,'Thread','Head',6)
        path('Clown ribbon left',[(.02,-.124,.678),(-.16,-.157,.642),(-.225,-.100,.715)],.035,'Felt','Chest',6)
        path('Clown ribbon right',[(.02,-.124,.678),(.173,-.165,.655),(.227,-.108,.732)],.040,'Felt','Chest',6)
    elif name == 'Crawler':
        for i in range(6):
            y=.38-.074*i
            loft('Raised rib blade', [(-.069+.011*i,y,.324,.095,.044),(-.01,y+.012,.413+.012*math.sin(i),.113,.036),(.022,y+.023,.458,.019,.016)], 'Tape' if i in (0,3) else 'Hide','Chest',7)
        path('Bent wire tail',[(.019,.351,.38),(.106,.484,.369),(.122,.580,.297),(.053,.619,.238)],.024,'Metal','Chest',6)
        for side,k in [(-1,'L'),(1,'R')]:
            path('Arm tension stripe',[(side*.259,.081,.315),(side*.402,.153,.197),(side*.477,-.035,.151)],.026,'Tape','Arm_'+k,6)
    elif name == 'Mockery':
        loft('Slumped theatre headdress',[(-.152,.061,1.614,.167,.094),(-.233,.074,1.745,.106,.075),(-.302,.122,1.829,.022,.041)],'Velvet','Head',8)
        path('Gold thread along mask edge',[(-.265,.042,1.765),(-.213,-.069,1.749),(-.147,-.151,1.715),(.005,-.218,1.666),(.181,-.198,1.635),(.269,-.141,1.558)],.016,'Enamel','Head',6)
        for side in (-1,1):
            path('Fanned collar',[(side*.18,.095,1.059),(side*.315,.103,1.096),(side*.367,.187,1.028),(side*.267,.225,.967)],.029,'Enamel','Chest',7)
    else:
        for i in range(5):
            x=-.245+i*.088
            loft('Peeling crown fold',[(x,.102,1.279,.055,.091),(x-.029,.135,1.355+.033*math.sin(i*1.1),.072,.079),(x-.056,.154,1.432-.007*i,.029,.045)],'Rash' if i in (0,3) else 'Dough','Head',8)
        orb('Hunched knitted shoulders',(0,.112,.584),(.250,.127,.121),'Sweater','Chest',12,6)
        path('Heavy knit yoke',[(-.229,.136,.599),(-.138,.210,.659),(0,.236,.672),(.114,.205,.653),(.216,.135,.613)],.025,'Trim','Chest',7)
    return native_combine(root)


native_combine = combine
art.combine = combine = garnish


def write_wear_map(name):
    target=art.ASSETS/'Textures'/f'{name} Wear.png'
    target.parent.mkdir(exist_ok=True)
    tag = ('Whisper','Watcher','Toy','Crawler','Mockery','Tantrum').index(name)
    size=128
    rng=random.Random(855 + tag * 59)
    data=bytearray()
    for y in range(size):
        data.append(0)
        for x in range(size):
            waves=math.sin(math.tau*(x+(tag-1)*y)/64)+math.sin(math.tau*(y-x)/64)
            if tag in (0,2,5):
                grain=7*math.cos(math.tau*(x+(tag==5)*y)/4)+6*math.cos(math.tau*y/(4 if tag!=5 else 8))
            elif tag==1:
                grain=9*math.sin(math.tau*x/16 + math.sin(math.tau*y/32))*abs(waves)
            else:
                grain=9*math.cos(math.tau*(x+math.sin(math.tau*y/64)*7)/16)+4*math.cos(math.tau*y/8)
            pits=rng.choice([0,0,0,0,0,-12,-23])
            value=max(128,min(255,230+int(grain+9*waves+pits)+rng.randrange(-7,8)))
            data.extend((value,min(255,value+(tag%3)),min(255,value+(tag+1)%4)))

    def chunk(name,payload):
        return (struct.pack('!I',len(payload))+name+payload+
                struct.pack('!I',zlib.crc32(name+payload)&0xffffffff))

    target.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('!IIBBBBB',size,size,8,2,0,0,0))+
                       chunk(b'IDAT',zlib.compress(data))+chunk(b'IEND',b''))
    art.write_meta(target,'''TextureImporter:
  serializedVersion: 13
  mipmaps:
    enableMipMap: 1
    sRGBTexture: 1
  textureSettings:
    serializedVersion: 2
    filterMode: 0
    aniso: 1
    wrapU: 0
    wrapV: 0
    wrapW: 0
  maxTextureSize: 128
  textureCompression: 1
''')
    return target


if __name__=='__main__':
    art.ASSETS = art.REPO / 'Assets/_Game/Floors/ChildhoodI/ClassicArt'
    art.SOURCES = Path(__file__).parent / 'Classic'
    art.SOURCES.mkdir(exist_ok=True)
    for folder in (art.ASSETS, art.ASSETS/'Materials', art.ASSETS/'Textures'):
        folder.mkdir(parents=True, exist_ok=True)
        art.write_meta(folder,'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n')
    for creature in (art.whisper,art.watcher,art.toy,crawler,mockery,tantrum):
        art.WEAR_TEXTURE=write_wear_map(creature.__name__.title())
        art.build(creature)
