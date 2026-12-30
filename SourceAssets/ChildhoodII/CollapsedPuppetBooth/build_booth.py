import os, sys, math, bpy, numpy as np, json
from math import sin,cos,pi
from mathutils import Vector, Matrix
from pathlib import Path
out=Path(__file__).resolve().parent
repo=next(p for p in Path(__file__).resolve().parents if (p/'Assets/_Game').is_dir() and (p/'SourceAssets/ChildhoodIFurniture/PuppetBooth').is_dir())
# Run in a separate review folder, never regenerate the production prefab implicitly.
out=Path(sys.argv[sys.argv.index('--')+1]).resolve() if '--' in sys.argv else repo/'Builds/FP_CH2_CollapsedBooth_ReviewB'
out.mkdir(parents=True,exist_ok=True)
reviewdir=out
source=repo/'SourceAssets/ChildhoodIFurniture/PuppetBooth/build_puppet_booth.py'
shared=repo/'Assets/_Game/Resources/ChildhoodIFurniture/PuppetBooth'
# Reuse the approved theatre's original authored cabinet, trim and UV-unwrapped curtains.
# Execute only the geometry section; its publishing/export operations are never run.
bpy.context.preferences.filepaths.save_version=0
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
albedo=bpy.data.images.load(str(shared/'BoothAlbedo.png'))
original=source.read_text(encoding='utf-8-sig')
exec(original[original.index("mat=bpy.data.materials.new"):original.index("# combine mesh")]);out=reviewdir
bs=mat.node_tree.nodes.get('Principled BSDF')
surf=bpy.data.images.load(str(shared/'BoothSurface.png')); surf.colorspace_settings.name='Non-Color'
ts=mat.node_tree.nodes.new('ShaderNodeTexImage');ts.image=surf
mat.node_tree.links.new(ts.outputs['Color'],bs.inputs['Metallic'])
rough=mat.node_tree.nodes.new('ShaderNodeMath');rough.operation='SUBTRACT';rough.inputs[0].default_value=1
mat.node_tree.links.new(ts.outputs['Alpha'],rough.inputs[1]);mat.node_tree.links.new(rough.outputs[0],bs.inputs['Roughness'])
# Remove the plain, intact top rails. A fractured moulding with two mating splintered faces replaces them.
for o in objs[:]:
    if any(t in o.name for t in ('Top stage header','Heavy top cornice','Cornice inset')):
        objs.remove(o);bpy.data.objects.remove(o,do_unlink=True)
def rail(name,h,y,width,height,depth,k):
    outline=[(-.47,.5),(.45,.5),(.5,.39),(.5,-.4),(.38,-.50),(-.32,-.50),(-.34,-.32),(-.50,-.27),(-.50,.36)]
    segments=[(-width/2,.095),(.13,width/2)]
    for seg,(a,b) in enumerate(segments):
        verts=[];uv=[];N=len(outline);L=12
        for j in range(L+1):
            t=j/L;x=a+(b-a)*t
            for i,(dy,dz) in enumerate(outline):
                knurl=[-.019, .01, -.014,.023,-.010,.012,-.005,.028,-.014][i] if (seg==0 and j==L or seg==1 and j==0) else 0
                verts.append((x+knurl,y+depth*dy,h+dz*height));uv.append((.1+.77*(i/N),.04+.9*t))
        faces=[(j*N+i,j*N+(i+1)%N,(j+1)*N+(i+1)%N,(j+1)*N+i) for j in range(L) for i in range(N)]
        faces += [tuple(range(N-1,-1,-1)),tuple(range(L*N,(L+1)*N))]
        mesh(name+' '+('fallen side' if seg else 'fixed side'),verts,faces,k,uv)
rail('Broken grooved crown',1.525,-.246,1.72,.126,.15,1)
# Open fly loft: do not cover the little stage with a roof in the elevated gameplay view.
for flank in [-1,1]:
    cube('Side crown return',(flank*.772,.017,1.521),(.137,.574,.116),1,.012)
