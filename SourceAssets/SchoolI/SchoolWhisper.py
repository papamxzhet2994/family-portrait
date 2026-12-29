"""FAMILY PORTRAIT / School I. Duty pupil study. Main reference: Little Nightmares.
Blender 5.2. Run --python SchoolWhisper.py -- save front side high.
Only the existing Puppet and its actions are loaded. No game assets are replaced.
"""
import bpy
import bmesh
import math
import random
import sys
from pathlib import Path
from math import sin, cos, exp, pi, tau, sqrt
from mathutils import Vector as V, Euler

src = Path(__file__).resolve().parent
repo = src.parents[1]
out = repo / 'Builds/SchoolWhisper'
out.mkdir(parents=True, exist_ok=True)
args = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
bpy.ops.wm.open_mainfile(filepath=str(src.parent/'Stage02/Art/Whisper.blend'))
scene=bpy.context.scene
rig=bpy.data.objects['Puppet']
for ob in list(scene.objects):
    if ob != rig: bpy.data.objects.remove(ob, do_unlink=True)
rig.animation_data.action=None
rig.hide_set(False)
for bone in rig.pose.bones: bone.matrix_basis.identity()
for action in bpy.data.actions: action.use_fake_user=True
scene.frame_set(1)
rng=random.Random(301)
uniform=rng.uniform
materials=[]

def dye(hexcode):
    return tuple((int(hexcode[i:i+2],16)/255.)**2.2 for i in [0,2,4])+(1,)

def finish(name,low,mid,high,kind='cloth',rough=.79):
    m=bpy.data.materials.new(name)
    m.diffuse_color=dye(mid)
    if not m.node_tree: m.use_nodes=True
    g=m.node_tree
    def node(t,x,y):
        n=g.nodes.new('ShaderNode'+t)
        n.location=(x,y)
        return n
    def link(a,b):g.links.new(a,b)
    bs=next(n for n in g.nodes if n.type=='BSDF_PRINCIPLED')
    bs.inputs['Roughness'].default_value=rough
    coord=node('TexCoord',-1440,60).outputs['Object']
    def noise(scale,y,d):
        n=node('TexNoise',-1150,y)
        n.inputs['Scale'].default_value=scale
        n.inputs['Detail'].default_value=d
        n.inputs['Roughness'].default_value=.69
        link(coord,n.inputs[0])
        return n.outputs[0]
    def blend(a,b,factor,mode,y):
        mx=node('MixRGB',-790,y)
        mx.blend_type=mode
        mx.inputs[0].default_value=factor
        link(a,mx.inputs[1]);link(b,mx.inputs[2])
        return mx.outputs[0]
    cloud=noise(8 if kind=='skin' else 5.5,540,6)
    grit=noise(48,180,4)
    fuzz=noise(385,-130,2)
    s=blend(cloud,grit,.42,'MIX',460)
    ramp=node('ValToRGB',-520,510)
    cr=ramp.color_ramp
    cr.elements[0].position=.327
    cr.elements[0].color=dye(low)
    cr.elements[1].position=.645
    cr.elements[1].color=dye(high)
    cr.elements.new(.485).color=dye(mid)
    cr.elements.new(.378).color=dye(low)
    link(s,ramp.inputs[0])
    if name.startswith('06') or name.startswith('07') or name.startswith('16'):
        split=node('SeparateXYZ',-860,760)
        link(coord,split.inputs[0])
        chalk=node('MapRange',-615,825)
        link(split.outputs['Z'],chalk.inputs[0])
        chalk.inputs[1].default_value=.172
        chalk.inputs[2].default_value=.32
        chalk.inputs[3].default_value=.85
        chalk.inputs[4].default_value=0.
        rub=node('MixRGB',-228,636)
        rub.inputs[2].default_value=dye('d4d0b8')
        link(chalk.outputs[0],rub.inputs[0]);link(ramp.outputs[0],rub.inputs[1])
        link(rub.outputs[0],bs.inputs['Base Color'])
    else:link(ramp.outputs[0],bs.inputs['Base Color'])
    if kind=='cloth':
        bs.inputs['Sheen Weight'].default_value=.14
        waves=[]
        for i,axis in enumerate(('X','Z')):
            w=node('TexWave',-1110,-510-i*380)
            w.bands_direction=axis
            w.inputs['Scale'].default_value=98+i*17
            w.inputs['Distortion'].default_value=3.5
            w.inputs['Detail Scale'].default_value=4
            link(coord,w.inputs[0])
            waves.append(w.outputs[0])
        twill=blend(*waves,.53,'MULTIPLY',-502)
        fuzz=blend(fuzz,twill,.24,'MIX',-120)
    b=node('Bump',-330,-110)
    b.inputs['Strength'].default_value=.38 if kind=='cloth' else .23
    b.inputs['Distance'].default_value=.0017 if kind=='cloth' else .001
    link(fuzz,b.inputs['Height'])
    link(b.outputs[0],bs.inputs['Normal'])
    materials.append(m)
    return len(materials)-1

