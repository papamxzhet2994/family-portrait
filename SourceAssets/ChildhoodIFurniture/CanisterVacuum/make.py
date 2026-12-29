import bpy, sys, struct, zlib, math
from pathlib import Path
from mathutils import Vector
import numpy as np
from math import sin,cos,pi
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
W,H=1536,1024;tw,th=W//4,H//2
rng=np.random.default_rng(1971);y,x=np.mgrid[0:th,0:tw];u=x/(tw-1);v=y/(th-1)
al=np.zeros((H,W,4),np.uint8);su=np.zeros_like(al)
def png(path,im):
 def chunk(a,b):return struct.pack('!I',len(b))+a+b+struct.pack('!I',zlib.crc32(a+b)&0xffffffff)
 path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('!2I5B',W,H,8,6,0,0,0))+chunk(b'IDAT',zlib.compress(b''.join(b'\x00'+row.tobytes() for row in im),7))+chunk(b'IEND',b''))
def blend(c,col,mask):
 mask=np.clip(mask,0,1);return c*(1-mask[...,None])+np.array(col)[None,None,:]*mask[...,None]
def oval(a,b,rx,ry):return np.exp(-2*((u-a)/rx)**2-2*((v-b)/ry)**2)
def organic(k):return np.sin(12*u+2*np.sin(10*v)+k)*np.cos(8*v+k)+.46*np.sin(57*u+19*v+k)+.20*np.sin(79*u-31*v)
# Aged oxblood enamel, darker chassis, grey-black rubber, worn nickel, faded cream belt, Bakelite, brass plaque, old brush.
for k,(rgb,me,sm) in enumerate([((54,74,60),.04,.51),((38,51,43),.03,.42),((45,44,39),.01,.25),((126,126,116),.78,.53),((93,95,82),.54,.42),((48,42,33),.02,.35),((126,99,59),.65,.42),((69,65,57),.01,.24)]):
 w=organic(k)*4+rng.normal(0,1.8,(th,tw));c=np.array(rgb)[None,None,:]+w[...,None]
 rough=np.full((th,tw),sm)+organic(k)*.025;metal=np.full((th,tw),me)
 if k in (0,1,4,5):
  edge=np.exp(-((u-.04)/.065)**2)+.62*np.exp(-((u-.96)/.063)**2)+.85*np.exp(-((v-.95)/.075)**2)+.2*np.exp(-((v-.045)/.045)**2)
  c=blend(c,(54,48,34),edge*.27);rough-=edge*.08
  if k in (0,1,4):
   wear=.46*oval(.12,.83,.18,.21)+.38*oval(.80,.91,.17,.13)+.22*oval(.74,.25,.13,.14)+.13*oval(.35,.34,.23,.17)
   wear*=.58+.42*np.sin(21*u+15*v+2*k)**2
   c=blend(c,(109,120,92) if k<2 else (148,143,118),wear);rough+=wear*.12
   stain=.22*oval(.68,.74,.18,.19)+.17*oval(.38,.87,.13,.11)
   c=blend(c,(43,47,34),stain*(.6+.4*np.cos(49*u+17*v)))
   for j in range(26 if k==0 else 13):
    a,b=rng.uniform(.09,.91,2);length=rng.uniform(.018,.09);slope=rng.uniform(-1.5,1.5)
    line=(abs(u-a)<length)*np.exp(-((v-b-slope*(u-a)-.006*np.sin(25*u+j))/.0037)**2)
    c=blend(c,(45,41,28),line*rng.uniform(.38,.84))
    shine=(abs(u-a)<length)*np.exp(-((v-b-slope*(u-a)-.003)/.0017)**2)
    c=blend(c,(170,164,132),shine*.34)
   for j in range(32 if k==0 else 22):
    side=int(rng.integers(0,4))
    if side==0:a,b=rng.uniform(.018,.09),rng.uniform(.08,.92)
    elif side==1:a,b=rng.uniform(.91,.982),rng.uniform(.08,.92)
    elif side==2:a,b=rng.uniform(.08,.92),rng.uniform(.018,.075)
    else:a,b=rng.uniform(.08,.92),rng.uniform(.925,.982)
    rx,ry=rng.uniform(.0034,.012),rng.uniform(.0026,.008);d=((u-a)/rx)**2+((v-b)/ry)**2+.21*np.sin(645*u+247*v+j)
    border=np.clip((1-d)*2.1,0,1)*.62;inside=np.clip((.55-d)*2.5,0,1)*.71
    c=blend(c,(64,42,24),border);c=blend(c,(146,143,121),inside);metal=np.maximum(metal,inside*.40)
   if k==0:
    # Larger enamel abrasion on a few asymmetric impact spots, exposed aged steel and a thin rust halo.
    for a,b,rx,ry in [(.14,.20,.030,.013),(.80,.86,.021,.015),(.77,.33,.017,.024),(.30,.91,.023,.011)]:
     d=((u-a)/rx)**2+((v-b)/ry)**2+.29*np.sin(341*u+227*v)+.14*np.sin(587*u-97*v)
     chipped=np.clip((.65-d)*2.6,0,1)*.84;oxide=np.clip((1.28-d)*2.2,0,1)*.65
     c=blend(c,(91,67,43),oxide);c=blend(c,(151,146,120),chipped);metal=np.maximum(metal,chipped*.48);rough-=oxide*.14
    # Uneven dull abrasion in the direction of long years of wiping and handling.
    rub=.29*oval(.37,.43,.20,.18)+.21*oval(.86,.61,.16,.12)
    c=blend(c,(111,121,96),rub*(.48+.52*np.cos(23*u+38*v)**2))
 elif k==2:
  c=blend(c,(92,84,67),.21*oval(.19,.85,.23,.22)+.20*np.exp(-((v-.09)/.14)**2));rough-=.06*organic(k)
 elif k==7:
  # Woven fabric jacket: crossed dark/light threads with worn irregular pale fibres.
  a=np.sin(2*pi*(u*108+v*25+.06*np.sin(10*v)))
  b=np.sin(2*pi*(u*108-v*25))
  knit=.5*a+.5*b;cross=np.maximum(0,a*b)
  c+=(knit*8+cross*6)[...,None]
  rub=.36*oval(.28,.65,.14,.22)+.39*oval(.67,.37,.11,.34)+.17*oval(.91,.42,.09,.19)
  c=blend(c,(112,103,84),rub);c=blend(c,(47,43,35),.17*oval(.45,.30,.15,.25))
  rough-=.045*knit
 elif k==3 or k==6:
  c+=np.sin(v*620)[...,None]*2.4
  patina=.39*oval(.10,.83,.17,.18)+.30*oval(.92,.24,.14,.22)+.16*oval(.46,.51,.28,.14)
  c=blend(c,(82,67,44),patina);rough-=patina*.27
 iy=k//4*th;ix=k%4*tw
 al[iy:iy+th,ix:ix+tw,:3]=np.clip(c,0,255);al[iy:iy+th,ix:ix+tw,3]=255
 su[iy:iy+th,ix:ix+tw,:3]=np.clip(metal[...,None]*255,0,255)
 su[iy:iy+th,ix:ix+tw,3]=np.clip(rough*255,0,255)
