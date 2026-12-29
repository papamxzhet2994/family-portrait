import bpy, math, sys, struct, zlib, uuid, re
from pathlib import Path
from mathutils import Vector
import numpy as np
from math import sin,cos,pi
out=Path(sys.argv[sys.argv.index('--')+1]); out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
# Atlas: front cream, side cream, dark rubber, aged chrome, mottled paint/base, black grille, zinc plate, enamel edge.
W,H=1536,1024; tw,th=W//4,H//2
rng=np.random.default_rng(1938)
albedo=np.zeros((H,W,4),np.uint8); surface=np.zeros_like(albedo)
def png(path,im):
 def chunk(a,b):return struct.pack('!I',len(b))+a+b+struct.pack('!I',zlib.crc32(a+b)&0xffffffff)
 path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('!2I5B',W,H,8,6,0,0,0))+chunk(b'IDAT',zlib.compress(b''.join(b'\x00'+row.tobytes() for row in im),7))+chunk(b'IEND',b''))
y,x=np.mgrid[0:th,0:tw];u=x/(tw-1);v=y/(th-1)
def organic(seed):
 return (np.sin(15*u+seed+np.sin(13*v))*np.cos(8*v+seed)+.5*np.sin(41*u+17*v+seed)+.3*np.sin(67*u-35*v+seed))
for k,(rgb,me,sm) in enumerate([((202,193,166),.03,.54),((187,181,157),.02,.52),((43,46,43),0,.24),((161,157,144),.73,.63),((152,149,129),.05,.38),((52,52,47),.1,.38),((145,143,135),.65,.53),((181,175,149),.05,.51)]):
 noise=rng.normal(0,1.8,(th,tw)); blotch=organic(k)*4+noise
 if k in (0,1,7):
  # lower grime plus faint wiping streaks, chips avoid all-over "noise" texture.
  blotch+=-17*np.exp(-((v-.93)/.09)**2)*(.54+.46*np.sin(19*u+np.sin(v*10))**2)
  blotch-=9*np.exp(-((u-.04)/.035)**2)+8*np.exp(-((u-.96)/.040)**2)
  blotch-=6*np.exp(-((u-.18)/.12)**2-((v-.78)/.12)**2)
  for n in range(65):
   cx,cy=rng.uniform(.035,.965),rng.uniform(.045,.97)
   if n<27:cx=rng.choice([rng.uniform(.025,.075),rng.uniform(.92,.98)])
   rx,ry=rng.uniform(.0015,.008),rng.uniform(.001,.0025)
   mask=((u-cx)/rx)**2+((v-cy)/ry)**2<1
   blotch[mask]-=rng.uniform(8,28)
  # sparse thin scratches angled from use
  for n in range(15):
   cx,cy=rng.uniform(.08,.92),rng.uniform(.10,.9);length=rng.uniform(.018,.075);slope=rng.uniform(-1.3,1.3)
   mask=(abs(u-cx)<length)&(abs(v-cy-slope*(u-cx))<.0019)
   blotch[mask]-=rng.uniform(4,17)
 elif k==3:blotch+=np.sin(v*600)*2.8+np.sin(u*17)*4
 elif k in (2,4,5):blotch+=organic(k)*3
 iy=k//4*th;ix=k%4*tw
 for c in range(3):albedo[iy:iy+th,ix:ix+tw,c]=np.clip(rgb[c]+blotch,0,255)
 albedo[iy:iy+th,ix:ix+tw,3]=255
 surface[iy:iy+th,ix:ix+tw,:3]=np.uint8(me*255)
 surface[iy:iy+th,ix:ix+tw,3]=np.clip(sm*255+organic(k)*6,0,255)
png(out/'FridgeAlbedo.png',albedo);png(out/'FridgeSurface.png',surface)
mat=bpy.data.materials.new('FPR_KenneyFridge');mat.use_nodes=True
nodes=mat.node_tree.nodes; links=mat.node_tree.links;p=nodes.get('Principled BSDF')
img=nodes.new('ShaderNodeTexImage');img.image=bpy.data.images.load(str(out/'FridgeAlbedo.png'));links.new(img.outputs['Color'],p.inputs['Base Color'])
surf=nodes.new('ShaderNodeTexImage');surf.image=bpy.data.images.load(str(out/'FridgeSurface.png'));surf.image.colorspace_settings.name='Non-Color'
links.new(surf.outputs['Color'],p.inputs['Metallic'])
inv=nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;links.new(surf.outputs['Alpha'],inv.inputs[1]);links.new(inv.outputs[0],p.inputs['Roughness'])
parts=[]
def finish(o,name,tile,face=None):
 o.name=name;o.data.materials.append(mat);parts.append((o,tile,face));return o
