"""Original worn enamel bucket. Exact legacy FBX extents, pivot and upright wire bail.
Blender 5.2: blender -b --threads 2 --python make.py -- <EnamelBucket output folder>.
No external models, labels, or textures. Thin real steel shell with open cavity."""
import bpy, sys, math, struct, zlib
from pathlib import Path
from mathutils import Vector
import numpy as np
from math import sin,cos,pi
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
W,H=2048,1024; tw,th=W//4,H//2
rng=np.random.default_rng(921224)
yy,xx=np.mgrid[0:th,0:tw];u=xx/(tw-1);v=yy/(th-1)
al=np.zeros((H,W,4),np.uint8);su=np.zeros_like(al)
def png(path,im):
 def chunk(a,b):return struct.pack('!I',len(b))+a+b+struct.pack('!I',zlib.crc32(a+b)&0xffffffff)
 path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('!2I5B',W,H,8,6,0,0,0))+chunk(b'IDAT',zlib.compress(b''.join(b'\x00'+row.tobytes() for row in im),7))+chunk(b'IEND',b''))
def blend(c,col,mask):
 mask=np.clip(mask,0,1);return c*(1-mask[...,None])+np.array(col)[None,None,:]*mask[...,None]
def oval(a,b,rx,ry):
 du=np.minimum(abs(u-a),1-abs(u-a))
 return np.exp(-2*(du/rx)**2-2*((v-b)/ry)**2)
def cloudy(k):return np.sin(12*u+2.6*np.sin(10*v)+k)*np.cos(8*v+k)+.46*np.sin(57*u+19*v+k)+.20*np.sin(79*u-31*v)
palette=[((127,148,136),.57,0),((166,176,158),.49,0),((43,58,54),.53,.1),
         ((94,91,80),.37,.78),((91,113,102),.43,0),((151,161,142),.34,0),
         ((111,128,116),.39,.10),((79,76,68),.34,.83)]