png(out/'VacuumAlbedo.png',al);png(out/'VacuumSurface.png',su)
mat=bpy.data.materials.new('FPR_CanisterVacuum');mat.use_nodes=True
p=mat.node_tree.nodes.get('Principled BSDF');L=mat.node_tree.links
im=mat.node_tree.nodes.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'VacuumAlbedo.png'));L.new(im.outputs['Color'],p.inputs['Base Color'])
su=mat.node_tree.nodes.new('ShaderNodeTexImage');su.image=bpy.data.images.load(str(out/'VacuumSurface.png'));su.image.colorspace_settings.name='Non-Color';L.new(su.outputs['Color'],p.inputs['Metallic'])
inv=mat.node_tree.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;L.new(su.outputs['Alpha'],inv.inputs[1]);L.new(inv.outputs[0],p.inputs['Roughness'])
parts=[]
def finish(o,n,k):
 o.name=n;o.data.materials.append(mat);parts.append((o,k));return o
def box(n,loc,ds,k,bev=.008,seg=2,rot=None):
 bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.dimensions=ds;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 m=o.modifiers.new('rolled corners','BEVEL');m.width=min(bev,min(ds)*.45);m.segments=seg;m.limit_method='ANGLE';bpy.ops.object.modifier_apply(modifier=m.name)
 for f in o.data.polygons:f.use_smooth=True
 m=o.modifiers.new('weighted normals','WEIGHTED_NORMAL');bpy.ops.object.modifier_apply(modifier=m.name)
 if rot:o.rotation_euler=rot
 return finish(o,n,k)
