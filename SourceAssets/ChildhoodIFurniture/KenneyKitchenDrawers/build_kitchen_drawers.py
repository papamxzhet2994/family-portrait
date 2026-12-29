"""Original 3-drawer vintage kitchen cabinet. Front +Y in Blender, matching original Kenney FBX."""
import bpy, math, numpy as np, os, json
from mathutils import Vector
from math import sin, cos, pi
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
root=os.path.abspath(os.path.join(os.path.dirname(__file__),'../../..'))
dst=os.path.join(root,'Assets','_Game','Resources','ChildhoodIFurniture','KenneyKitchenDrawers')
prev=os.path.join(root,'Previews')
N=1024; W=N//4; H=N//2
rng=np.random.default_rng(1281); v,u=np.mgrid[0:H,0:W];x=u/W;y=v/H
albedo=np.ones((N,N,4),np.float32);surf=np.ones_like(albedo)
# wood, darker wood, ivory enamel, brass-nickel, cream edge, shadow, side veneer, aged end grain
bases=[(.32,.20,.108),(.24,.125,.061),(.68,.64,.53),(.47,.43,.32),(.50,.45,.32),(.072,.048,.03),(.28,.155,.079),(.18,.087,.038)]
rough=[.56,.63,.36,.33,.52,.9,.61,.75];metal=[0,0,0,.68,.12,0,0,0]
for k,b in enumerate(bases):
    noise=rng.random((H,W))-.5
    warp=np.sin(y*12)*.11+np.sin(y*27+x*13)*.045
    grain=.035*np.sin((x*22+warp*3)*2*pi)+.013*np.sin((x*75+warp*5)*2*pi)
    broad=.032*np.sin(x*13+y*8)*np.cos(y*25-x*7)+.018*np.sin(x*37-y*5)
    val=noise*.055+broad
    if k in (0,1,6,7): val+=grain+.02*np.sin((x*41+warp*4)*2*pi)
    if k==2:val+=.012*np.cos(x*50)*np.sin(y*47)
    if k==3:val+=.018*np.sin(y*220*pi)
    # fine irregular scratches, sparse aged dings (not overly distressed)
    mult=np.ones((H,W))
    for j in range(24 if k in (0,2,6) else 12):
        sx=rng.integers(8,W-8);sy=rng.integers(5,H-12); ln=rng.integers(3,30)
        for t in range(int(ln)):
            yy=int(sy+t*.7);xx=int(sx+t*.22)
            if 0<=yy<H and 0<=xx<W: mult[yy,xx]*=rng.uniform(.72,.93)
    rgb=np.clip(np.array(b)[None,None,:]*(1+val[:,:,None]*3)*mult[:,:,None],0,1)
    row=k//4;col=k%4
    albedo[row*H:(row+1)*H,col*W:(col+1)*W,:3]=rgb
    surf[row*H:(row+1)*H,col*W:(col+1)*W,:3]=metal[k]
    surf[row*H:(row+1)*H,col*W:(col+1)*W,3]=np.clip(1-rough[k]+noise*.04,0,1)
def image(name,arr,linear=False):
    im=bpy.data.images.new(name,width=N,height=N,alpha=True)
    im.colorspace_settings.name='Non-Color' if linear else 'sRGB';im.pixels.foreach_set(arr.flatten())
    im.filepath_raw=os.path.join(dst,name+'.png');im.file_format='PNG';im.save();return im