rail('Rear narrow fly bar',1.49,.259,1.61,.069,.069,0)
rail('Broken lintel',1.418,-.237,1.52,.146,.16,0)
rail('Broken ochre lip',1.49,-.316,1.62,.052,.045,7)
# Use an explicit body-space vertical weight: feet are anchored, sag increases towards the failed right pivot.
def sat(v):return max(0,min(1,v))
def smooth(v):v=sat(v);return v*v*(3-2*v)
def bend(x,y,z):
    t=sat((z-.57)/.99);r=smooth((x+.73)/1.53)
    return Vector((x-.125*t*t*r+.024*sin(t*pi)*(1-r),y+.042*t*r,z-.285*t*r-.026*t*(1-r)))
for o in objs:
    mw=o.matrix_world.copy(); invm=mw.inverted_safe()
    for v in o.data.vertices:
        x,y,z=mw@v.co; bent=bend(x,y,z)
        if 'fallen side' in o.name:
            w=sat((.87-x)/.75)
            bent.z-=.073*w;bent.y-=.014*w
        elif 'Scalloped pleated' in o.name or 'ornamental star' in o.name or 'central star' in o.name:
            bent.z-=.069*smooth((x-.06)/.13)*sat((.87-x)/.75)
        elif 'Right velvet fall' in o.name or 'Frayed tie band 1' in o.name:
            # One tie slips; inside edge drags down and inwards, folds stay attached at the header.
            q=sat((1.397-z)/.76);edge=sat((.66-x)/.43)
            bent.x-=.21*smooth(q)*edge
            bent.z-=.105*sin(pi*q*.81)*edge
            bent.y-=.028*sin(pi*q)*edge
        elif 'Recessed faded apron panel' in o.name and x>.26:
            bent.z-=.022*(x-.25);bent.y-=.014*smooth((z-.17)/.3)
        v.co=invm@bent
    o.data.update()
# Original, hand-blocked mid-century stage scenery: blue cloth night sky, cut-paper roofs,
# one warmly lit window and a visible crescent hanging out in front.
S=512;Y,X=np.mgrid[0:S,0:S];u=X/(S-1);v=Y/(S-1)
def mix(a,b,h):return a*(1-h[...,None])+b*h[...,None]
base=mix(np.array([.31,.37,.31]),np.array([.085,.14,.18]),v**.67)
cloud=.015*(np.sin(2*pi*(2.5*v+.4*u))+.7*np.sin(2*pi*(3*u+3.1*v)))
base+=cloud[...,None]
ridge=.43+.045*np.sin(3*pi*u)+.033*np.sin(5.1*pi*u+.2)
base[v<ridge]=[.20,.28,.26]
ridge2=.27+.045*np.sin(2.4*pi*u-.7)+.031*np.sin(7*pi*u)
base[v<ridge2]=[.136,.20,.195]
for cx,ground,w,h in [(.20,.24,.13,.20),(.29,.25,.085,.12),(.72,.24,.15,.18),(.83,.19,.09,.13)]:
    dx=np.abs((u-cx)/w); wall=(dx<.70)&(v>ground)&(v<ground+h*.63)
    roof=(dx<1)&(v>=ground+h*.56)&(v<ground+h*(1.15-.59*dx))
    base[wall]=[.15,.20,.19];base[roof]=[.13,.14,.14]
    gl=((np.abs(u-cx)<w*.11)&(v>ground+.18*h)&(v<ground+.46*h))
    base[gl]=[.64,.45,.25] if cx==.20 else [.26,.29,.26]
