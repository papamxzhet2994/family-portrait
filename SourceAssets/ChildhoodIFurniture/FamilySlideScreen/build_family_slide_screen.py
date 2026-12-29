"""Original 3D slide-projection screen. Preserves existing childhood photograph shot and legacy pivot/AABB."""
import bpy, bmesh, math, numpy as np, os, json, hashlib
from mathutils import Vector
from math import pi, sin, cos
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
root=os.path.abspath(os.path.join(os.path.dirname(__file__),'../../..'))
dst=os.path.join(root,'Assets','_Game','Resources','ChildhoodIFurniture','FamilySlideScreen')
prev=os.path.join(root,'Previews')
repo=root if os.path.exists(os.path.join(root,'Assets','_Game','Art','Textures','V4 Family Print.jpg')) else os.path.abspath(os.path.join(root,'..','..'))
original=os.path.join(repo,'Assets','_Game','Resources','RewardModels','childhood_photograph','DevelopedPrint.png')
assert os.path.isfile(original)
print_image=bpy.data.images.load(original)
sw,sh=print_image.size
assert (sw,sh)==(1024,1024),(sw,sh)
tmp=np.empty((sh*sw*4,),dtype=np.float32);print_image.pixels.foreach_get(tmp)
crop=tmp.reshape(sh,sw,4)[554:996,40:983,:]
pw,ph=640,300
def resample_crop(crop):
    yy=np.linspace(0,crop.shape[0]-1,ph);xx=np.linspace(0,crop.shape[1]-1,pw)
    y0=np.floor(yy).astype(int);x0=np.floor(xx).astype(int)
    y1=np.minimum(y0+1,crop.shape[0]-1);x1=np.minimum(x0+1,crop.shape[1]-1)
    wy=(yy-y0)[:,None,None];wx=(xx-x0)[None,:,None]
    return np.array((crop[y0[:,None],x0[None,:]]*(1-wx)*(1-wy)+crop[y0[:,None],x1[None,:]]*wx*(1-wy)+crop[y1[:,None],x0[None,:]]*(1-wx)*wy+crop[y1[:,None],x1[None,:]]*wx*wy),dtype=np.float32)
photo=resample_crop(crop)
photo_hash=hashlib.sha256(photo.tobytes()).hexdigest()
N=1024;fabric_y=352;H=N-fabric_y
rng=np.random.default_rng(411)
alb=np.ones((N,N,4),np.float32);surf=np.ones_like(alb)
# purpose-built large fabric atlas region. Image pixels copied unedited at source resolution.
v,u=np.mgrid[0:H,0:N];x=u/N;y=v/H
noise=rng.random((H,N))-.5
wrinkle=.029*np.sin(x*11+y*7)*np.sin(x*5-y*12)+.018*np.sin(x*37+y*18)+.012*np.cos(x*65-y*8)
weave=.012*np.sin(x*450*pi)*np.sin(y*320*pi)
shadow=.042*np.exp(-((x-.08)/.10)**2)+.028*np.exp(-((x-.92)/.07)**2)
rgb=np.array([.50,.455,.342])[None,None,:]*(1+(noise*.060+wrinkle+weave-shadow)[:,:,None]*3)
rgb=np.clip(rgb,0,1)
# Irregular water rings and mild oxidation around the photo (photo itself overwritten below).
for cx,cy,sx,sy,amount in [(.15,.16,.12,.17,.22),(.88,.82,.08,.16,.23),(.75,.11,.21,.065,.16),(.08,.72,.07,.19,.16)]:
    rad=np.sqrt(((x-cx)/sx)**2+((y-cy)/sy)**2)
    boundary=1+.09*np.sin(x*36+y*29)+.055*np.cos(x*105-y*57)
    stain=amount*(.40*np.exp(-rad**2)+.55*np.exp(-((rad-boundary)/.22)**2))
    rgb*=1-stain[:,:,None]*np.array([.8,.90,1.42])[None,None,:]
