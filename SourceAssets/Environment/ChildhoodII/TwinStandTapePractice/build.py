import bpy, math, sys, os, random, json, shutil
import numpy as np
from mathutils import Vector
from math import sin,cos,pi
out=sys.argv[sys.argv.index('--')+1];os.makedirs(out,exist_ok=True)
root=r'C:\Users\papamxzhet\FamilyPortrait'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
exec(open(os.path.join(out,'helpers.py'),encoding='utf-8').read())
slate=mat('FP_TwinStand_WornSlateCloth',(.29,.38,.43),.94,0,'bare')
iron=mat('FP_TwinStand_AgedIron',(.19,.21,.205),.70,.57,'bare')
rope=mat('FP_TwinStand_OldCord',(.55,.45,.32),.93,0,'bare')
ivory=mat('FP_TwinStand_FadedPracticeCream',(.63,.56,.45),.91,0,'bare')
tapered=mat('FP_TwinStand_FadedTapeRust',(.38,.19,.15),.92,0,'bare')
tapeblue=mat('FP_TwinStand_FadedTapeBlue',(.27,.34,.39),.92,0,'bare')
# Existing approved puppet booth materials for wooden stage and red textile. Reuse actual atlas.
folder=os.path.join(root,'Assets/_Game/Resources/ChildhoodIFurniture/PuppetBooth')
old=bpy.data.materials.new('FPR_PuppetBooth');old.use_nodes=True;nt=old.node_tree;p=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED')
im=nt.nodes.new('ShaderNodeTexImage');im.image=bpy.data.images.load(os.path.join(folder,'BoothAlbedo.png'));im.image.pack();nt.links.new(im.outputs['Color'],p.inputs['Base Color'])
su=nt.nodes.new('ShaderNodeTexImage');su.image=bpy.data.images.load(os.path.join(folder,'BoothSurface.png'));su.image.colorspace_settings.name='Non-Color';su.image.pack();nt.links.new(su.outputs['Color'],p.inputs['Metallic'])
inv=nt.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;nt.links.new(su.outputs['Alpha'],inv.inputs[1]);nt.links.new(inv.outputs[0],p.inputs['Roughness'])
atlas={}
def mark(o,tile):
    atlas[o.name]=tile;return o
def ob(n,loc,dims,k=0,b=.004,rot=0):return mark(box(n,loc,dims,old,b,rot),k)
def ot(n,pts,r,k=0):return mark(tube(n,pts,r,old),k)
def oc(n,loc,r,h,k=0,axis='z',verts=16):return mark(cyl(n,loc,r,h,old,axis,verts),k)
def beam(n,a,b,w,d,m,tile=None):
    a=Vector(a);b=Vector(b);o=box(n,(a+b)/2,(w,d,(b-a).length),m,.004);o.rotation_euler=(b-a).to_track_quat('Z','Y').to_euler()
    return mark(o,tile) if tile is not None else o
# Real wooden practice hoop with cloth winding and open center, suspended behind individual flags.
def hoop(twin,cx,cy,cz):
    N=64;K=8;R=.206;r=.015;vs=[];fs=[]
    for i in range(N):
        a=2*pi*i/N
        for j in range(K):
            b=2*pi*j/K;rr=R+r*cos(b);vs.append((cx+rr*cos(a),cy+r*sin(b),cz+rr*sin(a)))
    for i in range(N):
        for j in range(K):fs.append((i*K+j,((i+1)%N)*K+j,((i+1)%N)*K+(j+1)%K,i*K+(j+1)%K))
    me=bpy.data.meshes.new('Open rehearsal hoop');me.from_pydata(vs,[],[tuple(reversed(f)) for f in fs]);me.update();o=bpy.data.objects.new('Open fabric wound rehearsal hoop',me);bpy.context.collection.objects.link(o);me.materials.append(old if twin<0 else slate)
    if twin<0:mark(o,2)
    for f in me.polygons:f.use_smooth=True
    # Fabric wrapped overlap at top hoop and two real suspension cords start on crossbar.
    for a in(.85*pi,.15*pi):
        pt=(cx+R*cos(a),cy,cz+R*sin(a))
        tube('Hoop supporting twine',[(pt[0],-.253,1.139),pt],.0042,rope)
    return o
def flag(n,x,tip,z,tw):
    # Slightly wrinkled three-dimensional fabric pennant with narrow stitched hem.
    # Top width .125, length .16-.20. Exactly five flags per stand.
    N=10;M=12;vs=[];fs=[]
    for j in range(M+1):
        t=j/M;w=.128*(1-t)+.014*t;cx=x+(tip-x)*t
        for i in range(N+1):
            u=i/N-.5;xx=cx+w*u;zz=z-.18*t+.006*sin(2*pi*u)*sin(pi*t)
            yy=.025+.015*cos(u*3*pi+t*2)*sin(pi*t)+.014*t*tw
            vs.append((xx,yy,zz))
    for j in range(M):
        for i in range(N):
            a=j*(N+1)+i;fs.append((a,a+1,a+N+2,a+N+1))
    me=bpy.data.meshes.new(n);me.from_pydata(vs,[],fs);me.update();o=bpy.data.objects.new(n,me);bpy.context.collection.objects.link(o);me.materials.append(old if tw<0 else slate)
    if tw<0:mark(o,2)
    for f in me.polygons:f.use_smooth=True
    md=o.modifiers.new('Actual fabric thickness','SOLIDIFY');md.thickness=.003
    tube('Pennant sewn upper hem',[(x-.065,.025,z),(x,.028,z+.002),(x+.065,.025,z)],.0025,rope)
    return o
