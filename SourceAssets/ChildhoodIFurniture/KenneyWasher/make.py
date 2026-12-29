import bpy, sys, struct, zlib, math
from pathlib import Path
from mathutils import Vector
import numpy as np
from math import sin,cos,pi
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
W,H=1536,1024;tw,th=W//4,H//2
rng=np.random.default_rng(1974); y,x=np.mgrid[0:th,0:tw];u=x/(tw-1);v=y/(th-1)
al=np.zeros((H,W,4),np.uint8);su=np.zeros_like(al)
def png(path,im):
 def chunk(a,b):return struct.pack('!I',len(b))+a+b+struct.pack('!I',zlib.crc32(a+b)&0xffffffff)
 path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('!2I5B',W,H,8,6,0,0,0))+chunk(b'IDAT',zlib.compress(b''.join(b'\x00'+row.tobytes() for row in im),7))+chunk(b'IEND',b''))
def worn(seed):return np.sin(12*u+seed+np.sin(10*v))*np.cos(8*v+seed)+.5*np.sin(37*u+19*v)+.25*np.sin(79*u-31*v)
def blend(c,col,mask):
 mask=np.clip(mask,0,1);return c*(1-mask[...,None])+np.array(col)[None,None,:]*mask[...,None]
def oval(a,b,rx,ry):return np.exp(-2*((u-a)/rx)**2-2*((v-b)/ry)**2)
def irregular(a,b,rx,ry,phase):
 norm=((u-a)/rx)**2+((v-b)/ry)**2
 return norm+0.18*np.sin(u*780+phase+np.sin(v*311))+.12*np.sin(v*539+phase)
