import bpy, sys, struct, zlib, math
from pathlib import Path
from mathutils import Vector
import numpy as np
from math import sin,cos,pi
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
W,H=1536,1024;tw,th=W//4,H//2
rng=np.random.default_rng(1936);y,x=np.mgrid[0:th,0:tw];u=x/(tw-1);v=y/(th-1)
al=np.zeros((H,W,4),np.uint8);su=np.zeros_like(al)
def png(path,im):
 def chunk(a,b):return struct.pack('!I',len(b))+a+b+struct.pack('!I',zlib.crc32(a+b)&0xffffffff)
 path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('!2I5B',W,H,8,6,0,0,0))+chunk(b'IDAT',zlib.compress(b''.join(b'\x00'+row.tobytes() for row in im),7))+chunk(b'IEND',b''))
def blend(c,col,mask):
 mask=np.clip(mask,0,1);return c*(1-mask[...,None])+np.array(col)[None,None,:]*mask[...,None]
def oval(a,b,rx,ry):return np.exp(-2*((u-a)/rx)**2-2*((v-b)/ry)**2)
def organic(k):return np.sin(12*u+2*np.sin(10*v)+k)*np.cos(8*v+k)+.46*np.sin(57*u+19*v+k)+.20*np.sin(79*u-31*v)
# Faded ivory-painted wood, honest oak rockers, dark carved mane, oxblood red saddle, varnished grip, painted hoof, near-black eye, raw wood.
for k,(rgb,sm) in enumerate([((182,164,128),.34),((133,99,59),.34),((91,64,39),.34),((114,56,40),.31),((96,67,42),.34),((77,59,40),.32),((39,34,27),.37),((167,128,81),.30)]):
 warp=v+.023*np.sin(6*u+k*1.7+8*v)+.010*np.sin(19*u+16*v)+.004*np.sin(51*u-14*v)
 wave=np.sin(2*pi*(warp*34+.08*np.sin(u*19+k)));fine=np.sin(2*pi*(warp*103+.20*np.cos(u*11+k)))
 w=organic(k)*4+wave*(3 if k in (0,3) else 6)+fine*2+rng.normal(0,1.7,(th,tw));c=np.array(rgb)[None,None,:]+w[...,None]
 rough=np.full((th,tw),sm)+organic(k)*.025
 if k in (0,1,2,3,4,5,7):
  edge=np.exp(-((u-.04)/.065)**2)+.62*np.exp(-((u-.96)/.063)**2)+.85*np.exp(-((v-.95)/.075)**2)+.2*np.exp(-((v-.045)/.045)**2)
  c=blend(c,(76,53,28),edge*.25);rough-=edge*.07
  wear=.49*oval(.12,.83,.18,.22)+.39*oval(.81,.91,.17,.15)+.25*oval(.89,.20,.14,.12)+.19*oval(.35,.34,.23,.17)
  wear*=.58+.42*np.sin(21*u+15*v+2*k)**2
  c=blend(c,(179,143,90) if k in (0,3,5) else (194,151,98),wear*.65);rough+=wear*.12
  for j in range(16 if k==0 else 10):
   a,b=rng.uniform(.09,.91,2);length=rng.uniform(.018,.09);slope=rng.uniform(-1.5,1.5)
   line=(abs(u-a)<length)*np.exp(-((v-b-slope*(u-a)-.006*np.sin(25*u+j))/.0027)**2)
   c=blend(c,(70,49,26),line*rng.uniform(.22,.62))
   shine=(abs(u-a)<length)*np.exp(-((v-b-slope*(u-a)-.0037)/.0019)**2)
   c=blend(c,(203,172,111),shine*.36)
  # Exposed wood chips at painted toy edges, dark grime in the creases and clear soft old paint.
  for j in range(29 if k in (0,3) else 12):
   side=int(rng.integers(0,4))
   if side==0:a,b=rng.uniform(.018,.09),rng.uniform(.08,.92)
   elif side==1:a,b=rng.uniform(.91,.982),rng.uniform(.08,.92)
   elif side==2:a,b=rng.uniform(.08,.92),rng.uniform(.018,.075)
   else:a,b=rng.uniform(.08,.92),rng.uniform(.925,.982)
   rx,ry=rng.uniform(.0034,.009),rng.uniform(.0026,.007);d=((u-a)/rx)**2+((v-b)/ry)**2+.21*np.sin(645*u+247*v+j)
   border=np.clip((1-d)*2.1,0,1)*.52;inside=np.clip((.55-d)*2.5,0,1)*.66
   c=blend(c,(94,62,31),border);c=blend(c,(169,130,79),inside)
  if k in (1,4,7):
   for a,b,rx,ry in [(.24,.38,.07,.15),(.73,.65,.051,.10)]:
    d=np.sqrt(((u-a)/rx)**2+((v-b)/ry)**2);c=blend(c,(65,43,23),np.exp(-d*d*.75)*(.20+.20*np.sin(d*24)**2));c=blend(c,(55,38,21),.55*np.exp(-d*d*17))
  if k==0:
   for a,b,rx,ry in [(.79,.76,.025,.014),(.28,.91,.02,.012),(.13,.25,.016,.018)]:
    d=((u-a)/rx)**2+((v-b)/ry)**2+.25*np.sin(341*u+227*v)
    c=blend(c,(100,64,30),np.clip((1.2-d)*2,0,1)*.60);c=blend(c,(170,126,69),np.clip((.63-d)*2.6,0,1)*.82)
 iy=k//4*th;ix=k%4*tw
 al[iy:iy+th,ix:ix+tw,:3]=np.clip(c,0,255);al[iy:iy+th,ix:ix+tw,3]=255
 su[iy:iy+th,ix:ix+tw,:3]=0;su[iy:iy+th,ix:ix+tw,3]=np.clip(rough*255,0,255)