hood=finish('01 / School shoe bag','38271d','977550','c8ac75')
hem=finish('02 / Rubbed welts','493125','836344','b19565')
coat=finish('03 / Petroleum wool','102024','2e494a','57706a')
facings=finish('04 / Worn sleeve ends','172525','445954','708378')
stitch=finish('05 / Waxed twine','795537','bd9d69','e2c48e')
skin=finish('06 / Sallow skin','62362c','b28967','d3b88a','skin',.54)
flush=finish('07 / Raw knuckles','54282a','965a47','bf8367','skin',.53)
shadow=finish('08 / Eye bags','31191a','623732','925843','skin',.63)
dark=finish('09 / Throat','090609','1e0e10','381b1d','skin',.59)
enamel=finish('10 / Stained enamel','684225','c4a46b','eed9a2','hard',.34)
shoe=finish('11 / Brown shoe leather','100e0e','33231f','604232','hard',.46)
pants=finish('12 / Corduroy','141417','312f2c','544736')
pupil=finish('13 / Black glass','070606','160e0b','372621','hard',.13)
brass=finish('14 / Tarnished brass','3d2616','947042','c6a466','hard',.39)
patch=finish('15 / Mended fabric','49201b','7c3826','ab623d')
nail=finish('16 / Nail','684533','ac8767','d3b990','skin',.4)

verts=[]; faces=[]; mids=[]; groups={}
bone='Chest'
def surface(rows,mat,cap=True):
    base=len(verts)
    n=len(rows[0])
    for row in rows:
        verts.extend(row)
    groups.setdefault(bone,[]).extend(range(base,len(verts)))
    def face(indices):
        faces.append(indices);mids.append(mat)
    if cap:face(tuple(reversed(range(base,base+n))))
    for j in range(len(rows)-1):
        a=base+j*n
        for i in range(n):
            l=a+i;r=a+(i+1)%n
            face((l,r,r+n,l+n))
    if cap:face(tuple(range(len(verts)-n,len(verts))))
def smooth(points,k=3):
    p=[V(v) for v in points]
    for i in range(len(p)-1):
        a,b,c,d=p[max(0,i-1)],p[i],p[i+1],p[min(i+2,len(p)-1)]
        for j in range(k):
            t=j/k
            yield .5*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3)
    yield p[-1]

def ball(pos,scale,mat,rot=(0,0,0),n=18,m=12):
    R=Euler(rot).to_matrix()
    x,y,z=scale
    rows=[]
    for j in range(m+1):
        t=(j/m-.5)*3.11
        rows.append([V(pos)+R@V((x*cos(t)*cos(a),y*cos(t)*sin(a),z*sin(t))) for a in angles(n)])
    surface(rows,mat)
def angles(n):return [tau*i/n for i in range(n)]
def tube(path,r,mat,n=8,k=3,flat=1.):
    if isinstance(r,(int,float)):r=[r]*len(path)
    p=list(smooth([(*v,w) for v,w in zip(path,r)],k))
    rows=[];axis=None
    for i,v in enumerate(p):
        t=(p[min(i+1,len(p)-1)].xyz-p[max(0,i-1)].xyz).normalized()
        if axis is None:axis=t.orthogonal()
        axis=(axis-axis.dot(t)*t).normalized()
        other=t.cross(axis)
        rows.append([v.xyz+max(.0003,v.w)*(axis*cos(a)+other*sin(a)*flat) for a in angles(n)])
    surface(rows,mat)
def loft(profile,mat,warp=None,n=36,k=3):
    # Rows are z, centre x, centre y, width, depth
    p=list(smooth([(z,x,y,w) for z,x,y,w,d in profile],k))
    depths=list(smooth([(d,0,0) for z,x,y,w,d in profile],k))
    rows=[]
    for (z,x,y,w),d in zip(p,depths):
        row=[]
        for a in angles(n):
            b=V((x+sin(a)*w,y-cos(a)*d.x,z))
            if warp:b=warp(b,a)
            row.append(b)
        rows.append(row)
    surface(rows,mat)
def G(x):return exp(-x*x)
def seam(p,r,mat=hem):
    tube(p,r,mat,8,2)
def button(pos,r):
    x,y,z=pos
    ball(pos,(r,.009,r),shoe,n=16,m=8)
    ball((x,y-.006,z),(r*.8,.006,r*.8),brass,n=16,m=8)
    for i in [-1,1]:ball((x+i*.29*r,y-.011,z),(.004,.003,.004),dark,n=7,m=5)
    seam([(x-.32*r,y-.014,z),(x+.32*r,y-.014,z)],.0018,stitch)

