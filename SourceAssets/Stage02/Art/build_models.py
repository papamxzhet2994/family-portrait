"""Build the original CHILDHOOD I creatures and reward in Blender 4.3+.

From the Unity repository root:
  blender -b --python SourceAssets/Stage02/Art/build_models.py
Optional after --: --enemies rebuilds the three enemies only, --preview renders the cast.
"""
import bpy
import hashlib
import math
import sys
import re
import tempfile
from pathlib import Path
from mathutils import Vector

REPO = Path(__file__).resolve().parents[3]
ASSETS = REPO / 'Assets/_Game/Art/Stage02'
SOURCES = Path(__file__).parent
PREVIEW = '--preview' in sys.argv
PALETTES = {
    # Linear values, used identically in Blender and Unity Lit.
    'Whisper': {
        'Ash': (.37,.28,.237), 'Bruise': (.18,.086,.084), 'Canvas': (.23,.205,.135),
        'Frayed': (.37,.335,.228), 'Cavity': (.021,.007,.010),
        'Teeth': (.68,.55,.35), 'Stitch': (.52,.403,.268)},
    'Watcher': {
        'Thorn': (.12,.17,.145), 'Skin': (.32,.36,.25), 'Iris': (.29,.63,.40),
        'Ivory': (.72,.68,.49), 'Pupil': (.019,.023,.013),
        'Vein': (.31,.133,.105), 'Glint': (.70,.88,.72)},
    'Toy': {
        'Felt': (.46,.147,.117), 'Cloth': (.56,.40,.22), 'Blue': (.119,.26,.31),
        'Wood': (.344,.215,.127), 'Cavity': (.047,.023,.024),
        'Iron': (.31,.29,.233), 'Thread': (.73,.65,.46)},
    'BrokenMicrophone': {
        'Metal': (.29,.32,.32), 'Grille': (.105,.121,.126), 'Grip': (.099,.084,.093),
        'Tape': (.40,.126,.089), 'Cable': (.033,.031,.028), 'Copper': (.48,.23,.102)},
}
FPS = 24
DURATIONS = {'Idle':24,'Chase':18,'Telegraph':18,'Attack':12,'Recovery':18,'Hurt':9,'Death':24,
             'Spawn':16,'Reposition':18}
WEAR_TEXTURE = None
TITLE = ''
PARTS = []
MATS = {}

def v(x):
    return Vector(x)

def begin(name):
    global TITLE, PARTS, MATS
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene
    s.unit_settings.system = 'METRIC'
    s.render.fps = FPS
    TITLE, PARTS, MATS = name, [], {}
    for key, rgb in PALETTES[name].items():
        mat = bpy.data.materials.new(name + '_' + key)
        mat.use_nodes = True
        p = mat.node_tree.nodes.get('Principled BSDF')
        rough, metal = finish(key)
        mat.diffuse_color = (*rgb,1)
        p.inputs['Base Color'].default_value = (*rgb,1)
        p.inputs['Roughness'].default_value = rough
        p.inputs['Metallic'].default_value = metal
        if WEAR_TEXTURE and name != 'BrokenMicrophone':
            texture = mat.node_tree.nodes.new('ShaderNodeTexImage')
            texture.image = bpy.data.images.load(str(WEAR_TEXTURE), check_existing=True)
            texture.image.pack()
            mix = mat.node_tree.nodes.new('ShaderNodeMixRGB')
            mix.blend_type = 'MULTIPLY'
            mix.inputs[0].default_value = 1
            mix.inputs[1].default_value = (*rgb,1)
            mat.node_tree.links.new(texture.outputs['Color'],mix.inputs[2])
            mat.node_tree.links.new(mix.outputs['Color'],p.inputs['Base Color'])
        MATS[key] = mat

def finish(key):
    return { 'Metal':(.44,.67),'Iron':(.53,.43),'Copper':(.46,.69),
        'Grille':(.61,.46),'Ivory':(.475,0),'Glint':(.23,0),'Iris':(.35,0),
        'Vein':(.73,0),'Cavity':(.86,0),'Pupil':(.36,0) }.get(key,(.82,0))

def capture(name, color, bone, scale=None):
    o=bpy.context.object
    o.name=name
    if scale: o.scale=scale
    o.data.materials.append(MATS[color])
    PARTS.append((o,bone))
    return o

def orb(name,pos,sizes,color,bone,segments=10,rings=6,rot=0):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments,ring_count=rings,location=pos)
    o=capture(name,color,bone,sizes)
    o.rotation_euler.y=rot
    return o

def panel(name,pos,extents,color,bone,rot=(0,0,0)):
    bpy.ops.mesh.primitive_cube_add(size=2,location=pos)
    o=capture(name,color,bone,extents)
    o.rotation_euler=rot
    return o

def shaft(name,a,b,r1,r2,color,bone,sides=8):
    a,b=v(a),v(b)
    if (b-a).length<1e-5: return
    bpy.ops.mesh.primitive_cone_add(vertices=sides,radius1=r1,radius2=r2,depth=(b-a).length,location=(a+b)*.5)
    o=capture(name,color,bone)
    o.rotation_euler=(b-a).to_track_quat('Z','Y').to_euler()
    return o

def path(name,points,r,color,bone,sides=5):
    """Single compact ring mesh, robust for cable and stitching paths."""
    pts=list(map(v,points))
    vert=[]; faces=[]
    for i,p in enumerate(pts):
        d=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized()
        hint=v((0,0,1)) if abs(d.z)<.87 else v((0,1,0))
        u=d.cross(hint).normalized(); w=d.cross(u)
        for j in range(sides):
            ang=2*math.pi*j/sides
            vert.append(p+r*(math.cos(ang)*u+math.sin(ang)*w))
    for i in range(len(pts)-1):
        for j in range(sides):
            k=(j+1)%sides
            faces.append((i*sides+j,i*sides+k,(i+1)*sides+k,(i+1)*sides+j))
    faces.append(tuple(reversed(range(sides))))
    faces.append(tuple(range(len(vert)-sides,len(vert))))
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(vert,[],faces);mesh.update()
    o=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(o)
    mesh.materials.append(MATS[color])
    PARTS.append((o,bone))

