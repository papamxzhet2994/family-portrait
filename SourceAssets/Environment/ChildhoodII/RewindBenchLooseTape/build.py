import bpy, math, sys, os, random, json, shutil,bmesh
import numpy as np
from mathutils import Vector
from math import sin,cos,pi
out=sys.argv[sys.argv.index('--')+1];os.makedirs(out,exist_ok=True)
root=r'C:\Users\papamxzhet\FamilyPortrait'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
exec(open(os.path.join(out,'helpers.py'),encoding='utf-8').read())
wood=mat('FP_RewindBench_WornWalnut',(.25,.155,.091),.83,0,'wood')
metal=mat('FP_RewindBench_BrushedAlloy',(.37,.39,.37),.58,.65,'bare')
dark=mat('FP_RewindBench_PaintedMetal',(.16,.22,.21),.76,.32,'paint')
film=mat('FP_RewindBench_OldMagneticTape',(.16,.089,.057),.71,.16,'bare')
bakelite=mat('FP_RewindBench_Bakelite',(.07,.066,.059),.80,0,'bare')
ivory=mat('FP_RewindBench_OldIvory',(.62,.54,.39),.86,0,'bare')
red=mat('FP_RewindBench_OxideRed',(.36,.085,.065),.74,0,'paint')
ink=mat('FP_RewindBench_FadedInk',(.074,.065,.052),.93,0,'bare')
# Reuse actual approved TapeEditingConsole structural stand and original UV/material only,
# replacing its cassette head with an original horizontal reel-to-reel transport.
folder=os.path.join(root,'Assets/_Game/Resources/ChildhoodIFurniture/TapeEditingConsole')
bpy.ops.import_scene.fbx(filepath=os.path.join(folder,'Model.fbx'))
orig=next(o for o in bpy.context.selected_objects if o.type=='MESH')
bpy.context.view_layer.objects.active=orig;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
data=orig.data.copy();bm=bmesh.new();bm.from_mesh(data)
# Source stand/deck top ring .733; cassette cabinet above, separated connected shells.
bmesh.ops.delete(bm,geom=[v for v in bm.verts if v.co.z>.734],context='VERTS')
bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS')
assert len(bm.faces)>0;bm.to_mesh(data);bm.free();data.update();bpy.data.objects.remove(orig,do_unlink=True)
lo=[min(v.co[i] for v in data.vertices) for i in range(3)];hi=[max(v.co[i] for v in data.vertices) for i in range(3)]
# Keep leg tubing cross-sections round: shift outer stand pieces as a unit, only deck/crossbar stretches.
for v in data.vertices:
    x,y,z=v.co
    if z>.62 or abs(x)<.41:
        x=x/1.22*1.935
    else:
        x+=.3575*(1 if x>0 else -1)
    v.co.x=x;v.co.y=y*.723/.58;v.co.z=(z-lo[2])/(hi[2]-lo[2])*.735