# faded variably frayed woven border with dashed stitches
edge=np.minimum(np.minimum(x,1-x),np.minimum(y,1-y))
edgew=.036+.005*np.sin(x*46+y*31)+.0027*np.sin(x*142+y*91)
dark=np.array([.12,.111,.080])[None,None,:]*(1+(noise*.15+wrinkle)[:,:,None])
worn=(edge<.012)*(.22+.15*np.sin(x*79+y*82)**2)
dark=dark*(1-worn[:,:,None])+np.array([.30,.25,.15])*worn[:,:,None]
rgb=np.where((edge<edgew)[:,:,None],dark,rgb)
stitch=(np.abs(edge-edgew+.006)<.0017)&(np.sin((x+y)*510)>-.12)
rgb=np.where(stitch[:,:,None],np.array([.36,.30,.195])[None,None,:],rgb)
for cx,cy in [(.19,.084),(.86,.64),(.08,.38),(.76,.88)]:
    patch=np.exp(-((x-cx)/.025)**2-((y-cy)/.04)**2)
    rgb=rgb*(1-.12*patch[:,:,None])+np.array([.44,.35,.21])*.12*patch[:,:,None]
alb[fabric_y:,:,:3]=rgb
surf[fabric_y:,:,:3]=0;surf[fabric_y:,:,3]=.17
px=(N-pw)//2;py=fabric_y+(H-ph)//2
alb[py:py+ph,px:px+pw,:]=photo
assert np.array_equal(alb[py:py+ph,px:px+pw,:],photo)
# lower atlas strips: painted graphite, aged nickel, rubber, backside canvas, old tape.
tile_width=204
colors=[(.105,.112,.076),(.32,.28,.19),(.063,.056,.043),(.225,.186,.126),(.43,.34,.19)]
rough=[.70,.52,.84,.86,.86];metal=[.12,.58,0,0,0]
v,u=np.mgrid[0:fabric_y,0:tile_width];x=u/tile_width;y=v/fabric_y
for k,b in enumerate(colors):
    noise=rng.random((fabric_y,tile_width))-.5
    broad=.022*np.sin(x*13+y*8)*np.cos(y*25-x*7)+.018*np.sin(x*37-y*5)
    val=noise*.065+broad
    if k==1:val+=.015*np.sin(y*210*pi)
    if k in (3,4):val+=.013*np.sin(x*180*pi)*np.sin(y*220*pi)
    rgb=np.clip(np.array(b)[None,None,:]*(1+val[:,:,None]*3),0,1)
    if k in (0,1):
        for j in range(42):
            sx=int(rng.integers(10,tile_width-10));sy=int(rng.integers(10,fabric_y-18));ln=int(rng.integers(3,14))
            for t in range(ln):rgb[sy+t,sx+int(t*.2)]=rgb[sy+t,sx+int(t*.2)]*.5+np.array([.18,.105,.053])*.5
    if k==0:
        for cx,cy in [(.16,.18),(.74,.82),(.92,.44)]:
            patch=np.exp(-((x-cx)/.075)**2-((y-cy)/.11)**2)*(.6+.4*np.sin(x*80+y*37)**2)
            rgb=rgb*(1-.32*patch[:,:,None])+np.array([.31,.16,.075])*.32*patch[:,:,None]
    c=k*tile_width
    alb[:fabric_y,c:c+tile_width,:3]=rgb
    surf[:fabric_y,c:c+tile_width,:3]=metal[k]
    surf[:fabric_y,c:c+tile_width,3]=np.clip(1-rough[k]+noise*.03,0,1)
def image(n,data,linear=False):
    im=bpy.data.images.new(n,width=N,height=N,alpha=True)
    im.colorspace_settings.name='Non-Color' if linear else 'sRGB';im.pixels.foreach_set(data.flatten());im.filepath_raw=os.path.join(dst,n+'.png');im.file_format='PNG';im.save();return im
