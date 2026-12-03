"""Build the original CHILDHOOD I creatures and reward in Blender 4.3+.

From the Unity repository root:
  blender -b --python SourceAssets/Stage02/Art/build_models.py
Optional after --: --preview writes a render to /tmp/Stage02Cast.png.
"""
import bpy
import hashlib
import math
import sys
import re
from pathlib import Path
from mathutils import Vector

REPO = Path(__file__).resolve().parents[3]
ASSETS = REPO / 'Assets/_Game/Art/Stage02'
SOURCES = Path(__file__).parent
PREVIEW = '--preview' in sys.argv
PALETTES = {
    # Linear values, used identically in Blender and Unity Lit.
    'Whisper': {
        'Ash': (.30,.24,.22), 'Bruise': (.17,.105,.113), 'Canvas': (.20,.204,.151),
        'Frayed': (.32,.306,.214), 'Cavity': (.022,.010,.013),
        'Teeth': (.65,.56,.37), 'Stitch': (.44,.335,.245)},
    'Watcher': {
        'Thorn': (.12,.166,.133), 'Skin': (.258,.292,.191), 'Iris': (.58,.28,.071),
        'Ivory': (.72,.65,.42), 'Pupil': (.019,.014,.006),
        'Vein': (.35,.132,.093), 'Glint': (.80,.80,.62)},
    'Toy': {
        'Felt': (.385,.142,.124), 'Cloth': (.529,.356,.173), 'Blue': (.145,.262,.315),
        'Wood': (.373,.252,.148), 'Cavity': (.047,.023,.024),
        'Iron': (.26,.27,.25), 'Thread': (.69,.609,.403)},
    'BrokenMicrophone': {
        'Metal': (.29,.32,.32), 'Grille': (.105,.121,.126), 'Grip': (.099,.084,.093),
        'Tape': (.40,.126,.089), 'Cable': (.033,.031,.028), 'Copper': (.48,.23,.102)},
}
FPS = 24
DURATIONS = {'Idle':24,'Chase':18,'Telegraph':18,'Attack':12,'Recovery':18,'Hurt':9,'Death':24}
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

def rig(head,chest,legs,arms,jaw=None):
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
    for s,k in enumerate(('L','R')):
        make('Leg_'+k,legs[s],'Root')
        make('Arm_'+k,arms[s],'Chest')
    bpy.ops.object.mode_set(mode='OBJECT')
    ob.animation_data_create()
    return ob

