"""Original aged low bookshelf; preserved legacy dimensions & top support plane at .89m."""
import bpy, math, random, numpy as np, os, json
from mathutils import Vector, Matrix
from math import sin, cos, pi
random.seed(1102)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
root=os.path.abspath(os.path.join(os.path.dirname(__file__),'../../..'))
dst=os.path.join(root,'Assets','_Game','Resources','ChildhoodIFurniture','KenneyLowBookcase')
prev=os.path.join(root,'Previews')
N=1024; W=N//4; H=N//2
rng=np.random.default_rng(1081);v,u=np.mgrid[0:H,0:W];x=u/W;y=v/H
alb=np.ones((N,N,4),np.float32);surf=np.ones_like(alb)
# stained pine, shadows/edge, old paper, faded russet cloth, green cloth, slate cloth, ochre leather, aged gold print
colors=[(.30,.185,.092),(.17,.085,.044),(.66,.53,.35),(.29,.085,.064),(.12,.22,.16),(.105,.17,.255),(.44,.28,.105),(.57,.40,.19)]
rough=[.58,.65,.82,.86,.88,.84,.68,.45];metal=[0,0,0,0,0,0,0,.26]
for k,b in enumerate(colors):
    noise=rng.random((H,W))-.5
    warp=np.sin(y*12)*.11+np.sin(y*32+x*13)*.045
    grain=.035*np.sin((x*25+warp*3)*2*pi)+.013*np.sin((x*75+warp*5)*2*pi)
    broad=.024*np.sin(x*13+y*8)*np.cos(y*25-x*7)+.018*np.sin(x*37-y*5)
    val=noise*.065+broad
    if k in (0,1):val+=grain
    if k==2:val+=.018*np.sin(x*285*pi)+.023*np.sin(y*175*pi)
    if k in (3,4,5,6):val+=.022*np.sin(x*180*pi)*np.sin(y*220*pi)
    rgb=np.clip(np.array(b)[None,None,:]*(1+val[:,:,None]*3),0,1)
    if k in (3,4,5,6):
        # scuffed crowns and lower edges, cloth fading
        mask=.10*np.exp(-((y-.06)/.055)**2)+.07*np.exp(-((y-.94)/.06)**2)
        rgb=rgb*(1-mask[:,:,None])+np.array([.31,.24,.14])*mask[:,:,None]
    for j in range(20 if k in (0,3,4,5,6) else 8):
        sx=int(rng.integers(10,W-10));sy=int(rng.integers(10,H-18));ln=int(rng.integers(3,14))
        for t in range(ln):rgb[sy+t,sx+int(t*.2)]*=rng.uniform(.72,.93)
    r=k//4;c=k%4;alb[r*H:(r+1)*H,c*W:(c+1)*W,:3]=rgb
    surf[r*H:(r+1)*H,c*W:(c+1)*W,:3]=metal[k]
    surf[r*H:(r+1)*H,c*W:(c+1)*W,3]=np.clip(1-rough[k]+noise*.03,0,1)
def image(n,data,linear=False):
    im=bpy.data.images.new(n,width=N,height=N,alpha=True)
    im.colorspace_settings.name='Non-Color' if linear else 'sRGB';im.pixels.foreach_set(data.flatten());im.filepath_raw=os.path.join(dst,n+'.png');im.file_format='PNG';im.save();return im
