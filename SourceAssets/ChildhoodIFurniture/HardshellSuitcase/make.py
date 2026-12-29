import bpy, sys, struct, zlib, math
from pathlib import Path
from mathutils import Vector
import numpy as np
from math import sin,cos,pi
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
W,H=1536,1024;tw,th=W//4,H//2
rng=np.random.default_rng(1958); y,x=np.mgrid[0:th,0:tw];u=x/(tw-1);v=y/(th-1)
al=np.zeros((H,W,4),np.uint8);su=np.zeros_like(al)
def png(path,im):
 def chunk(a,b):return struct.pack('!I',len(b))+a+b+struct.pack('!I',zlib.crc32(a+b)&0xffffffff)
 path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('!2I5B',W,H,8,6,0,0,0))+chunk(b'IDAT',zlib.compress(b''.join(b'\x00'+row.tobytes() for row in im),7))+chunk(b'IEND',b''))
def blend(c,col,mask):
 mask=np.clip(mask,0,1);return c*(1-mask[...,None])+np.array(col)[None,None,:]*mask[...,None]
def oval(a,b,rx,ry):return np.exp(-2*((u-a)/rx)**2-2*((v-b)/ry)**2)
def organic(k):return np.sin(12*u+2*np.sin(10*v)+k)*np.cos(8*v+k)+.46*np.sin(57*u+19*v+k)+.2*np.sin(79*u-31*v)
# Cognac coated fibreboard shell, side/rear leather, dark edge piping, aged brass, worn dark handle, corner leather, steel, raw fibre.
for k,(rgb,me,sm) in enumerate([((127,78,43),.02,.37),((111,64,35),.02,.34),((77,44,27),.02,.37),((150,117,63),.69,.55),((45,36,28),.01,.31),((95,51,30),.02,.36),((107,105,90),.66,.47),((157,110,66),.01,.30)]):
 grain=rng.normal(0,2.1,(th,tw));w=organic(k)*4+grain
 c=np.array(rgb)[None,None,:]+w[...,None];rough=np.full((th,tw),sm)+organic(k)*.025;metal=np.full((th,tw),me)
 if k in (0,1,2,4,5,7):
  # Fine pebbled leather relief pattern, directional cloth dots below the varnish.
  peb=(np.sin(2*pi*(u*117+.31*np.sin(v*53))) * np.sin(2*pi*(v*166+.23*np.sin(u*83))))
  c+=peb[...,None]*(2.8 if k in (0,1,5) else 1.8)
  # Sun-faded leatherette rubbed light along edges; deeper oxide at the creased perimeter.
  edge=np.exp(-((u-.04)/.065)**2)+.62*np.exp(-((u-.96)/.063)**2)+.85*np.exp(-((v-.95)/.075)**2)+.2*np.exp(-((v-.045)/.045)**2)
  c=blend(c,(64,35,19),edge*.24);rough-=edge*.08
  if k in (0,1):
   wear=.49*oval(.12,.83,.18,.22)+.39*oval(.80,.91,.17,.15)+.25*oval(.90,.20,.14,.12)+.19*oval(.35,.34,.23,.17)
   wear*=.58+.42*np.sin(21*u+15*v+2*k)**2
   c=blend(c,(178,121,68),wear);rough+=wear*.12
   stain=.23*oval(.68,.74,.18,.19)+.17*oval(.38,.87,.13,.11)
   c=blend(c,(58,35,19),stain*(.6+.4*np.cos(49*u+17*v)))
   # a ghost of the old luggage label and irregular flecks of worn coating
   phantom=.15*oval(.27,.20,.12,.08)
   c=blend(c,(165,122,77),phantom)
   for j in range(24):
    a,b=rng.uniform(.09,.91,2);length=rng.uniform(.018,.11);slope=rng.uniform(-1.5,1.5)
    line=(abs(u-a)<length)*np.exp(-((v-b-slope*(u-a)-.006*np.sin(25*u+j))/.0022)**2)
    c=blend(c,(60,35,20),line*rng.uniform(.24,.62))
    shine=(abs(u-a)<length)*np.exp(-((v-b-slope*(u-a)-.0027)/.0015)**2)
    c=blend(c,(192,136,82),shine*.24)
  for j in range(23 if k in (0,1) else 12):
   side=int(rng.integers(0,4))
   if side==0:a,b=rng.uniform(.02,.09),rng.uniform(.08,.92)
   elif side==1:a,b=rng.uniform(.91,.98),rng.uniform(.08,.92)
   elif side==2:a,b=rng.uniform(.08,.92),rng.uniform(.02,.08)
   else:a,b=rng.uniform(.08,.92),rng.uniform(.92,.98)
   rx,ry=rng.uniform(.0028,.009),rng.uniform(.002,.006)
   d=((u-a)/rx)**2+((v-b)/ry)**2+.21*np.sin(645*u+247*v+j)
   border=np.clip((1-d)*2.1,0,1)*.52;inside=np.clip((.55-d)*2.5,0,1)*.67
   c=blend(c,(56,31,15),border);c=blend(c,(170,119,70),inside)
  if k==4:
   c=blend(c,(105,77,49),.46*oval(.52,.46,.25,.24)+.18*oval(.45,.12,.18,.10))
 elif k==3 or k==6:
  c+=np.sin(v*620)[...,None]*2.4
  patina=.39*oval(.10,.83,.17,.18)+.30*oval(.92,.24,.14,.22)+.16*oval(.46,.51,.28,.14)
  c=blend(c,(79,64,36),patina);rough-=patina*.27
 iy=k//4*th;ix=k%4*tw
 al[iy:iy+th,ix:ix+tw,:3]=np.clip(c,0,255);al[iy:iy+th,ix:ix+tw,3]=255
 su[iy:iy+th,ix:ix+tw,:3]=np.clip(metal[...,None]*255,0,255)
 su[iy:iy+th,ix:ix+tw,3]=np.clip(rough*255,0,255)
