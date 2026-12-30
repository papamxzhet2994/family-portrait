import bpy,bmesh,math,sys,json
from math import sin,cos,pi
from pathlib import Path
from mathutils import Vector
out=Path(__file__).parent
repo=next(p for p in Path(__file__).resolve().parents if (p/'Assets/_Game/Resources/ChildhoodIFurniture/RotaryTelephone').is_dir())
out=Path(sys.argv[sys.argv.index('--')+1]).resolve() if '--' in sys.argv else repo/'Builds/FP_CH2_TelephoneStand_ReviewB'
out.mkdir(parents=True,exist_ok=True)
shared=repo/'Assets/_Game/Resources/ChildhoodIFurniture'
source=repo/'SourceAssets/ChildhoodIFurniture/BedsideCabinet/make.py'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
bpy.context.preferences.filepaths.save_version=0
def atlas_mat(name,base,detail,tint):
    m=bpy.data.materials.new(name);m.use_nodes=True;p=m.node_tree.nodes['Principled BSDF'];L=m.node_tree.links
    a=m.node_tree.nodes.new('ShaderNodeTexImage');a.image=bpy.data.images.load(str(base))
    f=m.node_tree.nodes.new('ShaderNodeMixRGB');f.blend_type='MULTIPLY';f.inputs[0].default_value=1;f.inputs[2].default_value=(*tint,1);L.new(a.outputs['Color'],f.inputs[1]);L.new(f.outputs[0],p.inputs['Base Color'])
    s=m.node_tree.nodes.new('ShaderNodeTexImage');s.image=bpy.data.images.load(str(detail));s.image.colorspace_settings.name='Non-Color';L.new(s.outputs['Color'],p.inputs['Metallic'])
    inv=m.node_tree.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;L.new(s.outputs['Alpha'],inv.inputs[1]);L.new(inv.outputs[0],p.inputs['Roughness'])
    return m,[a.image,s.image]
mat,images=atlas_mat('FPR_CH2_TelephoneStand_Walnut',shared/'BedsideCabinet/WalnutAlbedo.png',shared/'BedsideCabinet/WalnutSurface.png',(.58,.54,.48))
legacy=source.read_text(encoding='utf-8-sig')
helpers=legacy[legacy.index('parts=[]'):legacy.index('# Dark walnut cabinet carcass')]
exec(helpers)
def rounded(rx,ry,r,steps=8):
    pts=[]
    for sx,sy,offset in [(1,1,0),(-1,1,90),(-1,-1,180),(1,-1,270)]:
        for j in range(steps+1):
            t=math.radians(offset+j*90/steps)
            pts.append((sx*(rx-r)+r*cos(t),sy*(ry-r)+r*sin(t)))
    return pts
def rim_slab(name,profile,tile,center=(0,0),dark_edge=False):
    N=36;v=[];f=[]
    for z,rx,ry,r in profile:
        v.extend([(x+center[0],y+center[1],z) for x,y in rounded(rx,ry,r)])
    for i in range(len(profile)-1):
        for j in range(N):f.append((i*N+j,i*N+(j+1)%N,(i+1)*N+(j+1)%N,(i+1)*N+j))
    f.append(tuple(reversed(range(N))));f.append(tuple((len(profile)-1)*N+j for j in range(N)))
    d=bpy.data.meshes.new(name);d.from_pydata(v,[],f);d.update();o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o)
    for p in d.polygons:p.use_smooth=len(p.vertices)==4
    return finish(o,name,tile,'x')
# Broad flat telephone-supporting top with actual carved rounded hardwood edge.
# Approved phone local .57; source model underside -.001; support plane is .569 m.
rim_slab('Shaped rounded telephone top',
    [( .506,.425,.292,.034),(.516,.442,.316,.044),(.526,.450,.324,.049),(.534,.448,.325,.050),
     (.543,.456,.329,.054),(.550,.460,.330,.058),(.561,.457,.328,.057),(.569,.445,.316,.050)],0)
# Separate underside supporting frame, small shallow drawer above an open directory shelf.
for sx in [-1,1]:
    box('Apron cabinet end panel',(sx*.367,0,.427),(.065,.503,.171),1,'z',.008,3)
    box('Front left/right mortise stile',(sx*.346,.250,.425),(.082,.045,.171),1,'z',.009,3)
    box('End grain upper support rail',(sx*.372,0,.505),(.070,.541,.026),1,'y',.006)
    box('Scored thin recessed side veneer',(sx*.400,0,.43),(.012,.403,.108),0,'z',.006,2)
