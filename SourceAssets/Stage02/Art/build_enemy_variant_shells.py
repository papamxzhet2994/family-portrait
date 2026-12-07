"""Blender 4.3: generate the six detachable costume meshes for CHILDHOOD I."""
import math
from pathlib import Path
import bpy
from mathutils import Vector

REPO = Path(__file__).resolve().parents[3]
OUT = REPO / 'Assets/_Game/Scripts/Enemies/Resources/EnemyVariants'
OUT.mkdir(parents=True, exist_ok=True)
PALETTE = {
    'RackIron': ((.11,.095,.086), .58, .54),
    'Oxide': ((.47,.115,.052), .25, .66),
    'TarnishedBrass': ((.57,.32,.11), .58, .48),
    'ClayPorcelain': ((.58,.47,.31), .13, .57),
    'CoilInk': ((.21,.125,.31), .28, .58),
    'Mold': ((.30,.42,.09), .04, .8),
    'DeepMold': ((.13,.19,.055), .04, .83),
    'ChalkEdge': ((.73,.63,.40), .12, .68),
}

def material(name):
    name = 'EV_' + name
    m = bpy.data.materials.get(name)
    if m is None:
        color, metal, rough = PALETTE[name[3:]]
        m = bpy.data.materials.new(name)
        m.diffuse_color = (*color, 1)
        m.use_nodes = True
        p = m.node_tree.nodes.get('Principled BSDF')
        p.inputs['Base Color'].default_value = (*color,1)
        p.inputs['Metallic'].default_value = metal
        p.inputs['Roughness'].default_value = rough
    return m

def finish(moniker, mat):
    ob = bpy.context.object
    ob.name = moniker
    ob.data.materials.append(material(mat))
    return ob

def box(moniker, p, size, mat, tilt=0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=p)
    ob = finish(moniker, mat)
    ob.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    bevel=ob.modifiers.new('Stamped edge','BEVEL')
    bevel.width = min(size)*.17
    bevel.segments=1
    bpy.ops.object.modifier_apply(modifier=bevel.name)
    ob.rotation_euler.y=tilt
    return ob

def pin(moniker,a,b,r1,r2,mat,n=6):
    va,vb=Vector(a),Vector(b)
    axis=vb-va
    bpy.ops.mesh.primitive_cone_add(vertices=n,radius1=r1,radius2=r2,depth=axis.length,location=(va+vb)*.5)
    ob=finish(moniker,mat)
    ob.rotation_euler=axis.to_track_quat('Z','Y').to_euler()
    return ob

def bead(moniker,p,scale,mat):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,location=p)
    ob=finish(moniker,mat)
    ob.scale=scale
    return ob

def band(moniker,p,r,thickness,mat,start=0,end=2*math.pi,steps=12,plane='xy'):
    last=None
    for i in range(steps+1):
        a=start + (end-start)*i/steps
        delta=(math.cos(a)*r, math.sin(a)*r,0)
        if plane=='xz':
            delta=(delta[0],0,delta[1])
        q=tuple(x+y for x,y in zip(p,delta))
        if last is not None:
            pin(moniker,last,q,thickness,thickness,mat,5)
        last=q

def aggressive():
    for side in (-1,1):
        x=side*.205
        base=(x,-.12,.76)
        neck=(side*.39,-.07,1.04)
        tip=(side*.43,-.30,1.11 if side>0 else 1.18)
        pin('Bent sprung shoulder strip',base,neck,.105,.061,'RackIron',4)
        pin('Oxide hooked shoulder fin',neck,tip,.073,.003,'Oxide',5)
        pin('Inner spine',(x,-.22,.72),(side*.37,-.31,.86),.045,.003,'ChalkEdge',5)
        bead('Ceramic joint',base,(.072,.05,.077),'ClayPorcelain')

def unstable():
    for i in range(3):
        a = i*math.tau/3 + .28
        x,y = math.cos(a),math.sin(a)
        pin('Cracked rib',(.26*x,.26*y,.50),(.37*x,.37*y,.85),.044,.03,'RackIron')
        pin('Exposed caution strip',(.37*x,.37*y,.85),(.36*x,.36*y,1.05),.036,.01,'TarnishedBrass')
    band('Fractured canister collar',(0,0,.72),.35,.025,'Oxide',-.71,4.59,14)
    bead('Spent pilot charge',(0,-.335,.76),(.110,.070,.155),'TarnishedBrass')
    pin('Orange cut-off wire',(.09,-.341,.85),(.15,-.405,1.03),.023,.008,'Oxide')