# Hand-shaped bell coat. Compression at waist and armpits, pulled placket.
def wool(p,a):
    x,y,z=p
    d=.009*sin(7*a+z*6)+.006*sin(12*a-z*9)+.004*sin(16*a+z*12)
    d+=.012*sin(56*z+cos(3*a)*2)*G((z-.68)/.095)
    d-=.008*G((sin(a)+.21)/.15)
    return (x+sin(a)*d,y-cos(a)*d,z+.011*sin(4*a+z*4)+x*.065)
loft([(.355,0,.033,.197,.143),(.367,0,.034,.218,.153),(.408,0,.034,.217,.151),
      (.533,.008,.024,.185,.153),(.61,.01,.03,.203,.168),(.69,0,.05,.22,.172),
      (.77,-.008,.052,.252,.174),(.832,-.026,.061,.223,.171),(.93,-.049,.058,.103,.112),
      (.948,-.05,.05,.025,.04)],coat,wool,56,5)
for j in range(2):
    seam([(-.047+j*.055+.015*sin(z*11),-.132+.013*cos(z*16),z) for z in [.363,.425,.49,.59,.65,.73,.77]],.005,facings)
for i in range(4):
    z=.435+i*.087
    button((-.02+.015*sin(z*11),-.15+.012*cos(z*16),z),.023)
for s in (-1,1):
    tube([(s*.165,-.095,.84),(s*.14,-.132,.76),(s*.082,-.151,.714),(s*.026,-.148,.676)],
         [.05,.058,.043,.003],facings,16,4,.43)
    seam([(s*.21,-.062,.802),(s*.15,-.15,.727),(s*.036,-.16,.676)],.005,coat)
    tube([(s*.096,-.118,.49),(s*.151,-.099,.511),(s*.19,-.052,.541)],[.01,.018,.009],facings)
    # trouser legs, loose gathers, socks and battered shoes
    bone='Leg_'+('L' if s<0 else 'R')
    def leg(p,a):
        x,y,z=p
        d=.004*sin(6*a+z*14)+.006*cos(z*96+2*sin(2*a))*G((z-.235)/.071)
        return x+d*sin(a),y-d*cos(a),z+.009*sin(2*a+1)
    loft([(.107,s*.133,.05,.032,.039),(.15,s*.136,.042,.053,.055),
          (.196,s*.14,.028,.057,.061),(.218,s*.14,.002,.071,.074),
          (.252,s*.135,-.001,.063,.071),(.3,s*.124,.012,.077,.079),
          (.411,s*.101,.029,.094,.084),(.478,s*.099,.044,.077,.066)],pants,leg,28,4)
    def boot(p,a):
        x,y,z=p
        return x-s*.19*y,y,z+.008*sin(3*a)*G((z-.10)/.031)
    for mat,h in [(shoe,0),(pants,-.019)]:
        loft([(.027+h,s*.14,-.034,.077,.148),(.038+h,s*.14,-.034,.083,.15),
              (.056+h,s*.14,-.034,.081,.15),(.087+h,s*.14,-.043,.076,.139),
              (.109+h,s*.14,-.016,.054,.084),(.15+h,s*.14,.038,.061,.071),
              (.173+h,s*.14,.041,.06,.065)][:3 if h else 7],mat,boot,32,3)
    for i in range(3):
        y=-.074+.025*i
        seam([(s*.15-.047,y,.085+i*.009),(s*.15,y-.009,.108+i*.008),
              (s*.15+.047,y,.085+i*.009)],.005,hem)
    bone='Chest'