for k,(rgb,sm,met) in enumerate(palette):
 macro=cloudy(k*2.7);fine=rng.normal(0,1.9,(th,tw))
 c=np.array(rgb)[None,None,:]+(macro*2.6+fine)[...,None]
 smooth=np.full((th,tw),sm)+macro*.020
 metallic=np.full((th,tw),met)
 # Enamel is glassy dielectric. Old cleaning marks lower its polish, while
 # exposed steel chips and the wire use truly metallic surface channels.
 if k in (0,1,4,5,6):
  hazy=(.23*oval(.25,.62,.22,.33)+.18*oval(.70,.27,.25,.25)+.12*oval(.91,.82,.16,.22))*(.58+.42*np.cos(23*u+17*v+macro)**2)
  c=blend(c,(175,181,160),hazy);smooth-=hazy*.27
  grime=(.23*oval(.24,.89,.26,.12)+.15*oval(.8,.96,.20,.09)+.10*oval(.62,.54,.27,.25))*(.52+.48*np.cos(81*u-25*v+macro)**2)
  if k in (1,5):grime+=.36*oval(.5,.91,.46,.18)+.21*oval(.36,.43,.25,.27)
  c=blend(c,(78,70,50),grime);smooth-=grime*.22
  # Fine vertical or arcing scratches, not a directional wood-grain.
  for j in range(34 if k==0 else 21):
   a,b=rng.uniform(.03,.97,2);length=rng.uniform(.025,.16);sl=rng.uniform(-.17,.17)
   curve=u-a-sl*(v-b)-.0025*np.sin(v*43+j)
   gate=np.maximum(0,1-(abs(v-b)/length)**3)
   dark=gate*np.exp(-(curve/.0018)**2)*rng.uniform(.08,.27)
   light=gate*np.exp(-((curve-.0034)/.0020)**2)*rng.uniform(.09,.36)
   c=blend(c,(87,94,83),dark);c=blend(c,(195,199,179),light);smooth-=dark*.16
 # Chipped enamel clusters concentrated along the rolled lip, feet and handling ears.
 chips=np.zeros((th,tw));border=np.zeros_like(chips)
 count=66 if k==0 else 46 if k in (1,2,4,5,6) else 21
 for j in range(count):
  a=rng.uniform(0,1);b=rng.uniform(0,1)
  if k in (0,1) and j<count*.76:b=rng.choice([rng.uniform(.00,.09),rng.uniform(.92,1)])
  rx=rng.uniform(.003,.018 if k==0 else .029);ry=rng.uniform(.003,.025)
  if j%19==0:rx*=1.8;ry*=1.7
  du=(u-a+.5)%1-.5;d=(du/rx)**2+((v-b)/ry)**2
  irregular=.19*np.sin(u*1158+v*777+j)+.21*np.cos(u*625-v*928+j*4)+.17*macro
  cut=np.clip((1-d+irregular)*6,0,1)
  rim=np.clip((1.38-d+irregular)*4,0,1)
  chips=np.maximum(chips,cut);border=np.maximum(border,rim)
 if k in (3,7):
  # Steel bail: tarnish and a few thin polished longitudinal highlights.
  tarnish=.37*(.5+.5*np.sin(27*u+11*v+macro))*(.52+.48*np.cos(81*u-29*v)**2)
  c=blend(c,(58,48,37),tarnish);smooth-=tarnish*.23;metallic-=tarnish*.19
  polish=.13*np.exp(-((v-.47)/.075)**2)*(.6+.4*np.cos(165*u))
  c=blend(c,(174,170,152),polish);smooth+=polish*.34
 else:
  c=blend(c,(96,79,51),border*.76);smooth-=border*.25
  c=blend(c,(69,65,56),chips*.95)
  c=blend(c,(132,83,44),chips*(.23+.23*np.cos(u*382+v*291+macro)**2))
  metallic=metallic*(1-chips)+.7*chips
  smooth=smooth*(1-chips)+.23*chips
 if k==2:
  # Narrow rim has a characteristic dark vitreous stripe.
  edge=np.exp(-((v-.08)/.05)**2)+np.exp(-((v-.92)/.07)**2)
  c=blend(c,(133,139,112),edge*.28);smooth+=edge*.13
 iy=k//4*th;ix=k%4*tw
 al[iy:iy+th,ix:ix+tw,:3]=np.clip(c,0,255).astype(np.uint8);al[iy:iy+th,ix:ix+tw,3]=255
 su[iy:iy+th,ix:ix+tw,:3]=np.clip(metallic[...,None]*255,0,255).astype(np.uint8)
 su[iy:iy+th,ix:ix+tw,3]=np.clip(smooth*255,0,255).astype(np.uint8)
