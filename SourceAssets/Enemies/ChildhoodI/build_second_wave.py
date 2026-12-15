"""FAMILY PORTRAIT: sculpted second set of Childhood I creatures, authored for Blender 5.2.

Run from checkout root: blender -b --python SourceAssets/Enemies/ChildhoodI/build_second_wave.py
Shares the first set's UV/paint/export pipeline, not meshes or palettes.
"""
from pathlib import Path
import os
src = Path(__file__).with_name('build_minor_enemies.py').read_text(encoding='utf-8')
helpers, export = src.split("for index,(name,build) in enumerate(zip(", 1)
helpers = helpers.replace(
    "            polish=max(.05,min(.71,base+(n-.86)*.47-.06*m.sin(x*.17+y*.26)))",
    """            base = {'Bark':.20,'Shell':.33,'Scute':.36,'Skin':.29,'Lip':.55,
                    'Bile':.48,'Mouth':.14,'Flesh':.42,'Blister':.50,'Vein':.31,
                    'Crease':.18,'Mantle':.23,'Wax':.39,'Suture':.19}.get(name,base)
            polish=max(.05,min(.71,base+(n-.86)*.47-.06*m.sin(x*.17+y*.26)))""")
exec(compile(helpers, 'shared_creature_tools', 'exec'))


def plate(name, outline, pivot, depth, peak, mat, parent):
    """Three closed rings and a raised crown, giving a shell a real bevel."""
    centre = Vector(pivot)
    rings = [(-depth, .87), (0., 1.), (peak*.62, .83)]
    vs = [tuple(centre+Vector((x*s,y*s,z+dz))) for dz,s in rings for x,y,z in outline]
    n = len(outline)
    vs += [tuple(centre + Vector((0,0,peak)))]
    fs = [tuple(range(n-1,-1,-1))]
    for a in range(2):
        for i in range(n):
            j=(i+1)%n
            fs.append((a*n+i,a*n+j,(a+1)*n+j,(a+1)*n+i))
    for i in range(n):
        fs.append((2*n+i,2*n+(i+1)%n,3*n))
    uv=[(.5+(x-centre.x)*1.95,.5+(y-centre.y)*1.65) for x,y,z in vs]
    return mesh(name,vs,fs,mat,parent,pivot,uv,False)

def tick(root):
    # Slate arrowhead and an ivory split saddle, not the red egg-backed Mite.
    skin('Thin shale abdomen',(0,.074,.204),(.246,.266,.103),'Bark',root,24,12,.18,-.045)
    shape=[(-.275,-.119,-.015),(-.251,-.203,.012),(-.129,-.229,.028),(-.035,-.248,.006),
           (.022,-.227,.020),(.217,-.188,.013),(.277,-.085,-.021),(.239,.124,-.031),
           (.149,.215,-.040),(.013,.302,-.052),(-.074,.271,-.037),(-.223,.154,-.025),(-.196,.080,-.031)]
    plate('Chipped stone shield',shape,(.008,.022,.265),.065,.104,'Shell',root)
    for side in (-1,1):
        for i,(y,w,z) in enumerate([(-.111,.155,.353),(-.005,.177,.360),(.085,.136,.351)]):
            contour=[(-side*.018,-.033,-.006),(side*w,-.042,-.030),(side*(w+.026),.019,-.039),
                     (side*(w-.027),.033,-.016),(side*.058,.049,.004),(side*.016,.039,.013)]
            if side<0: contour.reverse()
            if i==1 and side==1: contour[2]=(side*(w-.013),.008,-.020)
            plate('Irregular bone saddle scale',contour,(0,y,z),.013,.028,'Scute',root)
    for s in (-1,1):
        for i in range(4):
            y=(i-1.6)*.127
            leg=joint(f'Leg{"L" if s<0 else "R"}{i}',(s*.177,y,.216),root)
            delta=(i-1.62)*.129
            reach=(.447,.466,.403,.366)[i]
            crest=(.166,.149,.112,.091)[i]
            tube('Raised dark coxa',[(0,0,0),(s*.094,delta*.21,.071),(s*.206,delta*.59,crest)],
                [.050,.038,.028],'Bark',leg,10)
            tube('Sand-coloured elbow socket',[(s*.179,delta*.53,crest-.017),(s*.213,delta*.60,crest),
                 (s*.236,delta*.665,crest-.019)],[.034,.041,.027],'Scute',leg,10)
            tube('Hooked down shin',[(s*.222,delta*.64,crest),(s*(reach-.047),delta*.94,-.039),
                (s*reach,delta-.040,-.181),(s*(reach-.039),delta-.083,-.193)],
                [.031,.023,.014,.003],'Shell',leg,9)
            for k in range(2):
                tube('Shin barb',[(s*(.314+.04*k),delta,-.012-.055*k),(s*(.366+.038*k),delta-.038,-.042-.06*k)],[.010,.0015],'Bristle',leg,5)
        jaw=joint('MandibleL' if s<0 else 'MandibleR',(s*.071,-.182,.205),root)
        tube('Forked feeding hook',[(0,0,0),(s*.053,-.075,-.014),(s*.021,-.153,-.044),
            (-s*.037,-.183,-.066)],[.053,.040,.026,.004],'Bristle',jaw,11)
        tube('Secondary mandible tine',[(s*.032,-.122,-.031),(s*.071,-.183,-.043),(s*.056,-.199,-.064)],
            [.022,.017,.002],'Scute',jaw,7)
        for k in range(3):
            skin('Pale pit eye',(s*(.045+k*.044),-.206+k*.017,.275+k*.006),(.024-k*.003,.019,.016),'Ocellus',root,10,6)
    skin('Triangular head',(0,-.153,.214),(.151,.111,.084),'Bark',root,16,8,.27)