# A rolled cuff one side and a slipping long sleeve on the other.
for s in [-1,1]:
    bone='Arm_'+('L' if s<0 else 'R')
    lift=.061 if s==1 else 0
    def wrinkles(p,a):
        x,y,z=p
        d=.005*cos(7*a-8*z)+.011*sin(59*z+2*cos(2*a)+s)*G((z-.57)/.122)
        d+=.004*sin(103*z-1.6*sin(a))
        if s>0:
            bind=min(1.,max(0.,(z-.53)*18),max(0.,(.77-z)*24))
            d=d*(1-.87*bind)-.014*bind
        return x+sin(a)*d,y-cos(a)*d,z+.011*sin(2*a+z*9)+s*x*.02
    h=.396+lift*1.14
    loft([(h,s*.33,-.105,.056,.06),(h+.035,s*.338,-.082,.081,.075),
          (h+.11,s*.331,-.052,.085,.081),(.682,s*.296,.01,.085,.105),
          (.76,s*.247,.038,.108,.122),(.835,s*.218,.048,.095,.089),
          (.88,s*.201,.045,.049,.043),(.887,s*.19,.045,.01,.012)],coat,wrinkles,36,5)
    loft([(h-.02,s*.337,-.109,.064,.065),(h-.011,s*.342,-.11,.082,.081),
          (h+.029,s*.342,-.097,.087,.082),(h+.056,s*.339,-.086,.081,.079),
          (h+.068,s*.338,-.082,.067,.068)],facings,wrinkles,34,4)
    def cuff(a):
        return wrinkles((s*.342+.088*sin(a),-.097-.083*cos(a),h+.029),a)
    for i in range(25):
        if i in (0,1,14,24):continue
        seam([cuff((i+t)*tau/25) for t in (0,.29,.58)],.00165,hem)
    button((s*.346,-.19,h+.02),.014)
    seam([(s*.16,.042,.874),(s*.261,.043,.868),(s*.343,.034,.795),(s*.364,.015,.71),
          (s*.357,-.043,.608),(s*.381,-.092,h+.05)],.005,facings)
    # Thin, bruised wrists and articulated, crooked fingers.
    wrist=.286+lift
    loft([(wrist-.058,s*.352,-.22,.04,.027),(wrist-.031,s*.354,-.213,.065,.044),
          (wrist+.004,s*.35,-.197,.062,.047),(wrist+.046,s*.343,-.178,.044,.039),
          (h-.029,s*.337,-.126,.053,.051),(h+.03,s*.335,-.098,.058,.056)],skin,n=26)
    for j in range(4):
        u=(j-1.5)*.032
        length=[.119,.157,.148,.11][j]
        x=s*(.355+u)
        z=wrist-.029+.005*(j-1)**2
        end=V((x+s*(u*.20-.011),-.276+.010*j,z-length))
        bend=V((x+s*(u*.22+.005),-.277+.006*j,z-length*.59))
        tip=V((x+s*u*.25,-.290+.007*j,z-length*.82))
        tube([(x,-.212,z+.021),(x+s*u*.13,-.231,z-.022),bend,
              tip,tip.lerp(end,.75),end],[.018,.018,.014,.011,.010,.004],skin,12,3)
        ball((x+s*u*.13,-.235,z-.022),(.016,.015,.018),flush,n=12,m=8)
        ball(bend,(.015,.014,.016),skin,n=12,m=8)
        ball(tip.lerp(end,.37)+V((0,-.009,0)),(.0075,.0035,.011),nail,(.47,s*.33,0),12,8)
        tube([(x,-.245,z),(x-s*u*.41,-.239,wrist+.008),(s*.342,-.21,wrist+.049)],[.003,.005,.001],skin,5,3)
    tube([(s*.323,-.212,wrist+.004),(s*.29,-.23,wrist-.019),
          (s*.263,-.257,wrist-.053),(s*.272,-.286,wrist-.09)],[.025,.022,.017,.008],skin,12)
bone='Chest'
# Collar with a double rolled edge.
loft([(.768,0,.005,.145,.143),(.807,0,.018,.236,.195),(.858,0,.017,.252,.214),
      (.889,-.014,.018,.237,.199),(.912,-.027,.007,.253,.215),
      (.949,-.035,.004,.217,.196),(.99,-.032,-.01,.167,.169)],facings,wool,48,4)
for h in [.837,.90]:
    seam([(.246*sin(a)-.014,.011-.208*cos(a),h+.024*sin(2*a-.52)) for a in [i*tau/37 for i in range(38)]],.008,coat)

# The sack is a continuous folded surface from the irregular face opening
# over the crown, flaring to one side and pinching behind the nape.
bone='Head'
sections=[
    (.223,.203,-.307,.004,1.135),(.223,.206,-.352,.005,1.135),
    (.234,.221,-.376,0,1.142),(.25,.234,-.356,-.002,1.148),
    (.268,.246,-.34,-.009,1.152),(.282,.266,-.326,-.014,1.16),
    (.284,.279,-.303,-.019,1.168),(.322,.298,-.25,-.021,1.174),
    (.345,.317,-.176,-.035,1.184),(.357,.322,-.084,-.046,1.195),
    (.343,.317,.009,-.058,1.21),(.309,.289,.084,-.073,1.224),
    (.251,.256,.139,-.086,1.235),(.199,.219,.16,-.106,1.248),
    (.158,.179,.172,-.127,1.251),(.115,.131,.183,-.148,1.254),
    (.069,.077,.196,-.162,1.244),(.001,.001,.2,-.164,1.235)]
def interp(k,t):
    i=min(len(sections)-2,int(t));u=t-i
    a,b,c,d=[sections[max(0,min(i+j,len(sections)-1))][k] for j in (-1,0,1,2)]
    return .5*(2*b+(c-a)*u+(2*a-5*b+4*c-d)*u*u+(3*b-a-3*c+d)*u**3)
