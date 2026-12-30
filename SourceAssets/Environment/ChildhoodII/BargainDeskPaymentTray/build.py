import bpy, math, sys, os, random, json, shutil
import numpy as np
from mathutils import Vector
from math import sin,cos,pi
out=sys.argv[sys.argv.index('--')+1];os.makedirs(out,exist_ok=True)
root=r'C:\Users\papamxzhet\FamilyPortrait'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
exec(open(os.path.join(out,'helpers.py'),encoding='utf-8').read())
wood=mat('FP_BargainDesk_OldWalnut',(.25,.143,.086),.83,0,'wood')
dark=mat('FP_BargainDesk_DarkWood',(.155,.085,.048),.87,0,'wood')
red=mat('FP_BargainDesk_WornOxblood',(.34,.174,.134),.80,0,'paint')
brass=mat('FP_BargainDesk_TarnishedBrass',(.50,.34,.14),.54,.72,'bare')
iron=mat('FP_BargainDesk_CastIron',(.19,.205,.20),.67,.68,'bare')
paper=mat('FP_BargainDesk_FadedPaper',(.65,.56,.41),.92,0,'bare')
ink=mat('FP_BargainDesk_FadedInk',(.09,.065,.044),.93,0,'bare')
felt=mat('FP_BargainDesk_WornFelt',(.22,.31,.267),.94,0,'bare')
# Existing approved WritingDesk tabletop atlas for real aged work surface. Asset is reused, not duplicated.
deskdir=os.path.join(root,'Assets/_Game/Resources/ChildhoodIFurniture/WritingDesk')
veneer=bpy.data.materials.new('FPR_WritingDesk');veneer.use_nodes=True;nt=veneer.node_tree;p=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED')
im=nt.nodes.new('ShaderNodeTexImage');im.image=bpy.data.images.load(os.path.join(deskdir,'DeskVeneer.png'));im.image.pack();nt.links.new(im.outputs['Color'],p.inputs['Base Color'])
su=nt.nodes.new('ShaderNodeTexImage');su.image=bpy.data.images.load(os.path.join(deskdir,'DeskSurface.png'));su.image.colorspace_settings.name='Non-Color';su.image.pack();nt.links.new(su.outputs['Color'],p.inputs['Metallic'])
inv=nt.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;nt.links.new(su.outputs['Alpha'],inv.inputs[1]);nt.links.new(inv.outputs[0],p.inputs['Roughness'])
# Old low barter counter, solid front panel with recessed fields and sturdy grounding.
# Exact old TrimmedShelf dimensions envelope W2.01,H.77,D.91.
box('Solid grounded counter plinth',(0,0,.052),(2.01,.90,.104),dark,.013)
box('Rear structural timber panel',(0,-.353,.379),(1.85,.074,.57),wood,.008)
for x in(-.90,.90):
    box('Thick counter end panel',(x,0,.388),(.105,.812,.574),wood,.012)
    box('End panel lower rail',(x,0,.134),(.11,.83,.082),dark,.008)
# Two broad red inset front fields separated by solid posts, not empty repeated decorative junk.
box('Counter main front backing',(0,.352,.383),(1.824,.092,.567),dark,.008)
for x in(-.464,.464):
    box('Inset aged oxblood panel',(x,.408,.374),(.831,.029,.438),red,.012)
    box('Panel shallow wooden upper rail',(x,.427,.613),(.858,.038,.057),wood,.005)
    box('Panel shallow wooden lower rail',(x,.427,.137),(.858,.038,.057),wood,.005)
for x in(-.898,0,.898):box('Front frame stiles',(x,.427,.378),(.077,.044,.512),wood,.007)
# Reuse actual WritingDesk top geometry and UV, retain slightly softened edge from prior sculpt.
bpy.ops.import_scene.fbx(filepath=os.path.join(deskdir,'Model.fbx'))
orig=next(o for o in bpy.context.selected_objects if o.type=='MESH')
import bmesh
bpy.context.view_layer.objects.active=orig;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
data=orig.data.copy();bm=bmesh.new();bm.from_mesh(data);bmesh.ops.delete(bm,geom=[v for v in bm.verts if v.co.z<.7205],context='VERTS');bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS');assert len(bm.faces)>0;bm.to_mesh(data);bm.free();data.update();bpy.data.objects.remove(orig,do_unlink=True)
lo=[min(v.co[i] for v in data.vertices) for i in range(3)];hi=[max(v.co[i] for v in data.vertices) for i in range(3)]
for v in data.vertices:
    v.co.x=(v.co.x-(hi[0]+lo[0])/2)/(hi[0]-lo[0])*1.965
    v.co.y=(v.co.y-(hi[1]+lo[1])/2)/(hi[1]-lo[1])*.903
    v.co.z=(v.co.z-lo[2])/(hi[2]-lo[2])*.087+.679
