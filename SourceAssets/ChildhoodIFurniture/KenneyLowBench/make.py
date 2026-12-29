import bpy, sys, struct, zlib, math
from pathlib import Path
from mathutils import Vector
import numpy as np
from math import sin,cos,pi
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
W,H=1536,1024;tw,th=W//4,H//2
rng=np.random.default_rng(5912); y,x=np.mgrid[0:th,0:tw];u=x/(tw-1);v=y/(th-1)
al=np.zeros((H,W,4),np.uint8);su=np.zeros_like(al)
def png(path,im):
 def chunk(a,b):return struct.pack('!I',len(b))+a+b+struct.pack('!I',zlib.crc32(a+b)&0xffffffff)
 path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('!2I5B',W,H,8,6,0,0,0))+chunk(b'IDAT',zlib.compress(b''.join(b'\x00'+row.tobytes() for row in im),7))+chunk(b'IEND',b''))
def blend(c,col,mask):
 mask=np.clip(mask,0,1);return c*(1-mask[...,None])+np.array(col)[None,None,:]*mask[...,None]
def oval(a,b,rx,ry):return np.exp(-2*((u-a)/rx)**2-2*((v-b)/ry)**2)
def scratches(c,seed,count):
 for j in range(count):
  a,b=rng.uniform(.08,.92,2);length=rng.uniform(.018,.11);slope=rng.uniform(-.45,.45)
  line=(abs(u-a)<length)*np.exp(-((v-b-slope*(u-a))/.0016)**2)
  c=blend(c,(64,44,28),line*rng.uniform(.26,.65));c=blend(c,(178,146,101),(abs(u-a)<length)*np.exp(-((v-b-slope*(u-a)-.002)/.0013)**2)*.24)
 return c