data.update();stand=bpy.data.objects.new('Reused original console stand and wooden deck',data);bpy.context.collection.objects.link(stand)
m=data.materials[0];m.name='FP_TapeEditingConsole';m.use_nodes=True;nt=m.node_tree;nt.nodes.clear();p=nt.nodes.new('ShaderNodeBsdfPrincipled');q=nt.nodes.new('ShaderNodeOutputMaterial');nt.links.new(p.outputs['BSDF'],q.inputs['Surface'])
im=nt.nodes.new('ShaderNodeTexImage');im.image=bpy.data.images.load(os.path.join(folder,'ConsoleAlbedo.png'));im.image.pack();nt.links.new(im.outputs['Color'],p.inputs['Base Color'])
su=nt.nodes.new('ShaderNodeTexImage');su.image=bpy.data.images.load(os.path.join(folder,'ConsoleMetallic.png'));su.image.colorspace_settings.name='Non-Color';su.image.pack();nt.links.new(su.outputs['Color'],p.inputs['Metallic'])
inv=nt.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;nt.links.new(su.outputs['Alpha'],inv.inputs[1]);nt.links.new(inv.outputs[0],p.inputs['Roughness'])
nm=nt.nodes.new('ShaderNodeTexImage');nm.image=bpy.data.images.load(os.path.join(folder,'ConsoleNormal.png'));nm.image.colorspace_settings.name='Non-Color';nm.image.pack();normal=nt.nodes.new('ShaderNodeNormalMap');nt.links.new(nm.outputs['Color'],normal.inputs['Color']);nt.links.new(normal.outputs[0],p.inputs['Normal'])
data.uv_layers.active.name='PropUV'
# Real fitted walnut inlay closes the original deck cavity and supports the new transport.
box('Continuous fitted wooden deck inset',(0,0,.729),(1.916,.705,.018),wood,.004)
# Vintage horizontal two-reel tape deck, on original support, compact coherent physical assembly.
box('Reel transport timber case',(0,-.023,.787),(1.19,.552,.104),wood,.017)
box('Metal transport mounting plate',(0,-.023,.844),(1.15,.520,.026),dark,.008)
box('Front control fascia',(0,.250,.792),(1.12,.021,.088),metal,.004)
# Four distinct physical transport keys + red stop, inset labels; no functional buttons.
for i in range(5):
    x=-.275+i*.092;k=red if i==0 else ivory
    box('Transport key',(x,.265,.790),(.075,.023,.039),k,.005)
    box('Small engraved key mark',(x,.278,.791),(.031,.002,.006),ink,.001)
for x in(-.465,.465):
    cyl('Knurled gain knob',(x,.269,.793),.027,.023,bakelite,'y',24)
    box('Gain index line',(x,.283,.806),(.004,.002,.013),ivory,.001)
# Two tiny analogue level meter windows, behind raised face.
for x in (.238,.344):
    box('Meter housing',(x,.267,.792),(.094,.011,.036),bakelite,.003)
    box('Aged meter dial',(x,.274,.793),(.077,.003,.026),ivory,.002)
    o=box('Meter needle',(x+.005,.276,.793),(.003,.001,.019),ink,.0007);o.rotation_euler.y=.32
# Physical wound reels: paired rings, shaped five spokes, center aperture. Use a single material family.
def ring(n,center,r,thick,width,m,N=40):
    vs=[];fs=[]
    for h,rad in [(-width/2,r),(width/2,r),(width/2,r-thick),(-width/2,r-thick)]:
        for i in range(N):
            a=2*pi*i/N;vs.append((center[0]+rad*cos(a),center[1]+rad*sin(a),center[2]+h))
    for j in range(4):
        for i in range(N):ni=(i+1)%N;fs.append((j*N+i,j*N+ni,((j+1)%4)*N+ni,((j+1)%4)*N+i))
    me=bpy.data.meshes.new(n);me.from_pydata(vs,[],fs);me.update();o=bpy.data.objects.new(n,me);bpy.context.collection.objects.link(o);me.materials.append(m)
    for f in me.polygons:f.use_smooth=f.index//N%2==0
    return o
def reel(x,y,z,r,coil,mat):
    cyl('Wound magnetic tape coil',(x,y,z),coil,.028,film,'z',40)
    for d in(-.020,.020):
        zz=z+d
        ring('Open reel flange edge',(x,y,zz),r,.017,.007,mat)
        ring('Open spindle hub',(x,y,zz),r*.23,.013,.012,mat)
        for j in range(5):
            a=2*pi*j/5;length=r*.60
            box('Reel radial support',(x+.52*r*cos(a),y+.52*r*sin(a),zz),(length,.030,.007),mat,.002,a)
    ring('Reel spindle locking collar',(x,y,z+.026),.026,.009,.012,bakelite)
# deck plate top .857; spindle base .861. Source reel diam .424; retain .40/.37.
for x,r,coil,mt in [(-.382,.203,.157,metal),(.382,.183,.111,ivory)]:
    cyl('Fixed reel mounting hub',(x,-.077,.867),.061,.021,bakelite,'z',32)
    reel(x,-.077,.897,r,coil,mt)