png(out/'HorseAlbedo.png',al);png(out/'HorseSurface.png',su)
mat=bpy.data.materials.new('FPR_RockingHorse');mat.use_nodes=True
p=mat.node_tree.nodes.get('Principled BSDF');L=mat.node_tree.links
im=mat.node_tree.nodes.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'HorseAlbedo.png'));L.new(im.outputs['Color'],p.inputs['Base Color'])
su=mat.node_tree.nodes.new('ShaderNodeTexImage');su.image=bpy.data.images.load(str(out/'HorseSurface.png'));su.image.colorspace_settings.name='Non-Color';L.new(su.outputs['Color'],p.inputs['Metallic'])
inv=mat.node_tree.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;L.new(su.outputs['Alpha'],inv.inputs[1]);L.new(inv.outputs[0],p.inputs['Roughness'])
parts=[]
def finish(o,n,k,g=1):
 o.name=n;o.data.materials.clear();o.data.materials.append(mat);parts.append((o,k,g));return o
def meshpart(n,verts,faces):
 m=bpy.data.meshes.new(n);m.from_pydata(verts,[],faces);m.update()
 o=bpy.data.objects.new(n,m);bpy.context.collection.objects.link(o)
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
 for f in m.polygons:f.use_smooth=True
 return o
def loft(n,points,rx,ry,sides=20):
 # Elliptical sections along arbitrary 3D centre-line, parallel transported width vector.
 v=[];f=[];ps=[Vector(p) for p in points];last=None
 for i,p in enumerate(ps):
  t=(ps[min(i+1,len(ps)-1)]-ps[max(0,i-1)]).normalized()
  ref=Vector((1,0,0)) if last is None else last
  a=ref-t*ref.dot(t)
  if a.length<.05:a=t.cross(Vector((0,0,1)))
  a.normalize();b=t.cross(a);last=a
  for j in range(sides):v.append(p+rx[i]*cos(2*pi*j/sides)*a+ry[i]*sin(2*pi*j/sides)*b)
 for i in range(len(ps)-1):
  for j in range(sides):a=i*sides+j;b=i*sides+(j+1)%sides;f.append((a,b,b+sides,a+sides))
 f.extend([tuple(reversed(range(sides))),tuple((len(ps)-1)*sides+j for j in range(sides))])
 return meshpart(n,v,f)
