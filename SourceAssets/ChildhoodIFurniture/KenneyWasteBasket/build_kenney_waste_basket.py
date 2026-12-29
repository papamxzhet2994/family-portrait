"""Original aged pedal wastebasket (legacy was closed lidded pedal bin). Exact local bounds and +Y pedal."""
import bpy, math, numpy as np, os, json
from mathutils import Vector
from math import pi, sin, cos
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
root=os.path.abspath(os.path.join(os.path.dirname(__file__),'../../..'))
dst=os.path.join(root,'Assets','_Game','Resources','ChildhoodIFurniture','KenneyWasteBasket');prev=os.path.join(root,'Previews')
N=512;W=N//4;H=N//2
rng=np.random.default_rng(4118);v,u=np.mgrid[0:H,0:W];x=u/W;y=v/H
alb=np.ones((N,N,4),np.float32);surf=np.ones_like(alb)
# muted green-grey enamel, darker enamel lid, worn bare metal, rubber, inside galvanised, old rust, seam, tread
colors=[(.17,.225,.157),(.14,.180,.127),(.37,.35,.27),(.055,.058,.050),(.23,.25,.23),(.22,.115,.049),(.108,.138,.093),(.10,.10,.079)]
rough=[.55,.50,.42,.88,.69,.78,.62,.75];metal=[.17,.18,.72,0,.49,.12,.19,.15]
for k,b in enumerate(colors):
    fine=rng.random((H,W))-.5
    macro=.026*np.sin(x*11+y*5)*np.sin(x*19-y*33)+.015*np.sin(x*37+y*18)
    val=fine*.060+macro
    if k==2:val+=.016*np.sin(y*125*pi)
    rgb=np.clip(np.array(b)[None,None,:]*(1+val[:,:,None]*3),0,1)
    if k in (0,1,6):
        streak=.075*np.exp(-((x-.22)/.06)**2)*np.exp(-((y-.24)/.28)**2)+.052*np.exp(-((x-.79)/.04)**2)
        rgb*=1-streak[:,:,None]*np.array([.78,.65,.90])[None,None,:]
        for j in range(25):
            sx=int(rng.integers(5,W-5));sy=int(rng.integers(2,H-12));ln=int(rng.integers(2,10))
            for t in range(ln):
                xx=sx+int(t*.2);yy=sy+t
                rgb[yy,xx]=rgb[yy,xx]*.5+np.array([.26,.20,.125])*.5
        for sx,sy,rx,ry in [(12,13,4,2),(96,9,5,3),(116,242,4,3),(45,38,3,7)]:
            chip=((u-sx)/rx)**2+((v-sy)/ry)**2<1+.2*np.sin(v*1.1)
            rgb[chip]=rgb[chip]*.37+np.array([.30,.23,.14])*.63
    r=k//4;c=k%4;alb[r*H:(r+1)*H,c*W:(c+1)*W,:3]=rgb
    surf[r*H:(r+1)*H,c*W:(c+1)*W,:3]=metal[k]
    surf[r*H:(r+1)*H,c*W:(c+1)*W,3]=np.clip(1-rough[k]+fine*.025,0,1)
def image(n,data,linear=False):
    im=bpy.data.images.new(n,width=N,height=N,alpha=True)
    im.colorspace_settings.name='Non-Color' if linear else 'sRGB';im.pixels.foreach_set(data.flatten());im.filepath_raw=os.path.join(dst,n+'.png');im.file_format='PNG';im.save();return im