def sack(a,t,off=0):
    w,h,y,cx,cz=(interp(k,t) for k in range(5))
    # Angle zero runs across the crown. The left corner has slipped over.
    q=G((a%tau-5.58)/.44)
    u=G((t-10.1)/3.6)
    d=.007*sin(a*7+t*.62)+.005*sin(a*12-t*.27)+.0035*sin(a*19+t*.44)
    d+=.013*sin(2.5*t+sin(5*a))*G((t-6.2)/2.3)*(.5+.5*sin(a)**2)
    d+=.016*sin(14*a+.57*t)*G((t-13.2)/2.6)
    d+=.009*cos(4*a+t*.43)
    # Fine compression folds fanning out from the knotted drawstring.
    d+=.009*sin(25*a+1.23*t)*q*G((t-8.8)/2.6)
    d-=.007*G((sin(a-ridge_angle(t)))/.078)*G((t-9)/4.3)
    d*=min(1,(17-t)/2)
    x=cx+sin(a)*(w+d+off)-.10*q*u
    z=cz+cos(a)*(h+d+off)-.095*x+.073*q*u+.014*sin(3*a+.26*t)*min(1,17-t)
    return V((x,y-.031*G((t-2.7)/2.3)*G((cos(a)-1)/.32)+(.016*sin(4*a+t*.1)+.022*cos(a))*min(1,17-t)+off*min(1,(t-9)/6),z))
def ridge_angle(t): return -.19-.026*t+.052*sin(.56*t)
rows=[[sack(a,j/4) for a in angles(120)] for j in range(69)]
surface(rows,hood,False)
for v in [1.75,3.8]:
    seam([sack(i*tau/90,v,.004) for i in range(91)],.008 if v<2 else .005,hem)
for j in range(49):
    a=j*tau/49
    if j in [7,21,32,36]:continue
    seam([sack(a,2.1,.005),sack(a+.018,2.55,.009),sack(a+.029,3.23,.006)],.0026,stitch)
# Prominent stitched ridge running back across the top of the hood.
for bias in [-.025,.026]:
    seam([sack(ridge_angle(t)+bias,t,.004) for t in (3.1+i*.25 for i in range(50))],.011,hem)
for j in range(19):
    t=3.55+j*.605
    a=ridge_angle(t)
    if j in [4,12]:continue
    tube([sack(a-.087,t,.002),sack(a-.036,t+.065,.012),sack(a+.026,t+.13,.012),sack(a+.078,t+.16,.002)],
        [.003,.0055,.0055,.003],stitch,7,2)
for side in [-1,1]:
    seam([sack(1.59*side+.13*sin(t*.4),t,.005) for t in [4+j*.34 for j in range(34)]],.007,hem)
    # Loose ear flaps and a stray thread.
    p=sack(side*2.2,6)
    tube([p,(side*.29,-.256,.952),(side*.316,-.203,.851),(side*.285,-.224,.778)],
        [.027,.05,.033,.004],hem,12,4,.41)
# A mismatched repair with a raised whipstitched edge.
def mend(i,j,h=.005):
    return sack(.45+i*.55+.05*j,6.6+j*3.1+.36*i,h)
surface([[mend(i/14,j/15) for i in range(15)]+[mend(i/14,j/15,-.005) for i in reversed(range(15))] for j in range(16)],patch)
for edge in [0,1]:
    for j in range(7):
        a=(j+.25)/7
        seam([mend(a,edge-.042,.004),mend(a+.012,edge,.01),mend(a+.02,edge+.042,.005)],.0026,stitch)
        seam([mend(edge-.04,a,.003),mend(edge,a+.01,.011),mend(edge+.04,a+.025,.003)],.0026,stitch)

# Number hand embroidered onto the repair, visible from the gameplay angle.
for path in [[(.16,.76),(.39,.76)],[(.39,.76),(.22,.24)],
             [(.54,.24),(.54,.75)],[(.54,.75),(.8,.75)],[(.54,.52),(.75,.52),(.8,.41),(.76,.27),(.54,.24)]]:
    seam([mend(i,j,.012) for i,j,z in smooth([(i,j,0) for i,j in path],4)],.0056,stitch)
# A sagging pear-shaped face. The orbits, cheeks and philtrum are formed
# directly on its surface. The two sides are at different heights.
def face(p,a):
    x,y,z=p
    eye=1.222-.115*x
    socket=.051*G((abs(x)-.098)/.069)*G((z-eye)/.046)
    cheek=.038*G((abs(x)-.151)/.062)*G((z-1.144+x*.05)/.071)
    nose=.038*G(x/.04)*G((z-1.205)/.085)
    brow=.024*G((abs(x)-.081)/.077)*G((z-eye-.055)/.033)
    crease=.012*G((abs(x)-.098+(z-1.104)*.7)/.016)*G((z-1.095)/.06)
    lip=.10*G((x-.009)/.10)*G((z-1.028)/.037)
    return (x,y+(socket-cheek-nose-brow+crease+lip)*max(0,cos(a)),z)
loft([(.936,.009,-.296,.086,.061),(.979,.01,-.302,.162,.109),
      (1.061,.012,-.299,.199,.122),(1.142,0,-.28,.234,.148),
      (1.244,0,-.26,.243,.158),(1.321,-.009,-.237,.219,.156),
      (1.382,-.029,-.19,.164,.127),(1.414,-.032,-.18,.063,.071)],skin,face,116,10)