box('Rear apron',(0,-.249,.428),(.67,.043,.168),1,'x',.008,3)
box('Front small top support',(0,.252,.498),(.661,.043,.032),1,'x',.005)
box('Drawer base support',(0,.006,.342),(.701,.502,.028),1,'x',.005)
box('Lower front sill below drawer',(0,.252,.348),(.654,.045,.026),1,'x',.006)
# Real shallow phone-number drawer; front has a curved bevel around the walnut inset and
# original style cast brass ring mounted in an aged escutcheon. No labels or new loose objects.
box('Drawer sides and dovetailed tray',(0,.014,.421),(.648,.487,.117),1,'x',.007,3)
box('Visible drawer face frame',(0,.267,.421),(.674,.052,.120),1,'x',.009,4)
box('Drawer face figured veneer insert',(0,.298,.421),(.604,.013,.081),0,'x',.006,3)
for sx in [-1,1]:box('Inset bead end',(sx*.315,.300,.421),(.012,.015,.086),1,'z',.004,2)
for zz in [.377,.466]:box('Inset longitudinal bead',(0,.305,zz),(.631,.012,.011),1,'x',.004,2)
lathe('Brass drawer ring rosette',0,.429,[(.303,.020),(.307,.022),(.312,.020),(.318,.011)],3,'y',16)
# A real hanging ring with a gap at the little pin at the top; held by the rosette.
tube('Curved brass telephone drawer ring',[(.031*cos(math.radians(26+j*360/20)),.326+.005*sin(pi*j/20),.408+.031*sin(math.radians(26+j*360/20))) for j in range(21)],.006,3,10)
# Lower shelf has distinctive softly rounded corners / ringed rim, with one well-worn rail.
rim_slab('Open shelf for folded address book',
    [(.121,.377,.249,.031),(.129,.398,.268,.044),(.139,.402,.273,.046),(.151,.396,.268,.044),(.158,.385,.257,.038)],1)
# Four lathe-cut tapered wooden legs, with broad shoulders and a restrained carved collar.
# A low telephone table, not a closed chest. Legs join the upper apron and the lower shelf.
for sx in [-1,1]:
    for sy in [-1,1]:
        x=sx*.326;y=sy*.215
        o=lathe('Turned tapered telephone-table leg',x,y,
           [(0,.028),(.014,.031),(.03,.034),(.052,.031),(.10,.033),(.146,.037),(.160,.045),(.173,.046),
            (.185,.038),(.245,.035),(.287,.040),(.310,.048),(.339,.047),(.357,.039)],1,'z',12)
        # One ruined mortise bends only along the shaft; both adjoining shoulder and feet stay anchored.
        if sx==1 and sy==-1:
            for v in o.data.vertices:
                zz=v.co.z;f=sin(pi*max(0,min(1,zz/.357)))**1.4
                v.co.x-=.049*f;v.co.y+=.018*f
            o.data.update()
        # Side shelf pegs directly in structural joints, not floating details.
        for sy2 in [sy]:
            box('Small shelf tenon',(x,sy2*.241,.140),(.033,.035,.025),1,'z',.004,2)