# Three independently sawn and weathered oak boards, apron timber, legs, end grain, old dowels, raw wear.
for k,(rgb,sm) in enumerate([((119,87,56),.33),((125,93,60),.34),((110,80,50),.32),((103,75,47),.30),((116,86,55),.32),((109,77,47),.26),((82,61,40),.28),((161,126,83),.29)]):
 phase=k*1.77
 warp=v+.023*np.sin(6*u+phase+8*v)+.010*np.sin(19*u+phase+16*v)+.004*np.sin(51*u+phase-14*v)
 # Bow the long growth rings around a few individual knots.
 knots=[(.24+.08*(k%3),.31+.12*(k%2),.078,.14),(.76-.05*(k%2),.71-.09*(k%3),.049,.10)]
 if k not in (0,1,2):knots=[(.61,.45,.069,.17)]
 for a,b,rx,ry in knots:
  du=(u-a)/rx;dv=(v-b)/ry
  warp+=(v-b)*.52*np.exp(-(du*du+dv*dv)*.8)
 if k==5:
  warp=np.sqrt((u-.35)**2+(v-.41)**2)+.008*np.sin(21*u+43*v)
 waves=np.sin(2*pi*(warp*34+.08*np.sin(u*19+phase)))
 fine=np.sin(2*pi*(warp*103+.20*np.cos(u*11+phase)))
 fiber=np.sin(2*pi*(warp*219+.10*np.sin(u*61)))
 coarse=np.sin(2*pi*(warp*8+.13*np.sin(8*u)))
 w=6.5*waves+3.4*fine+1.6*fiber+7*coarse+rng.normal(0,1.2,(th,tw))
 # Sharp dark pores in the latewood lines, not printed cartoon rings.
 w-=7.0*np.maximum(0,(waves-.77)/.23)**2;w-=2.2*np.maximum(0,(fine-.77)/.23)
 c=np.array(rgb)[None,None,:]+w[...,None];rough=np.full((th,tw),sm)+.018*waves-.018*coarse
 for a,b,rx,ry in knots:
  d=np.sqrt(((u-a)/rx)**2+((v-b)/ry)**2)
  ring=np.exp(-d*d*.75)*(.20+.20*np.sin(d*24+np.sin(5*u))**2)
  c=blend(c,(62,40,25),ring*1.35)
  c=blend(c,(58,40,26),.65*np.exp(-d*d*17))
 edge=(.18*np.exp(-((u-.04)/.065)**2)+.13*np.exp(-((u-.96)/.063)**2)+.15*np.exp(-((v-.97)/.045)**2)+.10*np.exp(-((v-.03)/.047)**2))
 c=blend(c,(67,45,28),edge*(.75+.25*np.sin(26*u+7*v)**2))
 if k in (0,1,2):
  # Rubbed varnish where bodies and objects moved over the seat. Boards keep separate histories.
  wear=.66*oval(.43+.09*k,.53,.23,.39)+.32*oval(.18,.26+.11*k,.12,.19)+.17*oval(.79,.73,.11,.21)
  wear*=.52+.48*np.sin(17*u+13*v+phase)**2
  c=blend(c,(178,142,92),wear);rough+=wear*.16
  # Gray dry patches and two old water marks, very subtle.
  dry=.16*oval(.70,.40,.17,.13)+.18*oval(.28,.80,.13,.12)
  c=blend(c,(143,133,110),dry)
  d=np.hypot((u-(.75-.13*k))*2.2,(v-(.22+.17*k)))
  c=blend(c,(86,65,41),.15*np.exp(-((d-.105)/.025)**2)*(.4+.6*np.sin(49*u+27*v)**2))
  c=scratches(c,k,18)
  # Larger isolated use scars: two old drag gouges and small roughened pale abrasion patches.
  for j in range(5):
   a,b=rng.uniform(.15,.85,2);length=rng.uniform(.033,.092);slope=rng.uniform(-.75,.75)
   bend=.018*np.sin(33*(u-a)+j)
   line=(abs(u-a)<length)*np.exp(-((v-b-slope*(u-a)-bend)/.0052)**2)*(0.55+.45*np.sin(190*u+j)**2)
   c=blend(c,(57,37,22),line*.67)
   shine=(abs(u-a)<length)*np.exp(-((v-b-slope*(u-a)-bend-.006)/.0038)**2)
   c=blend(c,(193,153,100),shine*.48)
  # A genuinely uneven dark water mark on one board plus dry patching on the others.
  if k==1:
   d=np.hypot((u-.71)*2.1,(v-.57));arc=np.exp(-((d-.18-.012*np.sin(41*u))/.016)**2)
   c=blend(c,(65,43,26),arc*.34*(.4+.6*np.sin(39*u+29*v)**2))
   c=blend(c,(73,51,32),.25*oval(.71,.57,.10,.24))
  c=blend(c,(171,145,109),.26*oval(.32+.11*k,.69,.07,.17)*(.6+.4*np.sin(92*u+11*v)))
  # Exposed wood at a handful of edge dents, stencil-like chips intentionally small.
  for j in range(13):
   a=rng.uniform(.035,.965);b=rng.choice([rng.uniform(.016,.039),rng.uniform(.961,.984)])
   rx,ry=rng.uniform(.0028,.009),rng.uniform(.004,.012)
   d=((u-a)/rx)**2+((v-b)/ry)**2+.21*np.sin(643*u+217*v+j)
   c=blend(c,(63,42,26),np.clip((1.1-d)*2.1,0,1)*.72)
   c=blend(c,(190,149,99),np.clip((.55-d)*2.5,0,1)*.67)
 elif k in (3,4):
  c=scratches(c,k,6)
  # Accumulated dust and dark joinery pockets near the foot of the timber.
  c=blend(c,(66,50,33),.24*oval(.09,.65,.16,.28)+.18*oval(.94,.24,.14,.17))
 elif k==6:c=blend(c,(164,128,81),.18*oval(.45,.4,.3,.28))
 iy=k//4*th;ix=k%4*tw
 al[iy:iy+th,ix:ix+tw,:3]=np.clip(c,0,255);al[iy:iy+th,ix:ix+tw,3]=255
 su[iy:iy+th,ix:ix+tw,:3]=0
 su[iy:iy+th,ix:ix+tw,3]=np.clip(rough*255,0,255)
png(out/'BenchAlbedo.png',al);png(out/'BenchSurface.png',su)
mat=bpy.data.materials.new('FPR_KenneyLowBench');mat.use_nodes=True
p=mat.node_tree.nodes.get('Principled BSDF');L=mat.node_tree.links
im=mat.node_tree.nodes.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'BenchAlbedo.png'));L.new(im.outputs['Color'],p.inputs['Base Color'])
su=mat.node_tree.nodes.new('ShaderNodeTexImage');su.image=bpy.data.images.load(str(out/'BenchSurface.png'));su.image.colorspace_settings.name='Non-Color';L.new(su.outputs['Color'],p.inputs['Metallic'])
inv=mat.node_tree.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;L.new(su.outputs['Alpha'],inv.inputs[1]);L.new(inv.outputs[0],p.inputs['Roughness'])
parts=[]
def finish(o,n,k,g):
 o.name=n;o.data.materials.append(mat);parts.append((o,k,g));return o