def combine(root=None):
    bpy.ops.object.select_all(action='DESELECT')
    for o,b in PARTS:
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
    orb('Heavy head',(.006,-.119,1.188),(.335,.247,.306),'Ash','Head',segments=13,rings=8,rot=.075)
    orb('Sunken mouth',(.022,-.342,1.067),(.225,.053,.138),'Cavity','Head',segments=12,rings=7,rot=-.12)
    orb('Lower jaw',(.025,-.219,.995),(.216,.145,.096),'Bruise','Jaw')
    path('Rough mouth seam',[(-.18,-.279,1.105),(-.113,-.335,1.155),(.005,-.366,1.163),(.125,-.338,1.145),(.206,-.272,1.109)],.021,'Bruise','Head')
    for i,x in enumerate((-.112,-.073,-.03,.024,.073,.122)):
        y=-.378+.38*abs(x)
        shaft('Broken front tooth',(x,y,1.142+.009*math.sin(i*2)),(x+.01,y-.004,1.097+.014*math.cos(i*2)),.020,.010,'Teeth','Head',5)
        if i%2==0:
            shaft('Lower cusp',(x+.012,y+.005,1.010),(x+.016,y-.006,1.043+.007*math.sin(i)),.021,.003,'Teeth','Jaw',5)
    for x,z in [(-.134,1.265),(.11,1.285)]:
        orb('Eye indentation',(x,-.320,z),(.076,.056,.031),'Bruise','Head',9,5,rot=x*.9)
        orb('Opaque eye',(x+.009,-.368,z+.005),(.044,.018,.012),'Cavity','Head',8,5)
    for k,i in [('L',-1),('R',1)]:
        a=(i*.185,.017,.785);el=(i*(.25+.027*(i>0)),-.021,.537);w=(i*.24,-.154,.302)
        shaft('Torn sleeve',a,el,.097,.06,'Canvas','Arm_'+k)
        shaft('Knuckled forearm',el,w,.062,.047,'Ash','Arm_'+k)
        orb('Hand',w,(.057,.05,.077),'Ash','Arm_'+k,8,5)
        for j in range(3):
            x=i*(.2+.034*j);y=-.171-.013*j
            shaft('Fingers',(x,y,.303),(x+i*.009,y-.057,.213+.013*j),.020,.009,'Ash','Arm_'+k,5)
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
    root=rig((0,.012,.775),(0,.022,.401),((-.065,.033,.32),(.066,.055,.32)),((-.107,.018,.62),(.108,.025,.62)))
    orb('Narrow body',(0,.078,.515),(.156,.136,.268),'Thorn','Chest',rot=.15)
    orb('Neck',(0,.072,.745),(.125,.127,.20),'Skin','Chest')
    orb('Bilateral brow shell',(0,.010,1.048),(.40,.258,.355),'Thorn','Head',12,7)
    orb('Oversize sclera',(0,-.163,1.055),(.353,.224,.260),'Ivory','Head',14,8)
    orb('Honey iris',(0,-.379,1.077),(.169,.030,.159),'Iris','Head',14,7)
    orb('Vertical pupil',(0,-.406,1.078),(.053,.018,.112),'Pupil','Head',10,7,rot=.1)
    orb('Eye reflection',(-.035,-.422,1.139),(.041,.009,.038),'Glint','Head',8,4)
    for k,i in [('L',-1),('R',1)]:
        path('Heavy lid',[(0,-.285,1.300),(i*.155,-.295,1.277),(i*.286,-.255,1.208),(i*.345,-.197,1.118),(i*.35,-.181,1.031),(i*.293,-.253,.932),(i*.155,-.284,.846),(0,-.278,.813)],.027,'Skin','Head',6)
        path('Tendon',[(i*.28,-.262,1.161),(i*.22,-.320,1.138),(i*.20,-.339,1.104),(i*.174,-.354,1.094)],.009,'Vein','Head')
        path('Branch tendon',[(i*.22,-.321,1.138),(i*.238,-.304,1.12),(i*.264,-.290,1.093)],.006,'Vein','Head')
        shaft('Shoulder',(i*.104,.034,.624),(i*.239,.059,.438),.056,.04,'Skin','Arm_'+k)
        shaft('Pointed arm',(i*.239,.059,.438),(i*.252,.005,.288),.04,.015,'Thorn','Arm_'+k)
        shaft('Needle shin',(i*.071,.057,.342),(i*.130,.093,.092),.053,.033,'Thorn','Leg_'+k)
        shaft('Pointed shoe',(i*.13,.086,.093),(i*.154,-.124,.043),.047,.015,'Skin','Leg_'+k)
    return root,combine(root)