def loft(name,sections,color,bone,sides=10):
    """Asymmetric cross-sections drawn along the vertical axis."""
    vert=[]; faces=[]
    for level,(cx,cy,z,rx,ry) in enumerate(sections):
        for i in range(sides):
            angle=math.tau*i/sides
            jitter=1+.09*math.sin(i*2.7+level*1.9)
            vert.append((cx+rx*jitter*math.cos(angle),cy+ry*jitter*math.sin(angle),
                         z+min(rx,ry)*.15*math.sin(angle+level*.73)))
    faces.append(tuple(reversed(range(sides))))
    for level in range(len(sections)-1):
        for i in range(sides):
            a=level*sides+i
            b=level*sides+(i+1)%sides
            faces.append((a,b,b+sides,a+sides))
    faces.append(tuple(range(len(vert)-sides,len(vert))))
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(vert,[],faces);mesh.update()
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    mesh.materials.append(MATS[color])
    PARTS.append((obj,bone))
    return obj

def rig(head,chest,legs,arms,jaw=None,iris=None):
    arm=bpy.data.armatures.new('Puppet')
    ob=bpy.data.objects.new('Puppet',arm)
    bpy.context.collection.objects.link(ob)
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active=ob;ob.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    def make(name,pos,parent=None):
        b=arm.edit_bones.new(name);b.head=pos;b.tail=v(pos)+v((0,0,.14))
        if parent: b.parent=arm.edit_bones[parent]
        return b
    make('Root',(0,0,0))
    make('Chest',chest,'Root')
    make('Head',head,'Chest')
    if jaw: make('Jaw',jaw,'Head')
    if iris: make('Iris',iris,'Head')
    for s,k in enumerate(('L','R')):
        make('Leg_'+k,legs[s],'Root')
        make('Arm_'+k,arms[s],'Chest')
    bpy.ops.object.mode_set(mode='OBJECT')
    ob.animation_data_create()
    return ob

def combine(root=None):
    bpy.ops.object.select_all(action='DESELECT')
    for o,b in PARTS:
        if len(o.data.uv_layers)==0:
            uv=o.data.uv_layers.new(name='UVMap')
            for polygon in o.data.polygons:
                major=max(range(3),key=lambda i: abs(polygon.normal[i]))
                axes=[i for i in range(3) if i!=major]
                for index in polygon.loop_indices:
                    coord=o.data.vertices[o.data.loops[index].vertex_index].co
                    uv.data[index].uv=(coord[axes[0]]*1.78+.5,coord[axes[1]]*1.78+.5)
        if root:
            vg=o.vertex_groups.new(name=b)
            vg.add(list(range(len(o.data.vertices))),1,'REPLACE')
        o.select_set(True)
    mesh=PARTS[0][0]
    bpy.context.view_layer.objects.active=mesh
    bpy.ops.object.join()
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    mesh.name='Body' if root else TITLE
    mesh.data.name=TITLE+'Mesh'
    if root:
        md=mesh.modifiers.new('Puppet skin','ARMATURE')
        md.object=root
        mesh.parent=root
    for p in mesh.data.polygons: p.use_smooth=False
    return mesh

def whisper():
    begin('Whisper')
    root=rig((0,-.08,.96),(0,.03,.48),((-.105,.03,.43),(.105,.035,.43)),((-.195,.02,.78),(.201,.005,.77)),(0,-.185,1.005))
    orb('Sackcloth torso',(0,.047,.625),(.235,.176,.29),'Canvas','Chest',rot=-.10)
    orb('Shoulder hump',(-.025,.087,.79),(.212,.150,.169),'Frayed','Chest')
    orb('Nape',(0,.011,.887),(.145,.118,.165),'Bruise','Chest')
    loft('Lopsided sack head',[(.025,-.100,.94,.18,.16),(.025,-.134,1.05,.321,.254),
        (-.015,-.143,1.233,.337,.256),(-.082,-.132,1.40,.246,.199),
        (-.137,-.075,1.495,.108,.107)],'Ash','Head',12)
    orb('Asymmetric crown fold',(-.127,-.017,1.329),(.181,.157,.14),'Frayed','Head',8,5,rot=-.28)
    orb('Split mouth cavity',(.022,-.360,1.113),(.219,.062,.157),'Cavity','Head',segments=12,rings=7,rot=-.22)
    orb('Unhinged mandible',(.025,-.247,.999),(.217,.153,.102),'Bruise','Jaw')
    path('Split upper lip',[(-.21,-.295,1.145),(-.146,-.355,1.218),(-.058,-.388,1.233),(.051,-.409,1.233),(.128,-.367,1.168),(.212,-.310,1.129)],.026,'Bruise','Head',6)
    path('Dragging lower lip',[(-.196,-.318,1.067),(-.121,-.377,1.013),(-.011,-.399,.995),(.119,-.369,1.014),(.217,-.298,1.063)],.025,'Ash','Jaw',6)
    for i in range(6):
        x=-.145+i*.037
        z=1.46-1.6*(x+.10)**2
        y=-.213+.19*i/5
        path('Sewn crown staple',[(x-.013,y,z-.013),(x,y-.006,z+.008),(x+.019,y+.006,z-.014)],.008,'Stitch','Head',4)
    path('Loose hood seam',[(-.189,.028,1.509),(-.302,-.039,1.377),(-.353,-.005,1.189),
        (-.298,.063,1.081),(-.262,.111,1.045)],.021,'Frayed','Head',5)
    for i,x in enumerate((-.112,-.073,-.03,.024,.073,.122)):
        y=-.421+.42*abs(x)
        shaft('Broken front tooth',(x,y,1.209+.009*math.sin(i*2)),(x+.01,y-.004,1.149+.019*math.cos(i*2)),.021,.009,'Teeth','Head',5)
        if i%2==0:
            shaft('Lower cusp',(x+.012,y+.005,1.022),(x+.016,y-.006,1.073+.009*math.sin(i)),.019,.005,'Teeth','Jaw',5)
    for x,z in [(-.134,1.265),(.11,1.285)]:
        orb('Eye indentation',(x,-.320,z),(.076,.056,.031),'Bruise','Head',9,5,rot=x*.9)
        orb('Opaque eye',(x+.009,-.372,z+.005),(.033,.018,.012),'Cavity','Head',8,5)
        shaft('Frayed hood flap',(x*1.73,-.148,1.227),(x*2.35,.007,.925),.052,.011,'Canvas','Head',5)
    for k,i in [('L',-1),('R',1)]:
        a=(i*.185,.017,.785);el=(i*(.27+.042*(i>0)),-.034,.541);w=(i*.29,-.195,.272+.050*(i>0))
        shaft('Torn sleeve',a,el,.097,.06,'Canvas','Arm_'+k)
        shaft('Knuckled forearm',el,w,.062,.047,'Ash','Arm_'+k)
        orb('Hand',w,(.057,.05,.077),'Ash','Arm_'+k,8,5)
        for j in range(3):
            x=w[0]+i*(.032*j-.031);y=w[1]-.013*j
            shaft('Knuckled fingers',(x,y,w[2]),(x+i*.017,y-.066,w[2]-.106+.020*j),.021,.009,'Ash','Arm_'+k,5)
        hip=(i*.10,.044,.464);shin=(i*.13,.09,.20);shoe=(i*.12,-.052,.065)
        shaft('Ragged trousers',hip,shin,.092,.057,'Bruise','Leg_'+k)
        shaft('Shin',shin,(i*.13,.08,.062),.058,.031,'Ash','Leg_'+k)
        orb('Worn foot',shoe,(.075,.142,.064),'Cavity','Leg_'+k,8,5)
    for j in range(7):
        z=.45+.036*j;x=-.10+math.sin(j*.42)*.07
        shaft('Sack thread',(x-.026,-.10,z),(x+.028,-.106,z+.019),.008,.008,'Stitch','Chest',5)
    return root,combine(root)