countertop=bpy.data.objects.new('Reused original veneered worktop',data);bpy.context.collection.objects.link(countertop);data.materials.clear();data.materials.append(veneer);data.uv_layers.active.name='PropUV'
for f in data.polygons:f.material_index=0
# Scale centered on countertop, width .95m versus original 1.31m beam; actual pan size .30m.
# Foot, cast column, tilted balance arm and real hanging chain points. Loaded left pan lower.
cx=.07;cy=-.025;z0=.766
cyl('Cast scale bottom foot',(cx,cy,z0+.027),.160,.054,iron,'z',40)
cyl('Scale base trim',(cx,cy,z0+.057),.137,.020,brass,'z',40)
# lathed classical spindle column
def revolve(n,centre,profile,m,N=40):
    vs=[];fs=[]
    for z,r in profile:
        for i in range(N):
            a=2*pi*i/N;vs.append((centre[0]+r*cos(a),centre[1]+r*sin(a),centre[2]+z))
    for j in range(len(profile)-1):
        for i in range(N):fs.append((j*N+i,j*N+(i+1)%N,(j+1)*N+(i+1)%N,(j+1)*N+i))
    fs+=[tuple(reversed(range(N))),tuple(range((len(profile)-1)*N,len(profile)*N))]
    me=bpy.data.meshes.new(n);me.from_pydata(vs,[],fs);me.update();o=bpy.data.objects.new(n,me);bpy.context.collection.objects.link(o);me.materials.append(m)
    for f in me.polygons:f.use_smooth=len(f.vertices)==4
    return o
revolve('Lathed cast balance central column',(cx,cy,z0+.063),[(0,.079),(.015,.074),(.044,.045),(.10,.033),(.27,.025),(.394,.026),(.416,.045),(.441,.047)],iron)
cyl('Brass balance fulcrum pin',(cx,cy+.022,1.271),.035,.035,brass,'y',24)
# Preserve the micro chain centerline and tubular silhouette with a compact smooth closed ring.
# Real gameplay uses small projected links; the old high-resolution Bezier tubes were redundant.
def compact_link(c,axis,side,rad):
    N=12;K=6;vs=[];fs=[];plane=axis.cross(side).normalized()
    for j in range(N):
        a=2*pi*j/N
        pt=c+axis*(rad*cos(a))+side*(.0043*sin(a))
        outward=(axis*(cos(a)/rad)+side*(sin(a)/.0043)).normalized()
        for k in range(K):
            b=2*pi*k/K;vs.append(tuple(pt+.0019*(outward*cos(b)+plane*sin(b))))
    for j in range(N):
        for k in range(K):
            jn=(j+1)%N;kn=(k+1)%K
            fs.append((j*K+k,jn*K+k,jn*K+kn,j*K+kn))
    me=bpy.data.meshes.new('Compact chain link');me.from_pydata(vs,[],fs);me.update();o=bpy.data.objects.new('Compact chain link',me);bpy.context.collection.objects.link(o);me.materials.append(iron)
    for f in me.polygons:f.use_smooth=True
# Beam rising to right, fixed firmly at center. Two suspension points at real arm ends.
pivot=Vector((cx,cy,1.275));left=pivot+Vector((-.465,0,-.046));right=pivot+Vector((.465,0,.046))
def beam(n,a,b,w,d,m):
    a=Vector(a);b=Vector(b);o=box(n,(a+b)/2,(w,d,(b-a).length),m,.004);o.rotation_euler=(b-a).to_track_quat('Z','Y').to_euler();return o
beam('Uneven brass balance beam',left,right,.031,.042,brass)
# Small upturned suspension hooks at ends, no disconnected chains.
for pin in(left,right):
    cyl('Beam suspension pin',pin,.019,.046,brass,'y',20)
    tube('Suspension hook',[(pin.x,pin.y,pin.z),(pin.x,pin.y,pin.z-.036),(pin.x+.011,pin.y,pin.z-.046)],.006,iron)
    pan=pin+Vector((0,0,-.295))
    # hollow spun bowl with curved interior, true profile; rim r .145, actual thickness
    revolve('Spun shallow receiving pan',pan,[(-.037,.044),(-.035,.081),(-.025,.112),(-.010,.136),(.004,.145),(.011,.146),(.011,.140),(.002,.138),(-.014,.108),(-.024,.079),(-.027,.044)],brass)
    # Chains have precise endpoints. Each thin link drawn as tubular loop alternating orientation.
    top=pin+Vector((0,0,-.041))
    for j in range(3):
        a=2*pi*j/3;end=pan+Vector((.137*cos(a),.137*sin(a),.006));d=end-top;axis=d.normalized()
        # 12 closed tiny links following each taut chain, alternating planes, actual touching.
        L=d.length;N=12
        u=axis.cross(Vector((0,1,0))).normalized();v=axis.cross(u).normalized()
        for k in range(N):
            c=top+d*((k+.5)/N);side=u if k%2==0 else v
            rad=L/N*.53
            compact_link(c,axis,side,rad)
        # Eyelet on pan rim; actual hook connection.
        cyl('Pan anchor rivet',end,.006,.010,iron,'z',12)
    if pin.x<cx:
        # Actual compact scale mass with grab knob on loaded lower pan.
        revolve('Heavy cast calibration mass',(pan.x,pan.y,pan.z-.024),[(0,.050),(.009,.058),(.067,.041),(.075,.023),(.087,.025),(.101,.014),(.106,.011)],iron,24)
