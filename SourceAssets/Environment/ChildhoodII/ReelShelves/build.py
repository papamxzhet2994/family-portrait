import bpy, math, sys, os, random, json, shutil
import numpy as np
from mathutils import Vector
from math import sin,cos,pi
out=sys.argv[sys.argv.index('--')+1];os.makedirs(out,exist_ok=True)
root=r'C:\Users\papamxzhet\FamilyPortrait'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
exec(open(os.path.join(out,'helpers.py'),encoding='utf-8').read())
wood=mat('FP_ReelShelf_AshWood',(.31,.245,.173),.86,0,'wood')
dark=mat('FP_ReelShelf_DarkTimber',(.17,.145,.116),.88,0,'wood')
paper=mat('FP_ReelShelf_FadedLabels',(.59,.51,.36),.94,0,'bare')
ink=mat('FP_ReelShelf_FadedInk',(.11,.097,.083),.95,0,'bare')
red=mat('FP_ReelShelf_OxideRed',(.36,.14,.08),.81,.12,'paint')
# Reuse existing approved film camera atlas metal and film surfaces; no copied texture assets.
camdir=os.path.join(root,'Assets/_Game/Resources/ChildhoodIFurniture/FilmCamera')
metal=bpy.data.materials.new('FPR_FilmCamera');metal.use_nodes=True;nt=metal.node_tree;p=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED');q=next(n for n in nt.nodes if n.type=='OUTPUT_MATERIAL')
im=nt.nodes.new('ShaderNodeTexImage');im.image=bpy.data.images.load(os.path.join(camdir,'CameraAlbedo.png'));im.image.pack();nt.links.new(im.outputs['Color'],p.inputs['Base Color'])
su=nt.nodes.new('ShaderNodeTexImage');su.image=bpy.data.images.load(os.path.join(camdir,'CameraSurface.png'));su.image.colorspace_settings.name='Non-Color';su.image.pack();nt.links.new(su.outputs['Color'],p.inputs['Metallic'])
inv=nt.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;nt.links.new(su.outputs['Alpha'],inv.inputs[1]);nt.links.new(inv.outputs[0],p.inputs['Roughness'])
# metal objects select actual suitable camera atlas patch (lower center brushed metal,
# lower right dark metal, lower left pebbled black) and preserve UV in final FBX.
atlas_slots={}
def atlas(o,k):atlas_slots[o.name]=k;return o
def mb(n,loc,dims,k=1,b=.004,rot=0):return atlas(box(n,loc,dims,metal,b,rot),k)
def mc(n,loc,r,h,k=1,axis='z',verts=40):return atlas(cyl(n,loc,r,h,metal,axis,verts),k)
def mbent(n,pts,r,k=1):return atlas(tube(n,pts,r,metal),k)
# Old warehouse wooden shelves: weight borne by 4 real posts, rear braces, three shelving levels.
for x in (-.697,.697):
    for y in(-.178,.178):
        mb('Folded steel upright',(x,y,.486),(.055,.058,.972),2,.004)
        mb('Grounded steel shoe',(x,y,.015),(.078,.079,.03),1,.004)
        for z in(.18,.52,.86):
            mc('Shelf upright rivet',(x,y+.035,z),.010,.007,1,'y',12)
for z in(.125,.500,.895):
    box('Thick old ash shelf',(0,0,z),(1.43,.418,.045),wood,.008)
    mb('Folded front shelf lip',(0,.203,z-.003),(1.43,.021,.054),2,.004)
    mb('Back shelf lip',(0,-.203,z-.003),(1.43,.021,.055),2,.004)
    for x in (-.697,.697):mb('Angle shelf support',(x,0,z-.045),(.054,.39,.042),2,.003)
for y in (-.178,):
    for x1,x2 in ((-.68,.68),(.68,-.68)):
        # actual slender anti-racking strap in back, no obstruction to front contents
        p1=Vector((x1,y,.16));p2=Vector((x2,y,.87));mid=(p1+p2)/2
        o=mb('Rear cross-brace',mid,(.023,.022,(p2-p1).length),2,.003);o.rotation_euler=(p2-p1).to_track_quat('Z','Y').to_euler()
