import bpy, math, sys, os, random, json, shutil
import numpy as np
from mathutils import Vector
from math import sin,cos,pi
out=sys.argv[sys.argv.index('--')+1];os.makedirs(out,exist_ok=True)
root=r'C:\Users\papamxzhet\FamilyPortrait'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
exec(open(os.path.join(out,'helpers.py'),encoding='utf-8').read())
muted=mat('FP_QuietRoom_SageCloth',(.32,.43,.37),.96,0,'bare')
warm=mat('FP_QuietRoom_OatCloth',(.54,.42,.29),.96,0,'bare')
thread=mat('FP_QuietRoom_OldSeam',(.66,.59,.46),.92,0,'bare')
wood=mat('FP_QuietRoom_WornAsh',(.33,.25,.16),.84,0,'wood')
dark=mat('FP_QuietRoom_DeepTimber',(.18,.14,.10),.88,0,'wood')
glass=mat('FP_QuietRoom_FrostedGlass',(.36,.49,.50),.40,.12,'bare')
back=mat('FP_QuietRoom_DarkWindowBack',(.12,.21,.23),.88,0,'bare')
ceramic=mat('FP_QuietRoom_DullCeramic',(.53,.49,.40),.65,.05,'bare')
paper=mat('FP_QuietRoom_OldPaper',(.65,.57,.43),.94,0,'bare')
ink=mat('FP_QuietRoom_FadedInk',(.09,.073,.052),.95,0,'bare')
# Existing approved actual assets. Adapt geometry by exact bounds to fit original quiet motif.
# Materials remain the original resource names and atlas UV. Preview nodes reproduce albedo/surface maps.
reused=[]
def reuse(folder,name,albedo,surface,normal,target,center,base):
    directory=os.path.join(root,'Assets/_Game/Resources/ChildhoodIFurniture',folder)
    bpy.ops.import_scene.fbx(filepath=os.path.join(directory,'Model.fbx'))
    o=next(x for x in bpy.context.selected_objects if x.type=='MESH')
    bpy.context.view_layer.objects.active=o;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    lo=[min(v.co[i] for v in o.data.vertices) for i in range(3)];hi=[max(v.co[i] for v in o.data.vertices) for i in range(3)]
    for v in o.data.vertices:
        v.co.x=(v.co.x-(hi[0]+lo[0])/2)/(hi[0]-lo[0])*target[0]+center[0]
        v.co.y=(v.co.y-(hi[1]+lo[1])/2)/(hi[1]-lo[1])*target[1]+center[1]
        v.co.z=(v.co.z-lo[2])/(hi[2]-lo[2])*target[2]+base
    o.data.uv_layers.active.name='PropUV';o.name=name
    for m in o.data.materials:
        m.use_nodes=True;nt=m.node_tree;nt.nodes.clear();p=nt.nodes.new('ShaderNodeBsdfPrincipled');q=nt.nodes.new('ShaderNodeOutputMaterial');nt.links.new(p.outputs['BSDF'],q.inputs['Surface'])
        im=nt.nodes.new('ShaderNodeTexImage');im.image=bpy.data.images.load(os.path.join(directory,albedo));im.image.pack();nt.links.new(im.outputs['Color'],p.inputs['Base Color'])
        su=nt.nodes.new('ShaderNodeTexImage');su.image=bpy.data.images.load(os.path.join(directory,surface));su.image.colorspace_settings.name='Non-Color';su.image.pack();nt.links.new(su.outputs['Color'],p.inputs['Metallic'])
        inv=nt.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;nt.links.new(su.outputs['Alpha'],inv.inputs[1]);nt.links.new(inv.outputs[0],p.inputs['Roughness'])
        if normal:
            nm=nt.nodes.new('ShaderNodeTexImage');nm.image=bpy.data.images.load(os.path.join(directory,normal));nm.image.colorspace_settings.name='Non-Color';nm.image.pack();node=nt.nodes.new('ShaderNodeNormalMap');nt.links.new(nm.outputs['Color'],node.inputs['Color']);nt.links.new(node.outputs[0],p.inputs['Normal'])
    reused.append(o);return o