png(out/'SuitcaseAlbedo.png',al);png(out/'SuitcaseSurface.png',su)
mat=bpy.data.materials.new('FPR_HardshellSuitcase');mat.use_nodes=True
p=mat.node_tree.nodes.get('Principled BSDF');L=mat.node_tree.links
im=mat.node_tree.nodes.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'SuitcaseAlbedo.png'));L.new(im.outputs['Color'],p.inputs['Base Color'])
su=mat.node_tree.nodes.new('ShaderNodeTexImage');su.image=bpy.data.images.load(str(out/'SuitcaseSurface.png'));su.image.colorspace_settings.name='Non-Color';L.new(su.outputs['Color'],p.inputs['Metallic'])
inv=mat.node_tree.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;L.new(su.outputs['Alpha'],inv.inputs[1]);L.new(inv.outputs[0],p.inputs['Roughness'])
parts=[]
def finish(o,n,k,fac=None):
 o.name=n;o.data.materials.append(mat);parts.append((o,k,fac));return o
def box(n,loc,ds,k,bev=.008,seg=2):
 bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.dimensions=ds;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 m=o.modifiers.new('rolled corners','BEVEL');m.width=min(bev,min(ds)*.45);m.segments=seg;m.limit_method='ANGLE';bpy.ops.object.modifier_apply(modifier=m.name)
 for f in o.data.polygons:f.use_smooth=True
 m=o.modifiers.new('weighted normals','WEIGHTED_NORMAL');bpy.ops.object.modifier_apply(modifier=m.name)
 return finish(o,n,k)
def ringpoints(ww,hh,rr,cz,yy,step=7):
 result=[]
 for sx,sz,a in [(1,1,0),(-1,1,90),(-1,-1,180),(1,-1,270)]:
  for j in range(step+1):
   t=math.radians(a+j*90/step)
   result.append((sx*(ww/2-rr)+rr*cos(t),yy,cz+sz*(hh/2-rr)+rr*sin(t)))
 return result
def shell(name,rings,k,fac=None):
 verts=[];faces=[]
 for yy,ww,hh,rr,cz in rings:verts+=ringpoints(ww,hh,rr,cz,yy)
 n=len(verts)//len(rings)
 for row in range(len(rings)-1):
  for j in range(n):
   a=row*n+j;b=row*n+(j+1)%n;faces.append((a,b,b+n,a+n))
 faces.extend([tuple(range(n-1,-1,-1)),tuple((len(rings)-1)*n+j for j in range(n))])
 mesh=bpy.data.meshes.new(name);mesh.from_pydata(verts,[],faces);mesh.update()
 o=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(o)
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
 for f in mesh.polygons:f.use_smooth=len(f.vertices)==4
 m=o.modifiers.new('soft curved fibreboard normals','WEIGHTED_NORMAL');bpy.ops.object.modifier_apply(modifier=m.name)
 return finish(o,name,k,fac)
