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
# Warm faded cream, greasy cooktop, black iron, smoked glass, tarnished metal, dark bakelite, aged trim.
for k,(rgb,me,sm) in enumerate([((193,182,155),.03,.46),((189,177,150),.04,.43),((36,35,31),.12,.28),((11,16,16),.03,.84),((132,131,121),.72,.55),((46,42,35),.02,.37),((180,169,141),.03,.42),((134,110,77),.65,.43)]):
 w=worn(k)*4+rng.normal(0,1.9,(th,tw));c=np.array(rgb)[None,None,:]+w[...,None]
 rough=np.full((th,tw),sm)+worn(k)*.025;metal=np.full((th,tw),me)
 if k in (0,1,6):
  # Enamel yellowing and irregular accumulations near rolled edges. Leave central faces clean.
  edge=np.exp(-((u-.035)/.048)**2)+.55*np.exp(-((u-.965)/.045)**2)+.73*np.exp(-((v-.95)/.095)**2)
  edge*=.22+.16*(.5+.5*np.sin(26*u+9*v+worn(k)))
  c=blend(c,(104,78,43),edge)
  if k==0 or k==6:
   # Asymmetric corner rubs, hand grease and wiping streaks. No printed rust blanket.
   rub=.38*oval(.12,.86,.17,.22)+.27*oval(.81,.23,.14,.12)+.20*oval(.67,.92,.28,.13)
   c=blend(c,(124,103,64),rub*(.72+.28*np.cos(49*u+9*v)))
   smear=.19*oval(.33,.31,.16,.09)+.15*oval(.53,.67,.24,.055)
   c=blend(c,(126,109,78),smear*(.55+.45*np.sin(23*u+11*v)**2))
   # A few naturally vertical old drip trails, fading before mid-panel.
   for a,b,len_,strength in [(.14,.84,.21,.23),(.82,.83,.15,.17),(.61,.91,.11,.14)]:
    path=a+.013*np.sin(19*v+k)
    drip=np.exp(-((u-path)/.006)**2)*np.clip(1-abs(v-b)/len_,0,1)*strength
    c=blend(c,(95,72,43),drip)
  if k==1:
   # Four different burner rings: broad amber grease first, then broken carbon deposits.
   # All halos aligned to actual array but varied in radius, intensity and angle.
   for a,b,radius,power,phase in [(.243,.25,.147,.82,1.6),(.747,.25,.123,.53,4.0),(.243,.75,.130,.62,2.4),(.747,.75,.155,1.0,6.1)]:
    du=u-a;dv=v-b;dist=np.hypot(du*1.03,dv);angle=np.arctan2(dv,du)
    sway=.008*np.sin(angle*5+phase)+.005*np.sin(angle*9-phase)
    mottled=.60+.27*np.sin(angle*3+phase)+.13*np.cos(angle*11+phase)
    grease=power*np.exp(-((dist-radius-sway)/.055)**2)*np.clip(mottled,.12,1)
    c=blend(c,(128,85,40),grease*.76)
    crust=power*np.exp(-((dist-radius-sway-.006)/.018)**2)*np.clip(.25+.58*np.sin(angle*4+phase)**2+.13*np.sin(167*u+143*v),0,1)
    c=blend(c,(52,36,22),crust*.86);rough-=crust*.23
    # Faint dispersed dark specks and islands between burner and grate.
    speck=(rng.random((th,tw))>.985)*np.exp(-((dist-radius)/.060)**2)*power
    c=blend(c,(62,44,28),speck*.63)
   for a,b,rx,ry,strength in [(.51,.73,.11,.045,.36),(.18,.48,.12,.026,.29),(.74,.50,.05,.10,.23),(.94,.83,.06,.12,.40)]:
    smear=oval(a,b,rx,ry)*strength*(.58+.42*np.cos(116*u+67*v))
    c=blend(c,(114,75,38),smear);rough-=smear*.14
  # Sparse true enamel chips on high-wear edges; dark oxide border, exposed steel centre.
  for n in range(32 if k!=1 else 19):
   side=int(rng.integers(0,4))
   if side==0:a,b=rng.uniform(.016,.09),rng.uniform(.08,.92)
   elif side==1:a,b=rng.uniform(.91,.984),rng.uniform(.08,.92)
   elif side==2:a,b=rng.uniform(.08,.92),rng.uniform(.018,.074)
   else:a,b=rng.uniform(.08,.92),rng.uniform(.926,.98)
   rx,ry=rng.uniform(.0028,.011),rng.uniform(.002,.006);d=irregular(a,b,rx,ry,n)
   border=np.clip((1.1-d)*2.5,0,1)*rng.uniform(.60,.94);inside=np.clip((.56-d)*2.7,0,1)
   c=blend(c,(77,46,26),border);c=blend(c,(108,102,87),inside*.84)
   metal=np.maximum(metal,inside*.38);rough-=border*.17
  # Short scratched enamel tracks and pale upper edge catch.
  for n in range(13):
   a,b=rng.uniform(.10,.90,2);length=rng.uniform(.013,.066);slope=rng.uniform(-1.3,1.3)
   line=(abs(u-a)<length)*np.exp(-((v-b-slope*(u-a))/.0017)**2)*rng.uniform(.23,.52)
   c=blend(c,(94,72,43),line)
   gloss=(abs(u-a)<length)*np.exp(-((v-b-slope*(u-a)-.002)/.0012)**2)*.22
   c=blend(c,(223,211,182),gloss)
 elif k==2:
  # Soot-black cast iron; polished tips and dark rust patches.
  c=blend(c,(82,67,48),.17*(.5+.5*worn(k))+oval(.23,.75,.22,.14)*.23)
  c=blend(c,(79,76,65),.37*np.exp(-((v-.06)/.15)**2)*(.6+.4*np.sin(17*u)**2))
  rough+=.03*np.sin(37*u)
 elif k==3:
  # Near-black smoked oven window: subtle grease at edges, not bright fake brushed stripes.
  soot=.26*oval(.09,.86,.22,.31)+.17*oval(.91,.23,.13,.19)
  c=blend(c,(57,42,27),soot)
  c=blend(c,(69,64,45),.10*np.exp(-((v-.93)/.08)**2))
  for a in [.19,.61,.77]:
   wipe=oval(a,.64,.020,.31)*.08
   c=blend(c,(63,57,42),wipe)
  rough-=soot*.27
 elif k==4:
  c=c+np.sin(v*600)[...,None]*2.2
  patina=.25*oval(.08,.83,.17,.18)+.21*oval(.92,.24,.14,.22)
  c=blend(c,(86,69,44),patina);rough-=patina*.25
 elif k==5:
  c=blend(c,(100,82,57),.22*np.exp(-((v-.12)/.12)**2)*(.5+.5*np.sin(25*u)**2))
 iy=k//4*th;ix=k%4*tw
 al[iy:iy+th,ix:ix+tw,:3]=np.clip(c,0,255);al[iy:iy+th,ix:ix+tw,3]=255
 su[iy:iy+th,ix:ix+tw,:3]=np.clip(metal[...,None]*255,0,255)
 su[iy:iy+th,ix:ix+tw,3]=np.clip(rough*255,0,255)