rug=reuse('LivingRoomRug','Original softly worn woven rug','RugAlbedo.png','RugSurface.png','RugNormal.png',(1.97,1.105,.031),(0,.0965),0)
bench=reuse('KenneyLowBench','Original approved wooden low bench','BenchAlbedo.png','BenchSurface.png',None,(1.60,.69,.478),(0,-.18),0)
# Soft cushions compressed against the bench seat, true rounded fabric surface and stitched seam.
def pillow(n,cx,cy,base,w,d,h,m):
    N=64;vs=[];faces=[]
    levels=[(0,.70),(.012,.85),(.038,1.0),(.077,.99),(.103,.86),(.118,.53),(.122,.17)]
    for z,scale in levels:
        for i in range(N):
            a=2*pi*i/N;x=math.copysign(abs(cos(a))**.61,cos(a))*w*.5*scale;y=math.copysign(abs(sin(a))**.61,sin(a))*d*.5*scale
            # soft compressed center and subtle nonuniform surface silhouette
            zz=base+z*h/.122-.010*(z/.122)**2*(.5+.5*cos(a*3))*(1-scale)
            vs.append((cx+x,cy+y,zz))
    for j in range(len(levels)-1):
        for i in range(N):faces.append((j*N+i,j*N+(i+1)%N,(j+1)*N+(i+1)%N,(j+1)*N+i))
    faces+=[tuple(reversed(range(N))),tuple(range((len(levels)-1)*N,len(levels)*N))]
    me=bpy.data.meshes.new(n);me.from_pydata(vs,[],faces);me.update();o=bpy.data.objects.new(n,me);bpy.context.collection.objects.link(o);me.materials.append(m)
    for f in me.polygons:f.use_smooth=len(f.vertices)==4
    pts=[]
    for i in range(N+1):
        a=2*pi*i/N;pts.append((cx+math.copysign(abs(cos(a))**.61,cos(a))*w*.499,cy+math.copysign(abs(sin(a))**.61,sin(a))*d*.499,base+.058*h/.122))
    tube('Continuous sewn pillow edge',pts,.0024,thread)
    return o