a=image('DrawerAlbedo',albedo);s=image('DrawerSurface',surf,True)
m=bpy.data.materials.new('FPR_KenneyKitchenDrawers');m.use_nodes=True
n=m.node_tree.nodes; l=m.node_tree.links
bs=next((x for x in n if x.type=='BSDF_PRINCIPLED'),None) or n.new('ShaderNodeBsdfPrincipled')
out=next((x for x in n if x.type=='OUTPUT_MATERIAL'),None) or n.new('ShaderNodeOutputMaterial')
l.new(bs.outputs[0],out.inputs['Surface'])
tx=n.new('ShaderNodeTexImage');tx.image=a; l.new(tx.outputs['Color'],bs.inputs['Base Color'])
tsx=n.new('ShaderNodeTexImage');tsx.image=s
sep=n.new('ShaderNodeSeparateColor'); l.new(tsx.outputs['Color'],sep.inputs[0]);l.new(sep.outputs[0],bs.inputs['Metallic'])
inv=n.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;l.new(tsx.outputs['Alpha'],inv.inputs[1]);l.new(inv.outputs[0],bs.inputs['Roughness'])
objs=[]
def finish(o,tile,b=0,coords=None,rotate_uv=False):
    if b:
        bpy.context.view_layer.objects.active=o;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
        mod=o.modifiers.new('Rounded authentic worn edges','BEVEL');mod.width=b;mod.segments=3;bpy.ops.object.modifier_apply(modifier=mod.name)
        mod=o.modifiers.new('Weighted normals','WEIGHTED_NORMAL');mod.keep_sharp=True;bpy.ops.object.modifier_apply(modifier=mod.name)
    if not o.data.uv_layers: o.data.uv_layers.new(name='UVMap')
    o.data.uv_layers.active.name='UVMap'
    if coords:
        for p in o.data.polygons:
            for li in p.loop_indices:o.data.uv_layers.active.data[li].uv=coords[o.data.loops[li].vertex_index]
    for loop in o.data.uv_layers.active.data:
        x,y=loop.uv
        if rotate_uv:x,y=y,x
        loop.uv=((tile%4+.035+.93*x)/4,(tile//4+.025+.95*y)/2)
    o.data.materials.append(m);objs.append(o);return o
def cube(n,p,d,tile,b=.006,rotuv=False):
    bpy.ops.mesh.primitive_cube_add(size=1,location=p);o=bpy.context.object;o.name=n;o.dimensions=d;return finish(o,tile,b,rotate_uv=rotuv)
def mesh(n,v,f,tile,uv,sm=True):
    data=bpy.data.meshes.new(n);data.from_pydata(v,[],f);data.update();o=bpy.data.objects.new(n,data);bpy.context.collection.objects.link(o)
    if sm:
        for p in data.polygons:p.use_smooth=True
    return finish(o,tile,coords=uv)
# strictly bounded by original FBX. Legacy front facing +Y in Blender.
WID=.8021059; DEP=.596916; HGT=.88
# Solid wooden box and recessed toe-kick, not a hollow passage.
cube('Cabinet carcass',(0,-.021,.441),(.735,.504,.744),6,.013)
cube('Recessed black toe-kick',(0,-.045,.074),(.676,.448,.148),5,.008)
for sx in [-1,1]:
    cube('Side cabinet board',(sx*.367,-.012,.447),(.039,.527,.754),6,.009)
    cube('Front face stile',(sx*.359,.231,.422),(.055,.042,.705),1,.008)
    cube('Base corner block',(sx*.328,.154,.059),(.074,.10,.118),1,.012)
    cube('Back foot',(sx*.328,-.207,.058),(.067,.068,.116),1,.011)
# plinth trim and top rail, wide ivory enameled counter
cube('Low plinth front',(0,.203,.127),(.710,.047,.094),1,.012)
cube('Undercounter rail',(0,.212,.789),(.732,.074,.080),1,.010)
cube('Counter softened laminate edge',(0,0,.827),(WID,DEP,.060),4,.015)
cube('Ivory rounded enamel worktop',(0,0,.855),(WID,DEP,.05),2,.016)
# narrow recessed dark strips beneath front panels to make physical drawer seam legible
for z in [.232,.466,.675]:
    cube('Drawer seam recess',(0,.235,z),(.672,.030,.021),5,.003)
# Three solid front panels with subtle lip, veneer grain along width
rows=[(.278,.225),(.507,.215),(.703,.155)]
for i,(z,h) in enumerate(rows):
    cube('Solid oak drawer '+str(i+1),(0,.249,z),(.656,.037,h),0,.009,True)
    # thin molded front edge and recessed center; no excessive ornament
    cube('Drawer panel '+str(i+1),(0,.269,z),(.616,.012,h-.036),0,.006,True)
    # rounded aged brass handle: arched crossbar with two standoff mounting escutcheons
    wz=.115 if i==2 else .13
    radius=.0074
    verts=[];uv=[];nr=18;ns=12
    for j in range(nr+1):
        t=j/nr
        xx=(t-.5)*2*wz
        yy=.279+.012*sin(pi*t)
        zz=z+.015+.007*sin(pi*t)
        # section oriented around horizontal curved centerline
        for k in range(ns):
            ang=k*2*pi/ns
            verts.append((xx,yy+radius*cos(ang),zz+radius*sin(ang)));uv.append((t,k/ns))
    faces=[(j*ns+k,j*ns+(k+1)%ns,(j+1)*ns+(k+1)%ns,(j+1)*ns+k) for j in range(nr) for k in range(ns)]
    faces.extend([tuple(range(ns-1,-1,-1)),tuple(range(nr*ns,(nr+1)*ns))])
    mesh('Arched aged metal drawer pull '+str(i),verts,faces,3,uv)
    for sx in [-1,1]:
        cube('Handle mounting plate',(sx*wz,.274,z+.015),(.034,.009,.038),3,.007)
        cube('Short pull standoff',(sx*wz,.282,z+.015),(.015,.020,.017),3,.004)
# one mesh/material
bpy.ops.object.select_all(action='DESELECT')
for o in objs:o.select_set(True)
bpy.context.view_layer.objects.active=objs[0];bpy.ops.object.join();o=bpy.context.object;o.name='KenneyKitchenDrawers';bpy.ops.object.origin_set(type='ORIGIN_CURSOR',center='MEDIAN')
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
o.data.calc_loop_triangles()
coords=[o.matrix_world@v.co for v in o.data.vertices]
bounds=[[min(v[i] for v in coords),max(v[i] for v in coords)] for i in range(3)]
stats={'vertices':len(o.data.vertices),'triangles':len(o.data.loop_triangles),'bounds_xyz':bounds,'facade_direction':'+Y Blender / original legacy equivalent'}
with open(os.path.join(prev,'stats.json'),'w') as f:json.dump(stats,f,indent=2)
bpy.ops.export_scene.fbx(filepath=os.path.join(dst,'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_anim=False,path_mode='RELATIVE')
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(os.path.dirname(__file__),'KenneyKitchenDrawers.blend'))
# Preview stage not part of game asset
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.002));floor=bpy.context.object
fm=bpy.data.materials.new('Preview studio only');fm.use_nodes=True
fb=next((x for x in fm.node_tree.nodes if x.type=='BSDF_PRINCIPLED'),None) or fm.node_tree.nodes.new('ShaderNodeBsdfPrincipled');fo=next((x for x in fm.node_tree.nodes if x.type=='OUTPUT_MATERIAL'),None) or fm.node_tree.nodes.new('ShaderNodeOutputMaterial')
fm.node_tree.links.new(fb.outputs[0],fo.inputs['Surface']);fb.inputs['Base Color'].default_value=(.105,.12,.128,1);floor.data.materials.append(fm)
sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=20;sc.cycles.use_denoising=True;sc.render.threads_mode='FIXED';sc.render.threads=2
sc.render.resolution_x=600;sc.render.resolution_y=600;sc.render.resolution_percentage=100
sc.world.color=(.18,.19,.2)
def area(n,p,e,c,size):
    bpy.ops.object.light_add(type='AREA',location=p);o=bpy.context.object;o.name=n;o.data.energy=e;o.data.color=c;o.data.shape='DISK';o.data.size=size;o.rotation_euler=(Vector((0,0,.43))-o.location).to_track_quat('-Z','Y').to_euler()
area('Soft cool window',(-1.5,2.4,2.6),175,(.78,.87,1),2.0)
area('Warm side fill',(1.7,1.3,1.4),95,(1,.79,.60),1.6)
area('Rim',(.5,-1.7,2.1),90,(.85,.9,1),1.7)
bpy.ops.object.camera_add();cam=bpy.context.object;sc.camera=cam;cam.data.type='ORTHO'
for n,p,scale in [('Drawers_34',(1.3,2.3,1.28),1.39),('Drawers_gameplay',(0.55,2.0,.43+math.tan(math.radians(52))*math.sqrt(.55**2+2**2)),1.44)]:
    cam.location=p;cam.rotation_euler=(Vector((0,0,.43))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=scale
    sc.render.filepath=os.path.join(prev,n+'.png');bpy.ops.render.render(write_still=True)
print('MODEL_STATS',stats)