def watcher():
    begin('Watcher')
    root=rig((0,.012,.775),(0,.022,.401),((-.065,.033,.32),(.066,.055,.32)),((-.107,.018,.62),(.108,.025,.62)),
             iris=(0,-.41,1.124))
    orb('Narrow body',(0,.078,.515),(.156,.136,.268),'Thorn','Chest',rot=.15)
    orb('Neck',(0,.072,.745),(.125,.127,.20),'Skin','Chest')
    loft('Bent orbital shell',[(.018,.06,.773,.175,.177),(.016,.03,.934,.353,.257),
        (-.013,.018,1.145,.391,.274),(-.060,.073,1.316,.234,.206),
        (-.115,.141,1.400,.077,.090)],'Thorn','Head',12)
    orb('Tilted sclera',(0,-.178,1.066),(.341,.228,.270),'Ivory','Head',14,8).rotation_euler.x=-.26
    orb('Beryl iris',(0,-.388,1.125),(.163,.035,.149),'Iris','Iris',14,7).rotation_euler.x=-.31
    orb('Shutter pupil',(0,-.418,1.130),(.066,.017,.109),'Pupil','Iris',10,7,rot=.1).rotation_euler.x=-.31
    orb('Eye reflection',(-.035,-.435,1.179),(.039,.011,.029),'Glint','Iris',8,4).rotation_euler.x=-.31
    for i in range(10):
        angle=math.tau*i/10
        a=(.120*math.cos(angle),-.416+.022*math.sin(angle),1.125+.118*math.sin(angle))
        b=(a[0]*1.19,a[1]+.006,1.125+(a[2]-1.125)*1.17)
        shaft('Iris fibres',a,b,.005,.002,'Glint','Iris',4)
    for k,i in [('L',-1),('R',1)]:
        path('Heavy lid',[(0,-.285,1.300),(i*.155,-.295,1.277),(i*.286,-.255,1.208),(i*.345,-.197,1.118),(i*.35,-.181,1.031),(i*.293,-.253,.932),(i*.155,-.284,.846),(0,-.278,.813)],.027,'Skin','Head',6)
        path('Tendon',[(i*.28,-.262,1.161),(i*.22,-.320,1.138),(i*.20,-.339,1.104),(i*.174,-.354,1.094)],.009,'Vein','Head')
        path('Branch tendon',[(i*.22,-.321,1.138),(i*.238,-.304,1.12),(i*.264,-.290,1.093)],.006,'Vein','Head')
        path('Swept socket ridge',[(i*.303,-.137,1.143),(i*.364,-.067,1.249),(i*.361,.035,1.304),(i*.304,.115,1.31)],.037,'Skin','Head',6)
        path('Visible neck tendon',[(i*.22,.029,1.00),(i*.17,-.024,.818),(i*.111,-.046,.699)],.024,'Vein','Chest',6)
        shaft('Split crown thorn',(i*.271,.086,1.259),(i*.347,.124,1.400-.056*(i>0)),.064,.010,'Thorn','Head',6)
        shaft('Shoulder',(i*.104,.034,.624),(i*.239,.059,.438),.056,.04,'Skin','Arm_'+k)
        shaft('Pointed arm',(i*.239,.059,.438),(i*.252,.005,.288),.04,.015,'Thorn','Arm_'+k)
        shaft('Needle shin',(i*.071,.057,.342),(i*.130,.093,.092),.053,.033,'Thorn','Leg_'+k)
        shaft('Pointed shoe',(i*.13,.086,.093),(i*.154,-.124,.043),.047,.015,'Skin','Leg_'+k)
    path('Backlit extra tendon',[(-.09,.242,1.269),(-.171,.295,1.165),
        (-.171,.232,.914),(-.097,.164,.711)],.039,'Vein','Head',6)
    return root,combine(root)