a=image('LowBookcaseAlbedo',alb);s=image('LowBookcaseSurface',surf,True)
m=bpy.data.materials.new('FPR_KenneyLowBookcase');m.use_nodes=True;n=m.node_tree.nodes;l=m.node_tree.links
bs=next((x for x in n if x.type=='BSDF_PRINCIPLED'),None) or n.new('ShaderNodeBsdfPrincipled');out=next((x for x in n if x.type=='OUTPUT_MATERIAL'),None) or n.new('ShaderNodeOutputMaterial')
l.new(bs.outputs[0],out.inputs['Surface']);tx=n.new('ShaderNodeTexImage');tx.image=a;l.new(tx.outputs['Color'],bs.inputs['Base Color'])
tsx=n.new('ShaderNodeTexImage');tsx.image=s;sep=n.new('ShaderNodeSeparateColor');l.new(tsx.outputs['Color'],sep.inputs[0]);l.new(sep.outputs[0],bs.inputs['Metallic'])
inv=n.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;l.new(tsx.outputs['Alpha'],inv.inputs[1]);l.new(inv.outputs[0],bs.inputs['Roughness'])
objs=[]
def finish(o,tile,b=0,rotuv=False):
    if b:
        bpy.context.view_layer.objects.active=o;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
        mod=o.modifiers.new('Soft worn edges','BEVEL');mod.width=b;mod.segments=2 if b>=.004 else 1;bpy.ops.object.modifier_apply(modifier=mod.name)
        mod=o.modifiers.new('Weighted normals','WEIGHTED_NORMAL');mod.keep_sharp=True;bpy.ops.object.modifier_apply(modifier=mod.name)
    if not o.data.uv_layers:o.data.uv_layers.new(name='UVMap')
    o.data.uv_layers.active.name='UVMap'
    for loop in o.data.uv_layers.active.data:
        x,y=loop.uv
        if rotuv:x,y=y,x
        loop.uv=((tile%4+.035+.93*x)/4,(tile//4+.025+.95*y)/2)
    o.data.materials.append(m);objs.append(o);return o
def cube(n,p,d,tile,b=.004,rotuv=False):
    bpy.ops.mesh.primitive_cube_add(size=1,location=p);o=bpy.context.object;o.name=n;o.dimensions=d;return finish(o,tile,b,rotuv)
# Low bookshelf, real top .89 support plane; +Y frontage.
WID=.89;DEP=.55625;HGT=.89
# four solid joinery posts, side panels, low plinth. Cabinet under top and side panels.
for sx in [-1,1]:
    for sy in [-1,1]:
        cube('Solid corner post',(sx*.407,sy*.238,.430),(.066,.065,.86),0,.009)
    cube('Open side upper rail',(sx*.407,0,.785),(.055,.435,.048),0,.006)
    cube('Open side middle rail',(sx*.407,0,.507),(.048,.430,.050),0,.006)
    cube('Open side lower rail',(sx*.407,0,.221),(.048,.430,.052),0,.006)
    cube('Foot shoe',(sx*.407,.238,.035),(.070,.072,.07),1,.010)
    cube('Rear foot',(sx*.407,-.238,.035),(.070,.072,.07),1,.010)
# Rear open, two narrow structural rails only (legacy open shelf).
for z in [.221,.507,.785]:
    cube('Open rear rail',(0,-.238,z),(.772,.045,.045),1,.006)
# heavy flat top, rounded lip with no decor so authored props remain supported
cube('Flat load bearing top',(0,0,.859),(WID,DEP,.062),0,.011,True)
cube('Top lower molding',(0,.231,.816),(.808,.077,.034),1,.007,True)
# Two open compartments below top; no props on top.
cube('Lower solid shelf',(0,0,.221),(.774,.483,.056),0,.006,True)
cube('Shelf edge bevel',(0,.241,.221),(.774,.034,.057),0,.005,True)
cube('Mid shelf',(0,0,.507),(.774,.483,.049),0,.006,True)
cube('Mid shelf edge',(0,.243,.507),(.774,.036,.049),0,.005,True)
cube('Lower front toe rail',(0,.215,.145),(.775,.045,.089),1,.006,True)
# real books as compact repeated joined mesh components. Spin axes to lean and vary.
def book(n,cx,cy,base,w,d,h,k,lean=0,flat=False):
    # local object center x 0, y 0, z h/2. Rotated about bottom center.
    parts=[]
    def part(name,p,dims,tile,b):
        o=cube(n+' '+name,p,dims,tile,b);parts.append(o);return o
    part('aged page block',(0,-.002,h/2),(w-.005,d-.007,h-.007),2,.0014)
    for sx in [-1,1]:
        part('cloth cover',(sx*(w/2-.002),0,h/2),(.0038,d,h),k,.0011)
    part('rounded cloth spine',(0,d/2-.002,h/2),(w,.009,h+.001),k,.0028)
    # printed/authentic bands on spines, subtle variations, no real titles
    if k!=5 and h>.155:
        for zz in ([.14,.79] if k in (3,6) else [.22,.68]):
            part('faded gilt rule',(0,d/2+.0025,h*zz),(max(.012,w-.011),.0014,.0020),7,.0004)
        if k==3 and w>.043:
            part('faded title block',(0,d/2+.0026,h*.61),(w*.48,.0011,.024),7,.0005)
    rot=Matrix.Rotation(math.radians(lean),4,'Y')
    if flat:rot=Matrix.Rotation(math.radians(90),4,'Y')
    for o in parts:
        o.matrix_world=Matrix.Translation((cx,cy,base))@rot@o.matrix_world
# Lower shelf: one row of seven variable-sized books, aimed +Y, and two laid-flat books
bottom=.249;mid=.5315
books=[
(-.343,.078,.050,.185,.223,3,0),
(-.289,.071,.047,.193,.204,4,0),
(-.239,.072,.040,.213,.232,5,0),
(-.192,.076,.047,.171,.188,6,0),
(-.138,.064,.043,.202,.220,3,0),
(-.090,.078,.043,.192,.209,4,0),
(-.036,.068,.035,.178,.170,5,5)]
for i,(x,y,w,d,h,k,angle) in enumerate(books):book('Lower volume '+str(i),x,y,bottom,w,d,h,k,angle)
# Horizontal books are modeled directly with covers and page block, safely on shelf.
def stack(n,cx,cy,z,w,d,h,k,yaw=0):
    parts=[]
    for name,p,dd,tile,b in [
        ('paper block',(0,0,h/2),(w-.007,d-.006,h-.006),2,.0015),
        ('bottom cover',(0,0,.002),(w,d,.004),k,.0012),
        ('top cover',(0,0,h-.002),(w,d,.004),k,.0012),
        ('spine',(0,d/2-.002,h/2),(w,.009,h),k,.0020)]:
        o=cube(n+' '+name,p,dd,tile,b);parts.append(o)
    transform=Matrix.Translation((cx,cy,z))@Matrix.Rotation(math.radians(yaw),4,'Z')
    for o in parts:o.matrix_world=transform@o.matrix_world
stack('Lower flat atlas',.205,.045,bottom,.243,.182,.047,6,-5)
stack('Lower flat green novel',.206,.053,bottom+.047,.206,.167,.037,4,6)
stack('Lower thin red story',.191,.046,bottom+.084,.198,.150,.025,3,-8)
# Upper shelf: books arranged in two uneven groups with generous gaps and tilted single book.
upper=[
(-.336,.071,.059,.212,.242,5,0),
(-.272,.080,.054,.184,.221,3,0),
(-.212,.067,.048,.207,.238,4,0),
(-.156,.062,.047,.196,.183,6,0),
(-.103,.068,.039,.193,.206,4,0),
(.053,.081,.043,.193,.201,3,-7),
(.124,.067,.043,.202,.232,6,0),
(.175,.071,.049,.186,.249,5,0),
(.229,.078,.047,.202,.213,4,0),
(.282,.061,.041,.180,.228,3,0),
(.328,.072,.037,.191,.184,6,0)]
for i,(x,y,w,d,h,k,angle) in enumerate(upper):book('Upper volume '+str(i),x,y,mid,w,d,h,k,angle)
# Join one mesh, material, geometry-only.
bpy.ops.object.select_all(action='DESELECT')
for o in objs:o.select_set(True)
bpy.context.view_layer.objects.active=objs[0];bpy.ops.object.join();o=bpy.context.object;o.name='KenneyLowBookcase';bpy.ops.object.origin_set(type='ORIGIN_CURSOR',center='MEDIAN')
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
o.data.calc_loop_triangles();coords=[o.matrix_world@v.co for v in o.data.vertices];bounds=[[min(v[i] for v in coords),max(v[i] for v in coords)] for i in range(3)]
stats={'vertices':len(o.data.vertices),'triangles':len(o.data.loop_triangles),'bounds_xyz':bounds,'facade_direction':'+Y Blender (legacy symmetric)','top_plane_z':.89}
with open(os.path.join(prev,'stats.json'),'w') as f:json.dump(stats,f,indent=2)
bpy.ops.export_scene.fbx(filepath=os.path.join(dst,'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_anim=False,path_mode='RELATIVE')
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(os.path.dirname(__file__),'KenneyLowBookcase.blend'))
# Preview stage is not exported.
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.003));floor=bpy.context.object
fm=bpy.data.materials.new('Preview studio only');fm.use_nodes=True;fb=next((x for x in fm.node_tree.nodes if x.type=='BSDF_PRINCIPLED'),None) or fm.node_tree.nodes.new('ShaderNodeBsdfPrincipled');fo=next((x for x in fm.node_tree.nodes if x.type=='OUTPUT_MATERIAL'),None) or fm.node_tree.nodes.new('ShaderNodeOutputMaterial');fm.node_tree.links.new(fb.outputs[0],fo.inputs['Surface']);fb.inputs['Base Color'].default_value=(.105,.12,.128,1);floor.data.materials.append(fm)
sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=20;sc.cycles.use_denoising=True;sc.render.threads_mode='FIXED';sc.render.threads=2;sc.render.resolution_x=600;sc.render.resolution_y=600;sc.render.resolution_percentage=100;sc.world.color=(.18,.19,.2)
def area(n,p,e,c,size):
    bpy.ops.object.light_add(type='AREA',location=p);o=bpy.context.object;o.name=n;o.data.energy=e;o.data.color=c;o.data.shape='DISK';o.data.size=size;o.rotation_euler=(Vector((0,0,.46))-o.location).to_track_quat('-Z','Y').to_euler()
area('Soft cool window',(-1.3,1.8,2.1),135,(.78,.87,1),1.6);area('Warm side fill',(1.4,1.1,1.4),65,(1,.79,.6),1.35);area('Rim',(.5,-1.7,1.8),80,(.85,.9,1),1.5)
bpy.ops.object.camera_add();cam=bpy.context.object;sc.camera=cam;cam.data.type='ORTHO'
for n,p,scale in [('LowBookcase_34',(1.25,2.3,1.36),1.42),('LowBookcase_gameplay',(.45,2.,.43+math.tan(math.radians(52))*math.sqrt(.45**2+2**2)),1.44)]:
    cam.location=p;cam.rotation_euler=(Vector((0,0,.43))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=scale;sc.render.filepath=os.path.join(prev,n+'.png');bpy.ops.render.render(write_still=True)
print('MODEL_STATS',stats)
