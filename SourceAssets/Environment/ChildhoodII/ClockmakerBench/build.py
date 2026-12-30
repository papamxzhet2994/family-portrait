import bpy, math, sys, os, random, json, shutil
import numpy as np
from mathutils import Vector
from math import sin,cos,pi
out=sys.argv[sys.argv.index('--')+1];os.makedirs(out,exist_ok=True)
root=r'C:\Users\papamxzhet\FamilyPortrait'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
exec(open(os.path.join(out,'helpers.py'),encoding='utf-8').read())
wood=mat('FP_ClockBench_AgedWalnut',(.22,.125,.061),.81,0,'wood')
top=mat('FP_ClockBench_WornMaple',(.40,.27,.15),.79,0,'wood')
dark=mat('FP_ClockBench_DarkWood',(.14,.081,.039),.87,0,'wood')
brass=mat('FP_ClockBench_TarnishedBrass',(.50,.34,.15),.57,.65,'bare')
steel=mat('FP_ClockBench_Steel',(.36,.38,.35),.52,.68,'bare')
paper=mat('FP_ClockBench_AgedDial',(.68,.58,.40),.92,0,'bare')
ink=mat('FP_ClockBench_DarkDial',(.052,.042,.030),.93,0,'bare')
felt=mat('FP_ClockBench_FeltMat',(.20,.29,.26),.94,0,'bare')
# Compact clock-repair bench with two banks of thin drawers, raised rear rim,
# knee space and practical solid timber footing. All original depth dimensions.
box('Solid maple worktop',(0,0,.785),(1.80,.50,.05),top,.010)
box('Rear catch rail',(0,-.224,.845),(1.76,.046,.09),wood,.005)
for x in (-.875,.875):box('Short end catch rail',(x,0,.835),(.038,.45,.06),wood,.006)
for x in (-.630,.630):
    box('Drawer-stack carcass',(x,-.018,.467),(.43,.438,.59),wood,.009)
    box('Stack bottom rail',(x,-.018,.162),(.45,.44,.058),dark,.006)
    for dx in (-.16,.16):
        for dy in (-.15,.15):box('Tapered supporting foot',(x+dx,dy,.084),(.068,.073,.168),wood,.009)
    for j in range(5):
        z=.245+.103*j
        box('Thin drawer seam shadow',(x,.207,z),(.390,.019,.095),dark,.003)
        box('Worn inset drawer face',(x,.219,z),(.375,.024,.083),top,.006)
        # original-style brass ring pulls, physically mounted
        cyl('Drawer pull backplate',(x,.235,z),.023,.008,brass,'y',16)
        pts=[(x+.016*cos(2*pi*q/16),.253+.004*sin(2*pi*q/16),z-.012+.016*sin(2*pi*q/16)) for q in range(17)]
        tube('Small dropped brass pull',pts,.0045,brass)
box('Central kneehole shallow tool drawer',(0,.003,.701),(.77,.43,.115),wood,.006)
box('Central drawer front',(0,.227,.702),(.752,.022,.092),top,.006)
for x in (-.23,.23):
    cyl('Central pull plate',(x,.242,.70),.022,.008,brass,'y',16)
    tube('Central drawer pull',[(x-.035,.242,.70),(x-.025,.261,.70),(x+.025,.261,.70),(x+.035,.242,.70)],.0055,brass)