for s in [-1,1]:
    x=.097*s; z=1.215-.115*x
    tilt=(0,s*.14,0)
    ball((x,-.385,z),(.078,.039,.049),shadow,tilt,32,20)
    ball((x,-.407,z-.001),(.047,.031,.023),dark,tilt,26,16)
    ball((x-s*.006,-.422,z),(.024,.024,.021),pupil,n=24,m=15)
    for k in [-1,1]:
        tube([(x+s*.065*t,-.438+.037*t*t+.01*t,z-.011*t+k*(.013+.006*s)*(1-t*t))
              for t in [-1,-.77,-.44,-.13,.19,.59,.88,1]],[.004,.012,.014,.013,.012,.011,.007,.002],
              flush if k<0 else skin,11,3)
    tube([(x+s*.071*t,-.421+.027*t*t+.009*t,z-.014*t-.036+.019*t*t)
          for t in [-1,-.65,-.25,.25,.64,1]],[.002,.01,.012,.011,.008,.001],skin,12)
    tube([(x+s*.08*t,-.428+.042*t*t+.014*t,z+.04-.014*t-.007*t*t)
          for t in [-1,-.6,-.25,.18,.61,1]],[.008,.025,.028,.024,.019,.004],skin,16)
    for j in range(3):
        tube([(x+s*.044,-.405,z-.02),(x+s*.069,-.392,z-.015-.006*j),
              (x+s*(.088+j*.008),-.374,z-.008-.013*j)],[.001,.002,.0004],shadow,5)
# Crooked nose, two flared nostrils and a tiny wart.
loft([(1.103,.015,-.479,.009,.009),(1.119,.012,-.479,.039,.039),
      (1.145,.009,-.475,.053,.058),(1.172,.003,-.458,.037,.054),
      (1.21,-.003,-.427,.024,.033),(1.26,-.004,-.413,.027,.032),
      (1.298,-.006,-.398,.04,.021)],skin,n=42,k=5)
for s in [-1,1]:
    ball((.009+s*.045,-.465,1.139),(.028,.03,.021),flush)
    ball((.009+s*.037,-.489,1.124),(.013,.009,.008),dark,(.35,0,0))
ball((.036,-.516,1.159),(.006,.006,.007),flush)
for i in range(3):
    tube([(.142*t,-.416+.051*t*t-.004*i,1.289+.016*i+.008*cos(4*t+i*.35))
          for t in [-1,-.5,-.17,.23,.55,1]],[.001,.004,.004,.004,.003,.001],skin,7)
# Wide trembling lips, recessed gums and broken milk teeth.
# Upper muzzle continues under the lip and joins the cheeks.
loft([(1.076,.003,-.403,.073,.043),(1.087,.004,-.404,.103,.057),
      (1.11,.005,-.398,.102,.056),(1.137,.003,-.387,.081,.043)],skin,n=34,k=4)
def hollow(p,a):
    x,y,z=p
    return (x,y+.055*G((z-1.038)/.048)*G((x-.009)/.088)*max(0,cos(a)),z)
loft([(.966,.013,-.373,.04,.05),(.989,.014,-.386,.10,.072),
      (1.027,.007,-.372,.125,.076),(1.062,.005,-.37,.094,.048),
      (1.077,.009,-.37,.047,.031)],dark,hollow,52,6)
tube([(-.135,-.407,1.034),(-.088,-.449,1.077),(-.024,-.465,1.092),
      (.017,-.465,1.085),(.063,-.459,1.087),(.118,-.432,1.058),(.15,-.392,1.021)],
     [.006,.015,.017,.017,.016,.012,.004],flush,14,4)
for j in range(-5,6):
    x=j*.021+.006
    if j in [-3,2]:continue
    ball((x,-.455+2.55*x*x,1.069-1.73*x*x+uniform(-.006,.005)),
         (uniform(.008,.012),.012,uniform(.011,.024)),enamel,(.16,uniform(-.25,.23),0),12,9)
bone='Jaw'
ball((.022,-.351,.969),(.142,.095,.064),skin,(0,-.082,.04),36,21)
ball((.02,-.41,.994),(.117,.044,.028),shadow,n=28)
ball((.026,-.426,1.013),(.058,.024,.016),shadow,n=22)
for j in range(-4,5):
    x=j*.022+.013
    ball((x,-.451+2.1*x*x,1.006+.99*x*x+uniform(-.005,.004)),(.009,.011,uniform(.009,.018)),enamel,(.19,-.12*j,.1),12,8)
tube([(-.129,-.408,1.041),(-.087,-.446,1.007),(-.023,-.47,.982),
      (.051,-.472,.981),(.122,-.43,1.003),(.145,-.393,1.031)],
     [.006,.013,.02,.021,.014,.003],flush,15,4)