def toy():
    begin('Toy')
    root=rig((0,.046,.68),(0,.022,.38),((-.137,.035,.34),(.115,.046,.33)),((-.197,.015,.60),(.195,.006,.56)),(0,-.094,.723))
    orb('Rag doll shell',(0,.034,.481),(.231,.171,.221),'Felt','Chest',10,6,rot=-.13)
    panel('Visible sewn repair',(.054,-.120,.479),(.092,.012,.108),'Blue','Chest',(0,.23,-.09))
    for j in range(8):
        x=-.091+.023*j
        shaft('Patch seam',(x,-.119,.406+.019*math.sin(.6*j)),(x+.012,-.133,.425+.022*math.sin(.6*j)),.0065,.0065,'Thread','Chest',4)
    loft('Chipped mascot mask',[(-.07,-.029,.694,.144,.123),(-.034,-.032,.795,.261,.200),
        (-.042,-.030,.926,.288,.205),(-.104,-.010,1.052,.215,.150),
        (-.165,.007,1.10,.086,.065)],'Cloth','Head',10)
    orb('Flattened muzzle',(.01,-.207,.79),(.155,.052,.086),'Wood','Jaw',10,5,rot=-.10)
    orb('Ragged smile',(.014,-.251,.786),(.132,.009,.024),'Cavity','Jaw',10,5,rot=-.17)
    orb('Broken nose',(.031,-.255,.829),(.053,.023,.033),'Felt','Head',8,5)
    orb('Torn long ear',(-.237,.013,1.062),(.087,.077,.155),'Felt','Head',8,5,rot=-.58)
    path('Ear repair', [(-.270,-.040,1.174),(-.290,-.050,1.120),(-.253,-.063,1.064),(-.229,-.058,1.027)],.012,'Thread','Head',5)
    shaft('Bare winding stem',(.125,.009,1.012),(.20,.016,1.102),.048,.025,'Iron','Head')
    shaft('Frayed peg',(.195,.014,1.085),(.23,-.007,1.144),.022,.010,'Wood','Head')
    orb('Tight black button',(-.115,-.194,.895),(.060,.028,.052),'Cavity','Head',9,5)
    orb('Loosened metal eye',(.082,-.172,.923),(.070,.028,.061),'Iron','Head',8,5,rot=.19)
    for x,z in [(-.115,.90),(.081,.924)]:
        for i in [-1,1]:
            shaft('Cross stitch',(x-.024,-.223,z-i*.016),(x+.024,-.224,z+i*.016),.006,.006,'Thread','Head',5)
    path('Hairline mask crack',[(.148,-.169,1.007),(.121,-.204,.972),(.176,-.165,.938),(.154,-.187,.897)],.011,'Cavity','Head',5)
    path('Broken tin rim',[(-.26,-.127,.963),(-.267,-.186,.880),(-.222,-.192,.791),
        (-.151,-.186,.745)],.022,'Iron','Head',5)
    shaft('Winding axle',(0,.134,.486),(0,.274,.486),.045,.04,'Iron','Chest',8)
    path('Bent winding key',[(-.106,.269,.526),(-.090,.290,.578),(-.021,.296,.565),(0,.274,.486),(.078,.292,.456),(.111,.301,.503)],.028,'Wood','Chest',6)
    path('Exposed seam spring',[(.128+.076*math.cos(j*.72),-.106+.054*math.sin(j*.72),.384+j*.009)
                              for j in range(16)],.012,'Iron','Chest',5)
    for k,i in [('L',-1),('R',1)]:
        if i<0:
            shaft('Fabric sleeve',(-.164,.012,.61),(-.327,-.006,.403),.095,.079,'Blue','Arm_'+k)
            orb('Oversize mitten',(-.321,-.079,.322),(.10,.091,.119),'Felt','Arm_'+k,8,5,rot=.25)
        else:
            shaft('Bent wooden forelimb',(.177,.024,.583),(.306,-.026,.428),.085,.050,'Wood','Arm_'+k)
            orb('Prosthetic hinge',(.299,-.023,.450),(.074,.060,.069),'Iron','Arm_'+k,8,5)
            shaft('Bent hook',(.300,-.021,.443),(.399,-.137,.381),.045,.025,'Iron','Arm_'+k)
            shaft('Hook point',(.391,-.135,.379),(.381,-.2,.435),.027,.007,'Iron','Arm_'+k)
        shaft('Exposed leg peg',(i*.111,.044,.368),(i*.15,.039,.127),.063,.040,'Wood','Leg_'+k)
        if i<0:
            orb('Soft clown shoe',(i*.15,-.027,.068),(.112,.164,.069),'Blue','Leg_'+k,10,5)
        else:
            panel('Split wooden skate',(.169,-.025,.069),(.101,.161,.043),'Wood','Leg_'+k,(.03,-.08,-.14))
            shaft('Skate strap',(.081,-.033,.124),(.258,-.069,.126),.018,.015,'Felt','Leg_'+k,6)
    return root,combine(root)

def microphone():
    begin('BrokenMicrophone')
    low=v((-.182,.018,.088));high=v((.12,-.008,.296))
    axis=(high-low).normalized()
    shaft('Bent handle',low,high,.049,.068,'Grip',None,10)
    shaft('Band of repair tape',low+.12*axis,low+.174*axis,.059,.061,'Tape',None,11)
    shaft('Fractured ferrule',high-.012*axis,high+.041*axis,.066,.079,'Metal',None,12)
    crown=high+.09*axis
    orb('Dented grille',crown,(.108,.109,.094),'Grille',None,12,8,rot=.21)
    for u in [-.05,-.022,.007,.036,.063]:
        r=math.sqrt(max(.0,.105**2-u*u))
        shell=[]
        for i in range(13):
            ang=i*math.tau/12
            shell.append(crown+v((r*math.cos(ang),r*math.sin(ang),u)))
        path('Wire cage ring',shell,.006,'Metal',None,5)
    panel('Detached grille fragment',(.22,-.172,.025),(.049,.024,.017),'Metal',None,(.2,.36,.44))
    path('Copper snapped end',[(-.17,.029,.089),(-.25,.04,.063),(-.275,.028,.043),(-.289,.001,.025)],.01,'Copper',None)
    path('Broken cable',[(-.252,.056,.052),(-.321,.08,.021),(-.411,.029,.016),(-.37,-.014,.016),(-.309,-.059,.016),(-.342,-.107,.016),(-.459,-.13,.021)],.014,'Cable',None,7)
    return None,combine()