a=image('FamilySlideScreenAlbedo',alb);s=image('FamilySlideScreenSurface',surf,True)
m=bpy.data.materials.new('FPR_FamilySlideScreen');m.use_nodes=True;n=m.node_tree.nodes;l=m.node_tree.links
bs=next((x for x in n if x.type=='BSDF_PRINCIPLED'),None) or n.new('ShaderNodeBsdfPrincipled');out=next((x for x in n if x.type=='OUTPUT_MATERIAL'),None) or n.new('ShaderNodeOutputMaterial')
l.new(bs.outputs[0],out.inputs['Surface']);tx=n.new('ShaderNodeTexImage');tx.image=a;l.new(tx.outputs['Color'],bs.inputs['Base Color'])
tsx=n.new('ShaderNodeTexImage');tsx.image=s;sep=n.new('ShaderNodeSeparateColor');l.new(tsx.outputs['Color'],sep.inputs[0]);l.new(sep.outputs[0],bs.inputs['Metallic'])
inv=n.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;l.new(tsx.outputs['Alpha'],inv.inputs[1]);l.new(inv.outputs[0],bs.inputs['Roughness'])
objs=[]
def mapuv(p,k):
    u,v=p
    if k=='front':return ((2+(1-u)*(N-4))/N,(fabric_y+2+v*(H-4))/N)
    return ((k*tile_width+3+u*(tile_width-6))/N,(3+v*(fabric_y-6))/N)
def mesh(n,verts,faces,uvs,tile,sm=True):
    data=bpy.data.meshes.new(n);data.from_pydata(verts,[],faces);data.update();o=bpy.data.objects.new(n,data);bpy.context.collection.objects.link(o)
    uv=data.uv_layers.new(name='UVMap')
    for p in data.polygons:
        p.use_smooth=sm
        for li,uvv in zip(p.loop_indices,uvs[p.index]):uv.data[li].uv=mapuv(uvv,tile)
    data.materials.append(m);objs.append(o);return o
def cube(n,p,d,tile,b=.003,rot=(0,0,0)):
    bpy.ops.mesh.primitive_cube_add(size=1,location=p);o=bpy.context.object;o.name=n;o.dimensions=d;o.rotation_euler=rot
    if b:
        bpy.context.view_layer.objects.active=o;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
        mod=o.modifiers.new('Soft worn edges','BEVEL');mod.width=b;mod.segments=2;bpy.ops.object.modifier_apply(modifier=mod.name)
        mod=o.modifiers.new('Weighted normals','WEIGHTED_NORMAL');mod.keep_sharp=True;bpy.ops.object.modifier_apply(modifier=mod.name)
    o.data.uv_layers.active.name='UVMap'
    for loop in o.data.uv_layers.active.data:loop.uv=mapuv(loop.uv,tile)
    o.data.materials.append(m);objs.append(o);return o
def tube(n,points,radii,tile,segments=16):
    verts=[];faces=[];uv=[]
    for j,p in enumerate(points):
        pos=Vector(p);tang=Vector(points[min(j+1,len(points)-1)])-Vector(points[max(j-1,0)]);tang.normalize()
        side=tang.cross(Vector((0,0,1)))
        if side.length<.05:side=tang.cross(Vector((1,0,0)))
        side.normalize();norm=tang.cross(side).normalized()
        for i in range(segments):
            theta=2*pi*i/segments;verts.append(tuple(pos+(side*cos(theta)+norm*sin(theta))*radii[j]))
    for j in range(len(points)-1):
        for i in range(segments):
            q=(i+1)%segments;faces.append((j*segments+i,j*segments+q,(j+1)*segments+q,(j+1)*segments+i))
            uv.append(((i/segments,j/(len(points)-1)),((i+1)/segments,j/(len(points)-1)),((i+1)/segments,(j+1)/(len(points)-1)),(i/segments,(j+1)/(len(points)-1))))
    for j in (0,len(points)-1):
        ids=tuple(j*segments+i for i in range(segments));faces.append(ids if j else tuple(reversed(ids)));uv.append(tuple((.5+.45*cos(i*2*pi/segments),.5+.45*sin(i*2*pi/segments)) for i in range(segments)))
    return mesh(n,verts,faces,uv,tile)