def meshpart(n,verts,faces,k,weight=False):
 mesh=bpy.data.meshes.new(n);mesh.from_pydata(verts,[],faces);mesh.update()
 o=bpy.data.objects.new(n,mesh);bpy.context.collection.objects.link(o)
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
 for f in mesh.polygons:f.use_smooth=len(f.vertices)==4
 if weight:m=o.modifiers.new('weighted casing normals','WEIGHTED_NORMAL');bpy.ops.object.modifier_apply(modifier=m.name)
 return finish(o,n,k)
def shell(n,profile,k,sides=36):
 verts=[];faces=[]
 for z,w,d,y in profile:
  for i in range(sides):
   a=2*pi*i/sides;xx=math.copysign(abs(cos(a))**.86,cos(a));yy=math.copysign(abs(sin(a))**.86,sin(a))
   verts.append((w*.5*xx,y+d*.5*yy,z))
 for row in range(len(profile)-1):
  for j in range(sides):
   a=row*sides+j;b=row*sides+(j+1)%sides;faces.append((a,b,b+sides,a+sides))
 faces.extend([tuple(reversed(range(sides))),tuple((len(profile)-1)*sides+j for j in range(sides))])
 return meshpart(n,verts,faces,k)
def lathe(n,center,axis,prof,k,sides=24,closed=False):
 v=[];f=[]
 for h,r in prof:
  for i in range(sides):
   a=i*2*pi/sides
   if axis=='x':v.append((center[0]+h,center[1]+r*cos(a),center[2]+r*sin(a)))
   elif axis=='y':v.append((center[0]+r*cos(a),center[1]+h,center[2]+r*sin(a)))
   else:v.append((center[0]+r*cos(a),center[1]+r*sin(a),center[2]+h))
 count=len(prof)
 for j in range(count if closed else count-1):
  b=((j+1)%count)*sides
  for i in range(sides):
   q=j*sides+i;r=j*sides+(i+1)%sides;f.append((q,r,b+(i+1)%sides,b+i))
 if not closed:f.extend([tuple(reversed(range(sides))),tuple((count-1)*sides+i for i in range(sides))])
 return meshpart(n,v,f,k)
def tube(n,pts,radius,k,sides=12,ribbed=False,oval=1.0):
 v=[];f=[];count=len(pts)
 last=None
 for i,p in enumerate(pts):
  pp=Vector(p);t=(Vector(pts[min(i+1,count-1)])-Vector(pts[max(0,i-1)])).normalized()
  # Parallel-transport the cross-section for a corrugated, twist-free hose.
  if last is None:
   a=t.cross(Vector((0,0,1)))
   if a.length<.05:a=t.cross(Vector((1,0,0)))
  else:a=last-t*last.dot(t)
  a.normalize();b=t.cross(a);last=a
  rad=radius*(.86+.14*[0,1,1,0][i%4]) if ribbed else radius
  for j in range(sides):v.append(pp+rad*(cos(2*pi*j/sides)*a+oval*sin(2*pi*j/sides)*b))
 for i in range(count-1):
  for j in range(sides):a=i*sides+j;b=i*sides+(j+1)%sides;f.append((a,b,b+sides,a+sides))
 f.extend([tuple(reversed(range(sides))),tuple((count-1)*sides+j for j in range(sides))])
 return meshpart(n,v,f,k)
def smooth_path(pts,samples=144):
 ps=[Vector(p) for p in pts];dense=[]
 for i in range(len(ps)-1):
  p0=ps[max(0,i-1)];p1=ps[i];p2=ps[i+1];p3=ps[min(len(ps)-1,i+2)]
  for j in range(32):
   t=j/32;dense.append(.5*((2*p1)+(-p0+p2)*t+(2*p0-5*p1+4*p2-p3)*t*t+(-p0+3*p1-3*p2+p3)*t*t*t))
 dense.append(ps[-1]);length=[0.]
 for a,b in zip(dense,dense[1:]):length.append(length[-1]+(b-a).length)
 target=np.linspace(0,length[-1],samples);result=[]
 for at in target:
  i=min(len(length)-2,max(0,int(np.searchsorted(length,at)-1)));t=(at-length[i])/max(1e-8,length[i+1]-length[i]);p=dense[i].lerp(dense[i+1],float(t))
  # Prevent spline overshoot beyond original stowed hose footprint, keep natural rounded shape.
  p.x=max(-.431,min(.001,p.x));p.z=min(.789,p.z);result.append(tuple(p))
 return result