# Actual tape path follows lower tangency of both coils around heads and roller posts.
# Model as thin ribbon with vertical width, no rod.
def ribbon(n,pts,width,m,axis='z',thick=.002):
    vs=[];N=len(pts)
    for i,c in enumerate(pts):
        c=Vector(c);ix=max(0,i-1);jx=min(N-1,i+1);t=(Vector(pts[jx])-Vector(pts[ix])).normalized()
        across=Vector((0,0,1)) if axis=='z' else Vector((-t.y,t.x,0)).normalized()
        normal=t.cross(across).normalized()
        for u,w in [(-width/2,-thick/2),(width/2,-thick/2),(width/2,thick/2),(-width/2,thick/2)]:vs.append(tuple(c+u*across+w*normal))
    fs=[(3,2,1,0),tuple(range((N-1)*4,N*4))]
    for j in range(N-1):
        for i in range(4):fs.append((j*4+i,j*4+(i+1)%4,(j+1)*4+(i+1)%4,(j+1)*4+i))
    me=bpy.data.meshes.new(n);me.from_pydata(vs,[],fs);me.update();o=bpy.data.objects.new(n,me);bpy.context.collection.objects.link(o);me.materials.append(m);return o
for x,y in [(-.30,.108),(.30,.108),(-.115,.143),(.115,.143)]:
    cyl('Tape transport roller',(x,y,.879),.022,.042,metal,'z',24)
    cyl('Roller dark cap',(x,y,.901),.025,.006,bakelite,'z',24)
