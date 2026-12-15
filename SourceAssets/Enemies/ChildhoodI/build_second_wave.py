"""FAMILY PORTRAIT: sculpted second set of Childhood I creatures, authored for Blender 5.2.

Run from checkout root: blender -b --python SourceAssets/Enemies/ChildhoodI/build_second_wave.py
Shares the first set's UV/paint/export pipeline, not meshes or palettes.
"""
from pathlib import Path
src = Path(__file__).with_name('build_minor_enemies.py').read_text(encoding='utf-8')
helpers, export = src.split("for index,(name,build) in enumerate(zip(", 1)
exec(compile(helpers, 'shared_creature_tools', 'exec'))

def tick(root):
    # Broad, flat shield and eight rim-high legs; deliberately unlike the upright,
    # narrow Mite and without the Mite's interlocking carapace.
    skin('Flat bark shield',(0,.052,.223),(.263,.277,.103),'Bark',root,24,12,.14)
    skin('Dusty inner scutum',(0,.026,.29),(.232,.211,.059),'Shell',root,23,10,.21)
    for i in range(13):
        a=i*m.tau/13
        x,y=.222*m.cos(a),.024+.213*m.sin(a)
        tube('Incised shield seam',[(x,y,.291),(.86*x,.024+.84*(y-.024),.337),(.71*x,.024+.65*(y-.024),.349)],[.016,.009,.002],'Bark',root,6)
    for s in (-1,1):
        for i in range(4):
            y=(i-1.6)*.127
            leg=joint(f'Leg{"L" if s<0 else "R"}{i}',(s*.177,y,.216),root)
            delta=(i-1.62)*.113
            tube('Armored thigh',[(0,0,0),(s*.142,delta*.44,.114),(s*.236,delta*.59,.116)],[.042,.031,.019],'Shell',leg,8)
            tube('Barbed shin',[(s*.223,delta*.58,.114),(s*.341,delta*.96,.026),(s*.420,delta,-.153),(s*.446,delta-.038,-.18)],[.025,.023,.013,.003],'Bark',leg,8)
            for k in range(2):
                tube('Shin barb',[(s*(.314+.04*k),delta,-.012-.055*k),(s*(.366+.038*k),delta-.038,-.042-.06*k)],[.010,.0015],'Bristle',leg,5)
        jaw=joint('MandibleL' if s<0 else 'MandibleR',(s*.071,-.182,.205),root)
        tube('Split feeding hook',[(0,0,0),(s*.045,-.084,-.014),(s*.012,-.141,-.052),(-s*.024,-.151,-.061)],[.04,.034,.023,.005],'Bristle',jaw,10)
        for k in range(3):
            skin('Pale pit eye',(s*(.045+k*.044),-.206+k*.017,.275+k*.006),(.024-k*.003,.019,.016),'Ocellus',root,10,6)
    skin('Triangular head',(0,-.153,.214),(.151,.111,.084),'Bark',root,16,8,.27)

def spitter(root):
    gut=joint('Gut',(0,.07,.29),root)
    skin('Sagging throat sac',(0,.017,.007),(.252,.249,.244),'Bile',gut,26,13,.18,.11)
    skin('Folded back',(0,.094,.405),(.245,.224,.183),'Skin',root,24,12,.27,.12)
    skin('Spit funnel, deep throat',(0,-.206,.404),(.232,.105,.174),'Mouth',root,24,12,.055)
    # A true recessed throat behind separate upper and hinged lower lips.
    for label,sign,z in [('JawUpper',1,.415),('JawLower',-1,.373)]:
        jaw=joint(label,(0,-.189,z),root)
        pts=[(.235*m.cos(m.pi*i/20),-.086-.038*m.sin(m.pi*i/20),
              sign*.146*m.sin(m.pi*i/20)) for i in range(21)]
        tube('Inflamed raised lip',pts,[.036+.017*m.sin(m.pi*i/20) for i in range(21)],'Lip',jaw,11)
        for j in range(8):
            x=-.174+j*.047
            zz=sign*.143*m.sqrt(1-(x/.235)**2)
            tube('Blunt ivory tooth',[(x,-.118,zz),(x+.008,-.139,zz-sign*.038),(x+.015,-.132,zz-sign*.054)],[.018,.015,.006],'Ivory',jaw,6)
    for s in (-1,1):
        skin('Pinched cheek',(s*.215,-.104,.391),(.097,.133,.182),'Skin',root,15,9,.26)
        skin('Milk eye',(s*.117,-.188,.574),(.039,.030,.037),'Ivory',root,12,8)
        skin('Reduced pupil',(s*.125,-.213,.579),(.014,.009,.015),'Mouth',root,8,7)
        for i in range(2):
            leg=joint(f'Leg{"L" if s<0 else "R"}{i}',(s*.145,-.005+i*.183,.205),root)
            tube('Bent little prop',[(0,0,0),(s*.087,-.071,-.041),(s*.098,-.137,-.177),(s*.126,-.195,-.181)],[.057,.042,.034,.015],'Skin',leg,9)
        for k in range(3):
            tube('Throat gill',[(s*(.151+k*.026),-.128,.243-.04*k),(s*(.202+k*.013),-.121,.220-.044*k),(s*(.229+k*.012),-.085,.218-.046*k)],[.008,.014,.006],'Lip',root,7)