def pose_keys(root,index,settings):
    for pb in root.pose.bones:
        pb.rotation_mode='XYZ'
        rx,ry,rz,z,s=settings.get(pb.name,q())
        pb.rotation_euler=tuple(math.radians(a) for a in (rx,ry,rz))
        bone_space=pb.bone.matrix_local.to_3x3()
        pb.location=bone_space.inverted() @ v((0,0,z))
        pb.keyframe_insert('rotation_euler',frame=index,group=pb.name)
        if pb.name=='Root':
            pb.keyframe_insert('location',frame=index,group=pb.name)
        if pb.name=='Iris':
            pb.scale=(s,s,1)
            pb.keyframe_insert('scale',frame=index,group=pb.name)

def q(x=0,y=0,z=0,h=0,s=1):
    return x,y,z,h,s

def clips(root, body):
    # Vertical offset is authored on the skeleton only, never on the collision root.
    if TITLE=='Whisper':
        idle={'Head':q(6,0,-5),'Chest':q(11),'Arm_R':q(10,0,-6)}
        breathing={**idle,'Head':q(3,0,-8),'Chest':q(14),'Jaw':q(5)}
        wind={'Root':q(h=-.075),'Chest':q(28,-6,-7),'Head':q(-24,6,9),'Jaw':q(34),
            'Arm_L':q(25,4,-12),'Arm_R':q(38,-6,14),'Leg_L':q(-8),'Leg_R':q(-15)}
        strike={'Root':q(h=.020),'Chest':q(32),'Head':q(-12,-5,-5),'Jaw':q(42),
            'Arm_L':q(-52,0,-8),'Arm_R':q(-38,-6,7),'Leg_L':q(29),'Leg_R':q(-23)}
        settle={'Root':q(h=-.04),'Chest':q(34,0,6),'Head':q(-11),'Jaw':q(10),
            'Arm_L':q(-23),'Arm_R':q(-9),'Leg_L':q(12),'Leg_R':q(-8)}
        amplitude, lean, sway, bob = 21, 12, 4, .025
    elif TITLE=='Watcher':
        idle={'Head':q(-3,0,-3),'Chest':q(3),'Iris':q(s=.93)}
        breathing={'Head':q(-5,0,3),'Chest':q(1),'Iris':q(s=1.03)}
        wind={'Root':q(h=-.024),'Chest':q(-7),'Head':q(4),'Iris':q(s=.60),
            'Arm_L':q(-12,10,-16),'Arm_R':q(-12,-10,16),'Leg_L':q(-7),'Leg_R':q(-7)}
        strike={'Chest':q(-24),'Head':q(-12),'Iris':q(s=1.11),'Arm_L':q(17,0,-17),'Arm_R':q(17,0,17)}
        settle={'Chest':q(-11),'Head':q(-6),'Iris':q(s=.82),'Arm_L':q(10),'Arm_R':q(10)}
        amplitude, lean, sway, bob = 19, 3, 5, .012
    elif TITLE=='Crawler':
        idle={'Head':q(9,0,-13),'Chest':q(13),'Arm_L':q(-16,0,9),'Arm_R':q(-20,0,-10)}
        breathing={**idle,'Chest':q(4),'Jaw':q(7),'Head':q(-12,-7,4)}
        wind={'Root':q(h=-.03),'Chest':q(-16,0,-7),'Head':q(12,-7,13),
            'Jaw':q(22),'Arm_L':q(35,0,13),'Arm_R':q(-42,0,-14)}
        strike={'Root':q(h=.11),'Chest':q(15),'Head':q(-23),'Jaw':q(39),
            'Arm_L':q(-56,0,-13),'Arm_R':q(-51,0,13),'Leg_R':q(28)}
        settle={'Chest':q(17,0,11),'Head':q(-7),'Arm_L':q(-28),'Arm_R':q(-28)}
        amplitude, lean, sway, bob = 29, 13, 9, .019
    elif TITLE=='Mockery':
        idle={'Head':q(-7,1,13),'Chest':q(-4,0,-5),'Jaw':q(7)}
        breathing={**idle,'Head':q(-12,-6,-5),'Jaw':q(15)}
        wind={'Chest':q(-13,-3,-9),'Head':q(-28,0,6),'Jaw':q(38),
            'Arm_L':q(15,0,-21),'Arm_R':q(20,0,31)}
        strike={'Chest':q(9,0,12),'Head':q(10,-6,-14),'Jaw':q(49),
            'Arm_L':q(-43,-9,-8),'Arm_R':q(-19,2,18)}
        settle={'Chest':q(7),'Head':q(21,3,7),'Jaw':q(11)}
        amplitude, lean, sway, bob = 11, -7, 7, .015
    elif TITLE=='Tantrum':
        idle={'Head':q(16,3,10),'Chest':q(8),'Arm_L':q(-4,0,12)}
        breathing={**idle,'Head':q(11,-3,-6),'Jaw':q(13),'Chest':q(12)}
        wind={'Root':q(h=-.07),'Chest':q(-19,4,13),'Head':q(-29,0,-8),
            'Arm_L':q(-32,-7,-13),'Arm_R':q(-25,7,17),'Jaw':q(30)}
        strike={'Root':q(h=.02),'Chest':q(32,-9,-15),'Head':q(-19,2,17),
            'Arm_L':q(-54,-8,18),'Arm_R':q(-43,6,-17),'Jaw':q(43),'Leg_L':q(25)}
        settle={'Chest':q(15,6,9),'Head':q(21,-2,-18),'Jaw':q(16)}
        amplitude, lean, sway, bob = 17, 7, 13, .037
    else:
        idle={'Head':q(5,2,-13),'Chest':q(2,4,4),'Arm_R':q(7,0,-14)}
        breathing={**idle,'Head':q(1,2,-7),'Jaw':q(5)}
        wind={'Root':q(h=-.12),'Chest':q(26,3,-5),'Head':q(-19,-7,13),'Jaw':q(17),
            'Arm_L':q(35,0,-18),'Arm_R':q(37,-9,-18),'Leg_L':q(-19),'Leg_R':q(-15)}
        strike={'Chest':q(-8,3,7),'Head':q(12,-5,-11),'Jaw':q(26),
            'Arm_L':q(-58,13,-21),'Arm_R':q(-67,-10,21),'Leg_L':q(-29),'Leg_R':q(24)}
        settle={'Root':q(h=-.11),'Chest':q(30,-6,8),'Head':q(17,3,-8),'Jaw':q(12),
            'Arm_L':q(-33,0,-18),'Arm_R':q(-15,10,19),'Leg_L':q(19),'Leg_R':q(-19)}
        amplitude, lean, sway, bob = 22, 7, 9, .022

    def walk(t):
        if TITLE=='Crawler':
            return {**idle,'Root':q(h=bob*abs(t)), 'Chest':q(lean,t*8,t*sway),
                'Head':q(12,t*10,-t*7),'Leg_L':q(21*t),'Leg_R':q(-21*t),
                'Arm_L':q(-7-t*18,-t*25,9),'Arm_R':q(-9+t*21,-t*27,-10)}
        return {**idle,'Root':q(h=bob*abs(t)), 'Chest':q(lean,0,t*sway),
            'Head':q(4,0,-t*sway),'Leg_L':q(t*amplitude),'Leg_R':q(-t*amplitude),
            'Arm_L':q(-t*amplitude*.75),'Arm_R':q(t*amplitude*.56)}

    stumble={**idle,'Root':q(y=-10,h=-.038),'Chest':q(-11-lean,4,sway*2),
        'Head':q(10,-sway*2,-sway),'Arm_L':q(17,-6,16),'Arm_R':q(34,8,-14),
        'Jaw':q(15),'Iris':q(s=.79)}
    fall, roll, height = {
        'Whisper':(-79,-18,.16), 'Watcher':(-58,38,.22), 'Toy':(76,31,.18),
        'Crawler':(12,10,-.09), 'Mockery':(68,-21,.27), 'Tantrum':(-71,28,.21)
    }[TITLE]
    death={'Root':q(fall,roll,-14,h=height),'Chest':q(lean*1.35),'Head':q(23,-sway,-8),
        'Arm_L':q(-24,17,14),'Arm_R':q(27,0,-36),'Jaw':q(29),'Leg_L':q(23),'Leg_R':q(-19),'Iris':q(s=.65)}
    if TITLE=='Crawler':
        death={'Root':q(7,8,-17,h=-.07),'Chest':q(9,0,-13),'Head':q(18,-12,-6),'Jaw':q(19),
            'Arm_L':q(-2,17,5),'Arm_R':q(-9,-7,-13),'Leg_L':q(13),'Leg_R':q(-12)}
    spawn={**idle,'Root':q(12,0,0,h=-.12 if TITLE=='Crawler' else -.19),
        'Chest':q(22+lean),'Head':q(28,0,sway),'Jaw':q(2),'Iris':q(s=.4)}
    take_data={
        'Idle':[(1,idle),(13,breathing),(25,idle)],
        'Chase':[(1,walk(0)),(5,walk(1)),(10,walk(0)),(14,walk(-1)),(19,walk(0))],
        'Telegraph':[(1,idle),(5,breathing),(13,wind),(19,wind)],
        'Attack':[(1,wind),(4,strike),(8,strike),(13,settle)],
        'Recovery':[(1,settle),(9,{**idle,'Chest':q(9,0,-5),'Head':q(8,0,5)}),(19,idle)],
        'Hurt':[(1,idle),(3,stumble),(10,idle)],
        'Death':[(1,idle),(6,stumble),(19,death),(25,death)],
        'Spawn':[(1,spawn),(7,breathing),(13,stumble),(17,idle)],
        'Reposition':[(1,idle),(5,walk(1)),(10,breathing),(15,walk(-1)),(19,idle)],
    }
    # Cadence and accents for the six legacy body plans. End frames match
    # their existing Unity clip boundaries; no collider motion is authored.
    if TITLE=='Whisper':
        take_data['Chase']=[(1,walk(.72)),(5,walk(1)),(8,walk(-.13)),(12,walk(-1)),(16,walk(-.28)),(19,walk(.72))]
        take_data['Telegraph']=[(1,idle),(5,{**idle,'Head':q(14,-12,12),'Jaw':q(8)}),(11,wind),(19,wind)]
        take_data['Attack']=[(1,wind),(3,strike),(7,{**strike,'Head':q(-19,4,9),'Jaw':q(47)}),(13,settle)]
    elif TITLE=='Watcher':
        take_data['Idle']=[(1,idle),(9,breathing),(13,{**breathing,'Iris':q(s=.82)}),(16,breathing),(25,idle)]
        look={**wind,'Head':q(8,0,-6),'Iris':q(s=.41)}
        take_data['Telegraph']=[(1,idle),(6,look),(13,wind),(19,wind)]
        take_data['Attack']=[(1,wind),(3,{**strike,'Head':q(-20),'Iris':q(s=1.21)}),(7,strike),(13,settle)]
    elif TITLE=='Toy':
        take_data['Chase']=[(1,walk(-1)),(7,walk(.26)),(11,walk(1)),(16,walk(-.67)),(19,walk(-1))]
        brace={**wind,'Arm_L':q(18,6,-14),'Arm_R':q(25,-14,-26),'Jaw':q(8)}
        take_data['Telegraph']=[(1,idle),(7,brace),(15,wind),(19,wind)]
        take_data['Attack']=[(1,wind),(4,strike),(8,{**strike,'Chest':q(-21,6,9),'Arm_R':q(-78,-10,21)}),(13,settle)]
    elif TITLE=='Crawler':
        take_data['Chase']=[(1,walk(-1)),(4,walk(0)),(7,walk(1)),(10,walk(.65)),(13,walk(0)),(16,walk(-.85)),(19,walk(-1))]
        take_data['Attack']=[(1,wind),(3,strike),(6,{**strike,'Root':q(h=.045),'Arm_L':q(-71,1,-17)}),(13,settle)]
    elif TITLE=='Mockery':
        smile={**breathing,'Head':q(-15,8,4),'Jaw':q(19),'Arm_R':q(5,0,9)}
        take_data['Idle']=[(1,idle),(7,smile),(15,breathing),(25,idle)]
        take_data['Telegraph']=[(1,idle),(6,smile),(14,wind),(19,wind)]
        take_data['Attack']=[(1,wind),(4,strike),(7,{**strike,'Chest':q(14,3,-7),'Jaw':q(42)}),(13,settle)]
    else:
        take_data['Chase']=[(1,walk(0)),(4,walk(1)),(9,walk(.42)),(12,walk(-1)),(16,walk(-.42)),(19,walk(0))]
        take_data['Attack']=[(1,wind),(4,strike),(8,{**strike,'Chest':q(41,-6,-12),'Arm_R':q(-49,6,-17)}),(13,settle)]
    twitch={**stumble,'Head':q(14,-sway*2,-sway*1.6),'Jaw':q(20)}
    take_data['Hurt']=[(1,idle),(3,twitch),(6,stumble),(10,idle)]
    overturn={**death,'Root':q(fall*.81,roll*.72,-9,h=height*.85)}
    if TITLE!='Crawler':
        take_data['Death']=[(1,idle),(5,twitch),(12,overturn),(21,death),(25,death)]
    if TITLE=='Tantrum':
        take_data['Frenzy']=[(1,stumble),(5,settle),(10,wind),(14,strike),(20,wind),(25,breathing)]
    for name,keyframes in take_data.items():
        act=bpy.data.actions.new(name)
        act.use_fake_user=True
        root.animation_data.action=act
        for frame,settings in keyframes: pose_keys(root,frame,settings)
        if TITLE in ('Crawler','Toy'):
            floor_contact(root,body,keyframes[-1][0],-.055 if name=='Spawn' else -.014)
    root.animation_data.action=bpy.data.actions['Idle']
    bpy.context.scene.frame_set(1)