def box(n,loc,ds,k,g=1,bev=.008,seg=3):
 bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.dimensions=ds;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 m=o.modifiers.new('worn rounded wood edges','BEVEL');m.width=min(bev,min(ds)*.45);m.segments=seg;m.limit_method='ANGLE';bpy.ops.object.modifier_apply(modifier=m.name)
 for f in o.data.polygons:f.use_smooth=True
 m=o.modifiers.new('weighted woodworking normals','WEIGHTED_NORMAL');bpy.ops.object.modifier_apply(modifier=m.name)
 return finish(o,n,k,g)
def sphere(n,loc,scale,k,g=1):
 bpy.ops.mesh.primitive_uv_sphere_add(segments=16,ring_count=8,radius=1,location=loc);o=bpy.context.object;o.dimensions=scale;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 for f in o.data.polygons:f.use_smooth=True
 return finish(o,n,k,g)
# One solid carved horse sculpture: bespoke torso, graceful neck and head with a long horse muzzle, fused and smoothed.
sculpt=[]
sculpt.append(loft('rounded horse torso',[(0,-.209,.265),(0,-.180,.263),(0,-.147,.260),(0,-.098,.257),(0,-.044,.256),(0,.015,.259),(0,.070,.267),(0,.113,.282),(0,.145,.296)], [.024,.064,.082,.088,.090,.089,.080,.067,.028],[.027,.049,.063,.067,.064,.063,.061,.055,.025],28))
sculpt.append(loft('carved rising neck',[(0,.044,.276),(0,.075,.306),(0,.103,.341),(0,.125,.373),(0,.144,.405),(0,.160,.430),(0,.175,.444)],[.059,.063,.057,.050,.044,.045,.040],[.061,.065,.060,.053,.045,.039,.028],24))
sculpt.append(loft('sloping forelock horse head',[(0,.110,.435),(0,.136,.438),(0,.165,.440),(0,.192,.435),(0,.221,.420),(0,.248,.412),(0,.274,.409),(0,.282,.409)],[.027,.048,.057,.055,.046,.039,.034,.022],[.019,.031,.035,.034,.029,.026,.023,.016],24))
for s in [-1,1]:
 sculpt.append(loft('pointed carved horse ear',[(s*.028,.146,.457),(s*.030,.141,.472),(s*.033,.139,.487),(s*.035,.138,.4895)],[.014,.012,.007,.002],[.015,.010,.005,.002],12))
# Fuse into a genuine softly rounded single wood carving, rather than visibly overlapping primitives.
bpy.ops.object.select_all(action='DESELECT')
for o in sculpt:o.select_set(True)
bpy.context.view_layer.objects.active=sculpt[0];bpy.ops.object.join();o=bpy.context.object
o.data.remesh_voxel_size=.0033
bpy.ops.object.voxel_remesh()
m=o.modifiers.new('polished hand-carved transitions','SMOOTH');m.factor=.55;m.iterations=3;bpy.ops.object.modifier_apply(modifier=m.name)
m=o.modifiers.new('game-ready carved sculpture','DECIMATE');m.ratio=.12;bpy.ops.object.modifier_apply(modifier=m.name)
for f in o.data.polygons:f.use_smooth=True
finish(o,'single sculpted wooden horse body neck and head',0,1)
# Separate carved fore and hind legs with mortised stance, narrow ankles and rounded hoof caps.
for s in [-1,1]:
 front=loft('tapered fore leg',[(s*.053,.081,.265),(s*.071,.099,.228),(s*.103,.124,.173),(s*.133,.150,.118),(s*.157,.166,.070)],[.040,.038,.029,.021,.022],[.045,.035,.029,.023,.020],16)
 finish(front,'carved front leg',0,2)
 hind=loft('tapered hind leg',[(s*.052,-.151,.259),(s*.081,-.164,.217),(s*.108,-.184,.167),(s*.136,-.169,.111),(s*.157,-.168,.069)],[.042,.039,.030,.023,.022],[.041,.039,.028,.023,.020],16)
 finish(hind,'carved rear leg',0,2)
 for yy in [-.168,.166]:
  box('dark worn hoof contact',(s*.157,yy,.061),(.050,.054,.029),5,1,.009,3)