def spitter(root):
    gut=joint('Gut',(0,.07,.29),root)
    skin('Sagging throat sac',(0,.017,.007),(.252,.249,.244),'Bile',gut,26,13,.18,.11)
    skin('Folded back',(0,.094,.405),(.245,.224,.183),'Skin',root,24,12,.27,.12)
    skin('Oblique recessed palate',(.012,-.218,.401),(.259,.108,.190),'Mouth',root,28,12,.14,.12)
    skin('Inset tongue',(.022,-.299,.353),(.132,.039,.044),'Lip',root,17,9,.22,-.1)
    # A true recessed throat behind separate upper and hinged lower lips.
    for label,sign,z in [('JawUpper',1,.415),('JawLower',-1,.373)]:
        jaw=joint(label,(0,-.189,z),root)
        pts=[]
        for i in range(25):
            a=m.pi*i/24
            pts.append((.277*m.cos(a),-.104-.040*m.sin(a)+.015*m.cos(3*a),
                        sign*(.159+.027*m.cos(a))*m.sin(a)+.027*m.cos(a)))
        tube('Thick crooked lip',pts,[.037+.021*m.sin(m.pi*i/24)+.006*m.cos(i*.83) for i in range(25)],
            'Lip',jaw,12)
        for j in range(9):
            if (sign>0 and j==4) or (sign<0 and j==1):
                continue
            x=-.210+j*.051+.009*m.sin(j*1.1+sign)
            zz=sign*.157*m.sqrt(1-(x/.279)**2)+.087*x
            length=.035+.018*(.5+.5*m.sin(j*2.15+sign))
            tube('Uneven cloudy tooth',[(x,-.153,zz),(x+.008,-.173,zz-sign*length*.86),
                 (x+.013,-.176,zz-sign*(length+.021))],[.021,.016,.005],'Ivory',jaw,7)
    for s in (-1,1):
        skin('Sunken outer cheek',(s*.242,-.094,.362+.017*s),(.084,.137,.160),'Skin',root,19,10,.31,s*.26)
        gland=(s*.218,.020,.11+(s==1)*.063)
        skin('Uneven saliva pouch',gland,(.083,.113,.121 if s==1 else .166),'Bile',gut,15,10,.26)
        skin('Deep socket',(s*.129,-.173,.575+s*.026),(.067,.041,.046),'Mouth',root,13,9,.19)
        skin('Uneven cloudy eye',(s*.126,-.208,.578+s*.024),(.036,.024,.030),'Ivory',root,13,9)
        skin('Reduced pupil',(s*.124,-.229,.583+s*.024),(.012,.008,.013),'Mouth',root,9,7)
        for i in range(2):
            leg=joint(f'Leg{"L" if s<0 else "R"}{i}',(s*.145,-.005+i*.183,.205),root)
            tube('Bent little prop',[(0,0,0),(s*.087,-.071,-.041),(s*.098,-.137,-.177),(s*.126,-.195,-.181)],[.057,.042,.034,.015],'Skin',leg,9)
        for k in range(3):
            tube('Throat gill',[(s*(.151+k*.026),-.128,.243-.04*k),(s*(.202+k*.013),-.121,.220-.044*k),(s*(.229+k*.012),-.085,.218-.046*k)],[.008,.014,.006],'Lip',root,7)

