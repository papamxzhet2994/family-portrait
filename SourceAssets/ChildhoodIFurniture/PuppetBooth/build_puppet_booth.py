import bpy, math, random, numpy as np, os, sys, json
from mathutils import Vector, Matrix
from math import sin, cos, pi
random.seed(627)
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
root=os.path.abspath(os.path.join(os.path.dirname(__file__),'../../..'))
dest=os.path.join(root,'Assets','_Game','Resources','ChildhoodIFurniture','PuppetBooth')
prev=os.path.join(root,'Previews')
# single UV palette tiled 4 x 2, color and packed metallic/smoothness
N=1024; W=N//4; H=N//2
rng=np.random.default_rng(278)
v,u=np.mgrid[0:H,0:W]; x=u/W; y=v/H
atlas=np.ones((N,N,4),dtype=np.float32); surf=np.ones_like(atlas)
colors=[(.245,.12,.064),(.36,.20,.102),(.33,.041,.046),(.19,.028,.032),(.62,.42,.20),(.087,.054,.041),(.13,.092,.057),(.34,.205,.117)]
for k,base in enumerate(colors):
    noise=rng.random((H,W))-.5
    grain=.08*sin(1) + .05*np.sin((x*32+np.sin(y*17)*.8+np.sin(x*11+y*5)*.8)*2*pi)
    blot=.05*np.sin(x*9+y*17)*np.sin(x*22-y*9)+.035*np.sin(x*41+y*25)
    if k in (0,1,6,7): val=grain+blot+noise*.08 + .018*np.sin(x*160*pi)
    elif k in (2,3): val=blot+noise*.055 + .022*np.sin(x*190*pi)*np.sin(y*340*pi)
    elif k==4: val=blot+noise*.085+.044*np.sin(x*30+y*56)
    else: val=blot*.4+noise*.045
    r=k//4; c=k%4
    rgb=np.clip(np.array(base)[None,None,:]*(1+val[:,:,None]*3),0,1)
    atlas[r*H:(r+1)*H,c*W:(c+1)*W,:3]=rgb
    surf[r*H:(r+1)*H,c*W:(c+1)*W,0:3]= .48 if k==4 else .0
    surf[r*H:(r+1)*H,c*W:(c+1)*W,3]= .48 if k==4 else (.22 if k in (0,1,7) else .14)
def png(name,data,linear=False):
    im=bpy.data.images.new(name,width=N,height=N,alpha=True)
    im.colorspace_settings.name='Non-Color' if linear else 'sRGB'
    im.pixels.foreach_set(data.flatten()); im.filepath_raw=os.path.join(dest,name+'.png'); im.file_format='PNG'; im.save(); return im
