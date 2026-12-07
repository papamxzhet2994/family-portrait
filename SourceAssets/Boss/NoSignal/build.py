"""Generate the editable CRT model. blender -b --python SourceAssets/Boss/NoSignal/build.py"""
import bpy
import math
import random
from pathlib import Path
from mathutils import Vector

root=Path.cwd()
assets=root/'Assets/_Game/Art/Boss/Resources/NoSignal'
src=root/'SourceAssets/Boss/NoSignal'
random.seed(7259)
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
materials={}
palette={
'NOS_Cabinet':((.18,.075,.035,1),.70), 'NOS_Bakelite':((.041,.035,.030,1),.57),
'NOS_Brass':((.28,.19,.085,1),.48), 'NOS_Paper':((.47,.36,.25,1),.75),
'NOS_Glass':((.24,.39,.33,1),.26), 'NOS_Copper':((.36,.134,.067,1),.64),
'NOS_Flesh':((.46,.17,.12,1),.72), 'NOS_Veins':((.135,.070,.080,1),.77),
'NOS_Bone':((.49,.38,.245,1),.66), 'NOS_Wire':((.033,.035,.032,1),.58),
'NOS_WhiteNoise':((.65,.85,.77,1),.40),
}
for name,(color,rough) in palette.items():
    material=bpy.data.materials.new(name); material.diffuse_color=color; material.use_nodes=True
    shader=material.node_tree.nodes.get('Principled BSDF')
    shader.inputs['Base Color'].default_value=color; shader.inputs['Roughness'].default_value=rough
    if name in ('NOS_Glass','NOS_WhiteNoise'):
        shader.inputs['Emission Color'].default_value=color
        shader.inputs['Emission Strength'].default_value=.60 if name=='NOS_Glass' else .23
    if name in ('NOS_Cabinet','NOS_Flesh','NOS_Paper'):
        noisy=material.node_tree.nodes.new('ShaderNodeTexNoise'); noisy.inputs['Scale'].default_value=43 if name=='NOS_Cabinet' else 17
        ramp=material.node_tree.nodes.new('ShaderNodeValToRGB')
        ramp.color_ramp.elements[0].color=tuple(x*.49 for x in color[:3])+(1,)
        ramp.color_ramp.elements[1].color=tuple(x*1.12 for x in color[:3])+(1,)
        material.node_tree.links.new(noisy.outputs['Fac'], ramp.inputs['Fac'])
        material.node_tree.links.new(ramp.outputs['Color'], shader.inputs['Base Color'])
    materials[name]=material

def mark(o,name,mat,parent=None):
    o.name=name
    if mat: o.data.materials.append(materials['NOS_'+mat])
    if parent:
        m=o.matrix_world.copy()
        o.parent=parent
        o.matrix_world=m
    return o

def empty(name,pos):
    o=bpy.data.objects.new(name,None);sc.collection.objects.link(o);o.location=pos; bpy.context.view_layer.update()
    return o

def block(name,pos,size,mat, bevel=.05,parent=None,rot=None):
    bpy.ops.mesh.primitive_cube_add(size=1,location=pos)
    o=bpy.context.object;o.scale=size
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if bevel:
        m=o.modifiers.new('Housing corner wear','BEVEL');m.width=bevel;m.segments=2
        bpy.ops.object.modifier_apply(modifier=m.name)
    if rot:o.rotation_euler=rot
    return mark(o,name,mat,parent)

def ball(name,pos,scale,mat,parent=None):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=1,location=pos)
    o=bpy.context.object;o.scale=scale
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    return mark(o,name,mat,parent)

def tube(name,vertices,radii,mat,n=8,parent=None):
    if not isinstance(radii,list):radii=[radii]*len(vertices)
    coords=[];faces=[]
    vectors=[Vector(v) for v in vertices]
    for i,(p,r) in enumerate(zip(vectors,radii)):
        normal=(vectors[min(i+1,len(vectors)-1)]-vectors[max(0,i-1)]).normalized()
        axis=normal.cross(Vector((0,0,1)))
        if axis.length<.05:axis=normal.cross(Vector((1,0,0)))
        axis.normalize();tangent=normal.cross(axis)
        for k in range(n):
            angle=2*math.pi*k/n
            jitter=1+random.uniform(-.09,.09)
            coords.append(p+(axis*math.cos(angle)+tangent*math.sin(angle))*r*jitter)
    faces.append(tuple(reversed(range(n))))
    for i in range(len(vertices)-1):
        for k in range(n):
            a=i*n+k;b=i*n+(k+1)%n
            faces.append((a,b,b+n,a+n))
    faces.append(tuple(range(len(coords)-n,len(coords))))
    mesh=bpy.data.meshes.new(name);mesh.from_pydata(coords,[],faces);mesh.update()
    o=bpy.data.objects.new(name,mesh);sc.collection.objects.link(o)
    return mark(o,name,mat,parent)

