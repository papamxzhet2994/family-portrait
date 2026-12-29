"""Original aged ceramic pedestal washbasin; +Y front matches adapted Kenney legacy FBX."""
import bpy, math, numpy as np, os, json
from mathutils import Vector
from math import sin, cos, pi
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
root=os.path.abspath(os.path.join(os.path.dirname(__file__),'../../..'))
dst=os.path.join(root,'Assets','_Game','Resources','ChildhoodIFurniture','KenneyWashbasin')
prev=os.path.join(root,'Previews')
N=1024; W=N//4; H=N//2
rng=np.random.default_rng(551);v,u=np.mgrid[0:H,0:W];x=u/W;y=v/H
alb=np.ones((N,N,4),np.float32);surf=np.ones_like(alb)
# ivory ceramic outside, water-stained inner bowl, worn chrome, drain dark, glaze edge, tarnished metal, dark rubber, porcelain pedestal
colors=[(.72,.675,.57),(.69,.66,.55),(.49,.50,.475),(.038,.041,.039),(.76,.71,.61),(.27,.255,.20),(.10,.092,.075),(.70,.665,.56)]
rough=[.35,.39,.27,.87,.32,.49,.79,.43];metal=[0,0,.92,0,0,.72,0,0]
for k,b in enumerate(colors):
    noise=rng.random((H,W))-.5
    broad=.020*np.sin(x*17+y*12)*np.sin(x*9-y*28)+.014*np.cos(x*56+y*10)
    val=noise*.032+broad
    rgb=np.clip(np.array(b)[None,None,:]*(1+val[:,:,None]*3),0,1)
    if k==1:
        stain=(.085*np.exp(-((y-.90)/.115)**2)+.04*np.exp(-((y-.57)/.035)**2))*(.6+.4*np.cos(x*6*pi+.8))
        rgb*=1-stain[:,:,None]*np.array([.80,.36,1.20])[None,None,:]
    if k in (0,7):
        streak=.075*np.exp(-((x-.24)/.04)**2)*np.exp(-((y-.37)/.34)**2)+.055*np.exp(-((x-.78)/.025)**2)*np.exp(-((y-.7)/.24)**2)
        rgb*=1-streak[:,:,None]*np.array([.8,.45,1.1])
    if k in (2,5):
        tarnish=.10*np.exp(-((x-.2)/.16)**2)*np.exp(-((y-.75)/.22)**2)+.06*np.sin(x*21+y*23)**2
        rgb*=1-tarnish[:,:,None]*np.array([.55,.8,1.])
    # very small scratches and chips, sparse age marks
    for j in range(13 if k in (0,1,7) else 6):
        sx=int(rng.integers(10,W-10));sy=int(rng.integers(10,H-15));ln=int(rng.integers(2,11))
        for t in range(ln):
            yy=sy+t;xx=sx+int(t*.34)
            rgb[yy,xx]*=rng.uniform(.78,.93)
    r=k//4;c=k%4
    alb[r*H:(r+1)*H,c*W:(c+1)*W,:3]=rgb
    surf[r*H:(r+1)*H,c*W:(c+1)*W,:3]=metal[k]
    surf[r*H:(r+1)*H,c*W:(c+1)*W,3]=np.clip(1-rough[k]+noise*.035,0,1)
def image(n,data,linear=False):
    im=bpy.data.images.new(n,width=N,height=N,alpha=True)
    im.colorspace_settings.name='Non-Color' if linear else 'sRGB';im.pixels.foreach_set(data.flatten());im.filepath_raw=os.path.join(dst,n+'.png');im.file_format='PNG';im.save();return im