# School uniform: faded duty band and a crooked, much too short neckerchief.
bone='Arm_R'
def band(a,t,d=0):
    w=.092+.012*t+.002*sin(6*a+t)
    return (.336-.061*t+(w+d)*sin(a),-.069+.095*t-(w+.006+d)*cos(a),
            .554+.165*t+.012*sin(a))
surface([[band(a,j/12) for a in angles(48)] for j in range(13)],patch)
loft([(.524,.339,-.094,.071,.074),(.558,.339,-.07,.084,.093),(.59,.329,-.047,.082,.084)],coat,n=28)
for h in [.055,.946]:
    seam([band(i*tau/56,h,.001) for i in range(57)],.0025,stitch)
for pts in [[(-.35,.32),(.35,.32)],[(-.24,.32),(-.12,.70)], [(-.12,.70),(.14,.70)],
            [(.14,.70),(.24,.32)], [(-.34,.24),(-.34,.32)],[(.34,.24),(.34,.32)]]:
    seam([band(a+.19,t,.002) for a,t,z in smooth([(a,t,0) for a,t in pts],5)],.004,stitch)
bone='Chest'
for s in [-1,1]:
    tube([(s*.164,-.145,.83),(s*.124,-.18,.782),(s*.08,-.194,.702)],
         [.053,.056,.003],stitch,15,5,.34)
    tube([(s*.201,-.129,.84),(s*.101,-.203,.8),(0,-.217,.785)],[.027,.023,.021],patch,14,4,.54)
ball((-.007,-.218,.774),(.039,.032,.031),patch)
for s in [-1,1]:
    tube([(0,-.217,.769),(s*.021,-.207,.717),(s*.038,-.18,.654),
          (s*.052,-.177,.59+s*.043)],[.016,.031,.037,.001],patch,15,4,.33)
# Looped, fraying cord tied to the corner of the school shoe bag.
bone='Head'
origin=sack(-.73,10,.001)
for i in [-1,1]:
    tube([origin+V(v) for v in [(0,0,-.016),(-.039,.016,.01),(-.089,i*.048,.028),
          (-.117,i*.064,.015),(-.099,i*.074,-.005),(-.034,.012,-.007),(-.025,.002,0)]],
          .008,hem,8,4)
    tube([origin+V(v) for v in [(-.02,0,0),(-.093,i*.015,-.058),(-.121,.018,-.178+i*.026),
          (-.104,.022*i,-.268+i*.034)]],[.009,.008,.007,.004],hem,8,4)
ball(origin+V((-.025,0,0)),(.03,.025,.025),hem)

def assemble():
    mesh=bpy.data.meshes.new('Duty uniform')
    mesh.from_pydata(verts,[],faces)
    mesh.update()
    for m in materials:mesh.materials.append(m)
    for f,idx in zip(mesh.polygons,mids):f.material_index=idx;f.use_smooth=True
    bm=bmesh.new();bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bm.to_mesh(mesh);bm.free()
    model=bpy.data.objects.new('SchoolWhisper',mesh)
    scene.collection.objects.link(model)
    model.parent=rig
    for name,ids in groups.items():
        model.vertex_groups.new(name=name).add(ids,1.,'REPLACE')
    model.modifiers.new('Puppet','ARMATURE').object=rig
    assert set(groups).issubset(rig.data.bones.keys())
    assert len(bpy.data.actions)==9 and len(rig.data.bones)==8
    assert all(len(v.groups)==1 for v in mesh.vertices)
    assert not mesh.validate(verbose=True)
    print('MODEL',len(mesh.vertices),len(mesh.polygons),flush=True)
    return model
model=assemble()
# Small studio for the review. The game camera is untouched.
studio=bpy.data.collections.new('Review')
scene.collection.children.link(studio)
def point(o,target):
    o.rotation_euler=(V(target)-o.location).to_track_quat('-Z','Y').to_euler()
def lamp(name,pos,color,power,size):
    data=bpy.data.lights.new(name,'AREA')
    o=bpy.data.objects.new(name,data)
    studio.objects.link(o);o.location=pos
    point(o,(0,0,.91));data.color=color;data.energy=power;data.shape='DISK';data.size=size
lamp('Window',(-1.75,-1.7,3.54),(1,.87,.72),158,1.64)
lamp('Skylight',(1.66,-1.47,1.58),(.61,.79,1),41,1.75)
lamp('Cool rim',(-.81,1.31,2.77),(.51,.77,1),196,1.18)
lamp('Door',(1.5,.87,2.02),(1,.67,.4),58,1.32)
scene.world=bpy.data.worlds.new('Studio slate')
scene.world.color=(.072,.095,.114)
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,.003))
floor=bpy.context.object
floor.name='Review floor'
floor.data.materials.append(materials[finish('Studio paper','192327','2d393c','354449','hard')])
for c in list(floor.users_collection):c.objects.unlink(floor)
studio.objects.link(floor)
data=bpy.data.cameras.new('Review lens')
cam=bpy.data.objects.new('Review lens',data);studio.objects.link(cam);scene.camera=cam
scene.render.engine='CYCLES'
scene.cycles.samples=6 if 'test' in args else 16
scene.cycles.use_denoising=True
scene.cycles.max_bounces=4
prefs=bpy.context.preferences.addons['cycles'].preferences
try:
    prefs.compute_device_type='OPTIX';prefs.refresh_devices()
    for dev in prefs.devices:dev.use=(dev.type=='OPTIX')
    if any(d.use for d in prefs.devices):scene.cycles.device='GPU'
