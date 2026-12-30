import bpy, math, sys, os, random, json
from mathutils import Vector
import numpy as np
from math import sin,cos,pi
out=sys.argv[sys.argv.index('--')+1]
os.makedirs(out,exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
exec(open(os.path.join(out,'helpers.py'),encoding='utf-8').read())
metal=mat('FP_Laundry_OxidisedFrame',(.26,.29,.26),.65,.55,'paint')
steel=mat('FP_Laundry_Steel',(.36,.34,.30),.56,.65,'bare')
rubber=mat('FP_Laundry_WornRubber',(.075,.067,.058),.91,0,'bare')
wood=mat('FP_Laundry_ClothespegWood',(.40,.27,.12),.86,0,'wood')
# Physical textile image maps with repeatable woven warp/weft and subtle accumulated discoloration.
def fabric(name,col,kind):
    N=512;x,y=np.meshgrid(np.linspace(0,1,N),np.linspace(0,1,N));randoms=rng.random((N,N));small=rng.random((32,32));small=np.repeat(np.repeat(small,16,axis=0),16,axis=1)
    weave=.89+.041*np.sin(2*pi*x*146)+.033*np.sin(2*pi*y*156)+.026*randoms+.05*small
    stains=(.95-.17*np.exp(-((x-.22)**2/.034+(y-.72)**2/.031))-.075*np.exp(-((x-.84)**2/.027+(y-.15)**2/.024)))
    data=np.zeros((N,N,4),dtype=np.float32);data[:,:,:3]=np.array(col)*weave[:,:,None]*stains[:,:,None];data[:,:,3]=1
    if kind=='stripe':
        band=(abs(x-.17)<.019)|(abs(x-.22)<.008)|(abs(x-.78)<.008)|(abs(x-.83)<.019)
        data[band,:3]*=np.array([.56,.72,.72])
    if kind=='check':
        band=((abs((x*7)%1-.5)<.065)|(abs((y*9)%1-.5)<.055))
        data[band,:3]*=np.array([.66,.73,.75])
    hem=(x<.012)|(x>.988)|(y<.014)|(y>.986);data[hem,:3]*=.81
    im=bpy.data.images.new(name,N,N);im.pixels.foreach_set(data.ravel());im.filepath_raw=os.path.join(out,name+'.png');im.file_format='PNG';im.save();im.pack()
    m=bpy.data.materials.new(name);m.diffuse_color=(*col,1);m.use_nodes=True;nt=m.node_tree;p=next((x for x in nt.nodes if x.type=='BSDF_PRINCIPLED'),None) or nt.nodes.new('ShaderNodeBsdfPrincipled');q=next((x for x in nt.nodes if x.type=='OUTPUT_MATERIAL'),None) or nt.nodes.new('ShaderNodeOutputMaterial');nt.links.new(p.outputs['BSDF'],q.inputs['Surface']);p.inputs['Roughness'].default_value=.92
    tex=nt.nodes.new('ShaderNodeTexImage');tex.image=im;nt.links.new(tex.outputs['Color'],p.inputs['Base Color'])
    return m
fabricA=fabric('FP_Laundry_FadedCreamSheet',(.57,.53,.42),'stripe')
fabricB=fabric('FP_Laundry_CheckTowel',(.39,.48,.44),'check')
fabricC=fabric('FP_Laundry_ThreadbareGreen',(.30,.39,.30),'plain')
fabricD=fabric('FP_Laundry_AshBlueLinen',(.35,.40,.45),'stripe')
# Slightly bent tubular portable rack with grounded front/back legs and plausible bolted bracing.
for side in (-1,1):
    x=side*.90
    tube('Oval foot rail',[(x,-.325,.024),(x,-.10,.038),(x,.15,.035),(x,.322,.024)],.024,metal)
    for y in (-.325,.322):
        box('Worn rubber foot',(x,y,.024),(.068,.065,.048),rubber,.008)
    tube('Bow buckled upright',[(x,.02,.045),(x-side*.016,.03,.43),(x+side*.012,.025,.91),(x-side*.012,.02,1.42 if side>0 else 1.52),(x-side*.061,.01,1.525 if side>0 else 1.58)],.029,metal)
    for y in (-.27,.27):tube('Folding side brace',[(x,y,.063),(x-side*.003,y*.55,.18),(x-side*.015,.028,.52)],.014,steel)
    cyl('Pivot bolt',(x-side*.013,.025,.49),.022,.035,steel,'x',16)
# Cross rail is bowed by memory, not melted: slightly curved center, declining to one end.
def rail(x):
    t=(x+.84)/1.68
    return 1.575-.055*t-.105*sin(pi*t)
tube('Bent upper towel rail',[(-.84,.01,rail(-.84)),(-.53,.014,rail(-.53)),(0,.028,rail(0)),(.52,.018,rail(.52)),(.84,.01,rail(.84))],.022,metal)
for x in (-.831,.831):
    cyl('Upper rail joined sleeve',(x,.01,rail(x)),.031,.066,metal,'x',16)
# Sagging secondary drying line behind the cloth, restrained not outside original depth.
# Textile topology: two-dimensional tailored cloth surfaces, smooth gravity-driven vertical folds, weighted pinned top points and denser hems.
def cloth(name,cx,w,h,mat,phase,tilt,front,tear=False):
    nx=20;nz=30;vs=[];faces=[];uv=[]
    for j in range(nz+1):
        v=j/nz
        for i in range(nx+1):
            u=i/nx
            X=cx+(u-.5)*w
            # edges stay inside original silhouette, and two pinned shoulders on line create soft scallops.
            X+=(.013*sin(pi*u)*sin(v*pi*.90)*cos(v*pi+phase)+.013*(v**1.5)*sin(phase))
            pinSag=.026*(1-abs(2*u-1))*max(0,1-v*4)
            lower=.026*sin(3*pi*u+phase)*(v**2)
            if tear: lower+=.026*max(0,1-abs(u-.79)*14)*v**8
            Z=rail(cx+(u-.5)*w)-.037-h*v-pinSag+lower
            Y=front+.024*(1-v)+(.012+.026*v)*sin(5*pi*u+phase+.55*v)+.023*sin(2*pi*u+phase)*(v**1.3)+tilt*v
            vs.append((X,Y,Z));uv.append((u,1-v))
    for j in range(nz):
        for i in range(nx):
            q=j*(nx+1)+i;faces.append((q,q+1,q+nx+2,q+nx+1))
    me=bpy.data.meshes.new(name);me.from_pydata(vs,[],faces);me.update();o=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(o);me.materials.append(mat)
    layer=me.uv_layers.new(name='ClothPattern')
    for f in me.polygons:
        f.use_smooth=True
        for li in f.loop_indices:layer.data[li].uv=uv[me.loops[li].vertex_index]
    md=o.modifiers.new('Woven cloth thickness','SOLIDIFY');md.thickness=.0024;md.offset=0
    # Hem stitches as discreet closed edge tape, not floating.
    def vert(j,i):return vs[j*(nx+1)+i]
    for f in (.18,.82):
        x=cx+(f-.5)*w;z=rail(x)-.025
        # paired wooden jaws and visible central clip spring
        for dy in (-.009,.009):
            peg=box('Wooden spring clothespeg',(x,front+.024+dy,z+.016),(.025,.013,.078),wood,.003)
            peg.rotation_euler.x=.09*(-1 if dy<0 else 1)
        cyl('Clothespeg steel spring',(x,front+.024,z+.024),.007,.028,steel,'x',12)
    return o
cloth('Old linen hand towel',-.64,.36,.78,fabricA,.30,.015,-.026)
cloth('Faded checked cotton',-.23,.41,.91,fabricB,1.25,-.020,-.022)
cloth('Stretched green towel',.22,.42,1.02,fabricC,2.1,.01,-.025,True)
cloth('Blue grey napkin',.65,.32,.70,fabricD,3.3,-.016,-.024)
# Consolidate into single mesh while retaining authored cloth UV patterns. Convert curves first.
for o in list(bpy.context.scene.objects):
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
    if o.type=='CURVE':bpy.ops.object.convert(target='MESH');o=bpy.context.object
    for m in list(o.modifiers):bpy.ops.object.modifier_apply(modifier=m.name)
    if not any(l.name=='ClothPattern' for l in o.data.uv_layers):
        bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=1.15,island_margin=.008);bpy.ops.object.mode_set(mode='OBJECT')
        o.data.uv_layers.active.name='ClothPattern'