def toy():
    begin('Toy')
    root=rig((0,.046,.68),(0,.022,.38),((-.137,.035,.34),(.115,.046,.33)),((-.197,.015,.60),(.195,.006,.56)),(0,-.094,.723))
    orb('Rag doll shell',(0,.034,.481),(.232,.165,.234),'Felt','Chest',10,6)
    panel('Visible sewn repair',(.054,-.120,.479),(.092,.012,.108),'Blue','Chest',(0,.23,-.09))
    for j in range(8):
        x=-.091+.023*j
        shaft('Patch seam',(x,-.119,.406+.019*math.sin(.6*j)),(x+.012,-.133,.425+.022*math.sin(.6*j)),.0065,.0065,'Thread','Chest',4)
    orb('Porcelain mascot head',(-.035,-.019,.847),(.281,.208,.218),'Cloth','Head',11,7,rot=-.19)
    orb('Flattened muzzle',(.01,-.207,.79),(.155,.052,.086),'Wood','Jaw',10,5,rot=-.10)
    orb('Ragged smile',(.014,-.251,.786),(.132,.009,.024),'Cavity','Jaw',10,5,rot=-.17)
    orb('Broken nose',(.031,-.255,.829),(.053,.023,.033),'Felt','Head',8,5)
    orb('Intact fabric ear',(-.207,.002,1.017),(.090,.076,.114),'Felt','Head',8,5,rot=-.35)
    shaft('Bare winding stem',(.125,.009,1.012),(.20,.016,1.102),.048,.025,'Iron','Head')
    shaft('Frayed peg',(.195,.014,1.085),(.23,-.007,1.144),.022,.010,'Wood','Head')
    orb('Tight black button',(-.115,-.194,.895),(.060,.028,.052),'Cavity','Head',9,5)
    orb('Loosened metal eye',(.082,-.172,.923),(.070,.028,.061),'Iron','Head',8,5,rot=.19)
    for x,z in [(-.115,.90),(.081,.924)]:
        for i in [-1,1]:
            shaft('Cross stitch',(x-.024,-.223,z-i*.016),(x+.024,-.224,z+i*.016),.006,.006,'Thread','Head',5)
    for k,i in [('L',-1),('R',1)]:
        if i<0:
            shaft('Fabric sleeve',(-.164,.012,.61),(-.327,-.006,.403),.095,.079,'Blue','Arm_'+k)
            orb('Oversize mitten',(-.321,-.079,.322),(.10,.091,.119),'Felt','Arm_'+k,8,5,rot=.25)
        else:
            shaft('Bent wooden forelimb',(.177,.024,.583),(.306,-.026,.428),.078,.047,'Wood','Arm_'+k)
            shaft('Bent hook',(.300,-.021,.443),(.399,-.137,.381),.045,.025,'Iron','Arm_'+k)
            shaft('Hook point',(.391,-.135,.379),(.381,-.2,.435),.027,.007,'Iron','Arm_'+k)
        shaft('Exposed leg peg',(i*.111,.044,.368),(i*.15,.039,.127),.063,.040,'Wood','Leg_'+k)
        orb('Clown shoe',(i*.15,-.027,.068),(.111,.16,.069),'Blue' if i<0 else 'Felt','Leg_'+k,10,5,rot=.03*i)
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

def pose_keys(root,name,index,settings):
    for pb in root.pose.bones:
        pb.rotation_mode='XYZ'
        rx,ry,rz,z=settings.get(pb.name,(0,0,0,0))
        pb.rotation_euler=tuple(math.radians(a) for a in (rx,ry,rz))
        bone_space=pb.bone.matrix_local.to_3x3()
        pb.location=bone_space.inverted() @ v((0,0,z))
        pb.keyframe_insert('rotation_euler',frame=index,group=pb.name)
        if pb.name=='Root':
            pb.keyframe_insert('location',frame=index,group=pb.name)

def q(x=0,y=0,z=0,h=0):
    return x,y,z,h