head=empty('CRT_Head',(0,0,1.66))
block('Rear housing',(0,.17,1.70),(1.88,.98,1.14),'Bakelite',.16,head)
block('Walnut sleeve',(0,-.01,1.70),(2.28,1.09,1.41),'Cabinet',.105,head)
block('Bakelite front face',(0,-.55,1.70),(2.16,.19,1.33),'Bakelite',.071,head)
block('Molded glass gasket',(-.25,-.667,1.72),(1.64,.144,1.12),'Brass',.088,head)
block('Optical shadow lip',(-.25,-.727,1.72),(1.56,.10,1.04),'Bakelite',.091,head)
# Screen surface bows outward instead of relying on a flattened cube.
coords=[];faces=[]
for y in range(10):
    v=y/9
    for x in range(15):
        u=x/14; dx=(u-.5)*2; dy=(v-.5)*2
        coords.append((-.25+.738*dx*(1-.09*abs(dy)**5),-.788-.075*(1-dx**2)*(1-dy**2),1.72+.465*dy*(1-.13*abs(dx)**5)))
for j in range(9):
    for i in range(14):
        n=j*15+i;faces.append((n,n+1,n+16,n+15))
mesh=bpy.data.meshes.new('Bowed CRT glass');mesh.from_pydata(coords,[],faces);mesh.update()
uv=mesh.uv_layers.new()
for poly in mesh.polygons:
    for li in poly.loop_indices:
        index=mesh.loops[li].vertex_index
        uv.data[li].uv=((index%15)/14,(index//15)/9)
screen=bpy.data.objects.new('ScreenGlass',mesh);sc.collection.objects.link(screen);mark(screen,'ScreenGlass','Glass',head)
screen_tex=bpy.data.images.load(str(assets/'NoSignal_Screen.png'))
screen_tex.pack(); node=materials['NOS_Glass'].node_tree.nodes.new('ShaderNodeTexImage');node.image=screen_tex
tree=materials['NOS_Glass'].node_tree
tree.links.new(node.outputs['Color'],tree.nodes.get('Principled BSDF').inputs['Base Color'])
tree.links.new(node.outputs['Color'],tree.nodes.get('Principled BSDF').inputs['Emission Color'])
port=empty('Port',(-.25,-.83,1.7)); world=port.matrix_world.copy();port.parent=head;port.matrix_world=world
block('Speaker grille',(.79,-.652,1.57),(.36,.14,.53),'Wire',.037,head)
for k in range(8):
    block('Pressed speaker rib %02d' % k,(.787,-.731,1.388+k*.052),(.287,.025,.013),'Brass',0,head)
for k,(x,z) in enumerate([(.66,2.104),(.88,2.104),(.88,1.995)]):
    path=[(x,-.66,z),(x,-.735,z),(x,-.779,z)]
    tube('Tuning knob %d'%k,path,[.091,.098,.075],'Brass',12,head)
    block('Knob position mark %d'%k,(x+.014,-.785,z+.028),(.014,.02,.055),'Paper',.004,head)
for k in range(11):
    x=-.81+.16*k
    block('Rear cooling vent %02d'%k,(x,.664,1.93),(.084,.023,.34),'Wire',.008,head)
for k,xx in enumerate((-1.062,1.062)):
    for i in range(3):
        block('Dented housing seam %d %d'%(k,i),(xx,-.356+.165*i,1.098),(.031,.126,.024),'Bakelite',0,head)
block('Peeling tuning strip',(.72,-.667,1.238),(.298,.047,.048),'Paper',.009,head,(0,.07,0))
for pos in [(-1.01,-.4,2.37),(.84,-.24,2.37),(-1.02,-.52,1.08),(1.026,-.51,1.10)]:
    ball('Rusted cabinet screw',pos,(.035,.035,.036),'Brass',head)
tube('Bent loop antenna',[(.31,.24,2.4),(.28,.29,2.62),(-.15,.37,2.93),(-.66,.25,2.74),(-.70,.22,2.57)],
     [.078,.055,.029,.028,.021],'Brass',7,head)
tube('Broken aerial',[(.33,.24,2.42),(.47,.35,2.69),(.89,.46,3.09),(1.02,.37,3.11)],[.081,.041,.025,.022],'Wire',7,head)
ball('Bent antenna terminal',(1.02,.37,3.11),(.044,.045,.045),'Brass',head)
# Irregular leg/cable anatomy grows below the chassis. Meshes and pivots remain individually editable.
for side,label in [(-1,'L'),(1,'R')]:
    cable=empty('CableRoot_'+label,(side*.91,-.053,1.25))
    points=[(side*.84,.20,1.40),(side*1.21,.16,1.16),(side*1.50,.24,.89),(side*1.75,-.01,.60),
            (side*1.87,-.27,.36),(side*1.58,-.58,.22),(side*1.41,-.77,.16)]
    tube('Hanging organic cable '+label,points,[.27,.25,.19,.175,.131,.096,.014],'Flesh',10,cable)
    for k in range(3):
        path=[(x+(k-1)*.067,y+.12,z+.047) for x,y,z in points]
        if k==1:path[-1]=(side*1.30,-.91,.083)
        tube('Wire graft '+label+str(k),path,[.062,.056,.055,.036,.027,.014,.006],
            'Wire' if k%2 else 'Copper',6,cable)
    for g,(x,y,z) in enumerate(points[1:5]):
        ball('Calcified cable joint '+label+str(g),(x,y,z),(.197*(1-g*.1),.146,.174*(1-g*.14)),
            'Veins' if g%2 else 'Flesh',cable)
    rear=[(side*.51,.17,1.14),(side*.92,.29,.80),(side*1.12,.41,.42),(side*1.04,.26,.17),(side*1.15,.06,.10)]
    tube('Back leg '+label,rear,[.28,.203,.19,.135,.066],'Flesh',10)
    rear2=[(x+side*.06,y+.09,z) for x,y,z in rear]
    tube('Leg tendon '+label,rear2,[.057,.069,.082,.051,.035],'Veins',6)
    ball('Twisted foot '+label,(side*1.15,.10,.118),(.285,.33,.13),'Veins')
    for toe in range(3):
        x=side*1.16+(toe-1)*.112
        tube('Ivory nail '+label+str(toe),[(x,.0,.137),(x+side*.05,-.178,.10),(x+side*.12,-.285,.056)],
            [.065,.043,.012],'Bone',6)
for i in range(6):
    x=(i-2.5)*.11
    tube('Torn signal stamen %02d'% i,[(x,-.16,1.132),(x*1.27,-.32,.964),(x*1.38,-.47,.899),
        (x*1.43,-.57,.988+random.uniform(-.08,.055))],[.064,.060,.038,.006],
         'Flesh' if i%2 else 'Veins',6)
for k in range(3):
    x=(k-1)*.21
    tube('Trailing copper thread %02d'%k,[(x,.55,1.27),(x-.16,.86,.92),(x-.13,1.12,.32),
        (x+.24,1.47,.08),(x+.65,1.65,.048)],[.066,.054,.041,.026,.008], 'Wire' if k==1 else 'Copper',7)

bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=str(assets/'NoSignal.fbx'),use_selection=True,
    object_types={'EMPTY','MESH'},axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',
    mesh_smooth_type='OFF',bake_anim=False,path_mode='STRIP')
bpy.ops.wm.save_as_mainfile(filepath=str(src/'NoSignal.blend'))

# Stand-alone preview of actual Blender geometry, not a Unity capture.
floor=block('Presentation tile',(0,0,-.115),(200,200,.14),'Bakelite',0)
floor.data.materials.clear()
m=bpy.data.materials.new('Studio');m.diffuse_color=(.081,.068,.057,1);floor.data.materials.append(m)
cam_dat=bpy.data.cameras.new('Preview')
cam=bpy.data.objects.new('Preview',cam_dat);sc.collection.objects.link(cam);sc.camera=cam
cam.location=(3.9,-8.7,5.25)
cam.rotation_euler=(Vector((0,0,1.57))-cam.location).to_track_quat('-Z','Y').to_euler()
cam_dat.type='ORTHO';cam_dat.ortho_scale=5.55
for label,position,energy,color,size in [('Warm key',(-4.2,-4.7,6.0),610,(1,.80,.62),4.4),
    ('Cold fill',(3.6,-4.7,4.0),330,(.62,.76,1),3.7),('Crown',(1.2,3.9,6.4),490,(.73,.90,.96),3.4)]:
    light=bpy.data.lights.new(label,'AREA');light.energy=energy;light.color=color;light.shape='DISK';light.size=size
    ob=bpy.data.objects.new(label,light);sc.collection.objects.link(ob);ob.location=position
    ob.rotation_euler=(Vector((0,0,1.55))-ob.location).to_track_quat('-Z','Y').to_euler()
sc.render.engine='BLENDER_EEVEE_NEXT';sc.eevee.taa_render_samples=16
sc.render.resolution_x=1024;sc.render.resolution_y=1024;sc.render.resolution_percentage=100
sc.world=bpy.data.worlds.new('Studio');sc.world.use_nodes=True
sc.world.node_tree.nodes.get('Background').inputs[0].default_value=(.105,.091,.088,1)
sc.world.node_tree.nodes.get('Background').inputs[1].default_value=.47
sc.render.filepath=str(root/'Docs/Images/NoSignal/Model.png')
bpy.ops.render.render(write_still=True)
print('NO SIGNAL',len([o for o in bpy.data.objects if o.type=='MESH']),
      sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in bpy.data.objects if o.type=='MESH'))
