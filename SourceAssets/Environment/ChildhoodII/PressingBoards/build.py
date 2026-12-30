import bpy, math, sys, os, random, json, shutil
import numpy as np
from mathutils import Vector
from math import sin,cos,pi
out=sys.argv[sys.argv.index('--')+1];os.makedirs(out,exist_ok=True)
root=r'C:\Users\papamxzhet\FamilyPortrait'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
exec(open(os.path.join(out,'helpers.py'),encoding='utf-8').read())
wood=mat('FP_PressingBoards_WornAsh',(.34,.24,.14),.86,0,'wood')
dark=mat('FP_PressingBoards_RubbedDarkWood',(.19,.12,.064),.86,0,'wood')
board=mat('FP_PressingBoards_AgedPlywood',(.49,.35,.21),.88,0,'wood')
paper=mat('FP_PressingBoards_OldBlottingPaper',(.65,.57,.44),.95,0,'bare')
cloth=mat('FP_PressingBoards_Felt',(.23,.29,.26),.94,0,'bare')
steel=mat('FP_PressingBoards_WornCastIron',(.22,.235,.215),.68,.64,'bare')
brass=mat('FP_PressingBoards_AgedBrass',(.42,.28,.13),.60,.55,'bare')
# Existing photo/conservation pressing-board tableau. Sturdy low trestle rack, not another full desk.
# Boards are genuinely flat continuous panels with visible thin blotter layers and paper edge.
# Width 1.28m, depth .55m, old rack 1.30x.60m.
for x in (-.505,.505):
    box('Trestle runner grounded rail',(x,0,.043),(.165,.52,.086),dark,.008)
    for y in(-.185,.185):
        box('Short trestle upright',(x,y,.246),(.088,.088,.408),wood,.008)
    box('Trestle lower crossrail',(x,0,.135),(.080,.39,.066),wood,.005)
    box('Trestle upper crosshead',(x,0,.435),(.176,.51,.087),dark,.008)
    for y in(-.19,.19):cyl('Visible timber pegging',(x,y,.476),.015,.007,dark)
box('Rear stretch beam',(0,-.18,.240),(1.00,.07,.092),wood,.007)
for x in (-.52,.52):
    box('Longitudinal support shoulder',(x,0,.473),(.15,.55,.038),dark,.005)
# Flattened stack bottom bed, uneven board edges but all bearing on underlying pad.
box('Solid stained base platen',(0,0,.505),(1.28,.55,.064),dark,.007)
box('Lower pressed felt pad',(0,.008,.544),(1.19,.49,.014),cloth,.005)
# Photos/blotters are thin flat layers, not opaque blocks; subtle offsets preserve original footprint.
def sheet(n,loc,dims,m,ang=0):
    X,Y,Z=loc;W,D,H=dims
    # softly worn asymmetric corners and planar load-bearing surface
    xy=[(-W/2+.011,-D/2), (W/2-.013,-D/2),(W/2,-D/2+.012),(W/2-.007,D/2-.008),(W/2-.018,D/2),(-W/2+.006,D/2),(-W/2,D/2-.014),(-W/2,-D/2+.018)]
    vs=[(X+x*cos(ang)-y*sin(ang),Y+x*sin(ang)+y*cos(ang),Z+h) for h in(-H/2,H/2) for x,y in xy];N=len(xy)
    fs=[tuple(reversed(range(N))),tuple(range(N,2*N))]+[(i,(i+1)%N,(i+1)%N+N,i+N) for i in range(N)]
    me=bpy.data.meshes.new(n);me.from_pydata(vs,[],fs);me.update();o=bpy.data.objects.new(n,me);bpy.context.collection.objects.link(o);me.materials.append(m);bevel(o,min(.002,H*.25));return o
z=.551
layers=[(-.009,.006,1.10,.447,.021,-.014),(0.017,-.008,1.05,.462,.027,.019),(-.025,.012,1.12,.454,.020,-.022),(.006,-.003,1.08,.44,.024,.007)]
for i,(x,y,w,d,h,a) in enumerate(layers):
    # paper edges between pressing boards, visible but not a giant loose scroll
    sheet('Blotting paper separator '+str(i),(x+.012,y+.004,z+.003),(w-.035,d+.019,.006),paper,a)
    z+=.006
    sheet('Aged flat plywood pressing board '+str(i),(x,y,z+h*.5),(w,d,h),board if i%2==0 else wood,a)
    z+=h