# Foldable telescoping pole sits at the original rear (-Y) offset, preserving pivot.
tube('Main painted stand pole',[(0,-.08,.115),(0,-.08,.30),(.018,-.073,.77),(.031,-.066,1.28)],[.023,.024,.024,.022],0,18)
tube('Exposed telescoping nickel pole',[(.030,-.066,1.23),(.042,-.056,1.70),(.046,-.053,1.89)],[.015,.014,.014],1,18)
tube('Height adjustment collar',[(.017,-.073,.725),(.017,-.073,.732),(.018,-.073,.78),(.018,-.073,.786)],[.030,.034,.034,.028],0,24)
tube('Height-lock pin',[(.033,-.073,.757),(.062,-.073,.757),(.073,-.073,.757)],[.009,.008,.012],1,12)
tube('Tripod folding hinge collar',[(0,-.08,.267),(0,-.08,.278),(0,-.08,.320),(0,-.08,.327)],[.029,.038,.038,.029],0,24)
# Three legs, real rubber foot pads, historical hinge rods.
for i in range(3):
    ang=i*2*pi/3+.5
    end=(-.30*cos(ang),-.08-.29*sin(ang),.024)
    start=(0,-.08,.30)
    p1=Vector(start);p2=Vector(end)
    tube('Tripod tapered folding leg '+str(i),[start,tuple(p1.lerp(p2,.12)),tuple(p1.lerp(p2,.88)),end],[.022,.021,.017,.017],0,16)
    tube('Soft rubber foot '+str(i),[tuple(p1.lerp(p2,.90)),end],[.0185,.019],2,16)
    tube('Folding steel brace '+str(i),[(0,-.08,.22),tuple(p1.lerp(p2,.57))],[.008,.007],1,12)
# upper roller case with dark painted metal rounded ends and capped hardware.
def roller_xyz(x):
    t=(x+.73)/1.46
    return (x,-.012+.014*sin(pi*t)+.014*(t-.5),1.758-.033*sin(pi*t)+.024*(t-.5))
roller_x=[-.73,-.716,-.69,-.55,-.35,-.18,0,.18,.35,.55,.69,.716,.73]
rads=[.034,.039,.041,.039,.037,.041,.040,.043,.039,.041,.041,.039,.034]
tube('Bent chipped roller case',[roller_xyz(x) for x in roller_x],rads,0,36)
for sx in [-1,1]:
    tube('Dulled roller end cap',[roller_xyz(sx*.699),roller_xyz(sx*.721),roller_xyz(sx*.73)],[.041,.039,.034],1,28)
# center bracket joins upper case to telescoping rod.
cube('Roller mounting bracket',(.043,-.043,1.725),(.115,.075,.069),0,.007)
# fabric with subtle loose folds and lower bar tension; real front/back separate UV sections
NX=48;NZ=24
def textile_xyz(u,v,back=False):
    x=(u-.5)*1.376+.008*sin(v*3*pi+.3)*(2*u-1)**5
    bottom=.837-.014*sin(pi*u)+.021*(u-.5)
    top=roller_xyz((u-.5)*1.376)[2]-.005
    z=bottom+(top-bottom)*v
    # asymmetric and deeper perimeter creases, original photograph across the surviving cloth
    wave=(.019*sin(u*7*pi+v*2.7)+.008*sin(u*17*pi-v*5))*sin(pi*v)*(.33+.67*abs(2*u-1))
    yy=.020+.010*sin(pi*u)*sin(pi*v)+wave+.008*(u-.5)
    return (x,yy-(.004 if back else 0),z)