def popper(root):
    sack=joint('Sack',(0,.035,.329),root)
    skin('Asymmetric pressure bladder',(.012,0,0),(.282,.307,.300),'Flesh',sack,28,16,.20,.09)
    skin('Sagging granular belly',(0,-.082,-.081),(.235,.254,.178),'Crease',sack,22,12,.23)
    for i in range(11):
        a=(i/11)*m.tau
        x,y=m.cos(a),m.sin(a)
        pts=[(.052*x,.067*y,.264),(.132*x,.135*y,.266),(.234*x,.235*y,.149),
             (.270*x,.280*y,.003),(.216*x,.230*y,-.153)]
        tube('Raised subdermal vein',pts,[.006,.015,.012,.008,.003],'Vein',sack,7)
    for i,(x,y,z) in enumerate([(-.128,-.122,.204),(.077,-.145,.259),(.17,.067,.196),(-.175,.07,.181),(-.01,.15,.25),(.19,-.09,.125)]):
        valve=joint(f'Valve{i}',(x,y,z),sack)
        skin('Asymmetric pressure nodule',(0,0,0),(.064,.062,.034),'Blister',valve,13,9,.18)
        skin('Dark valve pore',(0,-.015,.026),(.018,.021,.012),'Crease',valve,9,7)
    for s in (-1,1):
        skin('Buried eye hood',(s*.093,-.222,-.023),(.078,.06,.060),'Crease',sack,14,8,.2)
        skin('Pale eye bead',(s*.089,-.271,-.018),(.025,.014,.021),'Blister',sack,9,7)
        for i in range(2):
            leg=joint(f'Leg{"L" if s<0 else "R"}{i}',(s*.148,-.034+.18*i,.171),root)
            tube('Folded skin pad',[(0,0,0),(s*.065,-.079,-.070),(s*.102,-.112,-.139),(s*.151,-.17,-.145)],[.072,.053,.044,.017],'Crease',leg,10)

def splitter(root):
    # Two distinct viable halves with a visibly pulled connecting membrane.
    for j,s in enumerate((-1,1)):
        bud=joint('BudL' if s<0 else 'BudR',(s*.102,.036*j,.223+.019*j),root)
        skin('Soft valved mantle',(s*.056,.015,.024),(.185-j*.024,.191,.183-j*.019),'Mantle',bud,25,14,.21,s*.17)
        skin('Paler offset cap',(s*.094,.071,.104),(.127-j*.011,.130,.096),'Wax',bud,19,10,.19,s*.1)
        for k in range(5):
            y=-.114+.052*k
            tube('Mantle finger fold',[(s*.151,y,.096),(s*.200,y+.012,.052),(s*.202,y+.017,-.015),(s*.143,y-.016,-.075)],[.015,.026,.031,.010],'Pale',bud,8)
        skin('Watching bead socket',(s*.073,-.16,.045),(.060,.033,.059),'Seam',bud,14,9)
        skin('Sea-glass bead eye',(s*.075,-.184,.054),(.039,.018,.036),'Pale',bud,12,8)
        skin('Inset pupil',(s*.070,-.199,.055),(.015,.006,.020),'Seam',bud,8,6)
        for k in range(2):
            leg=joint(f'Leg{"L" if s<0 else "R"}{k}',(s*.117,-.055+.16*k,.136),root)
            tube('Soft dragging extremity',[(0,0,0),(s*.075,-.039,-.042),(s*.12,-.074,-.105)],[.056,.054,.013],'Wax',leg,9)
    for i in range(9):
        a=m.pi*i/8
        tube('Pulled split seam fiber', [(-.108,.145*m.cos(a),.217+.129*m.sin(a)),(0,.168*m.cos(a),.207+.157*m.sin(a)),(.108,.151*m.cos(a),.230+.149*m.sin(a))],[.017,.010,.019],'Seam',root,7)

PALETTES = [
    dict(Bark=(44,36,37),Shell=(100,87,68),Bristle=(135,107,78),Ocellus=(212,173,111)),
    dict(Skin=(93,107,65),Bile=(147,145,73),Mouth=(42,29,32),Lip=(127,77,65),Ivory=(203,175,134)),
    dict(Flesh=(147,69,87),Vein=(98,45,73),Blister=(203,112,92),Crease=(88,46,57)),
    dict(Mantle=(91,114,124),Wax=(134,154,158),Pale=(161,171,153),Seam=(59,62,81)),
]
exec(compile("for index,(name,build) in enumerate(zip(('Tick','Spitter','Popper','Splitter'),(tick,spitter,popper,splitter))):" + export.split('):',1)[1]
    .replace("cam.ortho_scale=1.81 if name=='Fly' else 1.49","cam.ortho_scale=1.64 if name=='Tick' else 1.16"), 'shared_creature_export', 'exec'))