def box(name,loc,dimensions,tile,bev=.008,seg=4):
 bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.dimensions=dimensions
 bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 mod=o.modifiers.new('rolled corners','BEVEL');mod.width=min(bev,min(dimensions)*.46);mod.segments=seg;mod.limit_method='ANGLE';bpy.ops.object.modifier_apply(modifier=mod.name)
 for q in o.data.polygons:q.use_smooth=True
 mod=o.modifiers.new('weighted panel normals','WEIGHTED_NORMAL');mod.weight=50;bpy.ops.object.modifier_apply(modifier=mod.name)
 return finish(o,name,tile)
# Rounded rect extrusions with gently convex front cap from graded rings.
def shell(name,rings,tile,face=None):
 verts=[];faces=[];step=7;n=4*(step+1)
 for yy,ww,hh,rr,cz in rings:
  for sx,sz,a in [(1,1,0),(-1,1,90),(-1,-1,180),(1,-1,270)]:
   for j in range(step+1):
    t=math.radians(a+j*90/step)
    verts.append((sx*(ww/2-rr)+rr*cos(t),yy,cz+sz*(hh/2-rr)+rr*sin(t)))
 for row in range(len(rings)-1):
  for j in range(n):
   a=row*n+j;b=row*n+(j+1)%n;faces.append((a,b,b+n,a+n))
 faces.extend([tuple(range(n-1,-1,-1)),tuple((len(rings)-1)*n+j for j in range(n))])
 mesh=bpy.data.meshes.new(name);mesh.from_pydata(verts,[],faces);mesh.update()
 o=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(o)
 bpy.context.view_layer.objects.active=o;o.select_set(True);bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT');o.select_set(False)
 for f in mesh.polygons:f.use_smooth=len(f.vertices)==4
 m=o.modifiers.new('smooth painted shell','WEIGHTED_NORMAL');m.weight=30;bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier=m.name)
 return finish(o,name,tile,face)
# +Y front; body with vintage round shoulders, no angular toy silhouette.
shell('rounded enamel cabinet', [(-.266,.752,1.577,.077,.904),(-.249,.795,1.61,.083,.9),(-.215,.804,1.64,.090,.9),(.104,.804,1.64,.09,.9),(.143,.792,1.628,.085,.9),(.158,.765,1.606,.078,.9)],1)
shell('continuous compressed rubber gasket',[(.152,.749,1.512,.071,.921),(.177,.763,1.527,.072,.921),(.187,.748,1.510,.071,.921)],2)
shell('single convex porcelain door',[ (.180,.746,1.496,.07,.921),(.193,.773,1.520,.076,.921),(.212,.778,1.529,.084,.921),(.230,.759,1.514,.089,.921),(.243,.714,1.477,.100,.921),(.248,.646,1.415,.101,.921)],7,0)
box('recessed pressed steel plinth',(0,-.013,.065),(.733,.454,.13),4,.028,5)
box('dark lower intake',(0,.217,.087),(.590,.017,.065),5,.015,4)
for i in range(9):box('rounded cream grille rib',(0,.228,.062+i*.006),(.555,.012,.0025),4,.001,2)
for xx in [-.283,.283]:
 for yy in [-.171,.143]:
  box('short rubber foot',(xx,yy,.018),(.084,.086,.036),2,.008,3)
# Distinctive old lever with offset chunky steel grip (not a bar fridge).
box('handle base',(-.259,.245,1.102),(.071,.021,.205),3,.014,5)
box('handle hinge boss',(-.259,.258,1.175),(.052,.026,.057),3,.012,4)
def tube(name,pts,rad,tile,d=12):
 verts=[];faces=[]
 for i,pnt in enumerate(pts):
  pp=Vector(pnt);t=(Vector(pts[min(i+1,len(pts)-1)])-Vector(pts[max(0,i-1)])).normalized()
  a=t.cross(Vector((1,0,0))).normalized();b=t.cross(a)
  for j in range(d):verts.append(pp+rad*(cos(2*pi*j/d)*a+sin(2*pi*j/d)*b))
 for i in range(len(pts)-1):
  for j in range(d):x=i*d+j;y=i*d+(j+1)%d;faces.append((x,y,y+d,x+d))
 faces.extend([tuple(reversed(range(d))),tuple((len(pts)-1)*d+j for j in range(d))])
 m=bpy.data.meshes.new(name);m.from_pydata(verts,[],faces);m.update();o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o)
 for f in m.polygons:f.use_smooth=len(f.vertices)==4
 return finish(o,name,tile)
