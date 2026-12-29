"""Original V4: regular upright Soviet veneered wardrobe; exact legacy bounds with flat horizontal crown, straight vertical sides and two symmetric closed doors."""
import bpy, math, numpy as np, os, json
from mathutils import Vector
from math import sin, cos, pi
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
root=os.path.abspath(os.path.join(os.path.dirname(__file__),'../../..'))
dst=os.path.join(root,'Assets','_Game','Resources','ChildhoodIFurniture','LeaningWardrobe');prev=os.path.join(root,'Previews')
# 2048x1024 mostly unique veneer swatches; grain generated with multiscale irregularities, not repeating waves.
W=512;H=512;NX=2048;NY=1024
rng=np.random.default_rng(63207);v,u=np.mgrid[0:H,0:W];x=u/W;y=v/H
alb=np.ones((NY,NX,4),np.float32);surf=np.ones_like(alb)
# body walnut, right leaf bookmatched veneer, left leaf veneer, dark patinated brass, black interior, exposed edge, backing, Bakelite
colors=[(.185,.103,.057),(.223,.121,.064),(.215,.112,.060),(.35,.25,.115),(.027,.018,.012),(.27,.151,.078),(.091,.051,.030),(.055,.042,.026)]
rough=[.56,.52,.57,.45,.95,.66,.82,.66];metal=[0,0,0,.62,0,0,0,0]
def field(w,h,nx,ny):
    grid=rng.uniform(-1,1,(ny,nx));out=np.empty((h,nx))
    yy=np.linspace(0,ny-1,h);xx=np.linspace(0,nx-1,w)
    for i in range(nx):out[:,i]=np.interp(yy,np.arange(ny),grid[:,i])
    return np.array([np.interp(xx,np.arange(nx),row) for row in out])
for k,b in enumerate(colors):
    fine=rng.random((H,W))-.5
    macro=field(W,H,8,7);micro=field(W,H,70,10)
    warp=.027*field(W,H,8,9)+.008*field(W,H,21,17)
    strand=x+warp
    # local burl swirl, diffused and asymmetric
    for cx,cy,rx,ry in ([(.32,.62,.11,.14),(.82,.28,.13,.15)] if k==1 else [(.62,.42,.13,.18),(.19,.81,.11,.12)]):
        rr=((x-cx)/rx)**2+((y-cy)/ry)**2
        strand+=.035*np.exp(-rr*.65)*np.sin((x-cx)*20+y*3)
    grain=.029*np.sin(strand*25*pi+1.3*macro)+.023*np.sin(strand*63*pi+.9*macro)+.024*np.sin(strand*121*pi+.8*macro)+.012*np.sin(strand*257*pi)+.010*np.sin(strand*395*pi)
    val=.065*macro+.034*micro+.022*fine
    if k in (0,1,2,5,6):val+=grain
    if k in (3,7):val+=.016*np.sin(y*125*pi)+.018*field(W,H,19,21)
    rgb=np.clip(np.array(b)[None,None,:]*(1+val[:,:,None]*3),0,1)
    if k in (0,1,2,5):
        edge=(.16*np.exp(-((x-.023)/.035)**2)+.10*np.exp(-((x-.977)/.043)**2))*(.4+.6*np.cos(y*10)**2)
        wear=.22*np.exp(-((x-.77)/.10)**2-((y-.53)/.14)**2)+.24*np.exp(-((x-.12)/.18)**2-((y-.11)/.10)**2)+.16*np.exp(-((x-.84)/.13)**2-((y-.06)/.09)**2)
        mix=np.clip((edge+wear)*(.75+.25*np.abs(micro)),0,.35)
        rgb=rgb*(1-mix[:,:,None])+np.array([.36,.22,.102])*mix[:,:,None]
        # Long shallow varnish scratches, small chips at exposed corners, not graffiti.
        for j in range(51):
            sx=int(rng.integers(10,W-10));sy=int(rng.integers(5,H-45));ln=int(rng.integers(6,39))
            for t in range(ln):
                yy=sy+t;xx=sx+int(t*.17)
                rgb[yy,xx]=rgb[yy,xx]*.45+np.array([.31,.19,.09])*.55
        for cx,cy in [(7,28),(500,56),(28,478),(486,496)]:
            chip=((u-cx)/5)**2+((v-cy)/8)**2<1+.3*np.sin(v*.7)
            rgb[chip]=rgb[chip]*.48+np.array([.36,.22,.10])*.52
    if k==3:
        tarnish=.16*np.abs(field(W,H,9,13))
        rgb*=1-tarnish[:,:,None]*np.array([.65,.85,1.0])[None,None,:]
    r=k//4;c=k%4;alb[r*H:(r+1)*H,c*W:(c+1)*W,:3]=rgb
    surf[r*H:(r+1)*H,c*W:(c+1)*W,:3]=metal[k]
    surf[r*H:(r+1)*H,c*W:(c+1)*W,3]=np.clip(1-rough[k]+fine*.025,0,1)