# Older cylindrical Soviet-style horizontal barrel steelwork; keep the canister in its original bay.
def barrel(n,profile,k,sides=36):
 v=[];f=[]
 for y,rx,rz in profile:
  for i in range(sides):
   a=2*pi*i/sides;v.append((rx*cos(a),y,.166+rz*sin(a)))
 for row in range(len(profile)-1):
  for j in range(sides):
   a=row*sides+j;b=row*sides+(j+1)%sides;f.append((a,b,b+sides,a+sides))
 f.extend([tuple(reversed(range(sides))),tuple((len(profile)-1)*sides+j for j in range(sides))])
 return meshpart(n,v,f,k)
# Long, straight-sided pressed metal cylinder with traditional removable metal end caps.
barrel('dark enamel cylindrical steel body',[(-.267,.183,.141),(-.249,.191,.146),(-.216,.194,.148),(.026,.194,.148),(.042,.191,.145),(.057,.181,.137)],0)
barrel('rear rounded steel exhaust end cap',[(-.309,.116,.097),(-.305,.146,.119),(-.293,.169,.133),(-.280,.183,.141),(-.265,.188,.144)],1)
barrel('rear folded nickel seam ring',[(-.280,.184,.141),(-.275,.194,.149),(-.262,.197,.151),(-.255,.190,.145)],3)
barrel('molded rubber gasket for removable dust cap',[(.037,.192,.147),(.046,.195,.150),(.055,.195,.150),(.060,.192,.147)],2)
barrel('front rolled dulled metal seam ring',[(.052,.193,.147),(.059,.200,.153),(.068,.198,.151),(.076,.189,.144)],3)
barrel('removable gently rounded metal dust-bag cap',[(.073,.187,.142),(.087,.174,.132),(.103,.150,.118),(.114,.112,.091),(.119,.064,.064)],0)
# Narrow old wheels and heavy steel hubcaps, original footprint and position.
for s in [-1,1]:
 center=(s*.187,-.151,.132)
 lathe('worn rubber wheel tread',center,'x',[(s*-.015,.090),(s*-.012,.104),(s*.010,.109),(s*.017,.102),(s*.020,.087)],2,sides=24)
 lathe('old pressed nickel wheel hub',center,'x',[(s*.014,.077),(s*.019,.083),(s*.024,.074),(s*.025,.055)],4,sides=24)
 lathe('dark axle cap',center,'x',[(s*.024,.031),(s*.028,.032),(s*.030,.027)],5,sides=20)
 for j in range(6):
  a=j*2*pi/6
  box('wheel stamped ventilation slot',(s*.213,-.151+.062*cos(a),.132+.062*sin(a)),(.006,.010,.019),1,.003,1,rot=(a,0,0))
lathe('small underbody roller',(0,.058,.043),'x',[(-.022,.028),(-.019,.031),(.019,.031),(.022,.028)],2,sides=18)
# Real metal intake throat at front end and worn rubber sleeve at the hose lip.
lathe('rolled nickel intake socket',(0,.091,.156),'y',[(0,.054),(.016,.061),(.030,.055),(.045,.044),(.049,.041)],3,sides=24)
lathe('black flexible intake coupling',(0,.124,.156),'y',[(0,.041),(.025,.038),(.051,.035)],2,sides=22)
# Carry grip and two authentic folded metal brackets, tucked close to the cylindrical shell.
handle=[(0,-.214,.303),(0,-.211,.313),(0,-.196,.321),(0,-.164,.322),(0,-.125,.322),(0,-.086,.321),(0,-.070,.313),(0,-.064,.303)]
for y in [-.211,-.066]:
 box('folded nickel grip anchor',(0,y,.304),(.068,.041,.013),3,.005,3)
 box('dark handle hinge',(0,y,.310),(.048,.025,.016),5,.005,3)
tube('old shallow Bakelite carrying grip',handle,.012,5,12,False,1.06)
# Visible top seam latch: fixed folded plate across metal lid and old sprung metal catch.
for x in [-.043,.043]:
 box('small aged metal catch bridge',(x,.057,.309),(.054,.055,.014),3,.005,3)
 box('brass latch keeper',(x,.096,.292),(.043,.027,.016),6,.005,3,rot=(math.radians(16),0,0))