def floor_contact(root,body,last_frame,ground):
    """Keep weight-bearing limbs and the falling body outside the room floor."""
    scene=bpy.context.scene
    depsgraph=bpy.context.evaluated_depsgraph_get()
    bone=root.pose.bones['Root']
    up=bone.bone.matrix_local.to_3x3().inverted() @ v((0,0,1))
    translations=[]
    for frame in range(1,last_frame+1):
        scene.frame_set(frame)
        posed=body.evaluated_get(depsgraph)
        mesh=posed.to_mesh()
        lowest=min((posed.matrix_world @ vertex.co).z for vertex in mesh.vertices)
        posed.to_mesh_clear()
        translations.append(bone.location.copy()+up*max(0.,ground-lowest))
    for frame,position in enumerate(translations,start=1):
        scene.frame_set(frame)
        bone.location=position
        bone.keyframe_insert('location',frame=frame,group='Root')

def guid(p):
    return hashlib.md5(p.relative_to(REPO).as_posix().encode()).hexdigest()

def write_meta(p,data):
    Path(str(p)+'.meta').write_text('fileFormatVersion: 2\nguid: '+guid(p)+'\n'+data)

def material_asset(name, key, rgb):
    rough, metal=finish(key)
    p=ASSETS/'Materials'/f'{name}_{key}.mat'
    color='{r: %.5f, g: %.5f, b: %.5f, a: 1}'%rgb
    p.write_text(f'''%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!21 &2100000
Material:
  serializedVersion: 8
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: {name}_{key}
  m_Shader: {{fileID: 4800000, guid: 933532a4fcc9baf4fa0491de14d08ed7, type: 3}}
  m_Parent: {{fileID: 0}}
  m_ModifiedSerializedProperties: 0
  m_ValidKeywords: []
  m_InvalidKeywords: []
  m_LightmapFlags: 4
  m_EnableInstancingVariants: 0
  m_DoubleSidedGI: 0
  m_CustomRenderQueue: -1
  stringTagMap:
    RenderType: Opaque
  disabledShaderPasses: []
  m_SavedProperties:
    serializedVersion: 3
    m_TexEnvs:{texture_properties(name)}
    m_Ints: []
    m_Floats:
    - _Surface: 0
    - _Cull: 2
    - _SrcBlend: 1
    - _DstBlend: 0
    - _AlphaClip: 0
    - _ZWrite: 1
    - _ReceiveShadows: 1
    - _SpecularHighlights: 1
    - _EnvironmentReflections: 1
    - _Smoothness: {1-rough:.4f}
    - _Metallic: {metal:.4f}
    - _WorkflowMode: 1
    m_Colors:
    - _BaseColor: {color}
    - _Color: {color}
''')
    write_meta(p,'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n')
    return guid(p)

