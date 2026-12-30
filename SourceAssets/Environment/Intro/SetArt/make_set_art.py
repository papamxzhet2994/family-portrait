import bpy,sys,math,struct,zlib
from pathlib import Path
from mathutils import Vector
import numpy as np
from math import sin,cos,pi
args=sys.argv[sys.argv.index('--')+1:]
repo=Path(args[0]).resolve(); root=Path(args[1]).resolve() if len(args)>1 else repo/'Builds'/'FP_IntroSetArt_Regenerate'
root.mkdir(parents=True,exist_ok=True)
out=root/'Assets/_Game/Resources/FamilyAlbumCut/SetArt'
out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
W=512; H=512
rng=np.random.default_rng(42); y,x=np.mgrid[0:H,0:W];u=x/(W-1);v=y/(H-1)
def png(path,im):
 def ch(a,b):return struct.pack('!I',len(b))+a+b+struct.pack('!I',zlib.crc32(a+b)&0xffffffff)
 path.write_bytes(b'\x89PNG\r\n\x1a\n'+ch(b'IHDR',struct.pack('!2I5B',W,H,8,6,0,0,0))+ch(b'IDAT',zlib.compress(b''.join(b'\x00'+row.tobytes() for row in im),7))+ch(b'IEND',b''))
a=np.zeros((H,W,4),np.uint8); s=a.copy(); noise=rng.normal(0,2,(H,W))
w=4*np.sin(u*470+3*np.sin(v*4))+3*np.cos(u*85+v*2)+noise
stain=np.exp(-((u-.24)/.28)**2-((v-.86)/.13)**2)+.55*np.exp(-((u-.79)/.23)**2-((v-.34)/.17)**2)
c=np.array([158,158,151])[None,None,:]+(w-14*stain)[...,None]
a[:,:,:3]=np.clip(c,0,255);a[:,:,3]=255
s[:,:,0:3]=214;s[:,:,3]=np.clip(171+10*w-24*stain,55,218)
png(out/'CutleryAlbedo.png',a);png(out/'CutlerySurface.png',s)
def mat(name,color,rough=.4,metal=0):
 m=bpy.data.materials.new(name);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*color,1);p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metal;return m
steel=mat('FPR_IntroCutlery',(.46,.45,.43),.34,.84)
def texture(m,tex,surf=None):
 p=m.node_tree.nodes.get('Principled BSDF');n=m.node_tree.nodes;L=m.node_tree.links
 t=n.new('ShaderNodeTexImage');t.image=bpy.data.images.load(str(tex));L.new(t.outputs['Color'],p.inputs['Base Color'])
 if surf:
  t=n.new('ShaderNodeTexImage');t.image=bpy.data.images.load(str(surf));t.image.colorspace_settings.name='Non-Color';L.new(t.outputs['Color'],p.inputs['Metallic'])
  inv=n.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;L.new(t.outputs['Alpha'],inv.inputs[1]);L.new(inv.outputs[0],p.inputs['Roughness'])
texture(steel,out/'CutleryAlbedo.png',out/'CutlerySurface.png')
def mesh(n,v,f,m):
 d=bpy.data.meshes.new(n);d.from_pydata(v,[],f);d.update();o=bpy.data.objects.new(n,d);bpy.context.collection.objects.link(o);d.materials.append(m)
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
 for p in d.polygons:p.use_smooth=True
 return o
def loft(n,rows,sides=16):
 v=[];f=[]
 for y,w,z,t in rows:
  for i in range(sides):
   a=2*pi*i/sides;v.append((w*cos(a),y,z+t*sin(a)))
 for j in range(len(rows)-1):
  for i in range(sides):
   k=(i+1)%sides;f.append((j*sides+i,j*sides+k,(j+1)*sides+k,(j+1)*sides+i))
 f.extend([tuple(range(sides-1,-1,-1)),tuple((len(rows)-1)*sides+i for i in range(sides))])
 return mesh(n,v,f,steel)