# Dark carved mane follows the rear edge of the neck, subtle low relief, not shaggy realistic hair.
mane=loft('carved arched mane',[(0,.018,.304),(0,.057,.337),(0,.081,.370),(0,.100,.403),(0,.113,.435),(0,.132,.458)],[.025,.031,.033,.031,.027,.019],[.012,.020,.019,.016,.014,.009],16)
finish(mane,'dark walnut mane',2,2)
# Curved short wooden tail, attached to rump, dark-painted and visibly carved.
tail=loft('downward curved carved tail',[(0,-.185,.285),(0,-.218,.268),(0,-.240,.238),(0,-.249,.199),(0,-.234,.169)],[.020,.025,.027,.020,.012],[.020,.023,.022,.018,.008],16)
finish(tail,'carved dark tail',2,2)
# Tiny inset eyes and nostrils, not cartoon expression. The subtly tapered muzzle stays a clear horse silhouette.
for s in [-1,1]:
 sphere('small drilled dark eye',(s*.052,.179,.450),(.010,.012,.012),6)
 sphere('small carved nostril',(s*.034,.261,.414),(.0065,.012,.007),2)
# Shallow old red varnish-painted saddle seat; top remains around old .3065–.324 height.
saddle=loft('rounded carved saddle seat',[(0,-.112,.304),(0,-.077,.311),(0,-.037,.313),(0,.011,.310),(0,.045,.302)],[.054,.077,.081,.072,.052],[.012,.017,.017,.016,.010],24)
finish(saddle,'worn oxblood wooden saddle',3,1)
# Practical cross-grip through the neck, anchored at the original position and at natural hand height.
handle=loft('straight worn grab handle',[(-.123,.154,.393),(-.116,.154,.393),(-.087,.154,.393),(.087,.154,.393),(.116,.154,.393),(.123,.154,.393)],[.013,.018,.013,.013,.018,.013],[.013,.017,.013,.013,.017,.013],16)
finish(handle,'dark turned horizontal handle bar',4,0)
# Proper rounded wooden rocker rails: broad rectangular curved timbers (not thin wire hoops).
def rocker(n,x):
 us=np.linspace(-.3505,.3505,30);upper=[];lower=[]
 for y in us:
  t=y/.3505;center=.009+.092*t*t+.004*t**4
  thickness=.036*(.88+.12*(1-t*t))
  upper.append((float(y),center+thickness*.5));lower.append((float(y),center-thickness*.5))
 outline=upper+lower[::-1];verts=[(xx,y,z) for xx in [x-.0245,x+.0245] for y,z in outline];N=len(outline)
 faces=[tuple(range(N-1,-1,-1)),tuple(N+i for i in range(N))]
 for i in range(N):j=(i+1)%N;faces.append((i,j,N+j,N+i))
 o=meshpart(n,verts,faces)
 m=o.modifiers.new('rounded milled rocker edges','BEVEL');m.width=.0055;m.segments=3;m.limit_method='ANGLE';bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier=m.name)
 m=o.modifiers.new('wooden side panel normals','WEIGHTED_NORMAL');bpy.ops.object.modifier_apply(modifier=m.name)
 return finish(o,n,1,1)
for x in [-.160,.160]:rocker('full curved wooden rocker rail',x)
# Honest crossbar joinery, seated above the curved rockers, functional not decorative.
for y in [-.168,.166]:
 box('mortised cross brace between rockers',(0,y,.048),(.320,.048,.030),1,0,.005,3)
 for s in [-1,1]:
  sphere('small exposed wooden dowel cap',(s*.183,y,.050),(.004,.016,.016),4)