# Circular film containers with actual rolled seam and numbered faded archival paper label.
# Far face +Y = visible gameplay front. Upright cans rest in shallow wooden stop rails.
def ring(n,center,r,thick,width,k=1,axis='y',N=48):
    vs=[];faces=[]
    for h,rad in [(-width/2,r),(width/2,r),(width/2,r-thick),(-width/2,r-thick)]:
        for i in range(N):
            a=2*pi*i/N
            v=Vector((rad*cos(a),h,rad*sin(a))) if axis=='y' else Vector((rad*cos(a),rad*sin(a),h))
            vs.append(tuple(Vector(center)+v))
    for j in range(4):
        for i in range(N):
            ni=(i+1)%N;faces.append((j*N+i,j*N+ni,((j+1)%4)*N+ni,((j+1)%4)*N+i))
    if axis=='y':faces=[tuple(reversed(f)) for f in faces]
    me=bpy.data.meshes.new(n);me.from_pydata(vs,[],faces);me.update();o=bpy.data.objects.new(n,me);bpy.context.collection.objects.link(o);o.data.materials.append(metal);atlas(o,k)
    for f in me.polygons:f.use_smooth=f.index//N%2==0
    return o
def label(x,y,z,w,h,axis='y'):
    if axis=='y':
        box('Pasted archival paper label',(x,y,z),(w,.003,h),paper,.001)
        box('Faded filing rule',(x,y+.002,z+h*.22),(w*.66,.001,.006),ink,.0006)
        for j in(-1,1):box('Tiny faded number mark',(x+j*w*.15,y+.002,z-h*.13),(w*.21,.001,.004),ink,.0005)
    else:
        box('Pasted archival paper label',(x,y,z),(w,h,.003),paper,.001)
        box('Faded filing rule',(x,y+h*.22,z+.002),(w*.66,.004,.001),ink,.0005)
def tin_upright(x,y,base,r,k=1):
    z=base+r
    mc('Closed pressed film can',(x,y,z),r,.058,k,'y')
    ring('Rolled lid rim',(x,y+.031,z),r+.002,.011,.014,1,'y')
    ring('Stamped inner face seam',(x,y+.036,z),r*.77,.004,.003,k,'y')
    label(x,y+.039,z,.13,.066,'y')
def tin_flat(x,y,base,r,k=1):
    z=base+.025
    mc('Horizontal closed film can',(x,y,z),r,.050,k)
    ring('Rolled horizontal lid rim',(x,y,z+.024),r+.002,.010,.012,1,'z')
    label(x,y,z+.030,.12,.064,'z')
def reel(x,y,z,r,axis='y'):
    # Two perforated open spokes with real center holes, dark wound film core visible at the edge.
    if axis=='y':
        mc('Wound film coil',(x,y,z),r*.76,.043,2,'y')
        for d in (-.028,.028):
            yy=y+d
            ring('Open reel outer rim',(x,yy,z),r,.018,.009,1,'y')
            ring('Reel spindle hub',(x,yy,z),r*.23,.013,.012,1,'y')
            for j in range(5):
                a=j*2*pi/5;length=r*.62
                o=mb('Reel metal spoke',(x+.53*r*cos(a),yy,z+.53*r*sin(a)),(length,.009,.031),1,.003);o.rotation_euler.y=-a
    else:
        mc('Wound film coil',(x,y,z),r*.76,.043,2)
        for d in (-.028,.028):
            zz=z+d
            ring('Open reel outer rim',(x,y,zz),r,.018,.009,1,'z')
            ring('Reel spindle hub',(x,y,zz),r*.23,.013,.012,1,'z')
            for j in range(5):
                a=j*2*pi/5;length=r*.62
                mb('Reel metal spoke',(x+.53*r*cos(a),y+.53*r*sin(a),zz),(length,.031,.009),1,.003,a)
# Shelf support heights = shelf centers + .0225. Top has lightweight can and exposed film reels.
upper=.918
for x,r,k in [(-.48,.134,1),(-.17,.145,2)]:
    tin_upright(x,-.018,upper,r,k)