for back in (False,True):
    verts=[];faces=[];uv=[]
    for j in range(NZ+1):
        for i in range(NX+1):verts.append(textile_xyz(i/NX,j/NZ,back))
    for j in range(NZ):
        for i in range(NX):
            q=j*(NX+1)+i;a0=(i/NX,j/NZ);a1=((i+1)/NX,j/NZ);a2=((i+1)/NX,(j+1)/NZ);a3=(i/NX,(j+1)/NZ)
            if back:faces.append((q,q+1,q+NX+2,q+NX+1));uv.append((a0,a1,a2,a3))
            else:faces.append((q+NX+1,q+NX+2,q+1,q));uv.append((a3,a2,a1,a0))
    mesh('Back woven canvas' if back else 'Front projection textile and exact family photo',verts,faces,uv,3 if back else 'front',True)
# tensioned lower metal slat and capped ends
def bottom_xyz(x):
    u=(x+.69)/1.38
    return (x,.019+.008*(u-.5),.835-.014*sin(pi*u)+.021*(u-.5))
tube('Crooked bottom tension bar',[bottom_xyz(x) for x in [-.69,-.675,-.46,-.23,0,.23,.46,.675,.69]],[.014,.016,.016,.015,.016,.016,.015,.016,.014],0,24)
for sx in [-1,1]:
    tube('Worn bottom bar end cap',[bottom_xyz(sx*.675),bottom_xyz(sx*.690)],[.016,.014],2,16)
# short exposed fibres where the original dark binding begins to fray
for sx,v0 in [(-1,.11),(-1,.15),(-1,.19),(1,.68),(1,.72),(1,.77)]:
    u=0.0 if sx<0 else 1.0
    xx,yy,zz=textile_xyz(u,v0)
    tube('Frayed canvas thread',[(xx,yy+.001,zz),(xx+sx*.008,yy+.004,zz-.004),(xx+sx*.014,yy+.003,zz-.010)],[.0014,.0011,.0007],4,6)
# existing legacy taped print corners: four tiny adhesive strips, aligned to projected print.
# Atlas image sits centrally at 640x300 and stays unaltered.
for sx in [-1,1]:
    for sz in [-1,1]:
        ux=.5+sx*(pw/(2*N)-.015);vz=.5+sz*(ph/(2*H)-.008)
        xx,yy,zz=textile_xyz(ux,vz)
        cube('Original taped picture corner',(xx,yy+.0035,zz),(.075,.007,.029),4,.0015,rot=(0,sx*sz*.14,0))
# One mesh, exact original asymmetric bounds and pivot.
bpy.ops.object.select_all(action='DESELECT')
for o in objs:o.select_set(True)
bpy.context.view_layer.objects.active=objs[0];bpy.ops.object.join();o=bpy.context.object;o.name='FamilySlideScreen';bpy.ops.object.origin_set(type='ORIGIN_CURSOR',center='MEDIAN')
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
# Open textile sheets can be flipped arbitrarily by recalc normals. Enforce photo +Y and back -Y via atlas regions.
bm=bmesh.new();bm.from_mesh(o.data);bm.normal_update();uvlayer=bm.loops.layers.uv.active;flip=[]
for face in bm.faces:
    uvlist=[loop[uvlayer].uv for loop in face.loops]
    if all(uv.y>.35 for uv in uvlist) and face.normal.y<0:
        flip.append(face)
    elif all(.598<uv.x<.797 and uv.y<.35 for uv in uvlist) and face.normal.y>0:
        flip.append(face)