pillow('Slumped oat-colored cushion',-.48,-.17,.477,.51,.47,.12,warm)
pillow('Slumped sage-colored cushion',.005,-.19,.477,.46,.44,.106,muted)
# FoldedBlankets exact approved art, normalized proportions of stacked pile at right.
blanket=reuse('FoldedBlankets','Existing folded blankets stack','BlanketAlbedo.png','BlanketSurface.png','BlanketNormal.png',(.43,.43,.16),(.51,-.175),.478)
# Existing soft toy originally borrowed by procedural QuietNook where available; use the approved SockRabbit.
rabbit=reuse('SockRabbit','Original little sock rabbit','RabbitAlbedo.png','RabbitSurface.png',None,(.21,.19,.25),(.005,-.105),.575)
# Consolidation: preserve UVs of ALL reused assets; newly generated parts use same UV name.
def finish(name,keep=None):
    objs=[o for o in bpy.context.scene.objects if o.type in ('MESH','CURVE') and not o.get('finished',False)]
    for o in objs:
        bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
        if o.type=='CURVE':bpy.ops.object.convert(target='MESH');o=bpy.context.object
        for md in list(o.modifiers):bpy.ops.object.modifier_apply(modifier=md.name)
        if o not in reused:
            while o.data.uv_layers:o.data.uv_layers.remove(o.data.uv_layers[0])
            bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=1.15,island_margin=.008);bpy.ops.object.mode_set(mode='OBJECT');o.data.uv_layers.active.name='PropUV'
    bpy.ops.object.select_all(action='DESELECT')
    for o in bpy.context.scene.objects:
        if o.type=='MESH' and not o.get('finished',False):o.select_set(True)
    bpy.context.view_layer.objects.active=keep or bpy.context.selected_objects[0];bpy.ops.object.join();o=bpy.context.object;o.name=name;o.data.name=name;bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR');bpy.ops.object.transform_apply(location=True,rotation=True,scale=True);o.data.calc_loop_triangles();o['finished']=True
    report={'bounds':[[min(v.co[i] for v in o.data.vertices),max(v.co[i] for v in o.data.vertices)] for i in range(3)],'triangles':len(o.data.loop_triangles),'materials':[m.name for m in o.data.materials],'uv_layers':[l.name for l in o.data.uv_layers]}
    bpy.ops.export_scene.fbx(filepath=os.path.join(out,name+'.fbx'),use_selection=True,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',path_mode='COPY',embed_textures=False,add_leaf_bones=False)
    return o,report
nook,nookr=finish('QuietNook',rug);reused=[]
# Independent symbolic, freestanding old window frame. Deep recess, frost glass and opaque back:
# intentionally not an actual light source, doorway, passage or gameplay entrance.
# Original Board center y1.01, width1.24 height.83, z+.27 => Blender y-.27.
# Original sill width1.31 depth.341 at height.586, center y-.104.
# Grounded narrow support legs replace previously floating symbolic sill without gameplay collision.
for x in(-.524,.524):
    box('Narrow grounded wooden stand foot',(x,-.096,.036),(.12,.29,.072),dark,.008)
    box('Sill support leg',(x,-.195,.297),(.075,.074,.526),wood,.008)
    tube('Short diagonal stand brace',[(x,-.195,.364),(x,-.104,.49),(x,-.028,.544)],.017,dark)
box('Rear structural crosspiece',(0,-.22,.224),(1.05,.049,.079),dark,.005)
box('Deep solid worn lower windowsill',(0,-.104,.586),(1.31,.341,.085),wood,.009)
# Actual opaque backed framed display, 4 separate panes recessed into chunky wood frame.
box('Solid symbolic window backing',(0,-.305,1.010),(1.235,.073,.83),back,.009)
for x in(-.603,.603):
    box('Tall mitered outer wooden window frame',(x,-.246,1.010),(.075,.120,.830),dark,.007)
for z in(.627,1.393):
    box('Upper/lower outer wooden sill rail',(0,-.246,z),(1.20,.12,.064),dark,.007)
for x in(-.278,.278):
    for z in(.824,1.194):
        box('Real thick frosted inset glass pane',(x,-.236,z),(.515,.021,.330),glass,.003)
        for dx in(-.268,.268):
            box('Small interior pane mounting bead',(x+dx,-.218,z),(.018,.040,.352),wood,.003)
        for dz in(-.172,.172):
            box('Horizontal pane mounting bead',(x,-.218,z+dz),(.555,.040,.018),wood,.003)
box('Middle vertical mullion',(0,-.193,1.009),(.043,.061,.705),wood,.004)
box('Middle horizontal mullion',(0,-.192,1.009),(1.117,.064,.043),wood,.004)
# Tiny still-life: one real dull glazed cup with hollow body, one short old letter.
def revolve(n,centre,profile,m,N=40):
    vs=[];fs=[]
    for z,r in profile:
        for i in range(N):a=2*pi*i/N;vs.append((centre[0]+r*cos(a),centre[1]+r*sin(a),centre[2]+z))
    for j in range(len(profile)-1):
        for i in range(N):fs.append((j*N+i,j*N+(i+1)%N,(j+1)*N+(i+1)%N,(j+1)*N+i))
    fs+=[tuple(reversed(range(N))),tuple(range((len(profile)-1)*N,len(profile)*N))]
    me=bpy.data.meshes.new(n);me.from_pydata(vs,[],fs);me.update();o=bpy.data.objects.new(n,me);bpy.context.collection.objects.link(o);me.materials.append(m)
    for f in me.polygons:f.use_smooth=len(f.vertices)==4
    return o
revolve('Small real hollow ceramic cup',(.335,-.008,.6285),[(0,.042),(.009,.051),(.061,.067),(.076,.070),(.081,.068),(.081,.059),(.074,.058),(.017,.041),(.012,.036)],ceramic,40)
tube('Cup handle loop',[(.396,-.008,.689),(.420,-.008,.699),(.439,-.008,.684),(.438,-.008,.661),(.418,-.008,.646),(.389,-.008,.650)],.007,ceramic)
box('Old short personal folded letter',(-.29,-.061,.632),(.39,.181,.006),paper,.003,-.05)
for j in range(3):box('Faded handwritten letter marks',(-.29,-.108+.035*j,.636),(.25-.024*j,.004,.001),ink,.0007,-.05)
window,windowr=finish('QuietWindowsill')
report={'meshes':{'QuietNook':nookr,'QuietWindowsill':windowr},'source':'FloorSession.ChildhoodIISpecialArt.cs SpecialInterior.QuietNook/QuietWindowsill; existing visual-only no collider; exact Place(far,1.05,.61), Place(corner,.69,.46)','legacy_envelope':{'rug_width':1.97,'rug_depth_with_fringe':1.10,'bench_width':1.60,'bench_height':.4795,'window_width':1.31,'window_height':1.425,'sill_depth':.341},'reuse':'LivingRoomRug, KenneyLowBench, FoldedBlankets, SockRabbit actual approved geometry UV/materials'}
open(os.path.join(out,'audit.json'),'w').write(json.dumps(report,indent=2));bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'QuietNookWindowsill.blend'))
# Local studio assembly; individual scene P pivots untouched.
nook.location=(-.62,0,0);window.location=(1.15,0,0)
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.0005));g=bpy.context.object;m=bpy.data.materials.new('Studio');m.diffuse_color=(.17,.15,.125,1);g.data.materials.append(m)
bpy.context.scene.world.color=(.22,.22,.22)
def area(n,p,e,s,col):
    bpy.ops.object.light_add(type='AREA',location=p);l=bpy.context.object;l.name=n;l.data.energy=e;l.data.shape='DISK';l.data.size=s;l.data.color=col;l.rotation_euler=(Vector((0,0,.7))-l.location).to_track_quat('-Z','Y').to_euler()
area('Key',(-3,4,4),500,4,(1,.89,.73));area('Fill',(2,-1.5,3),260,3,(.76,.86,1))
bpy.ops.object.camera_add();cam=bpy.context.object;bpy.context.scene.camera=cam;cam.data.type='ORTHO';cam.data.ortho_scale=3.90
sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=16;sc.cycles.use_denoising=True;sc.render.threads_mode='FIXED';sc.render.threads=2;sc.render.resolution_x=1200;sc.render.resolution_y=820;sc.render.resolution_percentage=100
for name,az,el in [('QuietNookWindowsill_ThreeQuarter',65,24),('QuietNookWindowsill_Game52',75,52)]:
    a=math.radians(az);e=math.radians(el);target=Vector((.12,0,.65));cam.location=target+Vector((cos(a)*cos(e),sin(a)*cos(e),sin(e)))*6;cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();sc.render.filepath=os.path.join(out,name+'.png');bpy.ops.render.render(write_still=True)
print('FP_QUIET_NOOK',json.dumps(report))