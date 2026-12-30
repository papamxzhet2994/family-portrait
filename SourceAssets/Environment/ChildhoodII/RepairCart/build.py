import bpy, math, os, sys, random, json
from mathutils import Vector
import numpy as np
from math import sin,cos,pi
out=sys.argv[sys.argv.index('--')+1]
os.makedirs(out,exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
rng=np.random.default_rng(128); random.seed(128)
materials={}
def mat(name, rgb, rough, metallic, style):
    n=512
    a=rng.random((n,n)); b=rng.random((n,n)); c=rng.random((32,32))
    c=np.repeat(np.repeat(c,16,axis=0),16,axis=1)
    v=(.79+.18*a+.10*c)
    if style=='wood':
        x,y=np.meshgrid(np.linspace(0,1,n),np.linspace(0,1,n))
        v=.77+.10*np.sin((x*94+.28*np.sin(y*12)+.14*c)*6.28)+.09*a+.08*c
    data=np.zeros((n,n,4),dtype=np.float32); data[:,:,:3]=v[:,:,None]*np.array(rgb);data[:,:,3]=1
    if style=='paint':
        chip=(a>.985)&(c>.58)
        data[chip,:3]=np.array([.22,.13,.076])*v[chip,None]
    if style=='bare':
        data[:,:,:3]*=(.83+.24*b[:,:,None])
    tex=bpy.data.images.new(name,n,n);tex.pixels.foreach_set(data.ravel());tex.filepath_raw=os.path.join(out,name+'.png');tex.file_format='PNG';tex.save();tex.pack()
    m=bpy.data.materials.new(name);m.diffuse_color=(*rgb,1);m.use_nodes=True;nt=m.node_tree;p=next((x for x in nt.nodes if x.type=='BSDF_PRINCIPLED'),None);p=p or nt.nodes.new('ShaderNodeBsdfPrincipled');output=next((x for x in nt.nodes if x.type=='OUTPUT_MATERIAL'),None);output=output or nt.nodes.new('ShaderNodeOutputMaterial');nt.links.new(p.outputs['BSDF'],output.inputs['Surface']);p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metallic
    t=nt.nodes.new('ShaderNodeTexImage');t.image=tex;nt.links.new(t.outputs['Color'],p.inputs['Base Color'])
    materials[name]=m;return m
paint=mat('FP_RepairCart_FadedSage',(.24,.34,.31),.72,.35,'paint')
wood=mat('FP_RepairCart_OiledPlywood',(.35,.22,.115),.83,0,'wood')
steel=mat('FP_RepairCart_OxidisedSteel',(.32,.33,.32),.58,.65,'bare')
rubber=mat('FP_RepairCart_Rubber',(.068,.063,.055),.93,0,'bare')
bakelite=mat('FP_RepairCart_Bakelite',(.17,.115,.08),.67,.04,'bare')
glass=mat('FP_RepairCart_CRTGlass',(.23,.31,.29),.23,.16,'bare')
copper=mat('FP_RepairCart_Copper',(.52,.245,.097),.51,.64,'bare')
board=mat('FP_RepairCart_Phenolic',(.285,.21,.115),.75,0,'bare')
paper=mat('FP_RepairCart_Paper',(.62,.54,.39),.91,0,'bare')
red=mat('FP_RepairCart_Oxblood',(.34,.08,.063),.72,.1,'paint')
def assign(o,n,m):
    o.name=n;o.data.materials.append(m);return o
def bevel(o,b=.004):
    mo=o.modifiers.new('Worn rounded edges','BEVEL');mo.width=b;mo.segments=2
    mo=o.modifiers.new('Split face normals','WEIGHTED_NORMAL');mo.keep_sharp=True
def box(n,loc,dims,m,b=.004,rot=0):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.scale=dims;o.rotation_euler.z=rot;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);assign(o,n,m);bevel(o,b);return o
def cyl(n,loc,r,h,m,axis='z',verts=24):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts,radius=r,depth=h,location=loc);o=bpy.context.object
    if axis=='x':o.rotation_euler.y=pi/2
    elif axis=='y':o.rotation_euler.x=pi/2
    assign(o,n,m);bevel(o,.0015)
    for f in o.data.polygons:f.use_smooth=len(f.vertices)==4
    return o
def tube(n,pts,r,m):
    d=bpy.data.curves.new(n,'CURVE');d.dimensions='3D';d.resolution_u=10;d.bevel_depth=r;d.bevel_resolution=2
    s=d.splines.new('BEZIER');s.bezier_points.add(len(pts)-1)
    for p,v in zip(s.bezier_points,pts):p.co=v;p.handle_left_type=p.handle_right_type='AUTO'
    o=bpy.data.objects.new(n,d);bpy.context.collection.objects.link(o);o.data.materials.append(m);return o