except Exception as e: print(e)
scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG'
scene.render.film_transparent=False
scene.render.use_compositing=False
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
scene.view_settings.exposure=-.26
scene.render.resolution_x=592 if 'test' in args else 1184
scene.render.resolution_y=768 if 'test' in args else 1536
scene.render.pixel_aspect_x=scene.render.pixel_aspect_y=1
scene.name='SCHOOL I · Дежурный'
cam.location=(0,-3,1.003)
point(cam,(0,-.076,.814))
cam.name='01 · Спереди'
def view(name, eye, aim, ortho=1.89):
    camera=bpy.data.objects.get(name)
    if not camera:
        camera=cam.copy();camera.data=cam.data.copy()
        camera.name=name
        studio.objects.link(camera)
    camera.location=V(eye)
    camera.rotation_euler=(V(aim)-camera.location).to_track_quat('-Z','Y').to_euler()
    data=camera.data
    data.type='ORTHO' if ortho else 'PERSP'
    if ortho:data.ortho_scale=ortho
    else:
        data.sensor_fit='VERTICAL'
        data.angle_y=math.radians(30)
    data.display_size=.15
    return camera
aim=V((-.045,-.134,.93))
rad=math.radians(52)
high=view('03 · Сверху 52°',aim+V((0,-math.cos(rad),math.sin(rad)))*3.59,aim,0)
side=view('02 · Справа',(3,-.076,1.003),(0,-.076,.814))
hero=view('04 · Три четверти',(1.48,-2.62,1.34),(-.038,-.102,.82),1.86)
close=view('05 · Детали',(.92,-2.69,1.72),(-.053,-.14,1.125),1.36)
for o in studio.objects:
    if o.type in {'LIGHT','CAMERA'}:o.hide_select=True
scene.camera=hero
scene.render.filepath="//../../Builds/SchoolWhisper/review.png"
for area in bpy.context.screen.areas if bpy.context.screen else ():
    if area.type=='VIEW_3D':
        v=area.spaces.active
        v.camera=hero
        v.region_3d.view_camera_zoom=0
        v.region_3d.view_perspective='CAMERA'
        v.shading.show_cavity=False
        area.tag_redraw()
scene['Study']='Дежурный. Пробная школьная модель для отдельного просмотра.'
scene['Rig']='Stage02 / Whisper · 8 костей · 9 исходных клипов'
scene['Reference']='FAMILY PORTRAIT · Little Nightmares'
# Slate studio and warm fabric response; leave the game's shaders untouched.
for m in model.data.materials:
    tree=m.node_tree
    bs=next(n for n in tree.nodes if n.type=='BSDF_PRINCIPLED')
    if m.name[:2] in {'06','07','08'}:
        bs.inputs["Subsurface Weight"].default_value=.056
        bs.inputs["Subsurface Scale"].default_value=.011
    if m.name[:2] in {'01','02','03','04','05','15'}:
        bs.inputs["Sheen Weight"].default_value=.21
    if m.name[:2]=='13':
        bs.inputs["Roughness"].default_value=.085
bpy.context.view_layer.update()

bpy.ops.object.select_all(action='DESELECT')
model.select_set(True);bpy.context.view_layer.objects.active=model
bpy.context.preferences.filepaths.save_version=0
if 'study' in args:
    rig.select_set(True)
    bpy.context.view_layer.objects.active=rig
    bpy.ops.export_scene.fbx(filepath=str(out/'DutyPupilTri.fbx'),use_selection=True,
        object_types={'ARMATURE','MESH'},axis_forward='-Z',axis_up='Y',
        apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',
        add_leaf_bones=False,use_armature_deform_only=False,
        use_mesh_modifiers=False,mesh_smooth_type='OFF',use_triangles=True,bake_anim=False)
    rig.select_set(False)
    bpy.context.view_layer.objects.active=model
if 'save' in args:
    bpy.ops.wm.save_as_mainfile(filepath=str(src/'SchoolWhisper.blend'))
for label, camera in [('front',cam),('side',side),('high',high),('portrait',close),('hero',hero)]:
    if label in args:
        scene.camera=camera
        scene.render.filepath=str(out/('Duty-'+label+('-test' if 'test' in args else '')+'.png'))
        bpy.ops.render.render(write_still=True)