# Hand-authored texture coordinates use the actual first-floor BedsideCabinet atlas,
# and grain follows each shaped structural member.
for o,tile,grain in parts:
    d=o.data
    while d.uv_layers:d.uv_layers.remove(d.uv_layers[0])
    uv=d.uv_layers.new(name='SurfaceUV');mn=[min(v.co[k] for v in d.vertices) for k in range(3)];mx=[max(v.co[k] for v in d.vertices) for k in range(3)]
    ox=(tile%2)*.5;oy=(1-tile//2)*.5
    for f in d.polygons:
        axis=max(range(3),key=lambda j:abs(f.normal[j]));a={'x':0,'y':1,'z':2}.get(grain,0);axes=[i for i in range(3) if i!=axis]
        if a not in axes:a=axes[0]
        b=next(i for i in axes if i!=a)
        for li in f.loop_indices:
            p=d.vertices[d.loops[li].vertex_index].co;u=(p[a]-mn[a])/max(mx[a]-mn[a],.000001);v=(p[b]-mn[b])/max(mx[b]-mn[b],.000001)
            uv.data[li].uv=(ox+.018+.464*u,oy+.018+.464*v)
bpy.ops.object.select_all(action='DESELECT')
for o,t,g in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[0][0];bpy.ops.object.join();stand=bpy.context.object;stand.name='CH2_UnsteadyTelephoneStand'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
bm=bmesh.new();bm.from_mesh(stand.data);bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(stand.data);bm.free()
# Mild, localized shelf sag in the warped-memory room. Top support and ground feet remain flat.
for v in stand.data.vertices:
    x,y,z=v.co
    if .075<z<.299:
        q=math.sin(pi*(z-.075)/.224)
        v.co.z=z-.009*q*max(0,x/.46)*max(0,-y/.33)
stand.data.update();stand.data.calc_loop_triangles()
coords=[v.co.copy() for v in stand.data.vertices];lo=[min(x[i] for x in coords) for i in range(3)];hi=[max(x[i] for x in coords) for i in range(3)]
# Keep exact old .92 x .66 horizontal envelope; preserve top .569 and real floor contact.
for v in stand.data.vertices:
    x,y,z=v.co;v.co=((x-(lo[0]+hi[0])/2)*.92/(hi[0]-lo[0]),(y-(lo[1]+hi[1])/2)*.66/(hi[1]-lo[1]),(z-lo[2])*.569/(hi[2]-lo[2]))
stand.data.update();stand.data.calc_loop_triangles();bpy.context.view_layer.update()
for im in images:im.pack()
# Standalone editable source (contains no telephone geometry: preview below reuses existing FBX).
bpy.ops.wm.save_as_mainfile(filepath=str(out/'UnsteadyTelephoneStand.blend'))
# Export the artist source as physical grounded geometry; integration will preserve authored scale separately.
bpy.ops.object.select_all(action='DESELECT');stand.select_set(True);bpy.context.view_layer.objects.active=stand
bpy.ops.export_scene.fbx(filepath=str(out/'UnsteadyTelephoneStand.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_anim=False,path_mode='COPY',embed_textures=True)
# Use the actual, approved phone asset. Its existing legacy prop in disconnected-room is a separate
# named object. No new telephone is generated; preserve the real authored location and yaw.
before=set(bpy.data.objects);bpy.ops.import_scene.fbx(filepath=str(shared/'RotaryTelephone/Model.fbx'))
phones=[o for o in bpy.data.objects if o not in before and o.type=='MESH'];assert phones
phoneMat,phoneImages=atlas_mat('Reused approved rotary phone',shared/'RotaryTelephone/PhoneAlbedo.png',shared/'RotaryTelephone/PhoneSurface.png',(1,1,1))
vts=[]
for ob in phones:
    mw=ob.matrix_world.copy()
    ob.parent=None;ob.matrix_world=mw
    ob.data.materials.clear();ob.data.materials.append(phoneMat)
    bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);bpy.context.view_layer.objects.active=ob
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    vts += [v.co.copy() for v in ob.data.vertices]
phoneLo=[min(x[i] for x in vts) for i in range(3)];phoneHi=[max(x[i] for x in vts) for i in range(3)]
assert abs(phoneLo[2]+.001)<.002,(phoneLo,phoneHi)
# Actual stand yaw 9 degrees and existing telephone yaw 135 degrees around Unity Y.
stand.rotation_euler[2]=math.radians(9)
for ob in phones:ob.rotation_euler[2]=math.radians(135);ob.location=(0,0,.57)
stats={'stand':{'triangles':len(stand.data.loop_triangles),'xyzBounds':[[min(v.co[i] for v in stand.data.vertices),max(v.co[i] for v in stand.data.vertices)] for i in range(3)]},'approvedPhoneBoundsBlender':[phoneLo,phoneHi],'authoredUnity':{'standPos':[3.7,.28,2.65],'standScale':[.92,.56,.66],'standYaw':9,'phonePos':[3.7,.57,2.65],'phoneYaw':135,'topSurface':.569,'minPhoneWorldY':.57+phoneLo[2]}}
(out/'stand-stats.json').write_text(json.dumps(stats,indent=2),encoding='utf8')
# Real Blender review; original phone visibly seated on the proposed new stand.
def plain(n,c,rough=.85):
    m=bpy.data.materials.new(n);m.use_nodes=True;p=m.node_tree.nodes['Principled BSDF'];p.inputs['Base Color'].default_value=(*c,1);p.inputs['Roughness'].default_value=rough;return m
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.002));o=bpy.context.object;o.data.materials.append(plain('Review only charcoal floor',(.085,.091,.092)))
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=14;scene.cycles.use_denoising=True
scene.render.threads_mode='FIXED';scene.render.threads=2;scene.render.resolution_x=900;scene.render.resolution_y=820;scene.render.resolution_percentage=100
world=bpy.data.worlds.new('Muted room');scene.world=world;world.use_nodes=True;world.node_tree.nodes['Background'].inputs['Color'].default_value=(.24,.26,.27,1);world.node_tree.nodes['Background'].inputs['Strength'].default_value=.4
def lamp(pos,e,c,size):
    bpy.ops.object.light_add(type='AREA',location=pos);o=bpy.context.object;o.data.energy=e;o.data.color=c;o.data.size=size;o.rotation_euler=(Vector((0,.03,.35))-o.location).to_track_quat('-Z','Y').to_euler()
lamp((1.6,2.9,3.0),270,(1,.82,.65),2.6);lamp((-2.0,1.8,2.5),200,(.65,.83,1),2.4);lamp((0,-2.5,2.4),240,(.87,.91,1),2.2)
bpy.ops.object.camera_add();cam=bpy.context.object;scene.camera=cam;cam.data.type='ORTHO'
for n,pos,scale in [('TelephoneStand_34',(2.2,3.8,1.85),1.55),('TelephoneStand_52',(-.4,2.8,.38+math.hypot(.4,2.8)*math.tan(math.radians(52))),1.56)]:
    cam.location=pos;cam.rotation_euler=(Vector((0,0,.38))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=scale
    scene.render.filepath=str(out/(n+'.png'));bpy.ops.render.render(write_still=True)
print('COMPLETE',stats)