# Match exact legacy bounds (including small original negative rail bottom and asymmetrical fore-aft extent).
for o,k,g in parts:
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
allv=[v.co for o,k,g in parts for v in o.data.vertices]
mn=[min(v[i] for v in allv) for i in range(3)];mx=[max(v[i] for v in allv) for i in range(3)]
lo=[-.185436636209,-.351549685001,-.01184091717];hi=[.185436636209,.350507646799,.489499956369]
for o,k,g in parts:
 m=o.data
 for vt in m.vertices:
  for a in range(3):vt.co[a]=lo[a]+(vt.co[a]-mn[a])*(hi[a]-lo[a])/(mx[a]-mn[a])
 m.update()
 while m.uv_layers:m.uv_layers.remove(m.uv_layers[0])
 uv=m.uv_layers.new(name='SurfaceUV');mn1=[min(v.co[i] for v in m.vertices) for i in range(3)];mx1=[max(v.co[i] for v in m.vertices) for i in range(3)]
 for f in m.polygons:
  axis=max(range(3),key=lambda j:abs(f.normal[j]));axes=[i for i in range(3) if i!=axis]
  a=g if g in axes else axes[0];b=next(i for i in axes if i!=a)
  for li in f.loop_indices:
   co=m.vertices[m.loops[li].vertex_index].co;aa=(co[a]-mn1[a])/max(1e-8,mx1[a]-mn1[a]);bb=(co[b]-mn1[b])/max(1e-8,mx1[b]-mn1[b])
   uv.data[li].uv=((k%4+.02+.96*aa)/4,(1-k//4+.02+.96*bb)/2)
bpy.ops.object.select_all(action='DESELECT')
for o,k,g in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_RockingHorse'
m=o.modifiers.new('game triangles','TRIANGULATE');m.keep_custom_normals=True;bpy.ops.object.modifier_apply(modifier=m.name)
o.data.calc_loop_triangles();print('TRIS',len(o.data.loop_triangles),'minArea',min(t.area for t in o.data.loop_triangles),'bounds',[[min(v.co[k] for v in o.data.vertices) for k in range(3)],[max(v.co[k] for v in o.data.vertices) for k in range(3)]])
assert min(t.area for t in o.data.loop_triangles)>1e-12
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
# Neutral studio: authentic authored toy, not Unity capture.
def solid(name,col,rough):
 m=bpy.data.materials.new(name);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*col,1);p.inputs['Roughness'].default_value=rough;return m
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.014));bpy.context.object.data.materials.append(solid('warm charcoal studio',(.072,.086,.092),.81))
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=12;scene.cycles.use_denoising=True;scene.render.threads_mode='FIXED';scene.render.threads=1
scene.render.resolution_x=600;scene.render.resolution_y=600;scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new('Neutral studio');scene.world.use_nodes=True;scene.world.node_tree.nodes.get('Background').inputs[0].default_value=(.24,.24,.24,1);scene.world.node_tree.nodes.get('Background').inputs[1].default_value=.45
def area(name,loc,energy,col,size):
 d=bpy.data.lights.new(name,'AREA');d.energy=energy;d.color=col;d.size=size;o=bpy.data.objects.new(name,d);scene.collection.objects.link(o);o.location=loc;o.rotation_euler=(Vector((0,0,.24))-o.location).to_track_quat('-Z','Y').to_euler()
area('warm key',(2.4,3.8,4),410,(1,.85,.67),3);area('cool side',(-3,1,2.4),260,(.54,.72,1),2.6);area('top rim',(0,-2.5,4),420,(.86,.94,1),2)
data=bpy.data.cameras.new('Preview');cam=bpy.data.objects.new('Preview',data);scene.collection.objects.link(cam);scene.camera=cam
for name,loc,aim,lens in [('RockingHorse_3quarter',(1.25,1.02,.76),(0,0,.235),63),('RockingHorse_gameplay',(.95,.90,1.73),(0,0,.235),76)]:
 cam.location=loc;cam.rotation_euler=(Vector(aim)-cam.location).to_track_quat('-Z','Y').to_euler();data.lens=lens;scene.render.filepath=str(out.parent/(name+'.png'));bpy.ops.render.render(write_still=True)
print('COMPLETE')