box('tiny unbranded maker plate',(-.089,-.085,.296),(.094,.052,.008),6,.005,2,rot=(0,math.radians(-18),0))
# Large old mechanical power toggle on top, partly worn paint around bezel.
lathe('nickel switch escutcheon',(.095,-.103,.278),'z',[(0,.028),(.014,.028),(.018,.021)],3,sides=20)
box('short black power rocker',(.095,-.103,.300),(.036,.027,.015),5,.005,3,rot=(0,math.radians(10),0))
# Rear exhaust face is perforated stamped nickel over a dark cavity, not shiny plastic.
lathe('rear aged exhaust frame',(0,-.300,.167),'y',[(-.005,.097),(-.007,.085),(-.015,.081)],3,sides=28)
lathe('rear exhaust dark cavity',(0,-.313,.167),'y',[(0,.078),(-.004,.074)],2,sides=28)
for i in range(7):
 x=(i-3)*.016
 h=max(.04,.115-.15*abs(i-3)*.08)
 box('rear exhaust pressed metal louvers',(x,-.317,.167),(.008,.010,h),4,.002,2)
# Original left-hand hose path, but the old cloth/rubber jacket has subtle ribbing and a flattened kink.
points=[(0,.146,.156),(-.07,.212,.14),(-.29,.31,.25),(-.43,.35,.45),(-.42,.27,.745),(-.36,.20,.789),(-.33,.16,.710)]
path=smooth_path(points,145)
def cloth_hose(n,pts,radius,sides=10):
 verts=[];faces=[];last=None;count=len(pts)
 for i,p in enumerate(pts):
  pp=Vector(p);t=(Vector(pts[min(i+1,count-1)])-Vector(pts[max(0,i-1)])).normalized()
  if last is None:
   a=t.cross(Vector((0,0,1)))
   if a.length<.05:a=t.cross(Vector((1,0,0)))
  else:a=last-t*last.dot(t)
  a.normalize();b=t.cross(a);last=a
  frac=i/(count-1);rad=radius*(.94+.06*[0,1,1,0][i%4])
  # Old tension kink around upper elbow, visibly flattened without changing the anchored path.
  kink=.27*math.exp(-((frac-.78)/.035)**2)
  for j in range(sides):verts.append(pp+rad*((1-kink)*cos(2*pi*j/sides)*a+(1+kink*.34)*sin(2*pi*j/sides)*b))
 for i in range(count-1):
  for j in range(sides):a=i*sides+j;b=i*sides+(j+1)%sides;faces.append((a,b,b+sides,a+sides))
 faces.extend([tuple(reversed(range(sides))),tuple((count-1)*sides+j for j in range(sides))])
 o=meshpart(n,verts,faces,7);o['hose_sides']=sides;o['hose_rings']=count;return o
cloth_hose('tired braided fabric-over-rubber suction hose',path,.0338,10)
# Tarnished telescopic metal wand with a worn black grip and distinct joint collars.
start=Vector((-.33,.160,.710));end=Vector((-.27,.590,.068));d=(end-start).normalized()
tube('old dark curved handle sleeve',[tuple(start-d*.018),tuple(start+d*.035),tuple(start+d*.107)],.027,5,14)
tube('tarnished nickel upper suction tube',[tuple(start+d*.100),tuple(start+d*.315)],.021,3,16)
tube('slightly smaller telescoping lower tube',[tuple(start+d*.302),tuple(end-d*.049)],.0185,3,16)
tube('pressed metal telescoping lock collar',[tuple(start+d*.292),tuple(start+d*.325)],.024,4,14)
tube('worn lower nozzle collar',[tuple(end-d*.066),tuple(end-d*.010)],.028,2,14)
# Pressed low metal floor head instead of squared plastic toy, rounded old rubber gasket and sole.
box('wide dust-worn rubber brush sole',(-.27,.620,.018),(.320,.190,.032),2,.011,4)
o=box('gently slanted pressed gunmetal floor nozzle',(-.27,.619,.049),(.309,.177,.040),4,.014,4)
# Hand-authored wedge-like steel housing: sloped top tapers towards the leading edge.
for vt in o.data.vertices:
 if vt.co.z>0:vt.co.z*=.91-.28*max(0.,vt.co.y/.0885)