def texture_properties(name):
    texture = WEAR_TEXTURE or (ASSETS/'Textures'/'Enemy Wear.png')
    if name=='BrokenMicrophone' or not texture.is_file():
        return ' []'
    return f'''
    - _BaseMap:
        m_Texture: {{fileID: 2800000, guid: {guid(texture)}, type: 3}}
        m_Scale: {{x: 1, y: 1}}
        m_Offset: {{x: 0, y: 0}}'''

def model_meta(path,animated):
    refs=[]
    for key,rgb in PALETTES[TITLE].items():
        g=material_asset(TITLE,key,rgb)
        refs.append(f'''  - first:
      type: UnityEngine:Material
      assembly: UnityEngine.CoreModule
      name: {TITLE}_{key}
    second: {{fileID: 2100000, guid: {g}, type: 2}}''')
    clips=[]
    durations = {**DURATIONS, 'Frenzy':24} if TITLE=='Tantrum' else DURATIONS
    for name, duration in (durations.items() if animated else []):
        loop=name in ('Idle','Chase','Reposition')
        # Blender FBX removes the initial frame offset when writing takes.
        clips.append(f'''    - serializedVersion: 16
      name: {name}
      takeName: Puppet|{name}
      internalID: {int(hashlib.md5((TITLE+name).encode()).hexdigest()[:14],16)}
      firstFrame: 0
      lastFrame: {duration}
      wrapMode: {2 if loop else 1}
      orientationOffsetY: 0
      level: 0
      cycleOffset: 0
      loop: {int(loop)}
      hasAdditiveReferencePose: 0
      loopTime: {int(loop)}
      loopBlend: 0
      loopBlendOrientation: 0
      loopBlendPositionY: 0
      loopBlendPositionXZ: 0
      keepOriginalOrientation: 1
      keepOriginalPositionY: 1
      keepOriginalPositionXZ: 1
      heightFromFeet: 0
      mirror: 0
      bodyMask: 01000000010000000100000001000000010000000100000001000000010000000100000001000000010000000100000001000000
      curves: []
      events: []
      transformMask: []
      maskType: 3
      maskSource: {{instanceID: 0}}
      additiveReferencePoseFrame: 0''')
    source=(REPO/'Assets/_Game/Art/Models/YoungMan/YoungMan.fbx.meta').read_text()
    template=source[source.index('ModelImporter:'):]
    template=re.sub(r'  externalObjects:\n.*?(?=  materials:)', '  externalObjects:\n'+'\n'.join(refs)+'\n',template,flags=re.S)
    template=re.sub(r'    clipAnimations:\n.*?(?=    isReadable:)',('    clipAnimations:\n'+'\n'.join(clips)+'\n') if animated else '    clipAnimations: []\n',template,flags=re.S)
    template=re.sub(r'^  importAnimation: .*$',f'  importAnimation: {int(animated)}',template,flags=re.M)
    template=re.sub(r'^  animationType: .*$',f'  animationType: {1 if animated else 0}',template,flags=re.M)
    template=re.sub(r'^  avatarSetup: .*$',r'  avatarSetup: 0',template,flags=re.M)
    template=template.replace('    importBlendShapes: 1','    importBlendShapes: 0')
    write_meta(path,'\n'.join(l.rstrip() for l in template.splitlines())+'\n')