# Cream porcelain enamel, worn top enamel, rubber, the porthole, nickel, warm Bakelite, faded grey-green base, rust.
for k,(rgb,me,sm) in enumerate([((190,186,165),.04,.45),((198,192,171),.04,.54),((47,48,42),0,.28),((17,27,26),.03,.82),((137,139,130),.72,.60),((171,162,136),.03,.38),((109,122,115),.08,.40),((124,83,49),.20,.38)]):
 w=worn(k)*4+rng.normal(0,1.8,(th,tw));c=np.array(rgb)[None,None,:]+w[...,None]
 rough=np.full((th,tw),sm)+worn(k)*.025;metal=np.full((th,tw),me)
 if k in (0,1,5,6):
  # Lower corners suffer from laundry moisture; preserve the large flat enamel surfaces.
  edge=np.exp(-((u-.035)/.046)**2)+.58*np.exp(-((u-.965)/.045)**2)+.9*np.exp(-((v-.95)/.095)**2)
  edge*=.15+.12*(.5+.5*np.sin(26*u+9*v+worn(k)))
  c=blend(c,(103,83,55),edge)
  if k==0 or k==6:
   rub=.44*oval(.12,.87,.15,.19)+.30*oval(.88,.90,.12,.17)+.14*oval(.76,.15,.18,.12)
   c=blend(c,(112,92,55),rub*(.72+.28*np.cos(49*u+9*v)))
   # Hard-water drips under the door and around the lower access hatch.
   for a,b,len_,strength in [(.21,.76,.19,.23),(.86,.82,.16,.29),(.61,.91,.10,.18),(.74,.49,.11,.14)]:
    path=a+.013*np.sin(19*v+k)
    drip=np.exp(-((u-path)/.006)**2)*np.clip(1-abs(v-b)/len_,0,1)*strength
    c=blend(c,(112,98,72),drip)
    c=blend(c,(223,219,196),np.exp(-((u-path-.006)/.003)**2)*np.clip(1-abs(v-b)/len_,0,1)*.14)
  if k==1:
   # Diluted water rings and old powder-residue wiping marks, distinct from stove burn marks.
   for a,b,radius,power in [(.24,.58,.12,.35),(.71,.34,.075,.22),(.61,.72,.16,.19)]:
    dist=np.hypot((u-a)*1.02,v-b);ang=np.arctan2(v-b,u-a)
    ring=np.exp(-((dist-radius-.007*np.sin(ang*4))/.012)**2)*power*(.35+.65*np.sin(ang*3+1)**2)
    c=blend(c,(157,145,112),ring);c=blend(c,(229,220,192),np.exp(-((dist-radius+.009)/.008)**2)*power*.46)
   c=blend(c,(222,215,193),.25*oval(.66,.65,.25,.13)*(.65+.35*np.sin(u*101+v*27)))
  if k==5:
   c=blend(c,(120,102,70),.15*oval(.78,.56,.14,.12)+.13*oval(.17,.18,.19,.15))
  # A few chipped corners expose oxidised metal instead of completely coating the cabinet in rust.
  for n in range(28 if k in (0,6) else 12):
   side=int(rng.integers(0,4))
   if side==0:a,b=rng.uniform(.016,.09),rng.uniform(.08,.92)
   elif side==1:a,b=rng.uniform(.91,.984),rng.uniform(.08,.92)
   elif side==2:a,b=rng.uniform(.08,.92),rng.uniform(.018,.074)
   else:a,b=rng.uniform(.08,.92),rng.uniform(.926,.98)
   rx,ry=rng.uniform(.0028,.009),rng.uniform(.002,.006);d=irregular(a,b,rx,ry,n)
   border=np.clip((1.1-d)*2.5,0,1)*rng.uniform(.60,.90);inside=np.clip((.55-d)*2.7,0,1)
   c=blend(c,(93,54,30),border);c=blend(c,(116,108,93),inside*.78)
   metal=np.maximum(metal,inside*.38);rough-=border*.17
  for n in range(10):
   a,b=rng.uniform(.10,.90,2);length=rng.uniform(.016,.062);slope=rng.uniform(-1.3,1.3)
   line=(abs(u-a)<length)*np.exp(-((v-b-slope*(u-a))/.0017)**2)*rng.uniform(.20,.42)
   c=blend(c,(112,92,63),line)
 elif k==2:
  c=blend(c,(86,83,68),.16*np.exp(-((v-.13)/.13)**2)+.14*oval(.23,.75,.22,.14))
 elif k==3:
  # Glass is dark translucent-looking in one opaque shader, soft reflection and subtle drum ring.
  d=np.hypot(u-.5,v-.5);angle=np.arctan2(v-.5,u-.5)
  ring=np.exp(-((d-.41)/.055)**2)*(.40+.23*np.cos(angle+1.9))
  c=blend(c,(64,76,68),ring)
  c=blend(c,(93,120,115),.22*oval(.30,.27,.12,.24))
  c=blend(c,(62,75,67),.13*oval(.64,.81,.27,.08))
  # faint mottled perforated drum behind the dark window rim
  dots=(np.sin(u*260)*np.sin(v*245)>.74)*np.exp(-((d-.39)/.035)**2)*.13
  c=blend(c,(78,98,87),dots)
  rough-=.18*oval(.10,.89,.16,.15)
 elif k==4:
  c+=np.sin(v*620)[...,None]*2.6
  patina=.29*oval(.10,.83,.17,.18)+.21*oval(.92,.24,.14,.22)
  c=blend(c,(87,72,48),patina);rough-=patina*.25
 elif k==7:c=blend(c,(83,58,37),.24*np.sin(19*u+27*v)**2)
 iy=k//4*th;ix=k%4*tw
 al[iy:iy+th,ix:ix+tw,:3]=np.clip(c,0,255);al[iy:iy+th,ix:ix+tw,3]=255
 su[iy:iy+th,ix:ix+tw,:3]=np.clip(metal[...,None]*255,0,255)
 su[iy:iy+th,ix:ix+tw,3]=np.clip(rough*255,0,255)
png(out/'WasherAlbedo.png',al);png(out/'WasherSurface.png',su)
mat=bpy.data.materials.new('FPR_KenneyWasher');mat.use_nodes=True
p=mat.node_tree.nodes.get('Principled BSDF');L=mat.node_tree.links
im=mat.node_tree.nodes.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'WasherAlbedo.png'));L.new(im.outputs['Color'],p.inputs['Base Color'])
su=mat.node_tree.nodes.new('ShaderNodeTexImage');su.image=bpy.data.images.load(str(out/'WasherSurface.png'));su.image.colorspace_settings.name='Non-Color';L.new(su.outputs['Color'],p.inputs['Metallic'])
inv=mat.node_tree.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;L.new(su.outputs['Alpha'],inv.inputs[1]);L.new(inv.outputs[0],p.inputs['Roughness'])
parts=[]
def finish(o,n,k):
 o.name=n;o.data.materials.append(mat);parts.append((o,k));return o