def image(n,data,linear=False):
    im=bpy.data.images.new(n,width=NX,height=NY,alpha=True)
    im.colorspace_settings.name='Non-Color' if linear else 'sRGB';im.pixels.foreach_set(data.flatten());im.filepath_raw=os.path.join(dst,n+'.png');im.file_format='PNG';im.save();return im
a=image('LeaningWardrobeAlbedo',alb);s=image('LeaningWardrobeSurface',surf,True)
m=bpy.data.materials.new('FPR_LeaningWardrobe');m.use_nodes=True;n=m.node_tree.nodes;l=m.node_tree.links
bs=next((x for x in n if x.type=='BSDF_PRINCIPLED'),None) or n.new('ShaderNodeBsdfPrincipled');out=next((x for x in n if x.type=='OUTPUT_MATERIAL'),None) or n.new('ShaderNodeOutputMaterial')
l.new(bs.outputs[0],out.inputs['Surface']);tx=n.new('ShaderNodeTexImage');tx.image=a;l.new(tx.outputs['Color'],bs.inputs['Base Color'])
tsx=n.new('ShaderNodeTexImage');tsx.image=s;sep=n.new('ShaderNodeSeparateColor');l.new(tsx.outputs['Color'],sep.inputs[0]);l.new(sep.outputs[0],bs.inputs['Metallic'])
inv=n.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;l.new(tsx.outputs['Alpha'],inv.inputs[1]);l.new(inv.outputs[0],bs.inputs['Roughness'])
objs=[]
def finish(o,tile,b=0,rotuv=False):
    if b:
        bpy.context.view_layer.objects.active=o;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
        mod=o.modifiers.new('Soft period furniture edges','BEVEL');mod.width=b;mod.segments=3 if b>=.011 else 2;bpy.ops.object.modifier_apply(modifier=mod.name)
        mod=o.modifiers.new('Weighted normals','WEIGHTED_NORMAL');mod.keep_sharp=True;bpy.ops.object.modifier_apply(modifier=mod.name)
    if not o.data.uv_layers:o.data.uv_layers.new(name='UVMap')
    o.data.uv_layers.active.name='UVMap'
    for loop in o.data.uv_layers.active.data:
        x,y=loop.uv
        if rotuv:x,y=y,x
        loop.uv=((tile%4+.035+.93*x)/4,(tile//4+.025+.95*y)/2)
    o.data.materials.append(m);objs.append(o);return o
def cube(n,p,d,tile,b=.007,rotuv=False):
    bpy.ops.mesh.primitive_cube_add(size=1,location=p);o=bpy.context.object;o.name=n;o.dimensions=d;return finish(o,tile,b,rotuv)
def prism(name,points,depth,k,b=.009,rotuv=False):
    # coordinates are front-center (x,y,z) outline. The prism can be slightly ajar.
    verts=[(x,y-depth/2,z) for x,y,z in points]+[(x,y+depth/2,z) for x,y,z in points]
    faces=[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]
    data=bpy.data.meshes.new(name);data.from_pydata(verts,[],faces);data.update();o=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(o)
    uv=data.uv_layers.new(name='UVMap')
    for p in data.polygons:
        for li,uvv in zip(p.loop_indices,[(0,0),(1,0),(1,1),(0,1)]):uv.data[li].uv=uvv
    bpy.ops.object.select_all(action='DESELECT');bpy.context.view_layer.objects.active=o;o.select_set(True)
    return finish(o,k,b,rotuv)
def slab(name,points,y,depth,k,b=.009,rotuv=False):return prism(name,[(x,y,z) for x,z in points],depth,k,b,rotuv)
# Regular cabinet: all verticals plumb, crown and base perfectly horizontal.
C=.056
cube('Solid cabinet back',(C,-.307,1.020),(1.43,.032,1.780),6,.008)
for sx in [-1,1]:
    cube('Straight side board',(C+sx*.716,-.005,1.020),(.066,.638,1.784),0,.014)
cube('Level floor plinth',(C,.006,.067),(1.540,.664,.134),0,.018,True)
cube('Dark inset toe kick',(C,.319,.050),(1.441,.022,.062),7,.008,True)
cube('Rounded lower apron',(C,.277,.112),(1.483,.075,.050),0,.012,True)
cube('Level interior bottom',(C,-.010,.149),(1.410,.593,.042),6,.008,True)
cube('Broad horizontal crown',(C,.020,1.990),(1.600,.692,.104),0,.021,True)
cube('Thin crown shadowline',(C,.305,1.922),(1.492,.070,.035),7,.007,True)
cube('Interior top shelf',(C,-.006,1.800),(1.410,.575,.041),6,.006,True)
# Two ordinary symmetric wide doors. Each closed in the same plane; only a restrained dark reveal.
left=(C-.722,C-.009)
right=(C+.009,C+.722)
z0=.155;z1=1.885
for label,(lo,hi),tile in [('Left',left,1),('Right',right,2)]:
    q=[(lo,z0),(hi,z0),(hi,z1),(lo,z1)]
    slab(label+' symmetric solid door',q,.310,.064,0,.014)
    # Classic Soviet veneer with one uninterrupted field and very fine inset profile.
    q2=[(lo+.039,z0+.037),(hi-.039,z0+.037),(hi-.039,z1-.037),(lo+.039,z1-.037)]
    slab(label+' tall veneered field',q2,.344,.008,tile,.006)
    # restrained dark lines at top and bottom laminate joints
    for zz in [z0+.028,z1-.028]:
        cube(label+' subtle edge line',((lo+hi)/2,.344,zz),(hi-lo-.090,.006,.006),7,.001)
    # slight real veneer wear at the bottom outside corner
    xchip=lo+.018 if label=='Left' else hi-.018
    cube(label+' exposed wood edge chip',(xchip,.343,z0+.027),(.012,.002,.025),5,.001)
# A central dark interior slit behind the narrow closed-door reveal.
cube('Dark central seam',(C,.280,1.020),(.025,.018,1.730),4,.002)
def tube(n,points,radius,k,segments=14):
    verts=[];faces=[]
    for j,p in enumerate(points):
        pos=Vector(p);tang=Vector(points[min(j+1,len(points)-1)])-Vector(points[max(j-1,0)]);tang.normalize()
        side=tang.cross(Vector((0,0,1)))
        if side.length<.05:side=tang.cross(Vector((1,0,0)))
        side.normalize();norm=tang.cross(side).normalized()
        for i in range(segments):
            theta=2*pi*i/segments;verts.append(tuple(pos+(side*cos(theta)+norm*sin(theta))*radius))
    for j in range(len(points)-1):
        for i in range(segments):
            q=(i+1)%segments;faces.append((j*segments+i,j*segments+q,(j+1)*segments+q,(j+1)*segments+i))
    faces.extend([tuple(range(segments-1,-1,-1)),tuple(range((len(points)-1)*segments,len(points)*segments))])
    data=bpy.data.meshes.new(n);data.from_pydata(verts,[],faces);data.update();o=bpy.data.objects.new(n,data);bpy.context.collection.objects.link(o)
    uv=data.uv_layers.new(name='UVMap')
    for p in data.polygons:
        p.use_smooth=True
        for li,uvv in zip(p.loop_indices,[(0,0),(1,0),(1,1),(0,1)]*(1+len(p.loop_indices)//4)):uv.data[li].uv=uvv
    finish(o,k)
def normal_hardware(label,sign):
    x=C+sign*.077;z=1.020;face=.350
    cube(label+' worn vertical handle base',(x,face+.002,z),(.042,.010,.168),7,.008)
    for zz in [-.058,.058]:
        cube(label+' tarnished brass mount',(x,face+.009,z+zz),(.029,.013,.028),3,.005)
    pts=[]
    for j in range(19):
        t=j/18;pts.append((x,face+.019+.052*sin(pi*t),z+(t-.5)*.136))
    tube(label+' curved vertical brass pull',pts,.009,3,14)
    # only one keyhole on the right, usual period furniture construction
    if sign>0:
        cube(label+' small key escutcheon',(x,face+.004,z-.111),(.025,.010,.038),3,.006)
        cube(label+' key slot',(x,face+.010,z-.111),(.008,.003,.017),4,.002)
    outer=C+sign*.722
    for hz in [.42,1.64]:
        cube(label+' hinge plate',(outer,.336,hz),(.034,.009,.069),3,.003)
        tube(label+' hinge barrel',[(outer,.345,hz-.040),(outer,.345,hz+.040)],.0065,3,10)
normal_hardware('Left',-1);normal_hardware('Right',1)
# Fit numerical legacy exact asymmetric extents; no pivot or floor shift.
bpy.ops.object.select_all(action='DESELECT')
for o in objs:o.select_set(True)
bpy.context.view_layer.objects.active=objs[0];bpy.ops.object.join();o=bpy.context.object;o.name='LeaningWardrobe';bpy.ops.object.origin_set(type='ORIGIN_CURSOR',center='MEDIAN')
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
target=[(-.7440000176429749,.8560000061988831),(-.3259997069835663,.43128132820129395),(0.,2.0420000553131104)]
coords=[v.co.copy() for v in o.data.vertices];original=[[min(v[i] for v in coords),max(v[i] for v in coords)] for i in range(3)]
scales=[(hi-lo)/(original[i][1]-original[i][0]) for i,(lo,hi) in enumerate(target)]
assert all(.94<s<1.06 for s in scales),scales
for v in o.data.vertices:v.co=tuple(target[i][0]+(v.co[i]-original[i][0])*scales[i] for i in range(3))
o.data.update();o.data.calc_loop_triangles();coords=[o.matrix_world@v.co for v in o.data.vertices];bounds=[[min(v[i] for v in coords),max(v[i] for v in coords)] for i in range(3)]
uvs=[tuple(l.uv) for l in o.data.uv_layers.active.data];assert all(0<=u<=1 and 0<=v<=1 for u,v in uvs)
stats={'vertices':len(o.data.vertices),'triangles':len(o.data.loop_triangles),'bounds_xyz':bounds,'facade_direction':'+Y Blender (upright symmetrical V4)','final_bbox_scale':scales,'pivot':list(o.location),'uv_minmax':[[min(p[i] for p in uvs),max(p[i] for p in uvs)] for i in range(2)]}
with open(os.path.join(prev,'stats.json'),'w') as f:json.dump(stats,f,indent=2)
bpy.ops.export_scene.fbx(filepath=os.path.join(dst,'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_anim=False,path_mode='RELATIVE')
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(os.path.dirname(__file__),'LeaningWardrobe.blend'))
# Preview stage not part of game.
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.003));floor=bpy.context.object
fm=bpy.data.materials.new('Preview studio only');fm.use_nodes=True;fb=next((x for x in fm.node_tree.nodes if x.type=='BSDF_PRINCIPLED'),None) or fm.node_tree.nodes.new('ShaderNodeBsdfPrincipled');fo=next((x for x in fm.node_tree.nodes if x.type=='OUTPUT_MATERIAL'),None) or fm.node_tree.nodes.new('ShaderNodeOutputMaterial');fm.node_tree.links.new(fb.outputs[0],fo.inputs['Surface']);fb.inputs['Base Color'].default_value=(.105,.12,.128,1);floor.data.materials.append(fm)
sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=20;sc.cycles.use_denoising=True;sc.render.threads_mode='FIXED';sc.render.threads=2;sc.render.resolution_x=600;sc.render.resolution_y=600;sc.render.resolution_percentage=100;sc.world.color=(.18,.19,.2)
def area(n,p,e,c,size):
    bpy.ops.object.light_add(type='AREA',location=p);o=bpy.context.object;o.name=n;o.data.energy=e;o.data.color=c;o.data.shape='DISK';o.data.size=size;o.rotation_euler=(Vector((.056,0,1.0))-o.location).to_track_quat('-Z','Y').to_euler()
area('Soft cool window',(-2.2,3.8,4.0),430,(.78,.87,1),2.6);area('Warm side fill',(2.4,2.1,2.7),185,(1,.79,.6),2.2);area('Rim',(.5,-2.7,3.5),160,(.85,.9,1),2.5)
bpy.ops.object.camera_add();cam=bpy.context.object;sc.camera=cam;cam.data.type='ORTHO'
for n,p,scale in [('LeaningWardrobe_34',(2.25,4.3,2.4),2.9),('LeaningWardrobe_gameplay',(.8,3.5,1.02+math.tan(math.radians(52))*math.sqrt(.8**2+3.5**2)),2.9)]:
    cam.location=p;cam.rotation_euler=(Vector((.056,0,1.02))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=scale;sc.render.filepath=os.path.join(prev,n+'.png');bpy.ops.render.render(write_still=True)
print('MODEL_STATS',stats)