png(out/'StoveAlbedo.png',al);png(out/'StoveSurface.png',su)
mat=bpy.data.materials.new('FPR_KenneyStove');mat.use_nodes=True
p=mat.node_tree.nodes.get('Principled BSDF');L=mat.node_tree.links
im=mat.node_tree.nodes.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'StoveAlbedo.png'));L.new(im.outputs['Color'],p.inputs['Base Color'])
su=mat.node_tree.nodes.new('ShaderNodeTexImage');su.image=bpy.data.images.load(str(out/'StoveSurface.png'));su.image.colorspace_settings.name='Non-Color';L.new(su.outputs['Color'],p.inputs['Metallic'])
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
# Full body; +Y front confirmed by original Kenney stove reimport (oven handle at Y+.445).
box('cream enamel rolled steel body',(0,-.021,.441),(.8504444,.848,.782),0,.035,5)
box('service toe panel',(0,-.013,.105),(.767,.765,.170),6,.021,4)
box('dark recessed toe kick',(0,.361,.073),(.681,.022,.070),2,.008)
for x in [-.316,.316]:
 for y in [-.345,.265]:
  lathe('black adjustable foot',x,y,[(0,.038),(.011,.042),(.035,.039),(.047,.031)],5,sides=14)
# Recessed lower storage drawer with a real seam and matching pull.
box('drawer opening',(0,.394,.153),(.722,.025,.113),2,.012)
box('enameled storage drawer',(0,.409,.153),(.691,.021,.089),0,.011)
box('drawer chrome finger pull',(0,.425,.161),(.191,.016,.018),4,.005)
# Large, slightly convex oven door / black gasket / rounded smoked window and chrome handle.
box('oven fitted dark cavity',(0,.399,.421),(.770,.031,.436),2,.025,4)
box('rolled enamel oven door',(0,.415,.419),(.744,.035,.416),0,.024,5)
box('oven glass outer gasket',(0,.435,.399),(.597,.013,.267),5,.019,4)
box('near black smoked convex oven pane',(0,.443,.399),(.564,.004,.237),3,.0018,3)
# Distinct silver profile inside the darker outer gasket: narrow, slightly oxidised trim.
for x in [-.289,.289]:box('vertical brushed oven window trim',(x,.446,.399),(.012,.008,.247),4,.003,2)
for z in [.274,.524]:box('horizontal brushed oven window trim',(0,.446,z),(.587,.008,.012),4,.003,2)
# Window face must stay below maximum handle projection; compress at the end if needed.
for x in [-.282,.282]:
 box('oven handle bracket',(x,.435,.580),(.050,.021,.046),4,.009)