# Broad top slip sheet remains horizontal under the pressure bar.
sheet('Top old blotter pad',(.003,.006,z+.003),(1.13,.465,.006),paper,-.009);z+=.006
box('Heavy upper press platen',(0,0,z+.022),(1.23,.51,.044),dark,.006);z+=.044
# Two low threaded screw clamps with genuine jaws supporting bottom and pressing top,
# not in-game interactive objects. Thumb screws oriented across width.
for x in(-.598,.598):
    box('Cast lower clamp heel',(x,0,.493),(.077,.10,.045),steel,.004)
    tube('Reinforced low C-frame',[(x,0,.512),(x+(-.022 if x<0 else .022),0,.538),(x+(-.022 if x<0 else .022),0,.690),(x,0,.720)],.018,steel)
    box('Cast threaded upper clamp head',(x,0,.720),(.081,.091,.043),steel,.004)
    cyl('Vertical press screw',(x,0,.728),.013,.105,steel,'z',20)
    # actual helical thread gently visible; only four turns.
    pts=[(x+.016*cos(t),.016*sin(t),.683+.079*t/(8*pi)) for t in [8*pi*i/56 for i in range(57)]]
    tube('Worn press screw thread',pts,.0026,brass)
    cyl('Pressure shoe flush against platen',(x,0,z+.007),.026,.014,steel,'z',20)
    cyl('Screw collar',(x,0,.785),.019,.025,steel,'z',20)
    tube('Removable cross handle',[(x-.035,0,.787),(x+.035,0,.787)],.008,steel)
    cyl('Handle end cap',(x-.035,0,.787),.012,.011,brass,'x',12);cyl('Handle end cap',(x+.035,0,.787),.012,.011,brass,'x',12)
# One lower shelf storing a spare flat board, supported by two runners (no hanging/floating paper).
box('Lower board support shelf',(0,0,.174),(1.02,.37,.036),dark,.005)
sheet('Spare lower backing board',(.015,0,.207),(.91,.34,.03),wood,.013)
# Apply and consolidate one model with single UV. Preserve legacy origin at floor center.
for o in list(bpy.context.scene.objects):
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
    if o.type=='CURVE':bpy.ops.object.convert(target='MESH');o=bpy.context.object
    for md in list(o.modifiers):bpy.ops.object.modifier_apply(modifier=md.name)
    while o.data.uv_layers:o.data.uv_layers.remove(o.data.uv_layers[0])
    bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=1.15,island_margin=.008);bpy.ops.object.mode_set(mode='OBJECT');o.data.uv_layers.active.name='PropUV'
bpy.ops.object.select_all(action='SELECT');bpy.context.view_layer.objects.active=bpy.context.selected_objects[0];bpy.ops.object.join();o=bpy.context.object;o.name='PressingBoards';o.data.name='PressingBoards';bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR');bpy.ops.object.transform_apply(location=True,rotation=True,scale=True);o.data.calc_loop_triangles()
report={'bounds':[[min(v.co[i] for v in o.data.vertices),max(v.co[i] for v in o.data.vertices)] for i in range(3)],'triangles':len(o.data.loop_triangles),'materials':[m.name for m in o.data.materials],'uv_layers':[l.name for l in o.data.uv_layers],'legacy_collider':{'center':[0,.35,0],'size':[1.25,.70,.54]},'placements':{'ch2-crooked-gallery':[4.5,0,4.1,0,1.14],'ch2-folded-luggage':[-3.6,0,2.6,0,.87],'ch2-negative-darkroom':[-3.95,0,3.17,-8,.85],'ch2-overgrown-frames':[3.3,0,-3.15,0,.8],'ch2-turning-table':[3,0,-3.15,0,.81]}}
open(os.path.join(out,'audit.json'),'w').write(json.dumps(report,indent=2))
bpy.ops.export_scene.fbx(filepath=os.path.join(out,'PressingBoards.fbx'),use_selection=True,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',path_mode='COPY',embed_textures=False,add_leaf_bones=False);bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'PressingBoards.blend'))
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.0005));g=bpy.context.object;m=bpy.data.materials.new('Studio');m.diffuse_color=(.17,.15,.125,1);g.data.materials.append(m)
bpy.context.scene.world.color=(.22,.22,.22)
def area(n,p,e,s,col):
    bpy.ops.object.light_add(type='AREA',location=p);l=bpy.context.object;l.name=n;l.data.energy=e;l.data.shape='DISK';l.data.size=s;l.data.color=col;l.rotation_euler=(Vector((0,0,.43))-l.location).to_track_quat('-Z','Y').to_euler()
area('Key',(-3,4,4),400,4,(1,.89,.73));area('Fill',(2,-1.5,3),220,3,(.76,.86,1))
bpy.ops.object.camera_add();cam=bpy.context.object;bpy.context.scene.camera=cam;cam.data.type='ORTHO';cam.data.ortho_scale=1.76
sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=16;sc.cycles.use_denoising=True;sc.render.threads_mode='FIXED';sc.render.threads=2;sc.render.resolution_x=1000;sc.render.resolution_y=820;sc.render.resolution_percentage=100
for name,az,el in [('PressingBoards_ThreeQuarter',65,24),('PressingBoards_Game52',75,52)]:
    a=math.radians(az);e=math.radians(el);target=Vector((0,0,.40));cam.location=target+Vector((cos(a)*cos(e),sin(a)*cos(e),sin(e)))*5;cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();sc.render.filepath=os.path.join(out,name+'.png');bpy.ops.render.render(write_still=True)
print('FP_PRESSING_BOARDS',json.dumps(report))