box('old rounded metal extraction boss',(-.27,.590,.068),(.194,.089,.030),3,.011,3,rot=(math.radians(-5),0,0))
box('front dark rubber lip',(-.27,.702,.040),(.286,.014,.017),2,.005,3)
lathe('angled nozzle swivel',(-.270,.590,.062),'x',[(-.031,.031),(-.026,.036),(.026,.036),(.031,.031)],5,sides=20)
box('old black mechanical toe switch',(-.363,.588,.074),(.044,.045,.009),5,.003,2)
# Match exact legacy asymmetric AABB and zero pivot. The corrections are only millimetres on component locations.
for o,k in parts:
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
allv=[v.co for o,k in parts for v in o.data.vertices]
mn=[min(v[i] for v in allv) for i in range(3)];mx=[max(v[i] for v in allv) for i in range(3)]
lo=[-.4596880376,-.3089876771,.0024998847];hi=[.20710000396,.7149999738,.8196642399]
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
   vi=m.loops[li].vertex_index
   if 'hose_sides' in o:
    sides=int(o['hose_sides']);rings=int(o['hose_rings']);around=vi%sides
    seam=any(m.loops[q].vertex_index%sides==sides-1 for q in f.loop_indices) and any(m.loops[q].vertex_index%sides==0 for q in f.loop_indices)
    aa=(vi//sides)/(rings-1);bb=(sides if seam and around==0 else around)/sides
   else:
    co=m.vertices[vi].co;aa=(co[a]-mn1[a])/max(1e-8,mx1[a]-mn1[a]);bb=(co[b]-mn1[b])/max(1e-8,mx1[b]-mn1[b])
   uv.data[li].uv=((k%4+.02+.96*aa)/4,(1-k//4+.02+.96*bb)/2)
bpy.ops.object.select_all(action='DESELECT')
for o,k in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_CanisterVacuum'
m=o.modifiers.new('game triangles','TRIANGULATE');m.keep_custom_normals=True;bpy.ops.object.modifier_apply(modifier=m.name)
o.data.calc_loop_triangles();print('TRIS',len(o.data.loop_triangles),'minArea',min(t.area for t in o.data.loop_triangles),'bounds',[[min(v.co[k] for v in o.data.vertices) for k in range(3)],[max(v.co[k] for v in o.data.vertices) for k in range(3)]])
assert min(t.area for t in o.data.loop_triangles)>1e-12
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
# Neutral studio: real authored FBX model, not Unity capture.
def solid(name,col,rough):
 m=bpy.data.materials.new(name);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*col,1);p.inputs['Roughness'].default_value=rough;return m
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.003));bpy.context.object.data.materials.append(solid('warm charcoal studio',(.072,.086,.092),.81))
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=20;scene.cycles.use_denoising=True;scene.render.threads_mode='FIXED';scene.render.threads=2
scene.render.resolution_x=600;scene.render.resolution_y=600;scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new('Neutral studio');scene.world.use_nodes=True;scene.world.node_tree.nodes.get('Background').inputs[0].default_value=(.24,.24,.24,1);scene.world.node_tree.nodes.get('Background').inputs[1].default_value=.45
def area(name,loc,energy,col,size):
 d=bpy.data.lights.new(name,'AREA');d.energy=energy;d.color=col;d.size=size;o=bpy.data.objects.new(name,d);scene.collection.objects.link(o);o.location=loc;o.rotation_euler=(Vector((-.12,.2,.3))-o.location).to_track_quat('-Z','Y').to_euler()
area('warm key',(2.4,3.8,4),410,(1,.85,.67),3);area('cool side',(-3,1,2.4),260,(.54,.72,1),2.6);area('top rim',(0,-2.5,4),420,(.86,.94,1),2)
data=bpy.data.cameras.new('Preview');cam=bpy.data.objects.new('Preview',data);scene.collection.objects.link(cam);scene.camera=cam
for name,loc,aim,lens in [('Vacuum_3quarter_v2',(1.37,2.18,1.33),(-.12,.20,.37),60),('Vacuum_gameplay_v2',(1.00,1.94,3.00),(-.12,.20,.32),74)]:
 cam.location=loc;cam.rotation_euler=(Vector(aim)-cam.location).to_track_quat('-Z','Y').to_euler();data.lens=lens;scene.render.filepath=str(out.parent/(name+'.png'));bpy.ops.render.render(write_still=True)
print('COMPLETE')