def box(n,loc,ds,k,bev=.008,seg=2):
 bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.dimensions=ds;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 m=o.modifiers.new('rolled steel corners','BEVEL');m.width=min(bev,min(ds)*.45);m.segments=seg;m.limit_method='ANGLE';bpy.ops.object.modifier_apply(modifier=m.name)
 for f in o.data.polygons:f.use_smooth=True
 m=o.modifiers.new('weighted panel normals','WEIGHTED_NORMAL');bpy.ops.object.modifier_apply(modifier=m.name)
 return finish(o,n,k)
def lathe(n,x,y,prof,k,axis='z',sides=24,closed=False):
 verts=[];faces=[]
 for h,r in prof:
  for i in range(sides):
   a=i*2*pi/sides
   if axis=='z':verts.append((x+r*cos(a),y+r*sin(a),h))
   else:verts.append((x+r*cos(a),h,y+r*sin(a)))
 rings=len(prof)
 for j in range(rings if closed else rings-1):
  a=j*sides;b=((j+1)%rings)*sides
  for i in range(sides):
   q=a+i;t=a+(i+1)%sides;s=b+i;r=b+(i+1)%sides;faces.append((q,t,r,s) if axis=='z' else (q,s,r,t))
 if not closed:
  faces.extend([tuple(reversed(range(sides))),tuple((rings-1)*sides+i for i in range(sides))] if axis=='z' else [tuple(range(sides)),tuple((rings-1)*sides+i for i in reversed(range(sides)))])
 m=bpy.data.meshes.new(n);m.from_pydata(verts,[],faces);m.update();o=bpy.data.objects.new(n,m);bpy.context.collection.objects.link(o)
 for f in m.polygons:f.use_smooth=len(f.vertices)==4
 return finish(o,n,k)
def tube(n,pts,radius,k,sides=10):
 v=[];f=[];closed=pts[0]==pts[-1]
 if closed:pts=pts[:-1]
 count=len(pts)
 for i,p in enumerate(pts):
  pp=Vector(p);before=(i-1)%count if closed else max(0,i-1);after=(i+1)%count if closed else min(i+1,count-1)
  t=(Vector(pts[after])-Vector(pts[before])).normalized()
  ref=Vector((0,0,1));a=t.cross(ref)
  if a.length<.05:a=t.cross(Vector((1,0,0)))
  a.normalize();b=t.cross(a)
  for j in range(sides):v.append(pp+radius*(cos(2*pi*j/sides)*a+sin(2*pi*j/sides)*b))
 for i in range(count if closed else count-1):
  nxt=(i+1)%count
  for j in range(sides):a=i*sides+j;b=i*sides+(j+1)%sides;f.append((a,b,nxt*sides+(j+1)%sides,nxt*sides+j))
 if not closed:f.extend([tuple(reversed(range(sides))),tuple((count-1)*sides+j for j in range(sides))])
 m=bpy.data.meshes.new(n);m.from_pydata(v,[],f);m.update();o=bpy.data.objects.new(n,m);bpy.context.collection.objects.link(o)
 for p in m.polygons:p.use_smooth=len(p.vertices)==4
 return finish(o,n,k)
# Old front-loading automatic washer, same legacy +Y front. Rounded enamel shell and flat removable top.
box('rounded cream washing machine case',(0,-.041,.438),(.721914887,.640,.777),0,.037,5)
box('removable flat enamel countertop',(0,-.040,.844),(.711,.642,.052),1,.018,5)
box('bottom faded grey-green pressed steel plinth',(0,-.041,.072),(.683,.606,.107),6,.018,4)
for x in [-.27,.27]:
 for y in [-.275,.185]:
  lathe('short anti-vibration rubber foot',x,y,[(0,.043),(.009,.044),(.028,.039),(.037,.030)],2,sides=16)
# Side inset seams under the top and the service panel in the back. The rear remains plain.
for x in [-.345,.345]:
 box('long side enamel top joint',(x,-.041,.802),(.006,.578,.014),6,.002,2)