def make_stand(twin):
    # Old exact footprint base 1.31x.82 and height <=1.26, open architecture, visible ground.
    ob('Grounded old wood rehearsal platform',(0,0,.0615),(1.31,.82,.123),1,.009)
    ob('Inset ash stage deck',(0,-.028,.137),(1.18,.64,.035),0,.005)
    # narrow panel seam and real front edge wear; keep no physical collider in runtime.
    for x in(-.43,0,.43):
        ob('Stage board joint seam',(x,.142,.156),(.003,.40,.003),5,.0006)
    for x in(-.51,.51):
        ob('Low floor-mounted support shoe',(x,-.26,.158),(.126,.142,.043),5,.006)
        oc('Shoe mounting screw',(x,-.26,.184),.012,.011,4)
        # actual two slightly leaning iron supports, open central silhouette.
        a=(x,-.26,.18);mid=(x*.97,-.258,.67);b=(x*.85+twin*.015,-.258,1.14+(x>0)*.028)
        tube('Rehearsal support tube',[a,mid,b],.025,iron)
        for z in(.28,.92):
            t=(z-.18)/.96;xx=x+(b[0]-x)*t
            cyl('Support tube collar',(xx,-.258,z),.031,.037,iron,'z',16)
        beam('Triangular grounded support',(x*.86,-.05,.174),(x*.976,-.258,.47),.030,.029,old,0)
        ob('Support brace base block',(x*.86,-.05,.174),(.07,.08,.037),0,.003)
    # Warped top crossbar physically rests on both pillars. Existing source height variants preserved.
    a=(-.457,-.258,1.143);b=(.457,-.258,1.193)
    beam('Worn upper wooden rehearsal crossbar',a,b,.066,.059,old,0)
    for x,z in [(-.435,1.149),(.435,1.190)]:
        oc('Visible crossbar fastener',(x,-.217,z),.014,.012,4,'y',12)
    hoop(twin,0,-.21,.884)
    # Individual taut cords to five soft fluttering pennants, not hazard arrows or floor reticles.
    for i in range(5):
        x=-.279+.144*i;z=.485+(i%2)*.082
        end=x+twin*.060
        tube('Individual old cotton practice string',[(x,-.248,1.14),(x+twin*.020,-.112,.87),(end,.025,z)],.0042,rope)
        flag('Soft hanging rehearsal pennant',end,end+twin*.035,z,twin)
    # A row of muted worn fabric strips on platform front from the original motif.
    for i in range(8):
        x=-.43+.125*i
        cloth=ivory if i%2==0 else (old if twin<0 else slate)
        o=box('Faded cloth practice tab',(x,.262,.157),(.084,.039,.004),cloth,.0015,(i%3-1)*.025)
        if cloth==old:mark(o,2)
