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


def write_wear_map():
    target=art.ASSETS/'Textures'/'Enemy Wear.png'
    target.parent.mkdir(exist_ok=True)
    rng=random.Random(1373)
    size=128
    data=bytearray()
    for y in range(size):
        data.append(0)
        for x in range(size):
            weave=4*math.cos(math.tau*x/4)+5*math.cos(math.tau*y/4)
            stains=8*math.sin(math.tau*(x+y)/64)+9*math.sin(math.tau*(x-2*y)/128)
            pits=rng.choice([0,0,0,0,0,0,-13,-27])
            value=max(128,min(255,230+int(weave+stains+pits)+rng.randrange(-7,8)))
            data.extend((value,min(255,value+2),min(255,value+2)))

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
    art.WEAR_TEXTURE=write_wear_map()
    for creature in (art.whisper,art.watcher,art.toy,crawler,mockery,tantrum):
        art.build(creature)