def shape(kind):
 parts=[]
 parts.append(loft('rounded forged handle',[(-.080,.003,.004,.0015),(-.078,.009,.004,.0024),(-.069,.0105,.004,.0028),(-.055,.0098,.004,.0029),(-.030,.0076,.005,.0027),(-.005,.0064,.007,.0022),(.021,.0055,.009,.002),(.041,.007,.010,.0019)]))
 if kind=='DinnerFork':
  parts.append(loft('forged spreading fork crown',[(.037,.006,.010,.002),(.047,.012,.011,.0022),(.058,.0198,.011,.0022),(.064,.021,.010,.002)]))
  for i in range(4):
   x0=(i-1.5)*.0106;rows=[(.061,.0041,.010,.0018),(.069,.0039,.0095,.0016),(.080,.0030,.008,.0015),(.094,.0022,.0065,.0013),(.101,.0008,.006,.0007)]
   o=loft('tapered fork tine',rows,12);o.location.x=x0;parts.append(o)
 else:
  # Seven closed nested rings give a real concave spoon dish (not an ellipsoid).
  rings=[(.002,.004,.001),(.010,.016,.002),(.016,.026,.004),(.020,.034,.010),(.021,.035,.012),(.0198,.033,.0125),(.016,.027,.008),(.010,.016,.005),(.002,.003,.004)]
  v=[];f=[];N=48
  for rx,ry,z in rings:
   for j in range(N):
    a=j*2*pi/N;v.append((rx*cos(a),.068+ry*sin(a),z+.0015*sin(a)))
  for k in range(len(rings)-1):
   for j in range(N):
    m=(j+1)%N;f.append((k*N+j,k*N+m,(k+1)*N+m,(k+1)*N+j))
  f.extend([tuple(range(N-1,-1,-1)),tuple((len(rings)-1)*N+i for i in range(N))])
  parts.append(mesh('pressed concave spoon bowl',v,f,steel))
 bpy.ops.object.select_all(action='DESELECT')
 for o in parts:o.select_set(True)
 bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();o=bpy.context.object;o.name=kind
 uv=o.data.uv_layers.new(name='SurfaceUV')
 for f in o.data.polygons:
  for li in f.loop_indices:
   p=o.data.vertices[o.data.loops[li].vertex_index].co
   uv.data[li].uv=((p.x+.023)/.046,(p.y+.081)/.186)
 tri=o.modifiers.new('triangles','TRIANGULATE');bpy.ops.object.modifier_apply(modifier=tri.name)
 o.data.calc_loop_triangles();print(kind,'tris',len(o.data.loop_triangles),'minArea',min(t.area for t in o.data.loop_triangles),flush=True)
 assert min(t.area for t in o.data.loop_triangles)>1e-12
 bpy.ops.export_scene.fbx(filepath=str(out/(kind+'.fbx')),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
 return o
for name in ['DinnerFork','TeaSpoon']:
 o=shape(name);bpy.data.objects.remove(o,do_unlink=True)
print('EXPORTS COMPLETE',flush=True)
# Identical studio/camera for each before/after pair. Blender placement reference,
# not a Unity capture; any character/actual camera footage must be checked in Unity.
wood=mat('old procedural brown',(.22,.105,.047));dark=mat('old drawer wood',(.16,.075,.033));brass=mat('brass',(.38,.25,.10),.35,.64);pine=mat('old pine',(.48,.27,.12));colors=[mat('old crayon '+str(i),c) for i,c in enumerate([(.53,.44,.28),(.15,.26,.31),(.51,.32,.13),(.44,.12,.08)])];ground=mat('paper charcoal studio',(.069,.079,.084),.85)
def box(n,loc,dim,m):
 bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.name=n;o.dimensions=dim;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);o.data.materials.append(m);return o
def ball(n,loc,dim,m):
 bpy.ops.mesh.primitive_uv_sphere_add(segments=16,ring_count=8,location=loc);o=bpy.context.object;o.name=n;o.dimensions=dim;o.data.materials.append(m);return o
def clear_geo():
 for o in list(bpy.data.objects):
  if o.type=='MESH':bpy.data.objects.remove(o,do_unlink=True)
def imported(path,base,dim,angle=0,alb=None,surf=None):
 bpy.ops.object.select_all(action='DESELECT');bpy.ops.import_scene.fbx(filepath=str(path));objs=[o for o in bpy.context.selected_objects if o.type=='MESH']
 assert objs
 bpy.context.view_layer.objects.active=objs[0]
 if len(objs)>1:bpy.ops.object.join()
 o=bpy.context.object;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True);o.rotation_euler.z=angle;bpy.ops.object.transform_apply(location=False,rotation=True,scale=False)
 mn=[min(v.co[k] for v in o.data.vertices) for k in range(3)];mx=[max(v.co[k] for v in o.data.vertices) for k in range(3)]
 for v in o.data.vertices:
  for k in range(3):v.co[k]=(v.co[k]-mn[k])/(mx[k]-mn[k])*dim[k]-(dim[k]/2 if k<2 else 0)+base[k]
 if alb:
  for m in o.data.materials:m.use_nodes=True;texture(m,alb,surf)
 return o