# One folded old receipt flat on right work surface, no random copied tableau.
box('Receipt lying on countertop',(.648,.217,z0+.003),(.235,.287,.006),paper,.003,-.12)
for j in range(4):box('Faded receipt lines',(.648,.183+.032*j,z0+.0066),(.150-.012*(j%2),.004,.001),ink,.0005,-.12)
# Consolidation helper. UV of actual reused tabletop remains untouched; all other parts get one layer.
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
desk,deskr=finish('BargainDesk',countertop)
# PaymentTray is a separate original near-floor scenic prop, exactly its own pivot/envelope.
# A low worn open payment case, lid replaced by a shallow rim, calibration tokens seated on dividers.
box('Payment box grounded base',(0,0,.026),(.94,.68,.052),dark,.010)
box('Shallow worn case front',(0,.316,.126),(.94,.048,.193),red,.006)
box('Shallow worn case back',(0,-.316,.126),(.94,.048,.193),wood,.006)
for x in(-.446,.446):box('Short payment box ends',(x,0,.126),(.048,.64,.193),wood,.007)
box('Case inner raised felt bed',(0,0,.059),(.884,.600,.023),felt,.006)
# Real long shallow dividers keeping five static tokens separate; authentic stacked weight rings.
for x in(-.27,-.09,.09,.27):box('Felt tray partition',(x,-.035,.107),(.014,.40,.083),dark,.002)
for i in range(5):
    x=-.36+i*.18;y=-.065+(.022 if i%2 else -.013);r=.050+.005*i;k=brass if i%2==0 else iron
    revolve('Old stationary payment calibration token',(x,y,.071),[(0,r*.91),(.006,r),(.020,r),(.026,r*.90),(.026,r*.42),(.008,r*.42),(.002,r*.91)],k,32)
    if i%2==0:
        revolve('Second stacked payment token',(x+.006,y+.003,.097),[(0,r*.72),(.005,r*.83),(.015,r*.83),(.020,r*.72),(.020,r*.29),(.005,r*.29),(.001,r*.72)],brass,24)
# One thin ledger slip supported by interior bed, no floating loose rewards.
box('Faded payment record slip',(.072,.195,.079),(.45,.145,.004),paper,.002,-.04)
for j in range(3):box('Record slip writing',(.072,.153+.022*j,.082),(.29-.025*j,.004,.001),ink,.0005,-.04)
box('External shallow carrying latch',(0,.345,.148),(.077,.017,.066),brass,.004)
cyl('Old case lock',(0,.357,.143),.014,.010,iron,'y',16)
tray,trayr=finish('PaymentTray')
report={'meshes':{'BargainDesk':deskr,'PaymentTray':trayr},'source':'FloorSession.ChildhoodIISpecialArt.cs SpecialInterior.BargainDesk/PaymentTray; existing procedural props no gameplay colliders; old Place far(1.05,.58), near(.62,.48) and authored interaction elsewhere unchanged','legacy_desk_envelope':{'width':2.01,'depth':.91,'tabletop':.766,'overall_height':1.467},'legacy_tray_envelope':{'width':.958,'depth':.68,'height':.29},'reuse':'FPR_WritingDesk existing tabletop geometry and UV/material'}
open(os.path.join(out,'audit.json'),'w').write(json.dumps(report,indent=2));bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'BargainDeskPaymentTray.blend'))
# Neutral comparative local studio arrangement only. Actual two independently placed art pivots untouched.
desk.location=(-.43,0,0);tray.location=(1.34,.10,0)
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.0005));g=bpy.context.object;m=bpy.data.materials.new('Studio');m.diffuse_color=(.17,.15,.125,1);g.data.materials.append(m)
bpy.context.scene.world.color=(.22,.22,.22)
def area(n,p,e,s,col):
    bpy.ops.object.light_add(type='AREA',location=p);l=bpy.context.object;l.name=n;l.data.energy=e;l.data.shape='DISK';l.data.size=s;l.data.color=col;l.rotation_euler=(Vector((0,0,.7))-l.location).to_track_quat('-Z','Y').to_euler()
area('Key',(-3,4,4),500,4,(1,.89,.73));area('Fill',(2,-1.5,3),260,3,(.76,.86,1))
bpy.ops.object.camera_add();cam=bpy.context.object;bpy.context.scene.camera=cam;cam.data.type='ORTHO';cam.data.ortho_scale=3.55
sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=16;sc.cycles.use_denoising=True;sc.render.threads_mode='FIXED';sc.render.threads=2;sc.render.resolution_x=1200;sc.render.resolution_y=820;sc.render.resolution_percentage=100
for name,az,el in [('BargainDeskPaymentTray_ThreeQuarter',65,24),('BargainDeskPaymentTray_Game52',75,52)]:
    a=math.radians(az);e=math.radians(el);target=Vector((.14,0,.64));cam.location=target+Vector((cos(a)*cos(e),sin(a)*cos(e),sin(e)))*6;cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();sc.render.filepath=os.path.join(out,name+'.png');bpy.ops.render.render(write_still=True)
print('FP_BARGAIN_DESK',json.dumps(report))