def build(fn):
    root,body=fn()
    if root: clips(root,body)
    body.data.calc_loop_triangles()
    print(TITLE,len(body.data.loop_triangles),'triangles',flush=True)
    bpy.ops.object.select_all(action='DESELECT')
    body.select_set(True)
    if root:root.select_set(True)
    bpy.context.view_layer.objects.active=root or body
    p=ASSETS/(TITLE+'.fbx')
    bpy.ops.export_scene.fbx(filepath=str(p), use_selection=True,
        object_types={'ARMATURE','MESH'}, axis_forward='-Z',axis_up='Y',
        apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',
        add_leaf_bones=False, use_armature_deform_only=False,
        use_mesh_modifiers=False,mesh_smooth_type='OFF',
        bake_anim=bool(root),bake_anim_use_all_bones=bool(root),bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=bool(root),bake_anim_step=1.0,bake_anim_simplify_factor=.10)
    model_meta(p,bool(root))
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCES/(TITLE+'.blend')))

def render_preview(output=None, enemies_only=False):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc=bpy.context.scene
    sc.render.engine='CYCLES'
    sc.cycles.samples=16
    sc.render.resolution_x=1180;sc.render.resolution_y=630;sc.render.resolution_percentage=100
    sc.world=bpy.data.worlds.new('Studio');sc.world.use_nodes=True
    sc.world.node_tree.nodes.get('Background').inputs[0].default_value=(.105,.122,.147,1)
    sc.world.node_tree.nodes.get('Background').inputs[1].default_value=.55
    sc.view_settings.view_transform='AgX';sc.view_settings.look='AgX - Medium High Contrast'
    def aim(o,p):o.rotation_euler=(v(p)-o.location).to_track_quat('-Z','Y').to_euler()
    for pos,power,size,rgb in [((-3.2,-4.7,4.1),410,4.6,(1,.89,.76)),((3.1,-3,3.8),245,4.3,(.76,.86,1)),((0,2.4,3.1),325,2.8,(1,.83,.68))]:
        bpy.ops.object.light_add(type='AREA',location=pos)
        l=bpy.context.object;l.data.energy=power;l.data.size=size;l.data.color=rgb;aim(l,(0,0,.92))
    bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.013))
    m=bpy.data.materials.new('Slate');m.diffuse_color=(.074,.089,.111,1);bpy.context.object.data.materials.append(m)
    cast=[('Whisper',-1.12),('Watcher',0),('Toy',1.12)] if enemies_only else [
        ('Whisper',-1.42),('Watcher',-.40),('Toy',.66),('BrokenMicrophone',1.64)]
    for name,x in cast:
        old=set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=str(ASSETS/(name+'.fbx')),use_image_search=False)
        new=set(bpy.data.objects)-old
        for o in new:
            if o.type=='ARMATURE':
                o.animation_data_clear()
                for b in o.pose.bones:
                    b.location=(0,0,0);b.rotation_quaternion=(1,0,0,0);b.rotation_euler=(0,0,0)
            if o.parent is None:
                o.location.x+=x
                o.rotation_euler.z=math.radians({'Whisper':12,'Watcher':-10,'Toy':13,'BrokenMicrophone':-22}[name])
                if name=='BrokenMicrophone':o.location.z+=.14
    bpy.ops.object.camera_add(location=(.33,-7.2,3.1));cam=bpy.context.object
    aim(cam,(0,0,.70));cam.data.type='ORTHO';cam.data.ortho_scale=3.64 if enemies_only else 4.38;sc.camera=cam
    sc.render.filepath=str(output or Path(tempfile.gettempdir())/'Stage02Cast.png')
    bpy.ops.render.render(write_still=True)

if __name__=='__main__':
    ASSETS.mkdir(exist_ok=True,parents=True)
    (ASSETS/'Materials').mkdir(exist_ok=True)
    for folder in (ASSETS,ASSETS/'Materials'):
        write_meta(folder,'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n')
    for create in ((whisper,watcher,toy) if '--enemies' in sys.argv else (whisper,watcher,toy,microphone)):
        build(create)
    if PREVIEW:render_preview(enemies_only='--enemies' in sys.argv)