a=image('WashbasinAlbedo',alb);s=image('WashbasinSurface',surf,True)
m=bpy.data.materials.new('FPR_KenneyWashbasin');m.use_nodes=True
n=m.node_tree.nodes;l=m.node_tree.links
bs=next((x for x in n if x.type=='BSDF_PRINCIPLED'),None) or n.new('ShaderNodeBsdfPrincipled');out=next((x for x in n if x.type=='OUTPUT_MATERIAL'),None) or n.new('ShaderNodeOutputMaterial')
l.new(bs.outputs[0],out.inputs['Surface']);tx=n.new('ShaderNodeTexImage');tx.image=a;l.new(tx.outputs['Color'],bs.inputs['Base Color'])
tsx=n.new('ShaderNodeTexImage');tsx.image=s;sep=n.new('ShaderNodeSeparateColor');l.new(tsx.outputs['Color'],sep.inputs[0]);l.new(sep.outputs[0],bs.inputs['Metallic'])
inv=n.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;l.new(tsx.outputs['Alpha'],inv.inputs[1]);l.new(inv.outputs[0],bs.inputs['Roughness'])
objs=[]
def mesh(n,verts,faces,face_uv,tile,sm=True):
    data=bpy.data.meshes.new(n);data.from_pydata(verts,[],faces);data.update();o=bpy.data.objects.new(n,data);bpy.context.collection.objects.link(o)
    uv=data.uv_layers.new(name='UVMap')
    for p in data.polygons:
        p.use_smooth=sm
        k=tile[p.index] if isinstance(tile,list) else tile
        for li,(u,v) in zip(p.loop_indices,face_uv[p.index]):
            uv.data[li].uv=((k%4+.035+.93*u)/4,(k//4+.025+.95*v)/2)
    data.materials.append(m);objs.append(o);return o
def rings(n,profiles,segments=56,tiles=0,cap=True):
    verts=[];faces=[];uv=[];ts=[]
    for rx,ry,cy,z,shape in profiles:
        for i in range(segments):
            theta=2*pi*i/segments; c=cos(theta)
            # rounded D outline flattened at wall, varied radii for bowl cross-section
            yy=c if (c>=0 or shape=='ell') else -abs(c)**.35
            verts.append((rx*sin(theta),cy+ry*yy,z))
    for j in range(len(profiles)-1):
        for i in range(segments):
            q=(i+1)%segments;faces.append((j*segments+i,j*segments+q,(j+1)*segments+q,(j+1)*segments+i))
            uv.append(((i/segments,j/(len(profiles)-1)),((i+1)/segments,j/(len(profiles)-1)),((i+1)/segments,(j+1)/(len(profiles)-1)),(i/segments,(j+1)/(len(profiles)-1))))
            ts.append(tiles[j] if isinstance(tiles,list) else tiles)
    if cap:
        for j in (0,len(profiles)-1):
            ids=tuple(j*segments+i for i in range(segments));faces.append(ids if j else tuple(reversed(ids)));uv.append(tuple((.5+.46*sin(i*2*pi/segments),.5+.46*cos(i*2*pi/segments)) for i in range(segments)));ts.append(tiles[0 if j==0 else -1] if isinstance(tiles,list) else tiles)
    return mesh(n,verts,faces,uv,ts)
# exact legacy dimensions
X=.5221428275/2;Y=.4453571439/2
# tall sculpted vitreous china pedestal, slightly flared foot and collar
rings('Glazed ceramic pedestal',[
 (.125,.108,-.034,0,'D'),(.139,.119,-.034,.012,'D'),(.140,.120,-.034,.032,'D'),
 (.131,.110,-.034,.052,'D'),(.107,.091,-.046,.102,'D'),(.095,.078,-.055,.245,'D'),
 (.092,.076,-.055,.390,'D'),(.106,.09,-.046,.542,'D'),(.129,.112,-.026,.592,'D'),
 (.137,.118,-.021,.616,'D')],segments=56,tiles=7)
# Real concave basin: continuous closed outer shell, rim, inner bowl and drain ring.
profiles=[
 (.145,.115,-.012,.596,'D'),(.158,.126,-.008,.604,'D'),
 (.193,.153,-.002,.620,'D'),(.230,.190,0,.648,'D'),
 (.250,.211,0,.681,'D'),(X,Y,0,.717,'D'),
 (X,Y,0,.728,'D'),(.255,.217,0,.741,'D'),
 (.246,.207,0,.749,'D'),(.209,.149,.031,.749,'ell'),
 (.201,.142,.031,.742,'ell'),(.194,.134,.031,.728,'ell'),
 (.181,.119,.030,.703,'ell'),(.163,.101,.027,.681,'ell'),
 (.131,.082,.024,.657,'ell'),(.095,.059,.022,.640,'ell'),
 (.058,.038,.020,.631,'ell'),(.024,.024,.019,.628,'ell'),
 (.015,.015,.019,.620,'ell')]
rings('True basin shell with concave drain floor',profiles,segments=80,tiles=[0,0,0,0,0,4,4,4,4,1,1,1,1,1,1,1,1,3],cap=True)
# chrome drain flange and deep black recess
rings('Chrome drain flange',[(.023,.023,.019,.628,'ell'),(.022,.022,.019,.631,'ell'),(.019,.019,.019,.632,'ell'),(.014,.014,.019,.630,'ell'),(.012,.012,.019,.624,'ell')],segments=36,tiles=[2,2,2,5],cap=False)
rings('Drain black recess',[(.014,.014,.019,.621,'ell'),(.014,.014,.019,.623,'ell')],segments=24,tiles=3)
# local tubular metal forms. UVs follow direction; smooth curved spout.
def tube(n,points,radii,tile,segments=14):
    verts=[];faces=[];uv=[]
    for j,p in enumerate(points):
        pos=Vector(p)
        tang=Vector(points[min(j+1,len(points)-1)])-Vector(points[max(j-1,0)])
        tang.normalize()
        side=tang.cross(Vector((1,0,0)))
        if side.length<.05:side=tang.cross(Vector((0,0,1)))
        side.normalize(); normal=tang.cross(side).normalized()
        for i in range(segments):
            theta=2*pi*i/segments;verts.append(tuple(pos+(side*cos(theta)+normal*sin(theta))*radii[j]))
    for j in range(len(points)-1):
        for i in range(segments):
            q=(i+1)%segments;faces.append((j*segments+i,j*segments+q,(j+1)*segments+q,(j+1)*segments+i))
            uv.append(((i/segments,j/(len(points)-1)),((i+1)/segments,j/(len(points)-1)),((i+1)/segments,(j+1)/(len(points)-1)),(i/segments,(j+1)/(len(points)-1))))
    for j in [0,len(points)-1]:
        ids=tuple(j*segments+i for i in range(segments));faces.append(ids if j else tuple(reversed(ids)));uv.append(tuple((.5+.45*cos(i*2*pi/segments),.5+.45*sin(i*2*pi/segments)) for i in range(segments)))
    return mesh(n,verts,faces,uv,tile)
# drain cross strainer with narrow authentic polished ribs
for ang in [0,pi/2]:
    p1=(-.013*cos(ang),.019-.013*sin(ang),.627);p2=(.013*cos(ang),.019+.013*sin(ang),.627)
    tube('Drain cross strainer',[p1,p2],[.0014,.0014],2,10)
# rear deck integrated with old tap: classic plinth and curved neck.
cy=-.163
rings('Faucet base old nickel collar',[(.030,.025,cy,.748,'ell'),(.035,.028,cy,.753,'ell'),(.034,.027,cy,.758,'ell'),(.024,.023,cy,.763,'ell'),(.022,.022,cy,.788,'ell'),(.024,.024,cy,.796,'ell')],segments=40,tiles=[5,2,2,2,2])
# bent spout from body to mouth, authentic thickness and downward nozzle
points=[];radii=[]
for i in range(25):
    t=i/24
    # cubic Bezier: starts rear body rising outward, finishes over rear of bowl
    p0=Vector((0,cy,.786));p1=Vector((0,cy+.020,.833));p2=Vector((0,-.055,.837));p3=Vector((0,-.041,.787))
    p=(1-t)**3*p0+3*(1-t)**2*t*p1+3*(1-t)*t*t*p2+t**3*p3
    points.append(tuple(p));radii.append(.0105+ .0020*(1-t))
tube('Curved nickel faucet spout',points,radii,2,18)
rings('Spout aerator',[(.014,.014,-.041,.777,'ell'),(.014,.014,-.041,.787,'ell'),(.012,.012,-.041,.791,'ell')],segments=32,tiles=[5,2])
rings('Dark water outlet',[(.009,.009,-.041,.776,'ell'),(.010,.010,-.041,.777,'ell')],segments=24,tiles=3)
# compact cross handle control, 860mm absolute top as original.
rings('Tap valve stem',[(.011,.011,cy,.788,'ell'),(.014,.014,cy,.807,'ell'),(.013,.013,cy,.828,'ell'),(.010,.010,cy,.841,'ell')],segments=32,tiles=2)
for ang in [0,pi/2]:
    p0=(-.024*cos(ang),cy-.024*sin(ang),.844);p1=(.024*cos(ang),cy+.024*sin(ang),.844)
    tube('Cross handle', [p0,p1],[.006,.006],2,14)
    for sign in (-1,1):
        # rounded knob end, short vertical decorative cap without overshooting height
        xx=sign*.025*cos(ang); yy=cy+sign*.025*sin(ang)
        tube('Cross handle end',[(xx,yy,.840),(xx,yy,.847)],[.0065,.0055],2,14)
rings('Porcelain center cap',[(.009,.009,cy,.847,'ell'),(.012,.012,cy,.851,'ell'),(.011,.011,cy,.856,'ell'),(.007,.007,cy,.860,'ell')],segments=32,tiles=[2,4,4])
# One mesh, UV atlas, export with legacy front +Y.
bpy.ops.object.select_all(action='DESELECT')
for o in objs:o.select_set(True)
bpy.context.view_layer.objects.active=objs[0];bpy.ops.object.join();o=bpy.context.object;o.name='KenneyWashbasin';bpy.ops.object.origin_set(type='ORIGIN_CURSOR',center='MEDIAN')
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
o.data.calc_loop_triangles()
coords=[o.matrix_world@v.co for v in o.data.vertices]
bounds=[[min(v[i] for v in coords),max(v[i] for v in coords)] for i in range(3)]
stats={'vertices':len(o.data.vertices),'triangles':len(o.data.loop_triangles),'bounds_xyz':bounds,'facade_direction':'+Y Blender / original legacy equivalent'}
with open(os.path.join(prev,'stats.json'),'w') as f:json.dump(stats,f,indent=2)
bpy.ops.export_scene.fbx(filepath=os.path.join(dst,'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_anim=False,path_mode='RELATIVE')
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(os.path.dirname(__file__),'KenneyWashbasin.blend'))
# Preview stage only, never exported
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.003));floor=bpy.context.object
fm=bpy.data.materials.new('Preview studio only');fm.use_nodes=True;fb=next((x for x in fm.node_tree.nodes if x.type=='BSDF_PRINCIPLED'),None) or fm.node_tree.nodes.new('ShaderNodeBsdfPrincipled');fo=next((x for x in fm.node_tree.nodes if x.type=='OUTPUT_MATERIAL'),None) or fm.node_tree.nodes.new('ShaderNodeOutputMaterial')
fm.node_tree.links.new(fb.outputs[0],fo.inputs['Surface']);fb.inputs['Base Color'].default_value=(.105,.12,.128,1);floor.data.materials.append(fm)
sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=20;sc.cycles.use_denoising=True;sc.render.threads_mode='FIXED';sc.render.threads=2
sc.render.resolution_x=600;sc.render.resolution_y=600;sc.render.resolution_percentage=100;sc.world.color=(.18,.19,.2)
def area(n,p,e,c,size):
    bpy.ops.object.light_add(type='AREA',location=p);o=bpy.context.object;o.name=n;o.data.energy=e;o.data.color=c;o.data.shape='DISK';o.data.size=size;o.rotation_euler=(Vector((0,0,.46))-o.location).to_track_quat('-Z','Y').to_euler()
area('Soft cool window',(-1.3,1.8,2.1),135,(.78,.87,1),1.6);area('Warm side fill',(1.4,1.1,1.4),65,(1,.79,.6),1.35);area('Rim',(.5,-1.7,1.8),80,(.85,.9,1),1.5)
bpy.ops.object.camera_add();cam=bpy.context.object;sc.camera=cam;cam.data.type='ORTHO'
for n,p,scale in [('Washbasin_34',(1.25,2.3,1.36),1.22),('Washbasin_gameplay',(.45,2.,.43+math.tan(math.radians(52))*math.sqrt(.45**2+2**2)),1.28)]:
    cam.location=p;cam.rotation_euler=(Vector((0,0,.43))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=scale
    sc.render.filepath=os.path.join(prev,n+'.png');bpy.ops.render.render(write_still=True)
print('MODEL_STATS',stats)