def resonant():
    for s in (-1,1):
        base=(s*.28,.115,.70)
        bend=(s*.35,.105,1.15)
        pin('Fork arm',base,bend,.056,.039,'CoilInk',5)
        pin('Ivory vibrating tine',bend,(s*.32,.01,1.31),.039,.02,'ChalkEdge',5)
        for i in range(4):
            band('Coil winding',(s*.28,.115,.74+i*.047),.065,.014,'TarnishedBrass',0,math.tau,7)
    bead('Chest pressure transducer',(0,-.31,.73),(.112,.084,.137),'CoilInk')
    band('Pickup wire arch',(0,-.337,.73),.14,.022,'TarnishedBrass',-.65,4.76,10,'xz')

def armored():
    for s in (-1,1):
        box('Convex stamped guard',(s*.144,-.26,.69),(.258,.105,.42),'ClayPorcelain',s*.14)
        box('Dark guard lip',(s*.245,-.274,.71),(.067,.10,.316),'RackIron',s*.19)
        box('Loose steel plate',(s*.25,-.155,.805),(.115,.21,.23),'TarnishedBrass',-s*.28)
        for z in (.54,.79,.87):
            pin('Guard rivet',(s*.15,-.29,z),(s*.15,-.332,z),.026,.018,'RackIron',7)
    pin('Front seam',(0,-.334,.49),(0,-.334,.87),.022,.025,'RackIron',5)
    pin('Flaked paint mark',(-.12,-.337,.63),(.092,-.337,.77),.022,.016,'Oxide',4)

def infected():
    for i in range(6):
        x=.32 + .054*math.sin(1.7*i)
        y=.11+.10*math.cos(1.3*i)
        z=.48+i*.096
        pin('Branching infected stalk',(.22,.14,.56),(x,y,z),.041,.018,'DeepMold')
        bead('Collapsed porous gall',(x,y,z),(.105,.078,.084),'Mold')
        bead('Brittle sore crust',(x+.052,y-.032,z+.016),(.064,.061,.061),'ChalkEdge' if i in (0,4) else 'DeepMold')
    pin('Drooping tendril',(.23,.18,.51),(.46,.13,.35),.043,.014,'Mold')
    pin('Drooping tendril tip',(.46,.13,.35),(.42,-.01,.26),.017,0,'DeepMold')

def elite():
    for i,x in enumerate((-.29,-.16,.0,.16,.29)):
        z=.98+(.15 if i==2 else .06 if i in (1,3) else 0)
        pin('Notched stamped crest',(x,.13,.82),(x*1.1,.16,z),.072,.031,'RackIron',4)
        pin('Broken exposed prong',(x*1.1,.16,z),(x*1.17,.13,z+.16+(.13 if i==2 else 0)),.033,.008,'TarnishedBrass',4)
    band('Brass face of mantle',(0,-.318,.75),.19,.023,'TarnishedBrass',0,math.tau,11,'xz')
    bead('Deep oscilloscope lens',(0,-.352,.75),(.118,.05,.135),'CoilInk')
    pin('Split crest insignia',(-.10,-.393,.68),(.10,-.39,.81),.024,.019,'ChalkEdge',4)

def export(label, author):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    author()
    bpy.ops.object.select_all(action='SELECT')
    bpy.context.view_layer.objects.active = bpy.context.selected_objects[0]
    bpy.ops.object.join()
    ob=bpy.context.object
    ob.name=label+' Shell'
    bpy.context.scene.cursor.location=(0,0,0)
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR',center='MEDIAN')
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    bpy.ops.export_scene.fbx(filepath=str(OUT/(label+'.fbx')), use_selection=True,
        object_types={'MESH'}, axis_forward='-Z',axis_up='Y',apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_UNITS', add_leaf_bones=False, bake_anim=False)
    print(label,len(ob.data.vertices),len(ob.data.polygons))

for label, author in [('Aggressive',aggressive),('Unstable',unstable),('Resonant',resonant),('Armored',armored),('Infected',infected),('Elite',elite)]:
    export(label,author)