box('rear service cover',(0,-.350,.425),(.527,.012,.579),0,.010)
# Real access hatch and shallow drainage slot, clearly readable from camera.
box('lower dark plinth seam',(0,.265,.133),(.676,.018,.032),2,.007)
box('drain pump access recess',(.225,.278,.154),(.147,.019,.082),2,.009)
box('enameled drain filter access cover',(.225,.291,.154),(.128,.012,.067),0,.009)
box('drain cover grip',(.225,.299,.168),(.051,.008,.012),4,.003)
# Door seating frame and real annular seals. The shell door has gently rounded chrome/plastic silhouette.
# Procedural porthole at 0.432 m, slightly below the mechanical control panel.
z=.435
lathe('black recessed door seal',0,z,[(.279,.254),(.289,.265),(.302,.260),(.309,.235),(.314,.202),(.293,.198)],2,axis='y',sides=48,closed=True)
lathe('thick softly rolled chrome porthole frame',0,z,[(.296,.242),(.307,.264),(.322,.271),(.338,.264),(.346,.247),(.347,.218),(.339,.202),(.322,.195),(.310,.204),(.304,.226)],4,axis='y',sides=48,closed=True)
lathe('inner warm aged plastic bezel',0,z,[(.323,.212),(.337,.221),(.348,.217),(.352,.203),(.343,.194),(.325,.194)],5,axis='y',sides=48,closed=True)
lathe('inset compressed rubber ring',0,z,[(.329,.198),(.343,.203),(.348,.193),(.336,.181),(.327,.181)],2,axis='y',sides=48,closed=True)
# Smoked aqua-black convex porthole, original painted highlights. Bowl extends forward by ~10 mm.
lathe('domed washer door glass',0,z,[(.321,.187),(.337,.188),(.346,.179),(.352,.150),(.355,.121),(.358,.077),(.359,.035),(.359,.005)],3,axis='y',sides=48)
# Chunky inset lever on legacy +X side; opposite edge has compact hinge.
box('door handle inset dark base',(.221,.340,z),(.080,.028,.112),2,.015,4)
box('worn Bakelite pull paddle',(.231,.356,z),(.063,.022,.092),5,.013,4)
box('metallic edge of paddle',(.240,.368,z),(.044,.005,.066),4,.002,2)
for zz in [z-.044,z+.044]:
 box('steel hinge cover',(-.250,.301,zz),(.058,.025,.048),4,.009,3)
# Distinct analog controls: separate detergent drawer, dark knob with a marker, smaller temp dial.
box('control fascia', (0,.274,.750),(.679,.042,.125),5,.017,4)
box('long control fascia lower joint',(0,.299,.684),(.661,.010,.012),6,.003)
box('detergent drawer opening',(-.206,.299,.755),(.231,.012,.091),2,.010)
box('detergent drawer front',(-.206,.307,.755),(.213,.021,.075),5,.010,3)
box('recessed drawer grip',(-.206,.320,.745),(.123,.010,.021),2,.006)
box('soft steel grip lip',(-.206,.326,.751),(.119,.007,.010),4,.002,2)
# Program dial uses dark rubber grip and cream pressed dial face; asymmetrical sizes.
for xx,rr in [(.181,.049),(.052,.031)]:
 lathe('dial nickel collar',xx,.760,[(.298,rr+.009),(.307,rr+.009),(.316,rr+.002)],4,axis='y',sides=24)
 lathe('dark grooved washer dial',xx,.760,[(.316,rr),(.329,rr),(.341,rr*.83)],2,axis='y',sides=24)
 lathe('dial aged ivory center',xx,.760,[(.341,rr*.70),(.345,rr*.68)],5,axis='y',sides=24)
 o=box('black selector direction',(xx,.347,.760),(.006,.0025,rr*1.04),2,.0012,2);o.rotation_euler.y=math.radians(22 if xx>.1 else -35)
 for j in range(9 if xx>.1 else 6):
  a=math.radians(34+j*35 if xx>.1 else 35+j*51)
  px=xx+(rr+.015)*sin(a);pz=.760+(rr+.015)*cos(a)
  if pz<.701 or pz>.808:continue
  q=box('small stamped selector tick',(px,.299,pz),(.0028,.002,.006),2,.0006,1);q.rotation_euler.y=a
# A few rectangular buttons and a restrained old amber power indicator; no emissive effects.
for i,xx in enumerate([-.058,-.017]):
 box('small aged rectangular switch',(xx,.305,.751),(.030,.018,.041),2,.004,2)
 box('switch ivory face',(xx,.316,.754),(.024,.006,.030),5,.002,2)