water=(v<.21+.023*np.sin(3*pi*u))&(v>.135+u*.026);base[water]=[.26,.33,.32]
rng=np.random.default_rng(4307)
texture=(.020*np.sin(X*2.7)+.014*np.cos(Y*2.5)+.011*rng.standard_normal((S,S)))
base+=texture[...,None]
sc_img=bpy.data.images.new('SecondAct_PaintedBackdrop',width=S,height=S,alpha=True)
rgba=np.ones((S,S,4),dtype='float32');rgba[:,:,:3]=np.clip(base,0,1)
sc_img.pixels.foreach_set(rgba.ravel());sc_img.filepath_raw=str(out/'SecondAct_PaintedBackdrop.png');sc_img.file_format='PNG';sc_img.save()
sc=bpy.data.materials.new('Worn printed linen');sc.use_nodes=True
pbs=sc.node_tree.nodes['Principled BSDF'];pbs.inputs['Roughness'].default_value=.94
it=sc.node_tree.nodes.new('ShaderNodeTexImage');it.image=sc_img;sc.node_tree.links.new(it.outputs['Color'],pbs.inputs['Base Color'])
vs=[];faces=[];NX,NZ=28,12
for j in range(NZ+1):
    for i in range(NX+1):
        a,b=i/NX,j/NZ; x=(a-.5)*1.28; vs.append(bend(x,.14-.23*(1-b)+.015*sin(a*7*pi+.1)*sin(b*pi),.633+.726*b-.019*sin(pi*a)*b))
for j in range(NZ):
    for i in range(NX):
        a=j*(NX+1)+i; faces.append((a,a+1,a+NX+2,a+NX+1))