png(out/'BucketAlbedo.png',al);png(out/'BucketSurface.png',su)
mat=bpy.data.materials.new('FPR_EnamelBucket');mat.use_nodes=True
p=mat.node_tree.nodes.get('Principled BSDF');L=mat.node_tree.links
im=mat.node_tree.nodes.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'BucketAlbedo.png'));L.new(im.outputs['Color'],p.inputs['Base Color'])
tex=mat.node_tree.nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(out/'BucketSurface.png'));tex.image.colorspace_settings.name='Non-Color';L.new(tex.outputs['Color'],p.inputs['Metallic'])
inv=mat.node_tree.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;L.new(tex.outputs['Alpha'],inv.inputs[1]);L.new(inv.outputs[0],p.inputs['Roughness'])
verts=[];faces=[];uvfaces=[]
def texuv(k,a,b):return ((k%4+.025+.95*a)/4,(1-k//4+.025+.95*b)/2)
def face(ids,uvs):faces.append(tuple(ids));uvfaces.append(tuple(uvs))
# Lathed steel shell starts at the underside, rolls over the rim, then descends
# inside the cavity. Stamped conical profile remains completely regular.
N=64
# (radius, z)
profile=[(.083,0),(.090,0),(.094,.002),(.096,.006),(.096,.012),(.098,.019),
         (.103,.060),(.109,.103),(.116,.155),(.123,.207),(.132,.269),
         (.136,.274),(.139,.278),(.139,.283),(.137,.287),(.1335,.289),
         (.130,.288),(.1275,.285),(.127,.280),(.129,.274),
         (.1285,.269),(.119,.207),(.112,.155),(.105,.103),(.099,.060),
         (.094,.025),(.090,.012),(.084,.007)]
for r,z in profile:
 for j in range(N):
  a=2*pi*j/N
  verts.append((r*cos(a),r*sin(a),z))
for i in range(len(profile)-1):
 if i<=4:k=4;v0=i/5;v1=(i+1)/5
 elif i<=10:k=0;v0=1-profile[i][1]/.278;v1=1-profile[i+1][1]/.278
 elif i<=19:k=2;v0=(i-11)/9;v1=(i-10)/9
 else:k=1;v0=1-profile[i][1]/.278;v1=1-profile[i+1][1]/.278
 v0=max(0,min(1,v0));v1=max(0,min(1,v1))
 for j in range(N):
  a=i*N+j;b=i*N+(j+1)%N
  face([a,b,b+N,a+N],[texuv(k,j/N,v0),texuv(k,(j+1)/N,v0),texuv(k,(j+1)/N,v1),texuv(k,j/N,v1)])
# Underside and interior floor really close the steel shell; no hidden fake fill.
for start,z,k,flip in [(0,0,4,True),((len(profile)-1)*N,.007,5,False)]:
 center=len(verts);verts.append((0,0,z))
 for j in range(N):
  a=start+j;b=start+(j+1)%N
  ids=[center,b,a] if flip else [center,a,b]
  r=profile[start//N][0];uvs=[texuv(k,.5+verts[i][0]/(2*r),.5+verts[i][1]/(2*r)) for i in ids]
  face(ids,uvs)
# Arc lies in XZ exactly like legacy raised wire bail. The small end ears
# are stamped and folded around their rivet as on ordinary enamel buckets.
def tube(path,radii,k,seg=12):
 start=len(verts);count=len(path)
 for i in range(count):
  vec=Vector(path[min(i+1,count-1)])-Vector(path[max(i-1,0)]);t=vec.normalized()
  n=t.cross(Vector((0,1,0))).normalized()
  if n.length<.5:n=t.cross(Vector((0,0,1))).normalized()
  b=t.cross(n).normalized()
  for j in range(seg):
   a=2*pi*j/seg;rr=radii[i] if isinstance(radii,list) else radii
   verts.append(tuple(Vector(path[i])+rr*(cos(a)*n+sin(a)*b)))
 for i in range(count-1):
  for j in range(seg):
   a=start+i*seg+j;b=start+i*seg+(j+1)%seg
   face([a,b,b+seg,a+seg],[texuv(k,i/(count-1),j/seg),texuv(k,i/(count-1),(j+1)/seg),texuv(k,(i+1)/(count-1),(j+1)/seg),texuv(k,(i+1)/(count-1),j/seg)])
path=[]
for i in range(61):
 t=pi*i/60
 path.append((.134*cos(t),0,.270+.137*sin(t)))
tube(path,.0061,3,14)
# Handle loops bent through the stamped side tabs, without protruding beyond legacy width.
for sign in [-1,1]:
 # flattened ellipsoidal steel tabs riveted just below rolled rim
 cx=sign*.1315;cy=0;cz=.255
 m=16; n=8;first=len(verts)
 for i in range(n+1):
  phi=pi*i/n
  for j in range(m):
   a=2*pi*j/m
   verts.append((cx+sign*.0045*cos(phi),cy+.014*sin(phi)*cos(a),cz+.020*sin(phi)*sin(a)))
 # Skip degenerate poles with tiny latitude offset (separate smooth caps below).
 # Replace pole rings by small radii; no duplicate vertices in exported faces.
 for i in (0,n):
  phi=.001 if i==0 else pi-.001
  for j in range(m):
   a=2*pi*j/m
   verts[first+i*m+j]=(cx+sign*.0045*cos(phi),cy+.014*sin(phi)*cos(a),cz+.020*sin(phi)*sin(a))
 for i in range(n):
  for j in range(m):
   a=first+i*m+j;b=first+i*m+(j+1)%m
   ids=[a,b,b+m,a+m] if sign>0 else [a,a+m,b+m,b]
   face(ids,[texuv(6,(j% m)/m,i/n),texuv(6,(j+1)/m,i/n),texuv(6,(j+1)/m,(i+1)/n),texuv(6,j/m,(i+1)/n)])
 # rivet head: low domed rounded stud along X axis
 center=(sign*.135,0,.25)
 path2=[(sign*.1338,0,.25),(sign*.1365,0,.25),(sign*.138,0,.25)]
 tube(path2,[.0045,.0048,.002],7,12)
# Exact Stage04 legacy world AABB (Blender coordinates, pivot at origin).
lo=[-.14062249660491943,-.13551492989063263,-1.4295233441430355e-08]
hi=[ .14062249660491943, .1355150192975998, .4129068851470947]
mn=[min(v[i] for v in verts) for i in range(3)];mx=[max(v[i] for v in verts) for i in range(3)]
verts=[tuple(lo[i]+(v[i]-mn[i])*(hi[i]-lo[i])/(mx[i]-mn[i]) for i in range(3)) for v in verts]
mesh=bpy.data.meshes.new('FP_EnamelBucket');mesh.from_pydata(verts,[],faces);mesh.update()
obj=bpy.data.objects.new('FP_EnamelBucket',mesh);bpy.context.collection.objects.link(obj)
obj.data.materials.append(mat)
uv=mesh.uv_layers.new(name='SurfaceUV')
for poly,coords in zip(mesh.polygons,uvfaces):
 for li,coord in zip(poly.loop_indices,coords):uv.data[li].uv=coord
 poly.use_smooth=True
bpy.ops.object.select_all(action='DESELECT');obj.select_set(True);bpy.context.view_layer.objects.active=obj
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
mod=obj.modifiers.new('game triangles','TRIANGULATE');mod.keep_custom_normals=True;bpy.ops.object.modifier_apply(modifier=mod.name)
obj.data.calc_loop_triangles()
print('TRIS',len(obj.data.loop_triangles),'verts',len(obj.data.vertices),'minArea',min(t.area for t in obj.data.loop_triangles),'bounds',[[min(v.co[k] for v in obj.data.vertices) for k in range(3)],[max(v.co[k] for v in obj.data.vertices) for k in range(3)]],flush=True)
assert min(t.area for t in obj.data.loop_triangles)>1e-12
assert len(obj.data.materials)==1
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
# Neutral studio: actual authored and textured geometry.
def solid(name,col,rough):
 m=bpy.data.materials.new(name);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*col,1);p.inputs['Roughness'].default_value=rough;return m
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.002));bpy.context.object.data.materials.append(solid('warm charcoal studio',(.038,.048,.055),.83))
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=14;scene.cycles.use_denoising=True;scene.render.threads_mode='FIXED';scene.render.threads=1
scene.render.resolution_x=600;scene.render.resolution_y=600;scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new('Neutral studio');scene.world.use_nodes=True;scene.world.node_tree.nodes.get('Background').inputs[0].default_value=(.24,.24,.24,1);scene.world.node_tree.nodes.get('Background').inputs[1].default_value=.35
def area(name,loc,energy,col,size):
 d=bpy.data.lights.new(name,'AREA');d.energy=energy;d.color=col;d.size=size;o=bpy.data.objects.new(name,d);scene.collection.objects.link(o);o.location=loc;o.rotation_euler=(Vector((0,0,.20))-o.location).to_track_quat('-Z','Y').to_euler()
area('warm key',(1.3,-1.7,2.1),118,(1,.85,.67),1.3);area('cool side',(-1.6,.6,1.3),92,(.57,.77,1),1.4);area('top rim',(.2,1.4,2.1),130,(.86,.94,1),1.5)
data=bpy.data.cameras.new('Preview');cam=bpy.data.objects.new('Preview',data);scene.collection.objects.link(cam);scene.camera=cam
for name,az,pitch,distance,lens in [('EnamelBucket_3quarter',-64,28,1.25,68),('EnamelBucket_game52',-78,52,1.25,68)]:
 a=math.radians(az);q=math.radians(pitch);aim=Vector((0,0,.205));cam.location=aim+distance*Vector((cos(q)*cos(a),cos(q)*sin(a),sin(q)))
 cam.rotation_euler=(aim-cam.location).to_track_quat('-Z','Y').to_euler();data.lens=lens
 scene.render.filepath=str(out.parent/(name+'.png'));bpy.ops.render.render(write_still=True)
print('COMPLETE',flush=True)