def box(n,loc,ds,k,g=0,bev=.008,seg=3,taper=None):
 bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.dimensions=ds;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 if taper:
  dx,dy=taper
  for vtx in o.data.vertices:
   t=(vtx.co.z+ds[2]*.5)/ds[2]
   factor=.77+.23*t
   vtx.co.x=vtx.co.x*factor+dx*(1-t);vtx.co.y=vtx.co.y*factor+dy*(1-t)
 m=o.modifiers.new('worn rounded millwork','BEVEL');m.width=min(bev,min(ds)*.45);m.segments=seg;m.limit_method='ANGLE';bpy.ops.object.modifier_apply(modifier=m.name)
 for f in o.data.polygons:f.use_smooth=True
 m=o.modifiers.new('weighted timber normals','WEIGHTED_NORMAL');bpy.ops.object.modifier_apply(modifier=m.name)
 return finish(o,n,k,g)
def peg(x,y,z,axis='y'):
 bpy.ops.mesh.primitive_cylinder_add(vertices=12,radius=.010,depth=.006,location=(x,y,z),rotation=(pi/2,0,0) if axis=='y' else (0,pi/2,0));o=bpy.context.object
 for f in o.data.polygons:f.use_smooth=len(f.vertices)==4
 return finish(o,'wooden drawbore pin',6,2)
# Three solid seat boards, each distinct grain, tops flush .470 high. 3.5 mm normal seam.
for j,yy in enumerate([-.1735,0,.1735]):
 box('wide worn oak seat board %d'%j,(0,yy,.443),(.987,.170,.054),j,0,.0095,5)
# Slightly splayed sturdy legs; old pegs and mortise rails.
for sx in [-1,1]:
 for sy in [-1,1]:
  box('tapered timber leg',(sx*.349,sy*.176,.212),(.087,.084,.424),4,2,.009,3,taper=(sx*.028,sy*.014))
# Deep under-seat aprons, their board ends meet the solid legs in a traditional housing.
for sy in [-1,1]:
 box('long seat apron',(0,sy*.178,.365),(.698,.050,.090),3,0,.007,3)
 for sx in [-1,1]:peg(sx*.346,sy*.216,.372,'y')
for sx in [-1,1]:
 box('short end apron',(sx*.349,0,.365),(.050,.351,.090),3,1,.007,3)
 for sy in [-1,1]:peg(sx*.391,sy*.172,.372,'x')
# H stretcher: both end ties joined by one central horizontal brace, no floating decoration.
for sx in [-1,1]:
 box('low end stretcher',(sx*.368,0,.147),(.060,.354,.058),3,1,.007,3)
 box('exposed through-tenon end',(sx*.401,0,.147),(.018,.043,.039),7,1,.003,2)
box('central longitudinal stretcher',(0,0,.147),(.737,.055,.052),3,0,.007,3)
# Fit the exact legacy outer dimensions; no protrusions beyond the flat top and footprint.
for o,k,g in parts:
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
allv=[v.co for o,k,g in parts for v in o.data.vertices]
mn=[min(v[i] for v in allv) for i in range(3)];mx=[max(v[i] for v in allv) for i in range(3)]
lo=[-.4935,-.2585,0];hi=[.4935,.2585,.47]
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
  tile=5 if axis==g and k not in (6,7) else k
  for li in f.loop_indices:
   co=m.vertices[m.loops[li].vertex_index].co;aa=(co[a]-mn1[a])/max(1e-8,mx1[a]-mn1[a]);bb=(co[b]-mn1[b])/max(1e-8,mx1[b]-mn1[b])
   uv.data[li].uv=((tile%4+.02+.96*aa)/4,(1-tile//4+.02+.96*bb)/2)
bpy.ops.object.select_all(action='DESELECT')
for o,k,g in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_KenneyLowBench'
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
 d=bpy.data.lights.new(name,'AREA');d.energy=energy;d.color=col;d.size=size;o=bpy.data.objects.new(name,d);scene.collection.objects.link(o);o.location=loc;o.rotation_euler=(Vector((0,0,.25))-o.location).to_track_quat('-Z','Y').to_euler()
area('warm key',(2.4,3.8,4),410,(1,.85,.67),3);area('cool side',(-3,1,2.4),260,(.54,.72,1),2.6);area('top rim',(0,-2.5,4),420,(.86,.94,1),2)
data=bpy.data.cameras.new('Preview');cam=bpy.data.objects.new('Preview',data);scene.collection.objects.link(cam);scene.camera=cam
for name,loc,aim,lens in [('LowBench_3quarter',(1.25,1.82,.94),(0,0,.235),60),('LowBench_gameplay',(1.07,1.53,2.57),(0,0,.235),78)]:
 cam.location=loc;cam.rotation_euler=(Vector(aim)-cam.location).to_track_quat('-Z','Y').to_euler();data.lens=lens;scene.render.filepath=str(out.parent/(name+'.png'));bpy.ops.render.render(write_still=True)
print('COMPLETE')