mm=bpy.data.meshes.new('Painted backcloth'); mm.from_pydata(vs,[],faces);mm.update();paper=bpy.data.objects.new('Hand-painted night drop',mm);bpy.context.collection.objects.link(paper);mm.materials.append(sc);uv=mm.uv_layers.new(name='UVMap')
for l in mm.loops:
    idx=l.vertex_index;uv.data[l.index].uv=(idx%(NX+1)/NX,idx//(NX+1)/NZ)
objs.append(paper)
# Actual cut brass crescent and suspension cord: continuous crescent strips, no alpha cards.
x0,y0,z0=-.15,-.151,1.073
verts=[];N=28
for yy in [y0-.007,y0+.007]:
    for j in range(N+1):
        t=j/N; a=math.radians(67+226*t); xo=.115*cos(a);zo=.115*sin(a)
        xi=xo+.083*sin(pi*t)**.86
        verts.extend([(x0+xo,yy,z0+zo),(x0+xi,yy,z0+zo)])
q=2*(N+1);faces=[]
for j in range(N):
    i=2*j;faces.extend([(i,i+2,i+3,i+1),(q+i+1,q+i+3,q+i+2,q+i),(i,q+i,q+i+2,i+2),(i+1,i+3,q+i+3,q+i+1)])
moon=mesh('Hammered brass crescent',verts,faces,4,[(.5+(a-x0)/.24,.5+(c-z0)/.24) for a,b,c in verts])
# No repeated loose objects; thread and right-hand join are tied to the set.
def line(n,pts,r,k):
    rings=6; vv=[];uv=[];ff=[]
    for i,pt in enumerate(pts):
        tangent=Vector(pts[min(i+1,len(pts)-1)])-Vector(pts[max(0,i-1)]);tangent.normalize();axis=tangent.cross(Vector((0,1,0)))
        if axis.length<.01:axis=tangent.cross(Vector((1,0,0)))
        axis.normalize();side=tangent.cross(axis).normalized()
        for j in range(rings):
            a=2*pi*j/rings;vv.append(Vector(pt)+r*(axis*cos(a)+side*sin(a)));uv.append((j/rings,i/(len(pts)-1)))
    for i in range(len(pts)-1):
        for j in range(rings):ff.append((i*rings+j,i*rings+(j+1)%rings,(i+1)*rings+(j+1)%rings,(i+1)*rings+j))
    mesh(n,vv,ff,k,uv,True)
left=bend(-.104,-.185,1.406)
line('Old stage cord',[left,(-.105,-.162,1.269),(-.105,-.151,1.178)],.0046,4)
for i in range(3):
    off=i*.012; line('Three linen repairs across break',[(.052+off,-.307,1.402),(.067+off,-.349,1.384),(.133+off,-.344,1.309),(.146+off,-.278,1.316)],.0053,4)
# Retain a centred floor pivot, same local forward as the legacy collapsed set (Unity -Z).
# Same baked 180-degree yaw used by the approved source FBX; Blender +Y faces its gameplay -Z.
bpy.ops.object.select_all(action='DESELECT')
for o in objs:o.select_set(True)
bpy.context.view_layer.objects.active=objs[0];bpy.ops.object.join();o=bpy.context.object;o.name='CH2_CollapsedPuppetBooth'
bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR',center='MEDIAN')
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
# Fit the original 1.57 m x .60 m collider rectangle exactly. Height is visual only.
vs=[v.co.copy() for v in o.data.vertices]
dims=tuple(max(a[i] for a in vs)-min(a[i] for a in vs) for i in range(3))
mid=[(max(a[i] for a in vs)+min(a[i] for a in vs))/2 for i in range(2)]
for v in o.data.vertices:
    x,y,z=v.co;v.co=((x-mid[0])*1.57/dims[0],(y-mid[1])*.60/dims[1],z*.88)
o.data.transform(Matrix.Diagonal((-1.,-1.,1.,1.)));o.data.update();bpy.context.view_layer.update();o.data.calc_loop_triangles()
counts={'vertices':len(o.data.vertices),'triangles':len(o.data.loop_triangles),'dimensions_blender_xyz':list(o.dimensions),'target_unity_collider_size':[1.57,.70,.60],'target_unity_collider_center':[0,.35,0],'source':str(source.relative_to(repo)).replace('\\','/'),'contains_colliders':False}
# Normalize relative image paths to portable copies, including the approved original maps.
import shutil
for im in [albedo,surf]:
    dst=out/Path(bpy.path.abspath(im.filepath)).name
    if not dst.exists():shutil.copyfile(bpy.path.abspath(im.filepath),dst)
    im.filepath=str(dst)
for im in [albedo,surf,sc_img]:im.pack()
bpy.ops.export_scene.fbx(filepath=str(out/'CollapsedPuppetBooth.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_anim=False,path_mode='COPY',embed_textures=True)
(out/'model-stats.json').write_text(json.dumps(counts,indent=2),encoding='utf8')
bpy.ops.wm.save_as_mainfile(filepath=str(out/'CollapsedPuppetBooth.blend'))
# Lighting rigs / ground live in the review renders only and are not shipped with model.
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=14;scene.cycles.use_denoising=True
scene.render.threads_mode='FIXED';scene.render.threads=2;scene.render.resolution_x=820;scene.render.resolution_y=680;scene.render.resolution_percentage=100
world=bpy.data.worlds.new('Quiet studio');scene.world=world;world.use_nodes=True
world.node_tree.nodes['Background'].inputs['Color'].default_value=(.27,.31,.32,1);world.node_tree.nodes['Background'].inputs['Strength'].default_value=.52
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.004))
fm=bpy.data.materials.new('Neutral review ground');fm.diffuse_color=(.115,.102,.093,1);bpy.context.object.data.materials.append(fm)
def lamp(p,e,c,size):
    bpy.ops.object.light_add(type='AREA',location=p);lo=bpy.context.object;lo.location.x=-lo.location.x;lo.location.y=-lo.location.y;lo.data.energy=e;lo.data.color=c;lo.data.shape='DISK';lo.data.size=size;lo.rotation_euler=(Vector((0,0,.62))-lo.location).to_track_quat('-Z','Y').to_euler()
lamp((-2.3,-3.0,3.8),410,(.83,.90,1),2.65);lamp((1.6,-2.5,2.1),195,(1,.80,.62),2);lamp((1.6,2.35,3.3),285,(.8,.85,1),1.9)
bpy.ops.object.camera_add();cam=bpy.context.object;scene.camera=cam;cam.data.type='ORTHO'
for name,pos,scale in [('Booth_detail',(-2.05,-4.8,2.03),2.15),('Booth_elevated52',(.53,-3.1,.62+3.145*math.tan(math.radians(52))),2.36)]:
    cam.location=(-pos[0],-pos[1],pos[2]);cam.rotation_euler=(Vector((0,0,.62))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=scale
    scene.render.filepath=str(out/(name+'.png'));bpy.ops.render.render(write_still=True)
print('COMPLETE',counts)