box('Central magnetic head block',(0,.150,.874),(.176,.077,.034),metal,.006)
box('Head block dark seam',(0,.190,.880),(.115,.008,.017),bakelite,.002)
pts=[(-.382,.080,.897),(-.331,.112,.896),(-.305,.133,.893),(-.138,.147,.891),(-.114,.166,.890),(-.065,.194,.889),(.065,.194,.889),(.115,.166,.891),(.138,.147,.891),(.30,.132,.893),(.333,.097,.895),(.382,.034,.897)]
ribbon('Threaded physical tape path',pts,.026,film,'z',.0018)
# One old cue sheet flat on left edge of the console deck, not additional borrowed decor.
box('Short tape cue note',(-.778,.098,.738),(.255,.274,.005),ivory,.002,.12)
for j in range(4):box('Faded cue line',(-.778,.019+.035*j,.741),(.164-.014*(j%2),.004,.001),ink,.0005,.12)
# Consolidation helper. Keep exact approved stand UV; all remaining meshes get shared UV name.
def finish(name,keep=None):
    objs=[o for o in bpy.context.scene.objects if o.type in ('MESH','CURVE') and not o.get('finished',False)]
    for o in objs:
        bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
        if o.type=='CURVE':bpy.ops.object.convert(target='MESH');o=bpy.context.object
        for md in list(o.modifiers):bpy.ops.object.modifier_apply(modifier=md.name)
        if o!=keep:
            while o.data.uv_layers:o.data.uv_layers.remove(o.data.uv_layers[0])
            bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=1.15,island_margin=.008);bpy.ops.object.mode_set(mode='OBJECT');o.data.uv_layers.active.name='PropUV'
    bpy.ops.object.select_all(action='DESELECT')
    for o in bpy.context.scene.objects:
        if o.type=='MESH' and not o.get('finished',False):o.select_set(True)
    bpy.context.view_layer.objects.active=keep or bpy.context.selected_objects[0];bpy.ops.object.join();o=bpy.context.object;o.name=name;o.data.name=name;bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR');bpy.ops.object.transform_apply(location=True,rotation=True,scale=True);o.data.calc_loop_triangles();o['finished']=True
    report={'bounds':[[min(v.co[i] for v in o.data.vertices),max(v.co[i] for v in o.data.vertices)] for i in range(3)],'triangles':len(o.data.loop_triangles),'materials':[m.name for m in o.data.materials],'uv_layers':[l.name for l in o.data.uv_layers]}
    bpy.ops.export_scene.fbx(filepath=os.path.join(out,name+'.fbx'),use_selection=True,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',path_mode='COPY',embed_textures=False,add_leaf_bones=False)
    return o,report
desk,deskr=finish('RewindBench',stand)
# Distinct floor prop: old loose tape reel and actual ribbon following original wavy floor path.
# Original L1.02 curve + spool radius .114; preserve extents and grounded footprint, no colliders.
reel(-.45,.12,.034,.114,.091,metal)
# Ribbon leaves actual winding edge, then lies/loosely twists over floor, not a tube.
pts=[]
for i in range(61):
    t=i/60;x=-.38+.88*t
    y=.12-.18*sin(7.7*t)-.19*t
    z=.013+.026*math.exp(-((t-.05)/.1)**2)+.012*max(0,sin(t*4*pi))**3
    pts.append((x,y,z))
ribbon('Unspooled actual magnetic tape floor ribbon',pts,.024,film,'horizontal',.0021)
# Faded transfer note near right end, resting on floor.
box('Flat creased tape label',( .30,-.13,.004),(.335,.255,.007),ivory,.003,-.06)
for j in range(4):box('Old note lines',(.30,-.213+.035*j,.008),(.216-.02*(j%2),.004,.001),ink,.0005,-.06)
loose,looser=finish('LooseTape')
report={'meshes':{'RewindBench':deskr,'LooseTape':looser},'source':'FloorSession.ChildhoodIISpecialArt.cs SpecialInterior.RewindBench/LooseTape; procedural visual only no colliders; exact Place(far,1.04,.48), Place(near,.69,.44)','legacy_envelope':{'bench_width':1.98,'bench_depth':.73,'highest_reel':.953,'loose_tape':{'curve_x':[-.52,.50],'reel_x':-.45,'reel_radius':.114}},'reuse':'FP_TapeEditingConsole actual approved stand/deck geometry and original material/atlas/normal'}
open(os.path.join(out,'audit.json'),'w').write(json.dumps(report,indent=2));bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'RewindBenchLooseTape.blend'))
# Neutral local studio side-by-side; runtime individual pivots not changed.
desk.location=(-.43,0,0);loose.location=(1.34,.10,0)
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.0005));g=bpy.context.object;m=bpy.data.materials.new('Studio');m.diffuse_color=(.17,.15,.125,1);g.data.materials.append(m)
bpy.context.scene.world.color=(.22,.22,.22)
def area(n,p,e,s,col):
    bpy.ops.object.light_add(type='AREA',location=p);l=bpy.context.object;l.name=n;l.data.energy=e;l.data.shape='DISK';l.data.size=s;l.data.color=col;l.rotation_euler=(Vector((0,0,.5))-l.location).to_track_quat('-Z','Y').to_euler()
area('Key',(-3,4,4),500,4,(1,.89,.73));area('Fill',(2,-1.5,3),260,3,(.76,.86,1))
bpy.ops.object.camera_add();cam=bpy.context.object;bpy.context.scene.camera=cam;cam.data.type='ORTHO';cam.data.ortho_scale=3.55
sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=16;sc.cycles.use_denoising=True;sc.render.threads_mode='FIXED';sc.render.threads=2;sc.render.resolution_x=1200;sc.render.resolution_y=820;sc.render.resolution_percentage=100
for name,az,el in [('RewindBenchLooseTape_ThreeQuarter',65,24),('RewindBenchLooseTape_Game52',75,52)]:
    a=math.radians(az);e=math.radians(el);target=Vector((.12,0,.48));cam.location=target+Vector((cos(a)*cos(e),sin(a)*cos(e),sin(e)))*6;cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();sc.render.filepath=os.path.join(out,name+'.png');bpy.ops.render.render(write_still=True)
print('FP_REWIND_BENCH',json.dumps(report))