pts=[(-.259,.273,1.180),(-.259,.296,1.172),(-.263,.308,1.148),(-.265,.312,1.116),(-.265,.312,1.073),(-.262,.307,1.027),(-.260,.289,1.006)]
tube('rounded heavy chrome latch handle',pts,.017,3)
# Tiny unbranded original metal maker plate: blank pressed inset with two embossed lines.
box('small brushed alloy plate',(.209,.249,1.525),(.121,.011,.036),3,.008,4)
box('metal plate inset',(.209,.256,1.525),(.106,.004,.023),6,.002,3)
for zz in [1.521,1.529]:box('subtle embossed line',(.208,.259,zz),(.058,.002,.0017),3,.0006,2)
# One subtle hinge cover each at far edge.
for zz in [.355,1.493]:box('rounded exposed hinge cover',(.362,.172,zz),(.043,.047,.063),7,.012,5)
# Normalize to legacy slot extents and assign per-part UVs in object space.
bpy.context.view_layer.update()
for o,_,_ in parts:
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
allv=[v.co for o,_,_ in parts for v in o.data.vertices]
mn=[min(q[k] for q in allv) for k in range(3)];mx=[max(q[k] for q in allv) for k in range(3)]
# Original dimensions 0.804 x 0.546 x 1.720. Fit around center and ground.
lo=[-.402,-.273,0];hi=[.402,.273,1.72]
for o,tile,fac in parts:
 m=o.data
 for vtx in m.vertices:
  for i in range(3):vtx.co[i]=lo[i]+(vtx.co[i]-mn[i])/(mx[i]-mn[i])*(hi[i]-lo[i])
 m.update()
 bmin=[min(v.co[k] for v in m.vertices) for k in range(3)];bmax=[max(v.co[k] for v in m.vertices) for k in range(3)]
 while m.uv_layers:m.uv_layers.remove(m.uv_layers[0])
 uv=m.uv_layers.new(name='SurfaceUV')
 for f in m.polygons:
  axis=max(range(3),key=lambda k:abs(f.normal[k]));aa=[k for k in range(3) if k!=axis]
  k=fac if fac is not None and f.normal.y>.65 else tile
  for li in f.loop_indices:
   co=m.vertices[m.loops[li].vertex_index].co
   a=(co[aa[0]]-bmin[aa[0]])/max(1e-8,bmax[aa[0]]-bmin[aa[0]])
   b=(co[aa[1]]-bmin[aa[1]])/max(1e-8,bmax[aa[1]]-bmin[aa[1]])
   uv.data[li].uv=((k%4+.02+.96*a)/4,(1-k//4+.02+.96*b)/2)
bpy.ops.object.select_all(action='DESELECT')
for o,_,_ in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();obj=bpy.context.object;obj.name='FP_KenneyFridge'
tri=obj.modifiers.new('game triangulation','TRIANGULATE');tri.keep_custom_normals=True;bpy.ops.object.modifier_apply(modifier=tri.name)
m=obj.data;m.calc_loop_triangles()
print('TRIS',len(m.loop_triangles),'minArea',min(t.area for t in m.loop_triangles), 'BOUNDS',[[min(v.co[k] for v in m.vertices) for k in range(3)],[max(v.co[k] for v in m.vertices) for k in range(3)]])
assert min(t.area for t in m.loop_triangles)>1e-12
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
# Neutral studio in-game prop preview, not exported.
def solid(name,col,rough):
 m=bpy.data.materials.new(name);m.diffuse_color=(*col,1);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*col,1);p.inputs['Roughness'].default_value=rough;return m
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.003));bpy.context.object.data.materials.append(solid('warm charcoal studio',(.072,.086,.092),.81))
scene=bpy.context.scene
scene.render.engine='CYCLES';scene.cycles.samples=20;scene.cycles.use_denoising=True;scene.render.threads_mode='FIXED';scene.render.threads=2
scene.render.resolution_x=600;scene.render.resolution_y=600;scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new("Neutral studio");scene.world.use_nodes=True;scene.world.node_tree.nodes.get("Background").inputs[0].default_value=(.24,.24,.24,1);scene.world.node_tree.nodes.get("Background").inputs[1].default_value=.45
def area(name,loc,energy,col,size,target=(0,0,.8)):
 data=bpy.data.lights.new(name,'AREA');data.energy=energy;data.color=col;data.shape='DISK';data.size=size
 o=bpy.data.objects.new(name,data);scene.collection.objects.link(o);o.location=loc;o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
area('warm key',(2.4,3.8,4.0),410,(1,.85,.67),3)
area('cool side',(-3,1,2.4),260,(.54,.72,1),2.6)
area('top rim',(0,-2.5,4),420,(.86,.94,1),2)
data=bpy.data.cameras.new('Preview');cam=bpy.data.objects.new('Preview',data);scene.collection.objects.link(cam);scene.camera=cam;data.lens=48
for name,loc,aim,lens in [('Fridge_3quarter',(2.26,3.12,2.04),(0,0,.87),52),('Fridge_gameplay',(2.65,3.62,5.45),(0,0,.77),72)]:
 cam.location=loc;cam.rotation_euler=(Vector(aim)-cam.location).to_track_quat('-Z','Y').to_euler();data.lens=lens
 scene.render.filepath=str(out.parent/(name+'.png'));bpy.ops.render.render(write_still=True)
print('COMPLETE')