# Original width 1.4, depth .52, height .78 plus parts. Twisted rear uprights only millimetres.
for xi in (-1,1):
    for yi in (-1,1):
        x=xi*.60;y=yi*.188
        cyl('Caster rubber tyre',(x,y,.047),.047,.031,rubber,'y')
        cyl('Caster pressed steel hub',(x,y-.017,.047),.025,.004,steel,'y')
        cyl('Caster pin',(x,y-.021,.047),.006,.009,steel,'y',12)
        box('Caster swivel fork',(x,y,.101),(.062,.044,.048),steel,.008)
        tube('Buckled square-tube upright',[(x,y,.112),(x+xi*.009,y,.27),(x-xi*.006,y+yi*.006,.46),(x+xi*.006,y,.64)],.021,paint)
for z in (.19,.61):
    box('Tactile plywood tray',(0,0,z),(1.30,.478,.041),wood,.008)
    for y in (-.232,.232):
        box('Rolled enamel tray lip',(0,y,z+.03),(1.32,.018,.061),paint,.006)
    for x in (-.654,.654):
        box('Rolled short side lip',(x,0,z+.03),(.021,.46,.061),paint,.005)
# Upper drawer and bowed handle.
box('Shallow steel drawer housing',(-.25,0,.532),(.66,.38,.115),paint,.013)
box('Lipped drawer front',(-.25,-.200,.529),(.638,.031,.103),paint,.007)
tube('Bent nickel drawer pull',[(-.375,-.218,.536),(-.375,-.248,.52),(-.125,-.248,.52),(-.125,-.218,.536)],.008,steel)
for x in (-.52,.04):
    cyl('Drawer slotted rivet',(x,-.219,.529),.010,.007,steel,'y',12)
tube('Rounded push handle',[(.655,-.181,.588),(.683,-.181,.695),(.68,-.10,.731),(.68,.1,.731),(.682,.181,.69),(.655,.181,.588)],.016,steel)
# Ventilated, half open CRT repair chassis (copper coils and phenolic substrate).
box('Open television chassis',(-.33,.012,.671),(.55,.32,.052),steel,.008,-.055)
box('Phenolic service board',(-.33,.008,.705),(.51,.28,.015),board,.004,-.055)
for i in range(5):
    x=-.53+i*.093
    box('Large wound coil core',(x,.05,.741),(.046,.060,.057),bakelite,.006)
    for j in range(5):
        cyl('Copper winding',(x-.018+j*.009,.05,.74),.03,.006,copper,'x',16)
for x,y,h in [(-.48,-.076,.05),(-.36,-.09,.075),(-.25,-.07,.043)]:
    cyl('Old electrolytic capacitor',(x,y,.715+h*.5),.016,h,rubber)
    cyl('Crimped aluminium capacitor top',(x,y,.715+h),.015,.003,steel)
# Convex CRT face with rounded rectangular profile; funnel rings merge neck & screen.
def crt(n,center,ang=0):
    cx,cy,cz=center
    vs=[];fs=[];N=40
    rings=[(-.113,.173,.108,.015),(-.101,.175,.113,.013),(-.076,.170,.111,.004),(.015,.151,.093,.0),(.098,.067,.053,.0),(.163,.035,.034,.0),(.194,.027,.027,.0)]
    for y,rx,rz,bow in rings:
        for i in range(N):
            t=2*pi*i/N
            x=rx*math.copysign(abs(cos(t))**.45,cos(t));z=rz*math.copysign(abs(sin(t))**.45,sin(t))
            Y=y-bow*(1-((x/rx)**2+(z/rz)**2)/2)
            vs.append((cx+x*cos(ang)-Y*sin(ang),cy+x*sin(ang)+Y*cos(ang),cz+z))
    for j in range(len(rings)-1):
        for i in range(N):fs.append((j*N+i,j*N+(i+1)%N,(j+1)*N+(i+1)%N,(j+1)*N+i))
    fs.append(tuple(reversed(range(N))));fs.append(tuple(range((len(rings)-1)*N,len(rings)*N)))
    me=bpy.data.meshes.new(n);me.from_pydata(vs,[],fs);me.update();o=bpy.data.objects.new(n,me);bpy.context.collection.objects.link(o)
    for m in (bakelite,glass,steel):me.materials.append(m)
    for f in me.polygons:
        f.material_index=1 if f.index==len(fs)-2 or f.index<N else (2 if f.index<2*N else 0);f.use_smooth=f.index<len(fs)-2
    bevel(o,.002)
    return o
# CRT lies horizontally on lower shelf to read in full model, top detached dark curved panel tilted toward viewer.
crt('Recovered CRT with tapered funnel',(.20,-.017,.347),-.10)
box('Crumpled service rag',(-.37,.03,.245),(.25,.22,.049),paper,.022,.18)
for x in (-.50,-.22):
    tube('Rag crease',[(x,-.05,.271),(x+.035,.015,.282),(x+.08,.08,.27)],.005,paper)