def reused(key,base,dim,angle=0):
 f=repo/'Assets/_Game/Resources/ChildhoodIFurniture'/key
 alb=next(f.glob('*Albedo.png'),f/'TruckShell.png'); surf=next(f.glob('*Surface.png'),None)
 return imported(f/'Model.fbx',base,dim,angle,alb,surf)
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=12;scene.cycles.use_denoising=True;scene.render.threads_mode='FIXED';scene.render.threads=1
scene.render.resolution_x=720;scene.render.resolution_y=480;scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new('Studio');scene.world.use_nodes=True; scene.world.node_tree.nodes.get('Background').inputs[0].default_value=(.24,.24,.24,1);scene.world.node_tree.nodes.get('Background').inputs[1].default_value=.55
def area(n,loc,power,col,size,target):
 d=bpy.data.lights.new(n,'AREA');d.energy=power;d.color=col;d.size=size;o=bpy.data.objects.new(n,d);scene.collection.objects.link(o);o.location=loc;o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
camd=bpy.data.cameras.new('Camera');cam=bpy.data.objects.new('Camera',camd);scene.collection.objects.link(cam);scene.camera=cam
def camera(pos,target,lens):
 cam.location=pos;cam.rotation_euler=(Vector(target)-cam.location).to_track_quat('-Z','Y').to_euler();camd.lens=lens
def render(n):scene.render.filepath=str(root/(n+'.png'));bpy.ops.render.render(write_still=True)
area('warm key',(1,3,3),220,(1,.83,.62),2,(0,0,.4));area('cool bounce',(-2,-1,2),120,(.56,.74,1),2,(0,0,.4));camera((1.1,2.4,1.3),(0,0,.46),52)
for after in [False,True]:
 clear_geo();box('floor',(0,0,-.056),(20,20,.1),ground)
 # old sideboard and bookcase share exactly authored bounding shape.
 x=-.43
 if not after:
  box('Veneer top',(x,0,.928),(.68,.45,.048),wood);box('Carcass',(x,-.009,.516),(.634,.382,.816),dark)
  for i in range(3):
   z=.25+.266*i;box('Drawer',(x,.197,z),(.62,.027,.257),wood);box('Pull',(x,.225,z),(.13,.035,.024),brass)
  for i in range(4):box('Foot',(x+(-.265 if i%2==0 else .265),(-.147 if i<2 else .147),.064),(.043,.05,.132),wood)
  x=.37
  for i in range(2):
   box('Pine shelf',(x,0,.27+i*.263),(.68,.34,.02),pine)
   for j in range(4):box('Crayon box',(x-.205+j*.106,(j%2-.5)*.075,.30+i*.263),(.091,.127,.063),colors[j])
  for j in [-1,1]:box('Upright',(x+j*.335,0,.31),(.022,.34,.62),pine)
 else:
  reused('DrawerChest',(-.43,0,0),(.68,.45,.952))
  reused('KenneyLowBookcase',(.37,0,0),(.692,.34,.62))
 render('Furniture_'+('after' if after else 'before'))
# Show original truck against same static wooden brick context, and new fit.
for l in list(bpy.data.lights):l.energy*=.12
camera((.36,.63,.47),(0,0,.07),59)
for after in [False,True]:
 clear_geo();box('floor',(0,0,-.03),(5,5,.05),ground)
 for i in range(3):
  b=box('unmodified bricks',(-.23+i*.11,-.16,.025),(.095,.060,.047),colors[i]);b.rotation_euler.z=i*.22
 if not after:
  box('Truck chassis',(0,0,.043),(.258,.129,.062),colors[1]);box('Truck cab',(.078,0,.10),(.087,.122,.105),colors[2])
  for x in [-.083,.075]:
   for y in [-.076,.072]:ball('Wheel',(x,y,.038),(.066,.025,.065),dark)
 else:reused('ToyDumpTruck',(0,0,.0055),(.258,.173,.147),-pi/2)
 render('Truck_'+('after' if after else 'before'))
for l in list(bpy.data.lights):l.energy*=.35/.12
camera((.085,.18,.43),(0,0,.016),47)
for after in [False,True]:
 clear_geo(); box('cloth',(0,0,-.008),(2,2,.016),mat('cotton',(.37,.30,.22),.95))
 for x,k in [(-.039,'DinnerFork'),(.039,'TeaSpoon')]:
  if not after:
   box('Handle',(x,-.025,.007),(.022,.16,.014),steel);box('Head',(x,.040,.008),(.043,.068,.009),steel)
  else:imported(out/(k+'.fbx'),(x,0,0),(.043,.179,.014),0,out/'CutleryAlbedo.png',out/'CutlerySurface.png')
 render('Cutlery_'+('after' if after else 'before'))
print('COMPLETE',flush=True)