def tube(n,pts,radius,k,sides=10,oval=1.0,closed=False):
 v=[];f=[];count=len(pts)
 for i,p in enumerate(pts):
  pp=Vector(p);before=(i-1)%count if closed else max(0,i-1);after=(i+1)%count if closed else min(i+1,count-1)
  t=(Vector(pts[after])-Vector(pts[before])).normalized();ref=Vector((0,1,0));a=t.cross(ref)
  if a.length<.05:a=t.cross(Vector((1,0,0)))
  a.normalize();b=t.cross(a)
  for j in range(sides):v.append(pp+radius*(cos(2*pi*j/sides)*a+oval*sin(2*pi*j/sides)*b))
 for i in range(count if closed else count-1):
  nxt=(i+1)%count
  for j in range(sides):a=i*sides+j;b=i*sides+(j+1)%sides;f.append((a,b,nxt*sides+(j+1)%sides,nxt*sides+j))
 if not closed:f.extend([tuple(reversed(range(sides))),tuple((count-1)*sides+j for j in range(sides))])
 m=bpy.data.meshes.new(n);m.from_pydata(v,[],f);m.update();o=bpy.data.objects.new(n,m);bpy.context.collection.objects.link(o)
 for p in m.polygons:p.use_smooth=len(p.vertices)==4
 return finish(o,n,k)
def rivet(n,x,y,z,k=3,r=.005):
 bpy.ops.mesh.primitive_uv_sphere_add(segments=8,ring_count=4,radius=r,location=(x,y,z));o=bpy.context.object;o.scale=(1,.43,1);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 for f in o.data.polygons:f.use_smooth=True
 return finish(o,n,k)
# A stiff upright vintage fibreboard suitcase; front +Y, main lid seam deliberately near front.
shell('rounded deep leather-covered main case',[(-.117,.552,.421,.052,.247),(-.109,.594,.454,.058,.247),(-.087,.615,.477,.060,.247),(-.060,.620,.486,.061,.247),(.031,.620,.486,.061,.247),(.048,.613,.478,.060,.247),(.058,.595,.460,.055,.247)],1)
shell('continuous compressed leather seam',[(.051,.601,.469,.056,.247),(.060,.615,.480,.058,.247),(.070,.613,.478,.058,.247),(.075,.597,.461,.054,.247)],2)
shell('gently domed cognac lid',[(.070,.598,.464,.054,.247),(.079,.615,.478,.058,.247),(.097,.612,.473,.058,.247),(.112,.592,.456,.057,.247),(.123,.558,.425,.055,.247),(.127,.515,.386,.054,.247)],1,0)
# Slim leather edging wrapped around the case lid, physically separating it from shell.
tube('dark rolled leather perimeter piping',ringpoints(.601,.467,.057,.247,.111),.007,2,8,1,True)
tube('lower shell rolled leather piping',ringpoints(.611,.477,.061,.247,-.064),.004,2,8,1,True)
# Two inset reinforcement seams across front, leather relief rather than flat decal.
for zz in [.171,.323]:
 pts=[(-.215,.125,zz),(-.17,.128,zz),(-.09,.130,zz),(0,.131,zz),(.09,.130,zz),(.17,.128,zz),(.215,.125,zz)]
 tube('gentle pressed lid reinforcement',pts,.0045,0,8,.50)
# Four distinct dark corner protectors. Rounded tapering caps wrap over the panel.
for sx in [-1,1]:
 for sz in [-1,1]:
  o=box('rounded stitched leather corner reinforcement',(sx*.233,.121,.247+sz*.167),(.071,.018,.064),5,.019,4);o.rotation_euler.y=math.radians(sx*sz*22)
  for dx,dz in [(-.019,-.016),(.019,.016)]:
   rivet('dull corner brass rivet',sx*.233+dx,.133,.247+sz*.167+dz,3,.0045)
# Closed latches on the original front side, one pair near the upper seam.
for x in [-.166,.166]:
 box('aged latch metal base', (x,.125,.441),(.075,.018,.055),3,.009,3)
 box('dark latch inset', (x,.136,.438),(.060,.006,.035),2,.004)
 box('hinged clasp tongue', (x,.139,.447),(.039,.010,.043),3,.005,2)
 box('pressed rectangular latch catch',(x,.144,.428),(.044,.007,.013),6,.003,2)
 box('metal top hasp', (x,.087,.480),(.052,.079,.016),3,.008,2)
 for dx in [-.026,.026]:
  rivet('small latch screw',x+dx,.137,.456,6,.0048)