if flip:bmesh.ops.reverse_faces(bm,faces=flip)
bm.normal_update();bm.to_mesh(o.data);bm.free();o.data.update()
target=[(-.7300000190734863,.7300000190734863),(-.24663013219833374,.22124944627285004),(.011845423839986324,1.8899999856948853)]
coords=[v.co.copy() for v in o.data.vertices];original_bounds=[[min(v[i] for v in coords),max(v[i] for v in coords)] for i in range(3)]
scales=[(hi-lo)/(original_bounds[i][1]-original_bounds[i][0]) for i,(lo,hi) in enumerate(target)]
assert all(.94<s<1.06 for s in scales),scales
for v in o.data.vertices:v.co=tuple(target[i][0]+(v.co[i]-original_bounds[i][0])*scales[i] for i in range(3))
o.data.update();o.data.calc_loop_triangles();coords=[o.matrix_world@v.co for v in o.data.vertices];bounds=[[min(v[i] for v in coords),max(v[i] for v in coords)] for i in range(3)]
uvs=[tuple(l.uv) for l in o.data.uv_layers.active.data]
assert all(0<=u<=1 and 0<=v<=1 for u,v in uvs)
stats={'vertices':len(o.data.vertices),'triangles':len(o.data.loop_triangles),'bounds_xyz':bounds,'facade_direction':'+Y Blender original legacy image side','pivot':list(o.location),'final_bbox_scale':scales,'uv_minmax':[[min(p[i] for p in uvs),max(p[i] for p in uvs)] for i in range(2)],'photo_pixels_exact_in_atlas':True,'photo_source_crop':[40,28,943,442],'photo_size':[pw,ph],'photo_buffer_sha256':photo_hash,'photo_source_sha256':hashlib.sha256(open(original,'rb').read()).hexdigest(),'photo_atlas_rect_px':[px,py,pw,ph]}
with open(os.path.join(prev,'stats.json'),'w') as f:json.dump(stats,f,indent=2)
bpy.ops.export_scene.fbx(filepath=os.path.join(dst,'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_anim=False,path_mode='RELATIVE')
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(os.path.dirname(__file__),'FamilySlideScreen.blend'))
# Preview stage not part of game.
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,.009));floor=bpy.context.object
fm=bpy.data.materials.new('Preview studio only');fm.use_nodes=True;fb=next((x for x in fm.node_tree.nodes if x.type=='BSDF_PRINCIPLED'),None) or fm.node_tree.nodes.new('ShaderNodeBsdfPrincipled');fo=next((x for x in fm.node_tree.nodes if x.type=='OUTPUT_MATERIAL'),None) or fm.node_tree.nodes.new('ShaderNodeOutputMaterial');fm.node_tree.links.new(fb.outputs[0],fo.inputs['Surface']);fb.inputs['Base Color'].default_value=(.105,.12,.128,1);floor.data.materials.append(fm)
sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=20;sc.cycles.use_denoising=True;sc.render.threads_mode='FIXED';sc.render.threads=2;sc.render.resolution_x=600;sc.render.resolution_y=600;sc.render.resolution_percentage=100;sc.world.color=(.18,.19,.2)
def area(n,p,e,c,size):
    bpy.ops.object.light_add(type='AREA',location=p);o=bpy.context.object;o.name=n;o.data.energy=e;o.data.color=c;o.data.shape='DISK';o.data.size=size;o.rotation_euler=(Vector((0,0,.94))-o.location).to_track_quat('-Z','Y').to_euler()
area('Soft cool window',(-2.2,3.8,4.0),380,(.78,.87,1),2.6);area('Warm side fill',(2.4,2.1,2.7),150,(1,.79,.6),2.2);area('Rim',(.5,-2.7,3.5),150,(.85,.9,1),2.5)
bpy.ops.object.camera_add();cam=bpy.context.object;sc.camera=cam;cam.data.type='ORTHO'
for n,p,scale in [('FamilySlideScreen_34',(1.7,4.3,1.94),2.48),('FamilySlideScreen_gameplay',(.5,3.5,.94+math.tan(math.radians(52))*math.sqrt(.5**2+3.5**2)),2.48)]:
    cam.location=p;cam.rotation_euler=(Vector((0,0,.94))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=scale;sc.render.filepath=os.path.join(prev,n+'.png');bpy.ops.render.render(write_still=True)
print('MODEL_STATS',stats)