bpy.ops.object.select_all(action='SELECT');bpy.context.view_layer.objects.active=next(o for o in bpy.context.scene.objects if o.type=='MESH');bpy.ops.object.join();o=bpy.context.object;o.name='LaundryFrame';o.data.name='LaundryFrame';bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR');bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
bounds=[[min((o.matrix_world@v.co)[i] for v in o.data.vertices),max((o.matrix_world@v.co)[i] for v in o.data.vertices)] for i in range(3)]
o.data.calc_loop_triangles();report={'bounds':bounds,'triangles':len(o.data.loop_triangles),'materials':[m.name for m in o.data.materials],'uv_layers':[l.name for l in o.data.uv_layers]}
open(os.path.join(out,'audit.json'),'w').write(json.dumps(report,indent=2))
bpy.ops.export_scene.fbx(filepath=os.path.join(out,'LaundryFrame.fbx'),use_selection=True,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',path_mode='COPY',embed_textures=False,add_leaf_bones=False)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'LaundryFrame.blend'))
# Grounded studio visual review.
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.0005));g=bpy.context.object;g.name='Preview ground';m=bpy.data.materials.new('Studio');m.diffuse_color=(.17,.15,.125,1);g.data.materials.append(m)
bpy.context.scene.world.color=(.22,.22,.22)
def area(n,p,e,s,col):
    bpy.ops.object.light_add(type='AREA',location=p);l=bpy.context.object;l.name=n;l.data.energy=e;l.data.shape='DISK';l.data.size=s;l.data.color=col;l.rotation_euler=(Vector((0,0,.8))-l.location).to_track_quat('-Z','Y').to_euler()
area('Key',(-4,-5,6),720,5,(1,.89,.73));area('Fill',(3,3,4),350,3,(.76,.86,1))
bpy.ops.object.camera_add();cam=bpy.context.object;bpy.context.scene.camera=cam;cam.data.type='ORTHO';cam.data.ortho_scale=2.70
sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=20;sc.cycles.use_denoising=True;sc.render.threads_mode='FIXED';sc.render.threads=2;sc.render.resolution_x=960;sc.render.resolution_y=720;sc.render.resolution_percentage=100
for name,az,el in [('LaundryFrame_ThreeQuarter',-66,23),('LaundryFrame_Game52',-72,52)]:
    a=math.radians(az);e=math.radians(el);target=Vector((0,0,.8));cam.location=target+Vector((cos(a)*cos(e),sin(a)*cos(e),sin(e)))*6;cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();sc.render.filepath=os.path.join(out,name+'.png');bpy.ops.render.render(write_still=True)
print('FP_LAUNDRY',json.dumps(report))