# Back hinges bridge the two stiff shell halves without adding an opening animation.
for x in [-.213,.213]:
 box('worn brass back hinge plate',(x,-.095,.063),(.070,.020,.049),3,.007,3)
 tube('hinge barrel',[(x-.029,-.107,.051),(x+.029,-.107,.051)],.008,6,12)
# Real central top handle: sculpted oval leather cross-section, chunky handle anchors.
for x in [-.116,.116]:
 box('metal grip mounting plate',(x,-.005,.488),(.064,.066,.013),3,.007,3)
 box('handle folding saddle',(x,-.005,.497),(.042,.038,.019),6,.007,2)
 for y in [-.024,.018]:rivet('handle saddle fastener',x,y,.503,3,.0045)
pts=[(-.118,-.005,.499),(-.116,-.005,.512),(-.108,-.005,.530),(-.09,-.005,.537),(-.057,-.005,.539),(0,-.005,.539),(.057,-.005,.539),(.09,-.005,.537),(.108,-.005,.530),(.116,-.005,.512),(.118,-.005,.499)]
tube('thick worn oval leather carrying handle',pts,.015,4,14,.82)
# Four short ground-contact bumpers sit below case, no modern wheels.
for x in [-.215,.215]:
 for y in [-.073,.054]:
  box('aged rubber foot bumper',(x,y,.009),(.047,.046,.016),4,.005,3)
# Fit EXACT asymmetric original bounds (offset front lid and elevated 1 mm origin preserved).
for o,k,fac in parts:
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
allv=[v.co for o,k,fac in parts for v in o.data.vertices]
mn=[min(v[i] for v in allv) for i in range(3)];mx=[max(v[i] for v in allv) for i in range(3)]
lo=[-.310,-.116999991,.0009999856];hi=[.310,.1405000687,.5531679392]
for o,k,fac in parts:
 m=o.data
 for vt in m.vertices:
  for a in range(3):vt.co[a]=lo[a]+(vt.co[a]-mn[a])*(hi[a]-lo[a])/(mx[a]-mn[a])
 m.update()
 while m.uv_layers:m.uv_layers.remove(m.uv_layers[0])
 uv=m.uv_layers.new(name='SurfaceUV');mn1=[min(v.co[i] for v in m.vertices) for i in range(3)];mx1=[max(v.co[i] for v in m.vertices) for i in range(3)]
 for f in m.polygons:
  axis=max(range(3),key=lambda j:abs(f.normal[j]));a,b=[i for i in range(3) if i!=axis]
  tile=fac if fac is not None and f.normal.y>.65 else k
  for li in f.loop_indices:
   co=m.vertices[m.loops[li].vertex_index].co;aa=(co[a]-mn1[a])/max(1e-8,mx1[a]-mn1[a]);bb=(co[b]-mn1[b])/max(1e-8,mx1[b]-mn1[b])
   uv.data[li].uv=((tile%4+.02+.96*aa)/4,(1-tile//4+.02+.96*bb)/2)
bpy.ops.object.select_all(action='DESELECT')
for o,k,fac in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_HardshellSuitcase'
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
 d=bpy.data.lights.new(name,'AREA');d.energy=energy;d.color=col;d.size=size;o=bpy.data.objects.new(name,d);scene.collection.objects.link(o);o.location=loc;o.rotation_euler=(Vector((0,0,.26))-o.location).to_track_quat('-Z','Y').to_euler()
area('warm key',(2.4,3.8,4),410,(1,.85,.67),3);area('cool side',(-3,1,2.4),260,(.54,.72,1),2.6);area('top rim',(0,-2.5,4),420,(.86,.94,1),2)
data=bpy.data.cameras.new('Preview');cam=bpy.data.objects.new('Preview',data);scene.collection.objects.link(cam);scene.camera=cam
for name,loc,aim,lens in [('Suitcase_3quarter',(.85,1.32,.82),(0,0,.28),65),('Suitcase_gameplay',(.68,1.05,1.57),(0,0,.25),76)]:
 cam.location=loc;cam.rotation_euler=(Vector(aim)-cam.location).to_track_quat('-Z','Y').to_euler();data.lens=lens;scene.render.filepath=str(out.parent/(name+'.png'));bpy.ops.render.render(write_still=True)
print('COMPLETE')