box('Rear knee-space crossbrace',(0,-.205,.336),(.88,.054,.084),dark,.005)
# Original approved PendulumClock with exact body + dial + face art. Import one copy only
# and scale it isotropically to a small bench repair clock, sitting squarely on tabletop.
clockdir=os.path.join(root,'Assets/_Game/Resources/ChildhoodIFurniture/PendulumClock')
bpy.ops.import_scene.fbx(filepath=os.path.join(clockdir,'Model.fbx'))
clock=next(x for x in bpy.context.selected_objects if x.type=='MESH')
bpy.context.view_layer.objects.active=clock;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
clock.name='Original compact pendulum repair clock'
for m in clock.data.materials:
    m.use_nodes=True;nt=m.node_tree;nt.nodes.clear();p=nt.nodes.new('ShaderNodeBsdfPrincipled');q=nt.nodes.new('ShaderNodeOutputMaterial');nt.links.new(p.outputs['BSDF'],q.inputs['Surface'])
    if 'Glass' in m.name:
        p.inputs['Base Color'].default_value=(.85,.89,.86,1);p.inputs['Roughness'].default_value=.18;p.inputs['Alpha'].default_value=.16
    else:
        im=nt.nodes.new('ShaderNodeTexImage');im.image=bpy.data.images.load(os.path.join(clockdir,'ClockAlbedo.png'));im.image.pack();nt.links.new(im.outputs['Color'],p.inputs['Base Color'])
        surf=nt.nodes.new('ShaderNodeTexImage');surf.image=bpy.data.images.load(os.path.join(clockdir,'ClockSurface.png'));surf.image.colorspace_settings.name='Non-Color';surf.image.pack();nt.links.new(surf.outputs['Color'],p.inputs['Metallic'])
        inv=nt.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;nt.links.new(surf.outputs['Alpha'],inv.inputs[1]);nt.links.new(inv.outputs[0],p.inputs['Roughness'])
for v in clock.data.vertices:v.co*=.86;v.co.x-=.625;v.co.y-=.10;v.co.z+=.81-.00172
clock.data.uv_layers.active.name='PropUV'
# Separate round mantle clock undergoing repair: sculpted domed solid wooden cabinet,
# real small brass bezel and paper face, face angled forward only subtly.
cx=.52;cy=-.065;cz=.81;rad=.156
box('Mantle-clock plinth',(cx,cy,cz+.017),(.365,.216,.034),dark,.007)
# Arch shape with a true curved top and a solid back
poly=[(-.159,.022),(.159,.022),(.159,.147)]
for i in range(1,17):
    th=pi*i/16;poly.append((.159*cos(th),.147+.159*sin(th)))
poly+=[(-.159,.022)]
verts=[(cx+x,cy+y,cz+z) for y in(-.095,.095) for x,z in poly[:-1]];N=len(poly)-1
faces=[tuple(reversed(range(N))),tuple(range(N,2*N))]+[(i,(i+1)%N,(i+1)%N+N,i+N) for i in range(N)]
me=bpy.data.meshes.new('Domed mantle clock shell');me.from_pydata(verts,[],faces);me.update();o=bpy.data.objects.new('Old walnut mantle clock case',me);bpy.context.collection.objects.link(o);me.materials.append(wood);bevel(o,.005)
cyl('Brass dial surround',(cx,cy+.098,cz+.165),.132,.014,brass,'y',40)
cyl('Inset warm paper dial',(cx,cy+.106,cz+.165),.118,.006,paper,'y',40)
# Twelve upright clock markers and hands physically laid on the dial, no extra flat billboard.
for j in range(12):
    a=2*pi*j/12;r=.097
    marker=box('Dial index',(cx+r*sin(a),cy+.111,cz+.165+r*cos(a)),(.009,.002,.023 if j%3==0 else .015),ink,.001)
    marker.rotation_euler.y=a
for a,l,w in ((.91,.068,.011),(-1.83,.091,.007)):
    obj=box('Clock hand',(cx+.5*l*sin(a),cy+.114,cz+.165+.5*l*cos(a)),(w,.003,l),steel,.001);obj.rotation_euler.y=a
cyl('Dial center arbor',(cx,cy+.116,cz+.165),.012,.006,brass,'y',20)
# A watch movement rests on green repair felt; few clear toothed brass wheels, actual layered geometry.
box('Watchmakers felt work pad',(0,.043,.816),(.48,.33,.012),felt,.009)
cyl('Removed watch back',(0,.055,.83),.105,.015,steel,'z',40)
cyl('Perforated brass movement plate',(0,.055,.841),.091,.012,brass,'z',40)
def gear(name,x,y,z,r,teeth):
    vs=[]
    for h in(-.005,.005):
        for i in range(teeth*4):
            a=2*pi*i/(teeth*4);rr=r*(1 if i%4 in(1,2) else .83);vs.append((x+rr*cos(a),y+rr*sin(a),z+h))
    N=teeth*4;fs=[tuple(reversed(range(N))),tuple(range(N,2*N))]+[(i,(i+1)%N,(i+1)%N+N,i+N) for i in range(N)]
    me=bpy.data.meshes.new(name);me.from_pydata(vs,[],fs);me.update();o=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(o);me.materials.append(brass)
    cyl('Steel arbor',(x,y,z+.006),r*.17,.012,steel,'z',12)