pts=[(-.282,.444,.580),(-.27,.449,.580),(-.245,.452,.580),(-.18,.452,.580),(0,.452,.580),(.18,.452,.580),(.245,.452,.580),(.27,.449,.580),(.282,.444,.580)]
tube('rounded broad chrome door handle',pts,.012,4,12)
# Slightly sloping controls slab with large selector knobs and fine stamped indicators.
box('control panel',(0,.400,.732),(.786,.049,.153),6,.021,5)
box('horizontal control trim',(0,.427,.668),(.761,.011,.014),4,.004)
for i,x in enumerate([-.29,-.145,0,.145,.29]):
 lathe('control collar',x,.737,[(.421,.043),(.429,.043),(.435,.037)],4,axis='y',sides=16)
 lathe('grooved black selector knob',x,.737,[(.435,.035),(.446,.036),(.454,.031),(.456,.028)],5,axis='y',sides=16)
 # One thick molded grip across front face reveals knob direction at distance.
 o=box('molded knob selector ridge',(x,.458,.738),(.011,.004,.040),5,.002,2);o.rotation_euler.y=math.radians(-18+7*i)
 box('white selector indicator',(x,.460,.745),(.005,.0015,.017),6,.0006,2)
 # Tiny stamped top marker, not invented typography.
 box('control reference tick',(x,.426,.789),(.006,.0025,.013),2,.0009,2)
# Inset cooktop. Legacy highest point .89 m is burner grate, exactly where SoupPot is authored.
box('deep pressed enamel cooktop',(0,-.022,.833),(.826,.820,.041),1,.018,5)
# Raised rolled backsplash and side rims fit exact original footprint and height.
box('rear rolled cooktop lip',(0,-.421,.865),(.822,.048,.050),0,.014,4)
for x in [-.406,.406]:box('rolled side spill rim',(x,-.021,.854),(.034,.785,.028),0,.009,3)
box('front enamel lip',(0,.382,.845),(.811,.048,.026),0,.008,4)
# Cast iron grates: four visible shallow burner cups and four crossed supports. All points stay below .89.
for i,(x,y) in enumerate([(-.208,-.214),(.208,-.214),(-.208,.190),(.208,.190)]):
 r=[.095,.071,.078,.099][i]
 lathe('aged burner recess',x,y,[(.852,r+.023),(.857,r+.026),(.863,r+.019),(.861,r+.011)],4,sides=20,closed=True)
 lathe('cast iron circular gas crown',x,y,[(.856,r+.008),(.860,r+.012),(.868,r+.004),(.866,r-.005)],2,sides=20,closed=True)
 lathe('burner central cap',x,y,[(.853,r*.73),(.863,r*.75),(.870,r*.70)],2,sides=20)
 # Square grate perimeter (rounded corners in silhouette); open center and gas heads visible.
 g=.155
 coords=[(x-g+.024,y-g,.879),(x+g-.024,y-g,.879),(x+g,y-g+.024,.879),(x+g,y+g-.024,.879),(x+g-.024,y+g,.879),(x-g+.024,y+g,.879),(x-g,y+g-.024,.879),(x-g,y-g+.024,.879),(x-g+.024,y-g,.879)]
 tube('cast iron grate rounded perimeter',coords,.011,2,8)
 for a in [0,pi/2,pi,3*pi/2]:
  # Discrete tapered supporting ribs rather than png decals.
  co=[(x+g*cos(a),y+g*sin(a),.879),(x+.11*cos(a),y+.11*sin(a),.879),(x+.075*cos(a),y+.075*sin(a),.879)]
  tube('grate pot support',co,.011,2,8)
# exact old AABB in Blender (+X width, +Y front, +Z up).
for o,k in parts:
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
allv=[v.co for o,k in parts for v in o.data.vertices]
mn=[min(v[i] for v in allv) for i in range(3)];mx=[max(v[i] for v in allv) for i in range(3)]
lo=[-.425222218,-.445,0];hi=[.425222218,.445,.89]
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
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_KenneyStove'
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
for name,loc,aim,lens in [('Stove_3quarter_v2',(1.55,2.24,1.50),(0,0,.44),65),('Stove_gameplay_v2',(1.10,2.04,3.40),(0,0,.40),78)]:
 cam.location=loc;cam.rotation_euler=(Vector(aim)-cam.location).to_track_quat('-Z','Y').to_euler();data.lens=lens;scene.render.filepath=str(out.parent/(name+'.png'));bpy.ops.render.render(write_still=True)
print('COMPLETE')