def popper(root):
    sack=joint('Sack',(0,.035,.329),root)
    skin('Pear-shaped pressure bladder',(.025,.013,.043),(.275,.289,.305),'Flesh',sack,34,18,.27,.15)
    skin('Lopsided hanging lower lobe',(-.045,-.049,-.086),(.251,.254,.156),'Crease',sack,25,15,.31,-.17)
    skin('Soft high shoulder',(.120,.051,.172),(.165,.151,.184),'Flesh',sack,21,13,.23,.12)
    for i in range(11):
        a=(i/11)*m.tau
        x,y=m.cos(a),m.sin(a)
        pts=[(.052*x,.067*y,.264),(.132*x,.135*y,.266),(.234*x,.235*y,.149),
             (.270*x,.280*y,.003),(.216*x,.230*y,-.153)]
        tube('Raised subdermal vein',pts,[.006,.018,.016,.009,.003],'Vein',sack,8)
        if i%2==0:
            tube('Fork of a taut vein',[pts[2],(.253*m.cos(a+.13),.245*m.sin(a+.13),.136),
                 (.272*m.cos(a+.235),.251*m.sin(a+.235),.104)],
                 [.008,.007,.002],'Vein',sack,6)
    for i,(x,y,z) in enumerate([(-.128,-.122,.204),(.077,-.145,.259),(.17,.067,.196),(-.175,.07,.181),(-.01,.15,.25),(.19,-.09,.125)]):
        valve=joint(f'Valve{i}',(x,y,z),sack)
        size=(.083,.067,.083,.051,.072,.054)[i]
        skin('Raised pressure collar',(0,0,.014),(size,size*.74,.043),'Blister',valve,16,8,.29,.26)
        skin('Sunken pressure valve',(0,-.005,.052),(size*.53,size*.42,.009),'Crease',valve,15,7,.14)
        skin('Inflated inner node',(.005,-.009,.057),(size*.23,size*.30,.015),'Vein',valve,12,7,.11)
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
        skin('Folded asymmetrical mantle',(s*.067,.014,.022),(.164+j*.029,.199-j*.016,.177+j*.023),
            'Mantle',bud,28,15,.34,s*.14)
        skin('Torn cap',(s*.074,.066,.116),(.109+j*.021,.127,.097+j*.014),
            'Wax' if j==0 else 'Pale',bud,24,14,.32,s*.2)
        for k in range(6):
            y=-.12+.046*k
            tube('Fluted raised mantle lip',[(s*.125,y,.129),(s*.179,y+.015,.078),
                (s*(.204+j*.014),y+.009,-.010),(s*.143,y-.013,-.077)],
                [.009,.020,.027,.014],'Wax' if k%3 else 'Pale',bud,8)
        skin('Watching bead socket',(s*.073,-.16,.045),(.060,.033,.059),'Seam',bud,14,9)
        skin('Sea-glass bead eye',(s*.075,-.184,.054),(.039,.018,.036),'Pale',bud,12,8)
        skin('Inset pupil',(s*.070,-.199,.055),(.015,.006,.020),'Seam',bud,8,6)
        for k in range(2):
            leg=joint(f'Leg{"L" if s<0 else "R"}{k}',(s*.117,-.055+.16*k,.136),root)
            tube('Soft dragging extremity',[(0,0,0),(s*.075,-.039,-.042),(s*.12,-.074,-.105)],[.056,.054,.013],'Wax',leg,9)
    for i in range(7):
        a=m.pi*i/6
        tube('Pulled split seam fiber',[(-.148,.152*m.cos(a),.218+.132*m.sin(a)),
            (-.036,.138*m.cos(a),.197+.159*m.sin(a)),(.038,.142*m.cos(a)+.026,.201+.151*m.sin(a)),
            (.150,.160*m.cos(a)+.041,.232+.149*m.sin(a))],[.026,.017,.016,.025],
            'Suture' if i in (0,3,6) else 'Seam',root,9)

PALETTES = [
    dict(Bark=(52,59,61),Shell=(96,111,113),Scute=(182,176,139),Bristle=(126,141,132),Ocellus=(206,208,157)),
    dict(Skin=(94,119,78),Bile=(160,167,90),Mouth=(42,29,33),Lip=(169,83,77),Ivory=(213,190,152)),
    dict(Flesh=(154,74,93),Vein=(98,41,62),Blister=(209,134,116),Crease=(67,41,48)),
    dict(Mantle=(78,111,119),Wax=(138,169,166),Pale=(176,184,158),Seam=(50,63,76),Suture=(165,136,157)),
]
exec(compile("for index,(name,build) in enumerate(zip(('Tick','Spitter','Popper','Splitter'),(tick,spitter,popper,splitter))):" + export.split('):',1)[1]
    .replace("    bpy.ops.wm.read_factory_settings", "    if os.environ.get('FP_SECOND_WAVE_MODEL', name) != name: continue\n    bpy.ops.wm.read_factory_settings")
    .replace("cam.ortho_scale=1.81 if name=='Fly' else 1.49","cam.ortho_scale={'Tick':1.72,'Spitter':1.26,'Popper':1.20,'Splitter':1.26}[name]"), 'shared_creature_export', 'exec'))