gear('Exposed main toothed wheel',-.035,.061,.854,.043,18)
gear('Meshed smaller pinion',.026,.091,.859,.029,14)
gear('Exposed fourth wheel',.020,.012,.856,.034,14)
# A single precision screwdriver and small screw tin within the pad's physical support.
tube('Clock repair screwdriver grip',[(-.189,.137,.837),(-.157,.112,.837),(-.131,.087,.837)],.012,wood)
tube('Screwdriver slotted steel shaft',[(-.131,.087,.837),(-.092,.047,.836)],.004,steel)
cyl('Removed shallow watch cover',(.177,-.036,.832),.044,.013,steel,'z',32)
# Apply and consolidate with existing pendulum clock UV preserved.
for o in list(bpy.context.scene.objects):
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
    if o.type=='CURVE':bpy.ops.object.convert(target='MESH');o=bpy.context.object
    for md in list(o.modifiers):bpy.ops.object.modifier_apply(modifier=md.name)
    if o!=clock:
        while o.data.uv_layers:o.data.uv_layers.remove(o.data.uv_layers[0])
        bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=1.15,island_margin=.008);bpy.ops.object.mode_set(mode='OBJECT');o.data.uv_layers.active.name='PropUV'
bpy.ops.object.select_all(action='SELECT');bpy.context.view_layer.objects.active=clock;bpy.ops.object.join();o=bpy.context.object;o.name='ClockmakerBench';o.data.name='ClockmakerBench';bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR');bpy.ops.object.transform_apply(location=True,rotation=True,scale=True);o.data.calc_loop_triangles()
report={'bounds':[[min(v.co[i] for v in o.data.vertices),max(v.co[i] for v in o.data.vertices)] for i in range(3)],'triangles':len(o.data.loop_triangles),'materials':[m.name for m in o.data.materials],'uv_layers':[l.name for l in o.data.uv_layers],'source':'Existing approved PendulumClock mesh + UV/mats, scaled .86 and grounded on new original clock repair bench','legacy_collider':{'center':[0,.35,0],'size':[1.82,.70,.47]},'placement':{'ch2-crooked-clockwall':[-3.8,0,3,0,1.09]}}
open(os.path.join(out,'audit.json'),'w').write(json.dumps(report,indent=2))
bpy.ops.export_scene.fbx(filepath=os.path.join(out,'ClockmakerBench.fbx'),use_selection=True,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',path_mode='COPY',embed_textures=False,add_leaf_bones=False);bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'ClockmakerBench.blend'))
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.0005));g=bpy.context.object;m=bpy.data.materials.new('Studio');m.diffuse_color=(.17,.15,.125,1);g.data.materials.append(m)
bpy.context.scene.world.color=(.22,.22,.22)
def area(n,p,e,s,col):
    bpy.ops.object.light_add(type='AREA',location=p);l=bpy.context.object;l.name=n;l.data.energy=e;l.data.shape='DISK';l.data.size=s;l.data.color=col;l.rotation_euler=(Vector((0,0,.7))-l.location).to_track_quat('-Z','Y').to_euler()
area('Key',(-3,4,4),450,4,(1,.89,.73));area('Fill',(2,-1.5,3),260,3,(.76,.86,1))
bpy.ops.object.camera_add();cam=bpy.context.object;bpy.context.scene.camera=cam;cam.data.type='ORTHO';cam.data.ortho_scale=2.48
sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=16;sc.cycles.use_denoising=True;sc.render.threads_mode='FIXED';sc.render.threads=2;sc.render.resolution_x=1040;sc.render.resolution_y=820;sc.render.resolution_percentage=100
for name,az,el in [('ClockmakerBench_ThreeQuarter',65,24),('ClockmakerBench_Game52',75,52)]:
    a=math.radians(az);e=math.radians(el);target=Vector((0,0,.67));cam.location=target+Vector((cos(a)*cos(e),sin(a)*cos(e),sin(e)))*5;cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();sc.render.filepath=os.path.join(out,name+'.png');bpy.ops.render.render(write_still=True)
print('FP_CLOCK_BENCH',json.dumps(report))