lathe('small old power indicator',.281,.768,[(.298,.009),(.305,.009),(.308,.007)],7,axis='y',sides=14)
# Small blank silver maker badge, no real brand or illegible generated text.
box('tiny unbranded metal badge',(.279,.300,.723),(.075,.006,.019),4,.003)
# exact old AABB in Blender (+X width, +Y front, +Z up).
for o,k in parts:
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
allv=[v.co for o,k in parts for v in o.data.vertices]
mn=[min(v[i] for v in allv) for i in range(3)];mx=[max(v[i] for v in allv) for i in range(3)]
lo=[-.360957444,-.360957444,0];hi=[.360957444,.360957444,.87]
for o,k in parts:
 m=o.data
 for vt in m.vertices:
  for a in range(3):vt.co[a]=lo[a]+(vt.co[a]-mn[a])*(hi[a]-lo[a])/(mx[a]-mn[a])
 m.update()
 while m.uv_layers:m.uv_layers.remove(m.uv_layers[0])
 uv=m.uv_layers.new(name='SurfaceUV');mn1=[min(v.co[i] for v in m.vertices) for i in range(3)];mx1=[max(v.co[i] for v in m.vertices) for i in range(3)]
 for f in m.polygons:
  axis=max(range(3),key=lambda j:abs(f.normal[j]));a,b=[i for i in range(3) if i!=axis]
  for li in f.loop_indices:
   co=m.vertices[m.loops[li].vertex_index].co;aa=(co[a]-mn1[a])/max(1e-8,mx1[a]-mn1[a]);bb=(co[b]-mn1[b])/max(1e-8,mx1[b]-mn1[b])
   uv.data[li].uv=((k%4+.02+.96*aa)/4,(1-k//4+.02+.96*bb)/2)
bpy.ops.object.select_all(action='DESELECT')
for o,k in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_KenneyWasher'
m=o.modifiers.new('game triangles','TRIANGULATE');m.keep_custom_normals=True;bpy.ops.object.modifier_apply(modifier=m.name)
o.data.calc_loop_triangles();print('TRIS',len(o.data.loop_triangles),'minArea',min(t.area for t in o.data.loop_triangles),'bounds',[[min(v.co[k] for v in o.data.vertices) for k in range(3)],[max(v.co[k] for v in o.data.vertices) for k in range(3)]])
assert min(t.area for t in o.data.loop_triangles)>1e-12
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
# Neutral studio: actual authored asset, not a Unity capture.
def solid(name,col,rough):
 m=bpy.data.materials.new(name);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*col,1);p.inputs['Roughness'].default_value=rough;return m
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.003));bpy.context.object.data.materials.append(solid('warm charcoal studio',(.072,.086,.092),.81))
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=20;scene.cycles.use_denoising=True;scene.render.threads_mode='FIXED';scene.render.threads=2
scene.render.resolution_x=600;scene.render.resolution_y=600;scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new('Neutral studio');scene.world.use_nodes=True;scene.world.node_tree.nodes.get('Background').inputs[0].default_value=(.24,.24,.24,1);scene.world.node_tree.nodes.get('Background').inputs[1].default_value=.45
def area(name,loc,energy,col,size):
 d=bpy.data.lights.new(name,'AREA');d.energy=energy;d.color=col;d.size=size;o=bpy.data.objects.new(name,d);scene.collection.objects.link(o);o.location=loc;o.rotation_euler=(Vector((0,0,.45))-o.location).to_track_quat('-Z','Y').to_euler()
area('warm key',(2.4,3.8,4),410,(1,.85,.67),3);area('cool side',(-3,1,2.4),260,(.54,.72,1),2.6);area('top rim',(0,-2.5,4),420,(.86,.94,1),2)
data=bpy.data.cameras.new('Preview');cam=bpy.data.objects.new('Preview',data);scene.collection.objects.link(cam);scene.camera=cam
for name,loc,aim,lens in [('Washer_3quarter',(1.38,1.96,1.45),(0,0,.44),64),('Washer_gameplay',(1.00,1.92,3.15),(0,0,.40),76)]:
 cam.location=loc;cam.rotation_euler=(Vector(aim)-cam.location).to_track_quat('-Z','Y').to_euler();data.lens=lens;scene.render.filepath=str(out.parent/(name+'.png'));bpy.ops.render.render(write_still=True)
print('COMPLETE')
