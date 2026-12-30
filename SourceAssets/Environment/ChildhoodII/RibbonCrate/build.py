import bpy, math, sys, os, random, json
from mathutils import Vector
import numpy as np
from math import sin,cos,pi
out=sys.argv[sys.argv.index('--')+1];os.makedirs(out,exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
exec(open(os.path.join(out,'helpers.py'),encoding='utf-8').read())
# Aging paper, faded textile ribbon and wooden support; no external assets.
kraft=mat('FP_RibbonCrate_KraftPaper',(.58,.42,.24),.91,0,'bare')
ivory=mat('FP_RibbonCrate_FadedOchrePaper',(.65,.55,.37),.92,0,'bare')
wood=mat('FP_RibbonCrate_WornWood',(.31,.20,.11),.82,0,'wood')
dark=mat('FP_RibbonCrate_DarkCardboard',(.34,.24,.14),.90,0,'bare')
red=mat('FP_RibbonCrate_OxbloodRibbon',(.37,.105,.080),.70,0,'bare')
green=mat('FP_RibbonCrate_FadedSageRibbon',(.25,.36,.25),.77,0,'bare')
tag=mat('FP_RibbonCrate_BrittleTag',(.69,.60,.44),.92,0,'bare')
ink=mat('FP_RibbonCrate_Ink',(.19,.16,.12),.95,0,'bare')
metal=mat('FP_RibbonCrate_RustedStaple',(.30,.22,.15),.75,.37,'bare')
# Authored subtle irregular paper creases and darker worn folds.
def transform(v,cx,cy,cz,a):
    x,y,z=v;return (cx+x*cos(a)-y*sin(a),cy+x*sin(a)+y*cos(a),cz+z)
def partbox(n,cx,cy,cz,a,loc,dims,m,b=.004):
    return box(n,transform(loc,cx,cy,cz,a),dims,m,b,a)
def ribbon_strip(n,points,width,m,cx,cy,cz,a,normal=(1,0,0),thickness=.0024):
    # Woven strip with a real finite width and double-sided physical thickness.
    vs=[];N=len(points);D=Vector(normal)
    for i,pt in enumerate(points):
        tangent=Vector(points[min(i+1,N-1)])-Vector(points[max(i-1,0)])
        side=D-D.dot(tangent.normalized())*tangent.normalized()
        if side.length<.0001:side=tangent.cross(Vector((0,0,1)))
        side.normalize()
        P=Vector(pt)
        for t in (-1,1):vs.append(transform(P+t*width*.5*side,cx,cy,cz,a))
    fs=[(2*i,2*i+1,2*i+3,2*i+2) for i in range(N-1)]
    me=bpy.data.meshes.new(n);me.from_pydata(vs,[],fs);me.update();o=bpy.data.objects.new(n,me);bpy.context.collection.objects.link(o);me.materials.append(m)
    uv=me.uv_layers.new(name='ParcelUV')
    for f in me.polygons:
        f.use_smooth=True
        for li in f.loop_indices:
            i=me.loops[li].vertex_index;uv.data[li].uv=(i%2,(i//2)/(N-1))
    md=o.modifiers.new('Woven ribbon thickness','SOLIDIFY');md.thickness=thickness;md.offset=0
    return o
def parcel(cx,cy,z,w,d,h,a,m,rib,idx):
    # Solid rounded parcel; paper layered corner fold and wrapping seam.
    partbox('Wrapped forgotten parcel',cx,cy,z,a,(0,0,h*.5),(w,d,h),m,.014)
    # top folded-paper seam and creased folded triangular corners, only subtle (<1mm) relief.
    for side in (-1,1):
        p=[(-w*.47,side*d*.44,h+.001),(w*.47,side*d*.44,h+.001),(w*.38,side*d*.32,h+.003),(-w*.38,side*d*.32,h+.003)]
        vs=[transform(v,cx,cy,z,a) for v in p];me=bpy.data.meshes.new('Paper folded seam');me.from_pydata(vs,[],[(0,1,2,3) if side>0 else (3,2,1,0)]);me.update();o=bpy.data.objects.new('Folded paper lip',me);bpy.context.collection.objects.link(o);me.materials.append(m)
    # Crossed bands hugging all surfaces and rolling gently over the worn corners.
    t=.009;dh=d/2;wh=w/2
    P=[(0,-dh+t,.009),(0,-dh-.002,.026),(0,-dh-.003,h-.017),(0,-dh-.001,h-.006),(0,-dh+.006,h+.001),(0,-dh+.018,h+.004),(0,0,h+.004),(0,dh-.018,h+.004),(0,dh-.006,h+.001),(0,dh+.001,h-.006),(0,dh+.003,h-.017),(0,dh+.002,.026),(0,dh-t,.009),(0,0,.005),(0,-dh+t,.009)]
    ribbon_strip('Continuous ribbon wrapped around depth',P,.053,rib,cx,cy,z,a,(1,0,0))
    P=[(-wh+t,0,.009),(-wh-.002,0,.026),(-wh-.003,0,h-.017),(-wh-.001,0,h-.006),(-wh+.006,0,h+.001),(-wh+.018,0,h+.004),(0,0,h+.005),(wh-.018,0,h+.004),(wh-.006,0,h+.001),(wh+.001,0,h-.006),(wh+.003,0,h-.017),(wh+.002,0,.026),(wh-t,0,.009),(0,0,.005),(-wh+t,0,.009)]
    ribbon_strip('Continuous ribbon wrapped across width',P,.049,rib,cx,cy,z,a,(0,1,0))
    # Flattened tied loops around central knot, physically connected and slightly asymmetric.
    for s in (-1,1):
        P=[]
        for i in range(25):
            t=i/24;P.append((s*.115*sin(pi*t),(.032 if s>0 else -.022)*sin(2*pi*t)+.014*sin(pi*t),h+.009+(.041 if s>0 else .033)*sin(pi*t)**.82))
        ribbon_strip('Collapsed soft bow loop',P,.045,rib,cx,cy,z,a,(0,1,0),.0026)
    partbox('Ribbon knot',cx,cy,z,a,(0,0,h+.012),(.053,.060,.024),rib,.008)
    for side in (-1,1):
        P=[(0,0,h+.016),(side*.052,-.026,h+.009),(side*.104,-.055,h+.006),(side*.149,-.089,h+.004)]
        ribbon_strip('Loose worn ribbon tail',P,.036,rib,cx,cy,z,a,(.45,1,0),.002)
    # A real tied kraft consignment tag, visible without narrative text. No private information.
    tx=.13;ty=-.13
    partbox('Pressed old parcel tag',cx,cy,z,a,(tx,ty,h+.004),(.146,.087,.007),tag,.006)
    for k in range(3):
        partbox('Faded ink rule',cx,cy,z,a,(tx+.007,ty-.022+k*.019,h+.008),(.086-.009*k,.0022,.0007),ink,.0002)
    tube('Short tag string',[transform((.000,-.022,h+.015),cx,cy,z,a),transform((.062,-.083,h+.012),cx,cy,z,a),transform((tx-.060,ty,h+.01),cx,cy,z,a)],.0026,wood)
# The central parcel was offset upward by .18 in legacy recipe. Ground it on an old shallow slatted packing tray.
a=math.radians(-5)
partbox('Shallow worn central packing tray',-.03,0,0,a,(0,0,.083),(.515,.56,.166),wood,.008)
for y in (-.24,.24):
    partbox('Tray reinforcement slat',-.03,0,0,a,(0,y,.045),(.525,.072,.089),dark,.006)
for x in (-.205,.205):
    for y in (-.18,.18):
        cyl('Old rusted packing nail',transform((x,y,.166),-.03,0,0,a),.008,.003,metal,'z',12)
parcel(-.54,0,0,.465,.50,.414,math.radians(-18),kraft,red,0)
parcel(-.03,0,.166,.455,.51,.574,math.radians(-5),dark,green,1)
parcel(.48,0,0,.47,.50,.412,math.radians(8),ivory,red,2)
# Reuse one mesh and atlas UV. No collider, that remains a legacy decorative tableau.
for o in list(bpy.context.scene.objects):
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
    if o.type=='CURVE':o.data.use_fill_caps=True;bpy.ops.object.convert(target='MESH');o=bpy.context.object
    for m in list(o.modifiers):bpy.ops.object.modifier_apply(modifier=m.name)
    if not any(l.name=='ParcelUV' for l in o.data.uv_layers):
        bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=1.15,island_margin=.008);bpy.ops.object.mode_set(mode='OBJECT');o.data.uv_layers.active.name='ParcelUV'
bpy.ops.object.select_all(action='SELECT');bpy.context.view_layer.objects.active=next(o for o in bpy.context.scene.objects if o.type=='MESH');bpy.ops.object.join();o=bpy.context.object;o.name='RibbonCrate';o.data.name='RibbonCrate'
bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR');bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
bounds=[[min((o.matrix_world@v.co)[i] for v in o.data.vertices),max((o.matrix_world@v.co)[i] for v in o.data.vertices)] for i in range(3)]
o.data.calc_loop_triangles();report={'bounds':bounds,'triangles':len(o.data.loop_triangles),'materials':[m.name for m in o.data.materials],'uv_layers':[l.name for l in o.data.uv_layers], 'placements':['ch2-unclaimed-gifts:2','ch2-supply-counter','ch2-empty-stage','ch2-nursery-stage','ch2-double-bedroom','ch2-unwound-toyroom']}
open(os.path.join(out,'audit.json'),'w').write(json.dumps(report,indent=2))
bpy.ops.export_scene.fbx(filepath=os.path.join(out,'RibbonCrate.fbx'),use_selection=True,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',path_mode='COPY',embed_textures=False,add_leaf_bones=False)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'RibbonCrate.blend'))
# Grounded studio only for preview.
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.0005));g=bpy.context.object;m=bpy.data.materials.new('Studio');m.diffuse_color=(.17,.15,.125,1);g.data.materials.append(m)
bpy.context.scene.world.color=(.22,.22,.22)
def area(n,p,e,s,col):
    bpy.ops.object.light_add(type='AREA',location=p);l=bpy.context.object;l.name=n;l.data.energy=e;l.data.shape='DISK';l.data.size=s;l.data.color=col;l.rotation_euler=(Vector((0,0,.40))-l.location).to_track_quat('-Z','Y').to_euler()
area('Key',(-3,-4,4),450,4,(1,.89,.73));area('Fill',(2,1.5,3),260,3,(.76,.86,1))
bpy.ops.object.camera_add();cam=bpy.context.object;bpy.context.scene.camera=cam;cam.data.type='ORTHO';cam.data.ortho_scale=2.15
sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=16;sc.cycles.use_denoising=True;sc.render.threads_mode='FIXED';sc.render.threads=2;sc.render.resolution_x=960;sc.render.resolution_y=720;sc.render.resolution_percentage=100
for name,az,el in [('RibbonCrate_ThreeQuarter',-63,24),('RibbonCrate_Game52',-72,52)]:
    a=math.radians(az);e=math.radians(el);target=Vector((0,0,.39));cam.location=target+Vector((cos(a)*cos(e),sin(a)*cos(e),sin(e)))*5;cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();sc.render.filepath=os.path.join(out,name+'.png');bpy.ops.render.render(write_still=True)
print('FP_RIBBON_CRATE',json.dumps(report))
