import bpy, math, sys, os, random, json, re, shutil
from mathutils import Vector, Matrix, Quaternion
from math import sin,cos,pi
out=sys.argv[sys.argv.index('--')+1];os.makedirs(out,exist_ok=True)
root=r'C:\Users\papamxzhet\FamilyPortrait'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
# Reuse existing authored riser atlas and actual material characteristics, not the rectangular service shaft geometry.
source=os.path.join(root,'Assets/_Game/Resources/ChildhoodIServiceRiser')
for n in ('RiserAlbedo.png','RiserSurface.png'):shutil.copyfile(os.path.join(source,n),os.path.join(out,n))
mat=bpy.data.materials.new('FPR_ChildhoodIServiceRiser');mat.use_nodes=True;nt=mat.node_tree
p=next((x for x in nt.nodes if x.type=='BSDF_PRINCIPLED'),None) or nt.nodes.new('ShaderNodeBsdfPrincipled')
q=next((x for x in nt.nodes if x.type=='OUTPUT_MATERIAL'),None) or nt.nodes.new('ShaderNodeOutputMaterial')
nt.links.new(p.outputs['BSDF'],q.inputs['Surface'])
im=nt.nodes.new('ShaderNodeTexImage');im.image=bpy.data.images.load(os.path.join(out,'RiserAlbedo.png'));im.image.pack();nt.links.new(im.outputs['Color'],p.inputs['Base Color'])
su=nt.nodes.new('ShaderNodeTexImage');su.image=bpy.data.images.load(os.path.join(out,'RiserSurface.png'));su.image.colorspace_settings.name='Non-Color';su.image.pack();nt.links.new(su.outputs['Color'],p.inputs['Metallic'])
inv=nt.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;nt.links.new(su.outputs['Alpha'],inv.inputs[1]);nt.links.new(inv.outputs[0],p.inputs['Roughness'])
def atlas(k,u,v):return ((k%2+.025+.95*u)/2,(1-k//2+.025+.95*v)/2)
def planar_uv(o,k):
    me=o.data
    while me.uv_layers:me.uv_layers.remove(me.uv_layers[0])
    uv=me.uv_layers.new(name='SurfaceUV');mn=[min(v.co[i] for v in me.vertices) for i in range(3)];mx=[max(v.co[i] for v in me.vertices) for i in range(3)]
    for f in me.polygons:
        axis=max(range(3),key=lambda j:abs(f.normal[j]));a,b=[i for i in range(3) if i!=axis]
        for li in f.loop_indices:
            co=me.vertices[me.loops[li].vertex_index].co;aa=(co[a]-mn[a])/max(1e-8,mx[a]-mn[a]);bb=(co[b]-mn[b])/max(1e-8,mx[b]-mn[b]);uv.data[li].uv=atlas(k,aa,bb)
def box(n,loc,dimensions,k,b=.004):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.name=n;o.dimensions=dimensions
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    md=o.modifiers.new('Stamped edge','BEVEL');md.width=min(b,min(dimensions)*.32);md.segments=2
    bpy.ops.object.modifier_apply(modifier=md.name);o.data.materials.append(mat);planar_uv(o,k)
    return o
def cyl(n,loc,r,depth,k,axis='z',verts=16):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts,radius=r,depth=depth,location=loc)
    o=bpy.context.object;o.name=n
    if axis=='y':o.rotation_euler.x=pi/2
    if axis=='x':o.rotation_euler.y=pi/2
    bpy.ops.object.transform_apply(location=False,rotation=True,scale=True);o.data.materials.append(mat);planar_uv(o,k)
    return o
def pipe(n,pts,r,k):
    d=bpy.data.curves.new(n,'CURVE');d.dimensions='3D';d.resolution_u=4;d.bevel_depth=r;d.bevel_resolution=1;d.use_fill_caps=True
    s=d.splines.new('POLY');s.points.add(len(pts)-1)
    for p,v in zip(s.points,pts):p.co=(*v,1)
    o=bpy.data.objects.new(n,d);bpy.context.collection.objects.link(o);o.data.materials.append(mat)
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.convert(target='MESH');o=bpy.context.object;planar_uv(o,k)
    return o
# Existing source root: 5 boxes on floor-mounted sheet-steel plinths. Preserve face orientation +Y=Unity -Z.
# Physical louvers: dark recessed mouths with projecting folded top lips; continuous worn enclosure and actual hinges.
for i in range(5):
    x=-1.05+i*.53; h=[1.21,1.38,1.55,1.21,1.38][i]; bottom=.118; top=bottom+h
    col=[0,1,0,1,0][i]; sign=1 if i%2==0 else -1
    # cabinet depth .20m; slight irregular door inclinations remain inside original bounds, rather than disconnected sheets
    box('Mounted low plinth '+str(i),(x,-.083,.059),(.41,.19,.118),2,.008)
    box('Folded steel cabinet shell '+str(i),(x,-.071,bottom+h/2),(.46,.22,h),1,.012)
    box('Raised top seam '+str(i),(x,-.070,top-.009),(.466,.225,.025),col,.006)
    box('Shadowed door rebate '+str(i),(x,.045,bottom+h/2),(.421,.022,h-.077),2,.008)
    box('Pressed enamel access door '+str(i),(x,.062,bottom+h/2),(.407,.026,h-.095),col,.008)
    # double vertical folded seam, worn lower kick edge
    box('Bottom rolled door edge',(x,.079,bottom+.062),(.389,.012,.021),1,.003)
    # physically inset horizontal vent mouths visually continuous; lips taper toward edges
    for j in range(4):
        z=top-.205-j*.075
        box('Recess vent opening',(x,.078,z),(.273,.008,.035),2,.004)
        lip=box('Stamped louver lip',(x,.089,z+.008),(.278,.033,.021),col,.004);lip.rotation_euler.x=.34
    # two interlocking hinge knuckles at edge, vertical hinge pin and rivets
    for z in (bottom+.23,top-.22):
        hx=x-sign*.202
        box('Door hinge strap',(hx+sign*.024,.083,z),(.068,.015,.075),1,.003)
        cyl('Hinge barrel',(hx,.088,z),.016,.087,2)
        cyl('Hinge pin end',(hx,.088,z+.048),.011,.010,3)
        for t in (-1,1):cyl('Hinge rivet',(hx+sign*.039,.093,z+t*.023),.006,.005,3,'y',10)
    # grab handle with two grounded posts and bent rounded steel pull (not a painted strip).
    hx=x+sign*.135; z=bottom+h*.49
    box('Upper handle mounting block',(hx,.089,z+.066),(.035,.024,.027),2,.003)
    box('Lower handle mounting block',(hx,.089,z-.066),(.035,.024,.027),2,.003)
    pipe('Pressed steel pull handle',[(hx,.10,z-.066),(hx,.126,z-.057),(hx,.141,z-.041),(hx,.141,z+.041),(hx,.126,z+.057),(hx,.10,z+.066)],.0105,3)
    cyl('Slotted lock escutcheon',(hx,.086,z-.117),.015,.010,3,'y')
    box('Lock slot',(hx,.092,z-.117),(.006,.003,.013),2,.001)
    # institutional identification plate, number punched as minimal bars (no invented readable brand).
    box('Recessed identification plate',(x-sign*.079,.082,bottom+.235),(.111,.008,.066),3,.004)
    for u,w in ((-.027,.034),(.021,.039)):
        box('Worn identification line',(x-sign*.079+u,.087,bottom+.246), (w,.003,.009),2,.001)
    for u in (-.039,.039):
        cyl('Plate rivet',(x-sign*.079+u,.088,bottom+.218),.004,.003,1,'y',10)
    # Cable gland rises from the roof, connecting to real continuous conduit header.
    cx=x+.055
    cyl('Top conduit gland',(cx,-.087,top+.018),.030,.042,2)
    pipe('Header branch conduit',[(cx,-.087,top+.036),(cx,-.087,1.675),(cx,-.108,1.717)],.017,1)
    cyl('Header union',(cx,-.108,1.711),.025,.044,2)
# Shared pipe above cabinets, lower right return and individual grounded entry collars.
pipe('Continuous aged overhead service conduit',[(-1.26,-.109,1.30),(-1.26,-.109,1.62),(-1.22,-.109,1.70),(-1.14,-.109,1.72),(1.17,-.109,1.72),(1.25,-.109,1.68),(1.28,-.109,1.60),(1.28,-.109,.088)],.026,1)
for x,z in [(-1.26,1.48),(-.78,1.72),(.28,1.72),(1.28,1.39),(1.28,.45)]:
    if z==1.72:cyl('Conduit sleeve',(x,-.109,z),.034,.066,2,'x')
    else:cyl('Conduit sleeve',(x,-.109,z),.034,.066,2)
    box('Mounting saddle',(x,-.163,z),(.087,.028,.064),1,.005)
cyl('Ground sleeve',(1.28,-.109,.066),.040,.085,2)
# consolidate actual model and preserve source pivot at floor center
bpy.ops.object.select_all(action='SELECT');bpy.context.view_layer.objects.active=bpy.context.selected_objects[0];bpy.ops.object.join();o=bpy.context.object;o.name='ServiceShutters';o.data.name='ServiceShutters';bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR');bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
o.data.calc_loop_triangles()
report={'bounds':[[min(v.co[i] for v in o.data.vertices),max(v.co[i] for v in o.data.vertices)] for i in range(3)],'triangles':len(o.data.loop_triangles),'materials':[m.name for m in o.data.materials],'uv_layers':[l.name for l in o.data.uv_layers],'source_material':'Assets/_Game/Resources/ChildhoodIServiceRiser/FPR_ChildhoodIServiceRiser.mat','legacy_box_collider':{'center':[0,.35,0],'size':[2.62,.70,.34]},'rooms':{'ch2-landing':[-3.15,0,4.9,0,1.02],'ch2-static-archive':[-4.85,0,3.83,8,.95],'ch2-stretched-hall':[3,0,4.1,0,.8],'ch2-stretched-hall-shape':[2.55,0,4.1,0,.8]},'axis':'Blender (x,y,z) -> target Unity (x,z,-y)'}
open(os.path.join(out,'audit.json'),'w').write(json.dumps(report,indent=2))
bpy.ops.export_scene.fbx(filepath=os.path.join(out,'ServiceShutters.fbx'),use_selection=True,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',path_mode='COPY',embed_textures=False,add_leaf_bones=False)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'ServiceShutters.blend'))
# Grounded studio preview only: no extra wall/floor geometry exported.
bpy.ops.mesh.primitive_plane_add(size=100,location=(0,0,-.0005));g=bpy.context.object;gm=bpy.data.materials.new('Studio');gm.diffuse_color=(.17,.15,.125,1);g.data.materials.append(gm)
bpy.context.scene.world.color=(.22,.22,.22)
def area(n,p,e,s,col):
    bpy.ops.object.light_add(type='AREA',location=p);l=bpy.context.object;l.name=n;l.data.energy=e;l.data.shape='DISK';l.data.size=s;l.data.color=col;l.rotation_euler=(Vector((0,0,.9))-l.location).to_track_quat('-Z','Y').to_euler()
area('Key',(-3,4,5),550,4,(1,.89,.73));area('Fill',(3,3,3),260,3,(.76,.86,1))
bpy.ops.object.camera_add();cam=bpy.context.object;bpy.context.scene.camera=cam;cam.data.type='ORTHO';cam.data.ortho_scale=3.35
sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=16;sc.cycles.use_denoising=True;sc.render.threads_mode='FIXED';sc.render.threads=2;sc.render.resolution_x=1100;sc.render.resolution_y=820;sc.render.resolution_percentage=100
for name,az,el in [('ServiceShutters_ThreeQuarter',65,24),('ServiceShutters_Game52',75,52)]:
    a=math.radians(az);e=math.radians(el);target=Vector((0,0,.86));cam.location=target+Vector((cos(a)*cos(e),sin(a)*cos(e),sin(e)))*6;cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();sc.render.filepath=os.path.join(out,name+'.png');bpy.ops.render.render(write_still=True)
print('FP_SERVICE',json.dumps(report))