# Finish one object at a time; original Booth atlas UV remap preserved using selected tile.
def finish(name):
    objs=[o for o in bpy.context.scene.objects if o.type in ('MESH','CURVE') and not o.get('finished',False)]
    for o in objs:
        k=atlas.get(o.name)
        bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
        if o.type=='CURVE':bpy.ops.object.convert(target='MESH');o=bpy.context.object
        for md in list(o.modifiers):bpy.ops.object.modifier_apply(modifier=md.name)
        while o.data.uv_layers:o.data.uv_layers.remove(o.data.uv_layers[0])
        bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=1.15,island_margin=.008);bpy.ops.object.mode_set(mode='OBJECT');uv=o.data.uv_layers.active;uv.name='PropUV'
        if k is not None:
            for a in uv.data:a.uv=((k%4+.035+.93*a.uv.x)/4,(k//4+.025+.95*a.uv.y)/2)
    bpy.ops.object.select_all(action='DESELECT')
    for o in bpy.context.scene.objects:
        if o.type=='MESH' and not o.get('finished',False):o.select_set(True)
    bpy.context.view_layer.objects.active=bpy.context.selected_objects[0];bpy.ops.object.join();o=bpy.context.object;o.name=name;o.data.name=name;bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR');bpy.ops.object.transform_apply(location=True,rotation=True,scale=True);o.data.calc_loop_triangles();o['finished']=True;atlas.clear()
    report={'bounds':[[min(v.co[i] for v in o.data.vertices),max(v.co[i] for v in o.data.vertices)] for i in range(3)],'triangles':len(o.data.loop_triangles),'materials':[m.name for m in o.data.materials],'uv_layers':[l.name for l in o.data.uv_layers]}
    bpy.ops.export_scene.fbx(filepath=os.path.join(out,name+'.fbx'),use_selection=True,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',path_mode='COPY',embed_textures=False,add_leaf_bones=False)
    return o,report
make_stand(-1);left,leftr=finish('TwinStandLeft')
make_stand(1);right,rightr=finish('TwinStandRight')
# Ten distinct old adhesive practice strips, same two rows/offsets from source. Thin real geometry, flat and walkable.
def practice_strip(a,b,width,n,m,i):
    a=Vector(a);b=Vector(b);t=(b-a).normalized();side=Vector((-t.y,t.x,0));vs=[]
    for j in range(9):
        f=j/8;pos=a+(b-a)*f;z=.003+(0.0015 if j in(0,8) else 0)
        for s in(-1,1):
            v=pos+side*(s*width/2*(1-.09*cos(i+j*2.7)));v.z=z+.0006*sin(i+j*3);vs.append(tuple(v))
    fs=[(2*j,2*j+1,2*j+3,2*j+2) for j in range(8)]
    me=bpy.data.meshes.new(n);me.from_pydata(vs,[],fs);me.update();o=bpy.data.objects.new(n,me);bpy.context.collection.objects.link(o);me.materials.append(m)
    md=o.modifiers.new('Thin cloth tape thickness','SOLIDIFY');md.thickness=.0018
for i in range(5):
    z=-.33+i*.164
    practice_strip((-.407,-z,0),(-.139+.014*i,-z-.038,0),.030,'Worn slate practice tape',tapeblue,i)
    practice_strip((.409,-z,0),(.123+.013*i,-z-.021,0),.030,'Worn rust practice tape',tapered,i)
tape,taper=finish('TapePractice')
report={'meshes':{'TwinStandLeft':leftr,'TwinStandRight':rightr,'TapePractice':taper},'source':'FloorSession.ChildhoodIISpecialArt.cs SpecialInterior.TwinStand/TapePractice; original Place(far,.74,.56) twin=-1, Place(corner,.74,.56) twin=+1, Place(near,.55,.50); visual-only no collider','legacy_envelope':{'stand_width':1.31,'stand_depth':.82,'stand_height':1.253,'tape_x':[-.423,.425],'tape_z':[-.35,.35]},'reuse':'FPR_PuppetBooth actual approved first-floor atlas/material, new open stand geometry'}
open(os.path.join(out,'audit.json'),'w').write(json.dumps(report,indent=2));bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'TwinStandTapePractice.blend'))
# Local studio assembly; floor tape displayed between the separate paired scenic items, not actual room placement.
left.location=(-.82,-.10,0);right.location=(.82,-.10,0);tape.location=(0,.70,0)
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.0005));g=bpy.context.object;m=bpy.data.materials.new('Studio');m.diffuse_color=(.17,.15,.125,1);g.data.materials.append(m)
bpy.context.scene.world.color=(.22,.22,.22)
def area(n,p,e,s,col):
    bpy.ops.object.light_add(type='AREA',location=p);l=bpy.context.object;l.name=n;l.data.energy=e;l.data.shape='DISK';l.data.size=s;l.data.color=col;l.rotation_euler=(Vector((0,0,.65))-l.location).to_track_quat('-Z','Y').to_euler()
area('Key',(-3,4,4),500,4,(1,.89,.73));area('Fill',(2,-1.5,3),260,3,(.76,.86,1))
bpy.ops.object.camera_add();cam=bpy.context.object;bpy.context.scene.camera=cam;cam.data.type='ORTHO';cam.data.ortho_scale=3.45
sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=16;sc.cycles.use_denoising=True;sc.render.threads_mode='FIXED';sc.render.threads=2;sc.render.resolution_x=1200;sc.render.resolution_y=820;sc.render.resolution_percentage=100
for name,az,el in [('TwinStandTapePractice_ThreeQuarter',65,24),('TwinStandTapePractice_Game52',75,52)]:
    a=math.radians(az);e=math.radians(el);target=Vector((0,.08,.60));cam.location=target+Vector((cos(a)*cos(e),sin(a)*cos(e),sin(e)))*6;cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();sc.render.filepath=os.path.join(out,name+'.png');bpy.ops.render.render(write_still=True)
print('FP_TWIN_STAND',json.dumps(report))
# Source approved ToyDrum bounds readback (separate real challenge visual, not included in this art).
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
bpy.ops.import_scene.fbx(filepath=os.path.join(root,'Assets/_Game/Resources/ChildhoodIFurniture/ToyDrum/Model.fbx'))
for o in bpy.context.scene.objects:
    if o.type=='MESH':
        co=[o.matrix_world@v.co for v in o.data.vertices];print('FP_TOY_DRUM',o.name,[[min(v[i] for v in co),max(v[i] for v in co)] for i in range(3)],[m.name for m in o.data.materials])