albedo=png('BoothAlbedo',atlas); surface=png('BoothSurface',surf,True)
mat=bpy.data.materials.new('FPR_PuppetBooth'); mat.use_nodes=True
nodes=mat.node_tree.nodes; bs=next((n for n in nodes if n.type=='BSDF_PRINCIPLED'),None) or nodes.new('ShaderNodeBsdfPrincipled'); out=next((n for n in nodes if n.type=='OUTPUT_MATERIAL'),None) or nodes.new('ShaderNodeOutputMaterial'); mat.node_tree.links.new(bs.outputs[0],out.inputs['Surface']); bs.inputs['Roughness'].default_value=.7
tx=nodes.new('ShaderNodeTexImage'); tx.image=albedo
mat.node_tree.links.new(tx.outputs['Color'],bs.inputs['Base Color'])
objs=[]
def finish(o,k,bevel=0,uv=None):
    if bevel:
        bpy.context.view_layer.objects.active=o
        bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
        mod=o.modifiers.new('Soft worn edges','BEVEL'); mod.width=bevel;mod.segments=2
        bpy.ops.object.modifier_apply(modifier=mod.name)
        mod=o.modifiers.new('Weighted normals','WEIGHTED_NORMAL'); mod.keep_sharp=True
        bpy.ops.object.modifier_apply(modifier=mod.name)
    if not o.data.uv_layers: o.data.uv_layers.new(name='UVMap')
    o.data.uv_layers.active.name='UVMap'
    if uv:
        for i,poly in enumerate(o.data.polygons):
            for l in poly.loop_indices:
                a,b=uv[o.data.loops[l].vertex_index]
                o.data.uv_layers.active.data[l].uv=(a,b)
    # remap original UVs safely, margins keep mipmap islands separated
    for loop in o.data.uv_layers.active.data:
        a,b=loop.uv
        loop.uv=((k%4+.035+.93*a)/4,(k//4+.025+.95*b)/2)
    o.data.materials.append(mat); objs.append(o); return o
def cube(n,p,d,k=0,b=.008,rot=(0,0,0)):
    bpy.ops.mesh.primitive_cube_add(size=1,location=p); o=bpy.context.object;o.name=n;o.dimensions=d;o.rotation_euler=rot
    return finish(o,k,b)
def mesh(n,verts,faces,k,uv=None,smooth=False):
    m=bpy.data.meshes.new(n);m.from_pydata(verts,[],faces);m.update()
    o=bpy.data.objects.new(n,m);bpy.context.collection.objects.link(o)
    if smooth:
        for p in m.polygons:p.use_smooth=True
    return finish(o,k,uv=uv)
# Max 1.72 wide, .674 deep, 1.595 tall; front -Y
# dense base, apron and stage platform; silhouette framed without crossing drapery
cube('Footboard heavy plinth',(0,-.015,.075),(1.72,.644,.15),0,.017)
for sx in [-1,1]:
    cube('Side cabinet upright',(sx*.757,.015,.755),(.145,.535,1.30),0,.015,rot=(0,sx*.009,0))
    cube('Side rear brace',(sx*.70,.238,.87),(.105,.14,1.27),1,.008)
    cube('Front pilaster',(sx*.748,-.26,.78),(.145,.14,1.42),1,.013,rot=(0,-sx*.008,0))
    cube('Capital',(sx*.748,-.255,1.405),(.20,.164,.085),7,.012)
    cube('Base pilaster collar',(sx*.748,-.25,.25),(.19,.178,.10),7,.011)
    cube('Side panel',(sx*.785,.04,.64),(.07,.53,.80),7,.007)
for i in range(5):
    cube('Backstage stained plank',((i-2)*.274,.279,.92),( .267,.036,1.15),5,.003)
cube('Stage shelf',(0,-.01,.60),(1.55,.61,.09),1,.012)
cube('Stage shelf edge',(0,-.308,.604),(1.58,.056,.075),7,.008)
cube('Lower cabinet body',(0,.035,.28),(1.40,.48,.35),0,.01)
cube('Lower apron frame',(0,-.25,.32),(1.41,.11,.34),1,.01)
for j in range(4):
    cube('Recessed faded apron panel',((j-1.5)*.335,-.31,.32),(.30,.027,.257),2,.008)
for xx in [-.67,-.335,0,.335,.67]:
    cube('Apron mullion',(xx,-.321,.32),(.035,.024,.285),7,.007)
cube('Top stage header',(0,-.234,1.414),(1.52,.164,.13),0,.009,rot=(0,.009,0))
cube('Heavy top cornice',(0,-.01,1.53),(1.72,.67,.13),1,.014)
cube('Cornice inset',(0,-.31,1.49),(1.60,.045,.072),7,.006)
# arch decorative raised finial motif simple handmade metal stars
def star(n,x,z,r,k=4):
    verts=[];faces=[]
    for yy in [-.333,-.316]:
        for i in range(10):
            a=pi/2+i*pi/5; rr=r if i%2==0 else r*.46
            verts.append((x+cos(a)*rr,yy,z+sin(a)*rr))
    faces=[tuple(range(9,-1,-1)),tuple(range(10,20))]
    faces += [(i,(i+1)%10,(i+1)%10+10,i+10) for i in range(10)]
    mesh(n,verts,faces,k,[(.5+(q[0]-x)/(2*r),.5+(q[2]-z)/(2*r)) for q in verts])
star('Hand cut central star',0,1.421,.032)
for sx in [-1,1]:star('Small ornamental star',sx*.55,1.421,.024)
# folded velvet drapes: within opening, hang behind pilasters; mesh thickness via opposing sheet
def cloth(n,side):
    nx=28;nz=28;verts=[];uv=[]
    for j in range(nz+1):
        t=j/nz
        width=.42-.23*sin(pi*t)**2 + .055*t
        outer=.645-.035*sin(t*pi)
        for i in range(nx+1):
            s=i/nx
            xx=side*(outer-width*s)
            zz=1.397-(.75+.035*sin(s*4*pi+.3))*t
            yy=-.17+.045*cos(s*10*pi+t*1.6)+.025*sin(t*pi)
            verts.append((xx,yy,zz));uv.append((s,t))
    f=[]
    for j in range(nz):
        for i in range(nx):
            a=j*(nx+1)+i; f.append((a,a+1,a+nx+2,a+nx+1))
    if side<0:f=[tuple(reversed(p)) for p in f]
    o=mesh(n,verts,f,2,uv,True);bpy.context.view_layer.objects.active=o
    mod=o.modifiers.new('Velvet thickness','SOLIDIFY');mod.thickness=.006
    bpy.ops.object.modifier_apply(modifier=mod.name)
    # old tied band across folds, follows arc
    verts=[];uv=[]
    for j in range(3):
        for i in range(29):
            s=i/28; t=.52+(j-1)*.025; width=.42-.23*sin(pi*t)**2+.055*t
            verts.append((side*(.645-.035*sin(t*pi)-width*s),-.222+.037*cos(s*10*pi+t*1.6)+.025*sin(t*pi),1.397-.75*t));uv.append((s,j/2))
    faces=[(j*29+i,j*29+i+1,(j+1)*29+i+1,(j+1)*29+i) for j in range(2) for i in range(28)]
    mesh('Frayed tie band '+str(side),verts,faces,4,uv,True)
cloth('Left velvet fall',-1);cloth('Right velvet fall',1)
# scalloped valance on front of drapes but behind frame
verts=[];uv=[];nx=80;nz=12
for j in range(nz+1):
    t=j/nz
    for i in range(nx+1):
        s=i/nx
        x=(s-.5)*1.32
        h=.13+.067*(.5+.5*cos(s*8*pi))+.013*sin(s*19*pi)
        verts.append((x,-.232+.027*cos(s*24*pi)*(1-.35*t),1.418-h*t));uv.append((s,t))
faces=[(j*(nx+1)+i,j*(nx+1)+i+1,(j+1)*(nx+1)+i+1,(j+1)*(nx+1)+i) for j in range(nz) for i in range(nx)]
o=mesh('Scalloped pleated velvet valance',verts,faces,3,uv,True)
bpy.context.view_layer.objects.active=o;mod=o.modifiers.new('Hem thickness','SOLIDIFY');mod.thickness=.006;bpy.ops.object.modifier_apply(modifier=mod.name)
# small worn fasteners; no random decorative clutter
for sx in [-1,1]:
    for z in [.21,.66,1.36]:
        bpy.ops.mesh.primitive_uv_sphere_add(segments=8,ring_count=4,radius=.013,location=(sx*.748,-.333,z));o=bpy.context.object;o.name='Darkened nail head';o.scale=(1,.28,1);finish(o,4)
# combine mesh for single draw call
bpy.ops.object.select_all(action='DESELECT')
for o in objs:o.select_set(True)
bpy.context.view_layer.objects.active=objs[0];bpy.ops.object.join();o=bpy.context.object;o.name='PuppetBooth';bpy.ops.object.origin_set(type='ORIGIN_CURSOR',center='MEDIAN')
# fix normals
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
# Legacy RoomStories mesh faces +Y in Blender (legacy Unity -Z). Bake 180 degree yaw.
o.data.transform(Matrix.Diagonal((-1.,-1.,1.,1.)))
o.data.update()
o.data.calc_loop_triangles()
coords=[o.matrix_world@v.co for v in o.data.vertices]
bounds=[[min(v[i] for v in coords),max(v[i] for v in coords)] for i in range(3)]
stats={'vertices':len(o.data.vertices),'triangles':len(o.data.loop_triangles),'bounds_xyz':bounds}
with open(os.path.join(prev,'stats.json'),'w') as f:json.dump(stats,f,indent=2)
bpy.ops.export_scene.fbx(filepath=os.path.join(dest,'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_anim=False,path_mode='RELATIVE')
# preview only: nonexported floor, studio lighting, two cameras
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(root,'SourceAssets','ChildhoodIFurniture','PuppetBooth','PuppetBooth.blend'))
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.006)); floor=bpy.context.object
fm=bpy.data.materials.new('Preview studio only');fm.diffuse_color=(.11,.095,.082,1);fm.use_nodes=True
fb=fm.node_tree.nodes.new('ShaderNodeBsdfPrincipled'); fo=fm.node_tree.nodes.new('ShaderNodeOutputMaterial'); fm.node_tree.links.new(fb.outputs[0],fo.inputs['Surface']); fb.inputs['Base Color'].default_value=(.105,.09,.078,1);floor.data.materials.append(fm)
scene=bpy.context.scene
scene.render.engine='CYCLES';scene.cycles.samples=20;scene.cycles.use_denoising=True
scene.render.threads_mode='FIXED';scene.render.threads=2
scene.render.resolution_x=600;scene.render.resolution_y=600;scene.render.resolution_percentage=100
scene.world.color=(.22,.19,.16)
def area(n,p,e,c,size):
    bpy.ops.object.light_add(type='AREA',location=p);l=bpy.context.object;l.name=n;l.data.energy=e;l.data.color=c;l.data.shape='DISK';l.data.size=size;l.rotation_euler=(Vector((0,0,.8))-l.location).to_track_quat('-Z','Y').to_euler()
area('Window cool',(-2,-3,3.8),370,(.72,.84,1),2.7)
area('Warm room practical',(2,-1,2.4),180,(1,.72,.48),1.7)
area('Soft separation',(0,2.5,2.8),180,(.76,.83,1),2.2)
bpy.ops.object.camera_add();cam=bpy.context.object;scene.camera=cam;cam.data.type='ORTHO'
for n,p,scale in [('PuppetBooth_34',(2.7,-4.2,2.15),2.55),('PuppetBooth_gameplay',(1.0,-3.6,4.2),2.7)]:
    cam.location=(-p[0],-p[1],p[2]);cam.rotation_euler=(Vector((0,0,.78))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=scale
    scene.render.filepath=os.path.join(prev,n+'.png');bpy.ops.render.render(write_still=True)
print('MODEL_STATS',stats)