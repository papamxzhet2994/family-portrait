"""Blender background authoring of the apartment's oak-veneer door and fixed jambs."""
import math, pathlib, sys
import bpy
from mathutils import Vector

dest=pathlib.Path(sys.argv[sys.argv.index('--')+1]).resolve()
source=pathlib.Path(__file__).resolve().parent
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
bpy.context.scene.unit_settings.system="METRIC"
bpy.context.preferences.filepaths.save_version=0
def mat(name, rgb, rough):
    m=bpy.data.materials.new(name)
    m.diffuse_color=(*rgb,1);m.use_nodes=True
    p=m.node_tree.nodes.get('Principled BSDF')
    p.inputs['Base Color'].default_value=(*rgb,1)
    p.inputs['Roughness'].default_value=rough
    return m
oak=mat('Aged oak veneer',(.28,.136,.065),.53)
edge=mat('Solid oak ogee',(.33,.171,.09),.43)
recess=mat('Dark stain in panel grooves',(.17,.067,.028),.62)
metal=mat('Blackened hinge steel',(.105,.078,.062),.38)
metal.node_tree.nodes.get('Principled BSDF').inputs['Metallic'].default_value=.67

def mesh(name,v,f,m):
    me=bpy.data.meshes.new(name)
    me.from_pydata(v,[],f);me.update()
    o=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(o)
    o.data.materials.append(m)
    uv=me.uv_layers.new()
    for poly in me.polygons:
        for i in poly.loop_indices:
            x,y,z=me.vertices[me.loops[i].vertex_index].co
            u=-y if abs(poly.normal.x)>.25 else x
            uv.data[i].uv=(u/.74,z/1.53)
    return o

def bevel(o, width, segments=3):
    b=o.modifiers.new('Hand eased edges','BEVEL');b.width=width;b.segments=segments
    o.modifiers.new('Weighted corner normals','WEIGHTED_NORMAL')

def box(name,x,z,w,d,h,l,m,rad):
    # Blender coordinates: x is thickness, -y is the door's hinge-to-latch axis.
    v=[(a,b,c) for c in (h-l/2,h+l/2) for b in (-z-d/2,-z+d/2)
          for a in (x-w/2,x+w/2)]
    o=mesh(name,v,[(0,2,3,1),(4,5,7,6),(0,1,5,4),(1,3,7,5),(3,2,6,7),(2,0,4,6)],m)
    bevel(o,rad)
    return o

def panel(name,side,z0,z1,h0,h1):
    steps=[(0,.037),(.009,.051),(.025,.055),(.045,.044),(.068,.040),(.09,.048)]
    verts=[]
    for inset,x in steps:
        verts += [(side*x,-z,h) for z,h in ((z0+inset,h0+inset),(z1-inset,h0+inset),
                    (z1-inset,h1-inset),(z0+inset,h1-inset))]
    quads=[(i+j,i+(j+1)%4,i+4+(j+1)%4,i+4+j) for i in range(0,20,4) for j in range(4)]
    quads+=[(20,21,22,23)]
    if side>0: quads=[tuple(reversed(f)) for f in quads]
    o=mesh(name,verts,quads,edge);o.data.materials.append(recess);o.data.materials.append(oak)
    for i,p in enumerate(o.data.polygons):p.material_index=2 if i==20 else 1 if 12<=i<16 else 0
    bevel(o,.002,2)

def cylinder(name,radius,depth,x,z,h):
    bpy.ops.mesh.primitive_cylinder_add(vertices=24,radius=radius,depth=depth,location=(x,-z,h))
    o=bpy.context.object;o.name=name;o.data.materials.append(metal);bevel(o,.0016,2)
    for p in o.data.polygons:p.use_smooth=len(p.vertices)==4

def export(name):
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=str(dest/(name+'.fbx')),use_selection=True,
        global_scale=1,axis_forward='-Z',axis_up='Y',object_types={'MESH'},
        mesh_smooth_type='FACE',bake_anim=False)

image=bpy.data.images.load(str(dest/'DoorOak.jpg'))
image.pack()
for m in (oak,edge,recess):
    nd=m.node_tree.nodes; lk=m.node_tree.links
    t=nd.new('ShaderNodeTexImage');t.image=image
    tint=nd.new('ShaderNodeMixRGB');tint.blend_type='MULTIPLY';tint.inputs[0].default_value=.72
    tint.inputs[2].default_value=(*m.diffuse_color[:3],1)
    lk.new(t.outputs['Color'],tint.inputs[1]);lk.new(tint.outputs[0],nd.get('Principled BSDF').inputs['Base Color'])

leaf=bpy.context.scene
leaf.name='Veneered door leaf'
box('Oak__Crossbanded solid core',0,.708,.078,1.416,1.092,2.142,oak,.010)
for side,face in ((1,'room'),(-1,'hall')):
    panel('Oak__Tall field '+face,side,.135,1.263,1.034,2.052)
    panel('Oak__Low field '+face,side,.135,1.263,.147,.891)
    box('Oak__Hinge stile '+face,side*.037,.071,.013,.112,1.106,2.081,edge,.003)
    box('Oak__Lock stile '+face,side*.037,1.347,.013,.112,1.106,2.081,edge,.003)
for index,h in enumerate((.283,1.048,1.882)):
    box('Blackened__Hinge leaf '+str(index),-.026,.025,.025,.075,h,.083,metal,.004)
    cylinder('Blackened__Rolled hinge knuckle '+str(index),.015,.103,-.042,.002,h)
    for s in (-1,1):
        cylinder('Blackened__Hinge pin cap '+str(index)+str(s),.016,.005,-.042,.002,h+s*.052)
export('BedroomDoorLeaf')

trim=bpy.data.scenes.new('Static lining and profiled architrave')
bpy.context.window.scene=trim
for z in (-.785,.785):
    box('Oak__Jamb liner '+str(z),0,z,.21,.103,1.104,2.208,oak,.006)
    for side in (-1,1):
        for i in range(3):
            box('Oak__Casing step '+str((z,side,i)),side*(.097+.009*i),z,
                .026-.004*i,.135-.031*i,1.12,2.22,edge,.004)
for i in range(3):
    box('Oak__Lintel profile '+str(i),0,0,.225+.008*i,1.706-.019*i,2.203+.012*i,.104-.022*i,edge,.005)
box('Oak__Rounded threshold',0,0,.294,1.491,.019,.036,oak,.009)
export('BedroomDoorSurround')
bpy.context.window.scene=leaf
bpy.ops.wm.save_as_mainfile(filepath=str(source/'BedroomDoor.blend'))