a=image('KenneyWasteBasketAlbedo',alb);s=image('KenneyWasteBasketSurface',surf,True)
m=bpy.data.materials.new('FPR_KenneyWasteBasket');m.use_nodes=True;n=m.node_tree.nodes;l=m.node_tree.links
bs=next((x for x in n if x.type=='BSDF_PRINCIPLED'),None) or n.new('ShaderNodeBsdfPrincipled');out=next((x for x in n if x.type=='OUTPUT_MATERIAL'),None) or n.new('ShaderNodeOutputMaterial')
l.new(bs.outputs[0],out.inputs['Surface']);tx=n.new('ShaderNodeTexImage');tx.image=a;l.new(tx.outputs['Color'],bs.inputs['Base Color'])
tsx=n.new('ShaderNodeTexImage');tsx.image=s;sep=n.new('ShaderNodeSeparateColor');l.new(tsx.outputs['Color'],sep.inputs[0]);l.new(sep.outputs[0],bs.inputs['Metallic'])
inv=n.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;l.new(tsx.outputs['Alpha'],inv.inputs[1]);l.new(inv.outputs[0],bs.inputs['Roughness'])
objs=[]
def mapuv(p,k):
    u,v=p;return ((k%4+.035+.93*u)/4,(k//4+.025+.95*v)/2)
def mesh(n,verts,faces,uvs,tile,sm=True):
    data=bpy.data.meshes.new(n);data.from_pydata(verts,[],faces);data.update();o=bpy.data.objects.new(n,data);bpy.context.collection.objects.link(o)
    uv=data.uv_layers.new(name='UVMap')
    for p in data.polygons:
        p.use_smooth=sm
        k=tile[p.index] if isinstance(tile,list) else tile
        for li,uvv in zip(p.loop_indices,uvs[p.index]):uv.data[li].uv=mapuv(uvv,k)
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
def rings(n,profiles,segments=48,tiles=0,cap=True,rib=False):
    verts=[];faces=[];uv=[];ts=[]
    for rx,ry,cy,z in profiles:
        for i in range(segments):
            theta=2*pi*i/segments
            # subtle deep-drawn pressed metal surface; no deformation to main silhouette
            wave=1+(0.005*cos(theta*12) if rib and .07<z<.43 else 0)
            verts.append((rx*cos(theta)*wave,cy+ry*sin(theta)*wave,z))
    for j in range(len(profiles)-1):
        for i in range(segments):
            q=(i+1)%segments;ids=(j*segments+i,j*segments+q,(j+1)*segments+q,(j+1)*segments+i);faces.append(ids)
            uv.append(((i/segments,j/(len(profiles)-1)),((i+1)/segments,j/(len(profiles)-1)),((i+1)/segments,(j+1)/(len(profiles)-1)),(i/segments,(j+1)/(len(profiles)-1))))
            ts.append(tiles[j] if isinstance(tiles,list) else tiles)
    if cap:
        for j in (0,len(profiles)-1):
            ids=tuple(j*segments+i for i in range(segments));faces.append(ids if j else tuple(reversed(ids)));uv.append(tuple((.5+.45*cos(i*2*pi/segments),.5+.45*sin(i*2*pi/segments)) for i in range(segments)));ts.append(tiles[0 if j==0 else -1] if isinstance(tiles,list) else tiles)
    return mesh(n,verts,faces,uv,ts)
def tube(n,points,radii,tile,segments=14):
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
# cylindrical lidded pedal trashcan, dimensions exact at x±.118927, pedal and hinge determine depth.
X=.1189272627;Y=.134061694
# substantial shell with real inner wall and solid floor, rounded rolled top lip
profiles=[
(.106,.109,-.006,.010),(.111,.114,-.006,.023),(.113,.116,-.006,.044),
(.113,.116,-.006,.075),(.113,.116,-.006,.418),(.115,.118,-.006,.442),
(.116,.119,-.006,.453),(.114,.117,-.006,.455),(.110,.113,-.006,.449),
(.110,.113,-.006,.421),(.109,.112,-.006,.076),(.106,.109,-.006,.035),(.101,.104,-.006,.031)]
rings('Deep drawn enamel can shell with inner wall',profiles,segments=48,tiles=[0,0,0,0,0,0,2,2,4,4,4,4],cap=True,rib=True)
rings('Rubber bottom protective ring',[(.109,.112,-.006,0),(.114,.117,-.006,.005),(.115,.118,-.006,.017),(.112,.115,-.006,.026)],segments=48,tiles=[3,3,3])
# lower pressed metal surround, simple groove.
rings('Worn lower rolled seam',[(.113,.116,-.006,.041),(.115,.118,-.006,.045),(.115,.118,-.006,.052),(.113,.116,-.006,.057)],segments=48,tiles=[6,0,6])
# closed slightly sloping pressed metal lid: original lid type and measured height maintained
rings('Closed domed pedal bin lid',[(.113,.116,-.006,.450),(.117,.120,-.006,.455),(X,.121,-.006,.462),
(X,.121,-.006,.466),(.115,.117,-.006,.471),(.108,.110,-.006,.483),(.096,.097,-.006,.489),(.071,.072,-.006,.490)],segments=48,tiles=[6,1,1,1,1,1,1],cap=True)
rings('Narrow dark lid gasket',[(.115,.118,-.006,.449),(.116,.119,-.006,.452)],segments=48,tiles=3)
# hinge rear + physical linkage, no extra litter
cube('Rear hinge base plate',(0,-.124,.435),(.066,.016,.045),6,.005)
tube('Rear hinge barrel',[(-.032,-.129,.455),(.032,-.129,.455)],[.005,.005],2,16)
cube('Pedal housing',(0,.108,.028),(.082,.043,.039),6,.008)
cube('Rounded foot pedal',(0,.120,.025),(.101,.028,.022),2,.005)
for i in range(5):
    cube('Pedal nonslip grip ridge',(-.036+i*.018,.123,.036),(.010,.022,.0034),7,.001)
# old narrow rear vertical welded join; subtle, not oversized
cube('Rear welded vertical seam',(0,-.121,.24),(.007,.005,.375),6,.002)
# Fit the exact legacy local bounds and floor base, preserve pivot.
bpy.ops.object.select_all(action='DESELECT')
for o in objs:o.select_set(True)
bpy.context.view_layer.objects.active=objs[0];bpy.ops.object.join();o=bpy.context.object;o.name='KenneyWasteBasket';bpy.ops.object.origin_set(type='ORIGIN_CURSOR',center='MEDIAN')
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
target=[(-.11892726272344589,.11892726272344589),(-.13406166434288025,.13406172394752502),(0.,.49000000953674316)]
coords=[v.co.copy() for v in o.data.vertices];original=[[min(v[i] for v in coords),max(v[i] for v in coords)] for i in range(3)]
scales=[(hi-lo)/(original[i][1]-original[i][0]) for i,(lo,hi) in enumerate(target)]
assert all(.96<s<1.04 for s in scales),scales
def fit(p):return tuple(target[i][0]+(p[i]-original[i][0])*scales[i] for i in range(3))
for v in o.data.vertices:v.co=fit(v.co)
o.data.update();o.data.calc_loop_triangles();coords=[o.matrix_world@v.co for v in o.data.vertices];bounds=[[min(v[i] for v in coords),max(v[i] for v in coords)] for i in range(3)]
uvs=[tuple(l.uv) for l in o.data.uv_layers.active.data]
assert all(0<=u<=1 and 0<=v<=1 for u,v in uvs)
stats={'vertices':len(o.data.vertices),'triangles':len(o.data.loop_triangles),'bounds_xyz':bounds,'facade_direction':'+Y Blender (original pedal side)','pivot':list(o.location),'final_bbox_scale':scales,'uv_minmax':[[min(p[i] for p in uvs),max(p[i] for p in uvs)] for i in range(2)],'body_footprint_xz_m':[.23,.236],'closed_lid':True}
with open(os.path.join(prev,'stats.json'),'w') as f:json.dump(stats,f,indent=2)
bpy.ops.export_scene.fbx(filepath=os.path.join(dst,'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_anim=False,path_mode='RELATIVE')
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(os.path.dirname(__file__),'KenneyWasteBasket.blend'))
# Preview stage not part of game.
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.002));floor=bpy.context.object
fm=bpy.data.materials.new('Preview studio only');fm.use_nodes=True;fb=next((x for x in fm.node_tree.nodes if x.type=='BSDF_PRINCIPLED'),None) or fm.node_tree.nodes.new('ShaderNodeBsdfPrincipled');fo=next((x for x in fm.node_tree.nodes if x.type=='OUTPUT_MATERIAL'),None) or fm.node_tree.nodes.new('ShaderNodeOutputMaterial');fm.node_tree.links.new(fb.outputs[0],fo.inputs['Surface']);fb.inputs['Base Color'].default_value=(.105,.12,.128,1);floor.data.materials.append(fm)
sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=20;sc.cycles.use_denoising=True;sc.render.threads_mode='FIXED';sc.render.threads=2;sc.render.resolution_x=600;sc.render.resolution_y=600;sc.render.resolution_percentage=100;sc.world.color=(.18,.19,.2)
def area(n,p,e,c,size):
    bpy.ops.object.light_add(type='AREA',location=p);o=bpy.context.object;o.name=n;o.data.energy=e;o.data.color=c;o.data.shape='DISK';o.data.size=size;o.rotation_euler=(Vector((0,0,.245))-o.location).to_track_quat('-Z','Y').to_euler()
area('Soft cool window',(-.75,1.05,1.2),65,(.78,.87,1),.85);area('Warm side fill',(.8,.65,.82),35,(1,.79,.6),.75);area('Rim',(.28,-1.0,1.0),40,(.85,.9,1),.9)
bpy.ops.object.camera_add();cam=bpy.context.object;sc.camera=cam;cam.data.type='ORTHO'
for n,p,scale in [('KenneyWasteBasket_34',(.65,1.3,.72),.73),('KenneyWasteBasket_gameplay',(.24,1.0,.245+math.tan(math.radians(52))*math.sqrt(.24**2+1**2)),.73)]:
    cam.location=p;cam.rotation_euler=(Vector((0,0,.245))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=scale;sc.render.filepath=os.path.join(prev,n+'.png');bpy.ops.render.render(write_still=True)
print('MODEL_STATS',stats)