def clips(root):
    # Vertical offset is authored on the skeleton only, never on the collision root.
    profiles={
        'Whisper': (16,-23,-43,12,-.055,.035),
        'Watcher': (12,-19,-16,11,-.04,.025),
        'Toy': (23,-25,-36,20,-.085,.14)}
    amplitude, windup, rush, recoil,crouch,lift=profiles[TITLE]
    idle={'Head':q(2,0,-2),'Chest':q(-2)}
    walk=lambda t:{'Root':q(h=.035*abs(t)), 'Chest':q(-8,0,t*3), 'Head':q(4,0,-t*4),
        'Leg_L':q(t*amplitude),'Leg_R':q(-t*amplitude),
        'Arm_L':q(-t*amplitude*.85),'Arm_R':q(t*amplitude*.85)}
    wind={'Root':q(h=crouch),'Chest':q(windup),'Head':q(-11,0,2),'Arm_L':q(24,7,-8),
        'Arm_R':q(30,-7,14),'Jaw':q(17),'Leg_L':q(-10),'Leg_R':q(-14)}
    strike={'Root':q(h=lift),'Chest':q(-rush),'Head':q(rush*.31,4,0),'Jaw':q(24),
        'Arm_L':q(-52,3,-8),'Arm_R':q(-62,-6,9),'Leg_L':q(26),'Leg_R':q(-19)}
    if TITLE=='Watcher':
        wind.update({'Arm_L':q(-8,15,-9),'Arm_R':q(-6,-15,6),'Head':q(-5,0,0)})
        strike.update({'Chest':q(18),'Head':q(-8),'Arm_L':q(12),'Arm_R':q(8)})
    stumble={'Root':q(y=-12,h=-.04),'Chest':q(recoil,4,12),'Head':q(recoil,-16,-7),
        'Arm_L':q(17,-6,16),'Arm_R':q(34,8,-14),'Jaw':q(15)}
    death={'Root':q(-65,-25,-18,h=.16),'Chest':q(-9),'Head':q(23,-14,-8),
        'Arm_L':q(-24,17,14),'Arm_R':q(27,0,-36),'Jaw':q(29),'Leg_L':q(23),'Leg_R':q(-19)}
    take_data={
        'Idle':[(1,idle),(13,{'Root':q(h=.018),'Head':q(-2,0,2),'Chest':q(2)}),(25,idle)],
        'Chase':[(1,walk(0)),(5,walk(1)),(10,walk(0)),(14,walk(-1)),(19,walk(0))],
        'Telegraph':[(1,idle),(9,wind),(19,{**wind,'Head':q(-15,0,-4)})],
        'Attack':[(1,wind),(4,strike),(8,strike),(13,stumble)],
        'Recovery':[(1,stumble),(9,{'Chest':q(9,0,-5),'Head':q(8,0,5)}),(19,idle)],
        'Hurt':[(1,idle),(3,stumble),(10,idle)],
        'Death':[(1,idle),(6,stumble),(19,death),(25,death)],
    }
    for name,keyframes in take_data.items():
        act=bpy.data.actions.new(name)
        act.use_fake_user=True
        root.animation_data.action=act
        for frame,settings in keyframes: pose_keys(root,name,frame,settings)
    root.animation_data.action=bpy.data.actions['Idle']
    bpy.context.scene.frame_set(1)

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
    m_TexEnvs: []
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
    for name, duration in (DURATIONS.items() if animated else []):
        loop=name in ('Idle','Chase')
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
    if root: clips(root)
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
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCES/(TITLE+'.blend')))

def render_preview():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc=bpy.context.scene
    sc.render.engine='BLENDER_EEVEE_NEXT'
    sc.eevee.taa_render_samples=16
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
    for name,x in [('Whisper',-1.42),('Watcher',-.40),('Toy',.66),('BrokenMicrophone',1.64)]:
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
    aim(cam,(0,0,.70));cam.data.type='ORTHO';cam.data.ortho_scale=4.38;sc.camera=cam
    sc.render.filepath='/tmp/Stage02Cast.png'
    bpy.ops.render.render(write_still=True)

if __name__=='__main__':
    ASSETS.mkdir(exist_ok=True,parents=True)
    (ASSETS/'Materials').mkdir(exist_ok=True)
    for folder in (ASSETS,ASSETS/'Materials'):
        write_meta(folder,'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n')
    for create in (whisper,watcher,toy,microphone):build(create)
    if PREVIEW:render_preview()