reel(.20,-.010,upper+.143,.143,'y')
# Wood stop blocks keep upright tins/reel from rolling; real base rail supports cans.
box('Upper horizontal retaining strip',(-.12,.102,upper+.016),(.98,.026,.032),dark,.003)
tin_flat(.51,.012,upper,.125,1)
tin_flat(.51,.012,upper+.054,.107,2)
# Middle shelf low stack, upright reel and covered film cartridge.
mid=.523
for z,r,k in [(mid,.143,1),(mid+.055,.125,2),(mid+.11,.111,1)]:tin_flat(-.48,.015,z,r,k)
tin_upright(-.10,-.005,mid,.137,1)
reel(.25,-.010,mid+.132,.132,'y')
box('Middle retaining strip',(.06,.100,mid+.016),(.69,.023,.032),dark,.003)
box('Small closed cartridge case',(.52,.01,mid+.053),(.21,.17,.106),red,.007)
label(.52,.098,mid+.059,.15,.046,'y')
# Lower shelf: two moderate stacks and one open lid, all objects in physical contact.
low=.148
for z,r in [(low,.143),(low+.055,.135)]:tin_flat(-.49,-.01,z,r,2)
for z,r in [(low,.142),(low+.055,.121)]:tin_flat(-.13,-.01,z,r,1)
# Open circular bottom tray plus exposed reel laid flat; no scattered abstract clutter.
mc('Open film can base',(.28,0,low+.014),.141,.028,1)
ring('Open film can rolled sidewall',(.28,0,low+.029),.142,.012,.042,1,'z')
reel(.28,0,low+.055,.124,'z')
tin_flat(.54,-.007,low,.095,2)
# Prepare UVs, keep material atlas precisely in intended patch; join one mesh.
for o in list(bpy.context.scene.objects):
    key=atlas_slots.get(o.name)
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
    if o.type=='CURVE':bpy.ops.object.convert(target='MESH');o=bpy.context.object
    for md in list(o.modifiers):bpy.ops.object.modifier_apply(modifier=md.name)
    while o.data.uv_layers:o.data.uv_layers.remove(o.data.uv_layers[0])
    bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=1.15,island_margin=.008);bpy.ops.object.mode_set(mode='OBJECT');uv=o.data.uv_layers.active;uv.name='PropUV'
    if key is not None:
        for a in uv.data:
            a.uv.x=(key+.04+.92*a.uv.x)/3
            a.uv.y=.04+.42*a.uv.y
bpy.ops.object.select_all(action='SELECT');bpy.context.view_layer.objects.active=bpy.context.selected_objects[0];bpy.ops.object.join();o=bpy.context.object;o.name='ReelShelves';o.data.name='ReelShelves';bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR');bpy.ops.object.transform_apply(location=True,rotation=True,scale=True);o.data.calc_loop_triangles()
report={'bounds':[[min(v.co[i] for v in o.data.vertices),max(v.co[i] for v in o.data.vertices)] for i in range(3)],'triangles':len(o.data.loop_triangles),'materials':[m.name for m in o.data.materials],'uv_layers':[l.name for l in o.data.uv_layers],'source':'Existing approved FPR_FilmCamera metal+film atlas reused; original shelf and reel/can geometry','legacy_collider':{'center':[0,.35,0],'size':[1.44,.70,.42]},'placement':{'ch2-faded-projection':[-4.15,0,3.62,-6,1.09]}}
open(os.path.join(out,'audit.json'),'w').write(json.dumps(report,indent=2))
bpy.ops.export_scene.fbx(filepath=os.path.join(out,'ReelShelves.fbx'),use_selection=True,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',path_mode='COPY',embed_textures=False,add_leaf_bones=False);bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'ReelShelves.blend'))
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.0005));g=bpy.context.object;m=bpy.data.materials.new('Studio');m.diffuse_color=(.17,.15,.125,1);g.data.materials.append(m)
bpy.context.scene.world.color=(.22,.22,.22)
def area(n,p,e,s,col):
    bpy.ops.object.light_add(type='AREA',location=p);l=bpy.context.object;l.name=n;l.data.energy=e;l.data.shape='DISK';l.data.size=s;l.data.color=col;l.rotation_euler=(Vector((0,0,.7))-l.location).to_track_quat('-Z','Y').to_euler()
area('Key',(-3,4,4),450,4,(1,.89,.73));area('Fill',(2,-1.5,3),260,3,(.76,.86,1))
bpy.ops.object.camera_add();cam=bpy.context.object;bpy.context.scene.camera=cam;cam.data.type='ORTHO';cam.data.ortho_scale=2.10
sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=16;sc.cycles.use_denoising=True;sc.render.threads_mode='FIXED';sc.render.threads=2;sc.render.resolution_x=1000;sc.render.resolution_y=820;sc.render.resolution_percentage=100
for name,az,el in [('ReelShelves_ThreeQuarter',65,24),('ReelShelves_Game52',75,52)]:
    a=math.radians(az);e=math.radians(el);target=Vector((0,0,.62));cam.location=target+Vector((cos(a)*cos(e),sin(a)*cos(e),sin(e)))*5;cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();sc.render.filepath=os.path.join(out,name+'.png');bpy.ops.render.render(write_still=True)
print('FP_REEL_SHELVES',json.dumps(report))