# top faceplate and tool grouping, deliberately clear at game distance.
box('Detached CRT surround',(.24,-.018,.684),(.43,.29,.061),bakelite,.019,-.12)
box('Reclaimed curved green glass',(.24,-.022,.721),(.367,.237,.035),glass,.017,-.12)
tube('Hairline crack in old panel',[(.11,-.11,.738),(.18,-.045,.739),(.15,.021,.739),(.24,.089,.738)],.0018,steel)
for x,y,a in [(.49,.11,.45),(.48,-.117,-.37)]:
    dx=.095*cos(a);dy=.095*sin(a)
    tube('Screwdriver steel shaft',[(x,y,.668),(x+dx,y+dy,.668)],.005,steel)
    tube('Worn red screwdriver handle',[(x-.065*cos(a),y-.065*sin(a),.668),(x,y,.668)],.011,red)
# coiled cable with loose, snagged tail within old extents
tube('Frayed television lead',[(.40,.08,.73),(.53,.15,.665),(.57,.177,.48),(.49,.195,.27),(.63,.21,.08),(.81,.25,.016),(1.02,.37,.012),(1.17,.49,.014)],.009,rubber)
box('Old plug',(1.18,.49,.022),(.065,.037,.031),bakelite,.008,.20)
# convert curves and apply modifiers, unwrap all meshes, consolidate by material to reduce draw calls
for o in list(bpy.context.scene.objects):
    bpy.context.view_layer.objects.active=o;o.select_set(True)
    if o.type=='CURVE':bpy.ops.object.convert(target='MESH');o=bpy.context.object
    for m in list(o.modifiers):bpy.ops.object.modifier_apply(modifier=m.name)
    bpy.ops.object.select_all(action='DESELECT')
for o in [o for o in bpy.context.scene.objects if o.type=='MESH']:
    bpy.context.view_layer.objects.active=o;o.select_set(True);bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=1.15,island_margin=.008);bpy.ops.object.mode_set(mode='OBJECT');o.select_set(False)
# join objects into one draw-call-per-material mesh (FBX material slots retain descriptive names)
bpy.ops.object.select_all(action='SELECT');bpy.context.view_layer.objects.active=next(o for o in bpy.context.scene.objects if o.type=='MESH');bpy.ops.object.join();o=bpy.context.object;o.name='RepairCart';o.data.name='RepairCart';bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR');bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
bounds=[[min((o.matrix_world@v.co)[i] for v in o.data.vertices),max((o.matrix_world@v.co)[i] for v in o.data.vertices)] for i in range(3)]
o.data.calc_loop_triangles();report={'bounds_blender_x_depth_z':bounds,'triangles':len(o.data.loop_triangles),'vertices':len(o.data.vertices),'materials':[m.name for m in o.data.materials],'uv_layers':len(o.data.uv_layers)}
with open(os.path.join(out,'audit.json'),'w') as f:json.dump(report,f,indent=2)
bpy.ops.export_scene.fbx(filepath=os.path.join(out,'RepairCart.fbx'),use_selection=True,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',path_mode='COPY',embed_textures=False,add_leaf_bones=False)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'RepairCart.blend'))
# Grounded neutral studio previews; no pedestal.
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.0005));g=bpy.context.object;g.name='Preview ground';m=bpy.data.materials.new('Studio');m.diffuse_color=(.17,.15,.125,1);g.data.materials.append(m)
world=bpy.context.scene.world;world.color=(.22,.22,.22)
def area(n,p,e,s,col):
    bpy.ops.object.light_add(type='AREA',location=p);l=bpy.context.object;l.name=n;l.data.energy=e;l.data.shape='DISK';l.data.size=s;l.data.color=col;l.rotation_euler=(Vector((0,0,.4))-l.location).to_track_quat('-Z','Y').to_euler()
area('Key',(-3,-4,5),430,4,(1,.89,.73));area('Fill',(2,1.5,3),260,3,(.76,.86,1))
bpy.ops.object.camera_add();cam=bpy.context.object;bpy.context.scene.camera=cam;cam.data.type='ORTHO';cam.data.ortho_scale=2.58
sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=24;sc.cycles.use_denoising=True;sc.render.threads_mode='FIXED';sc.render.threads=2;sc.render.resolution_x=960;sc.render.resolution_y=720;sc.render.resolution_percentage=100
for name,az,el in [('RepairCart_ThreeQuarter',-55,27),('RepairCart_Game52',-68,52)]:
    a=math.radians(az);e=math.radians(el);target=Vector((.22,.06,.36));cam.location=target+Vector((cos(a)*cos(e),sin(a)*cos(e),sin(e)))*5;cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();sc.render.filepath=os.path.join(out,name+'.png');bpy.ops.render.render(write_still=True)
print('FP_REPAIR_CART',report)
