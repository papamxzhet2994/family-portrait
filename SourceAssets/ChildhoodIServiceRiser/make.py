import bpy, sys, struct, zlib, math
from pathlib import Path
from mathutils import Vector
import numpy as np
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
W,H=1024,1024;tw,th=W//2,H//2
rng=np.random.default_rng(1337);y,x=np.mgrid[0:th,0:tw];u=x/(tw-1);v=y/(th-1)
al=np.zeros((H,W,4),np.uint8);su=np.zeros_like(al)
def png(path,im):
 def chunk(a,b):return struct.pack('!I',len(b))+a+b+struct.pack('!I',zlib.crc32(a+b)&0xffffffff)
 path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('!2I5B',W,H,8,6,0,0,0))+chunk(b'IDAT',zlib.compress(b''.join(b'\x00'+row.tobytes() for row in im),7))+chunk(b'IEND',b''))
for k,(rgb,me,sm) in enumerate([((138,151,134),.05,.43),((83,94,83),.2,.36),((47,48,42),.08,.24),((160,148,118),.60,.53)]):
 noise=rng.normal(0,1.8,(th,tw));w=4*np.sin(9*u+3*np.cos(8*v))*np.cos(21*v)+2*np.sin(49*u+33*v)+noise
 if k in (0,1):
  w-=15*np.exp(-((v-.95)/.095)**2)+10*np.exp(-((u-.04)/.05)**2)+9*np.exp(-((u-.96)/.05)**2)
  # Rust chips and scuffs concentrated near the edge; no random rainbow weathering.
  for i in range(110):
   a=rng.choice([rng.uniform(.016,.09),rng.uniform(.91,.984),rng.uniform(.08,.92)])
   b=rng.uniform(.04,.96);rx=rng.uniform(.0015,.008);ry=rng.uniform(.001,.0035)
   mask=((u-a)/rx)**2+((v-b)/ry)**2<1;w[mask]-=rng.uniform(12,43)
  for i in range(11):
   a,b=rng.uniform(.15,.85,2);length=rng.uniform(.022,.086)
   mask=(abs(u-a)<length)&(abs(v-b-(u-a)*rng.uniform(-1,1))<.0017);w[mask]-=rng.uniform(9,24)
 iy=k//2*th;ix=k%2*tw
 for c in range(3):al[iy:iy+th,ix:ix+tw,c]=np.clip(rgb[c]+w,0,255)
 al[iy:iy+th,ix:ix+tw,3]=255;su[iy:iy+th,ix:ix+tw,:3]=np.uint8(me*255)
 su[iy:iy+th,ix:ix+tw,3]=np.uint8(sm*255)
png(out/'RiserAlbedo.png',al);png(out/'RiserSurface.png',su)
mat=bpy.data.materials.new('FPR_ChildhoodIServiceRiser');mat.use_nodes=True
p=mat.node_tree.nodes.get('Principled BSDF');L=mat.node_tree.links
im=mat.node_tree.nodes.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'RiserAlbedo.png'));L.new(im.outputs['Color'],p.inputs['Base Color'])
su=mat.node_tree.nodes.new('ShaderNodeTexImage');su.image=bpy.data.images.load(str(out/'RiserSurface.png'));su.image.colorspace_settings.name='Non-Color';L.new(su.outputs['Color'],p.inputs['Metallic'])
inv=mat.node_tree.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;L.new(su.outputs['Alpha'],inv.inputs[1]);L.new(inv.outputs[0],p.inputs['Roughness'])
parts=[]
def finish(o,n,k):
 o.name=n;o.data.materials.append(mat);parts.append((o,k));return o
def box(n,loc,ds,k,bev=.007):
 bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.dimensions=ds;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 m=o.modifiers.new('rolled corners','BEVEL');m.width=min(bev,min(ds)*.45);m.segments=3;m.limit_method='ANGLE';bpy.ops.object.modifier_apply(modifier=m.name)
 for f in o.data.polygons:f.use_smooth=True
 m=o.modifiers.new('steel sheet normals','WEIGHTED_NORMAL');bpy.ops.object.modifier_apply(modifier=m.name)
 return finish(o,n,k)
def screw(x,y,z):
 bpy.ops.mesh.primitive_cylinder_add(vertices=12,radius=.010,depth=.009,location=(x,y,z),rotation=(math.pi/2,0,0));o=bpy.context.object;finish(o,'brass slotted screw',3)
 box('dark screwdriver slot',(x,y+.006,z),(.011,.002,.0017),2,.0006)
# Local ground origin, Blender +Y faces playable room. Old root at (x,0,back-.0575), Unity -Z front.
# Shaft center .0775 toward back and base center .0275 toward back, exact old extents.
box('rolled steel service shaft',(0,-.0775,1.385),(.44,.36,2.77),0,.022)
box('ground plinth',(0,-.0275,.1875),(.56,.47,.375),1,.023)
box('upper inspection cap',(0,-.028,2.60),(.48,.390,.105),1,.012)
box('upper panel backing',(0,.112,2.16),(.347,.035,.61),1,.009)
box('removable upper inspection door',(0,.138,2.16),(.322,.025,.582),0,.012)
for x in [-.139,.139]:
 for z in [1.894,2.426]: screw(x,.154,z)
# Frame / recessed dark cavity. The solid dark recess is visually open between louvres.
box('recessed rusted ventilation frame',(0,.125,1.455),(.397,.075,.747),1,.008)
box('dark void inside vent',(0,.166,1.455),(.330,.012,.630),2,.004)
for z in [1.123,1.787]:box('rolled vent frame lip',(0,.180,z),(.403,.065,.044),0,.008)
for x in [-.186,.186]:box('vent jamb',(x,.18,1.455),(.032,.065,.699),0,.006)
for i in range(7):
 z=1.201+i*.087
 o=box('angled steel louvre %02d'%i,(0,.211,z),(.333,.092,.032),0,.005);o.rotation_euler.x=math.radians(-18)
for x in [-.185,.185]:
 for z in [1.128,1.782]: screw(x,.218,z)
# Lower blank removable panel and tiny generic stamped label, no brand / fake text.
box('lower panel seam',(0,.112,.73),(.345,.023,.55),1,.006)
box('lower access cover',(0,.126,.73),(.32,.021,.523),0,.011)
for x in [-.138,.138]:
 for z in [.49,.97]:screw(x,.139,z)
box('plain metal identification tab',(0,.155,2.305),(.122,.013,.047),3,.008)
for z in [2.299,2.312]:box('embossed blank rule',(0,.164,z),(.071,.002,.002),1,.0005)
# exact legacy local footprint including louvres: x ±.28, y -0.2625..+0.2625, z 0..2.77.
for o,k in parts:
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
 m=o.data
 while m.uv_layers:m.uv_layers.remove(m.uv_layers[0])
 uv=m.uv_layers.new(name='SurfaceUV');mn=[min(v.co[i] for v in m.vertices) for i in range(3)];mx=[max(v.co[i] for v in m.vertices) for i in range(3)]
 for f in m.polygons:
  axis=max(range(3),key=lambda j:abs(f.normal[j]));a,b=[i for i in range(3) if i!=axis]
  for li in f.loop_indices:
   co=m.vertices[m.loops[li].vertex_index].co;aa=(co[a]-mn[a])/max(1e-8,mx[a]-mn[a]);bb=(co[b]-mn[b])/max(1e-8,mx[b]-mn[b])
   uv.data[li].uv=((k%2+.02+.96*aa)/2,(1-k//2+.02+.96*bb)/2)
bpy.ops.object.select_all(action='DESELECT')
for o,k in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_ChildhoodIServiceRiser'
m=o.modifiers.new('triangulated','TRIANGULATE');m.keep_custom_normals=True;bpy.ops.object.modifier_apply(modifier=m.name)
o.data.calc_loop_triangles();print('TRIS',len(o.data.loop_triangles),'minArea',min(t.area for t in o.data.loop_triangles),'bounds',[[min(v.co[k] for v in o.data.vertices) for k in range(3)],[max(v.co[k] for v in o.data.vertices) for k in range(3)]])
assert min(t.area for t in o.data.loop_triangles)>1e-12
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
# Neutral dim interior proxy: gameplay-height camera plus a close 3/4. Not Unity.
def solid(name,col,rough):
 m=bpy.data.materials.new(name);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*col,1);p.inputs['Roughness'].default_value=rough;return m
bpy.ops.mesh.primitive_plane_add(size=20);bpy.context.object.location.z=-.004;bpy.context.object.data.materials.append(solid('dark slate tile proxy',(.055,.078,.092),.52))
bpy.ops.mesh.primitive_cube_add(size=1,location=(0,-.33,2));wall=bpy.context.object;wall.dimensions=(8,.1,4);wall.data.materials.append(solid('muted wallpaper proxy',(.19,.17,.14),.82))
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=16;scene.cycles.use_denoising=True;scene.render.threads_mode='FIXED';scene.render.threads=2
scene.render.resolution_x=600;scene.render.resolution_y=600;scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new('Dim neutral');scene.world.use_nodes=True;scene.world.node_tree.nodes.get('Background').inputs[0].default_value=(.24,.24,.24,1);scene.world.node_tree.nodes.get('Background').inputs[1].default_value=.3
def area(name,loc,energy,col,size):
 d=bpy.data.lights.new(name,'AREA');d.energy=energy;d.color=col;d.size=size;o=bpy.data.objects.new(name,d);scene.collection.objects.link(o);o.location=loc;o.rotation_euler=(Vector((0,0,1.4))-o.location).to_track_quat('-Z','Y').to_euler()
area('warm key',(2,3,4),270,(1,.79,.53),3);area('cold side',(-2,1.5,2.2),180,(.61,.76,1),2.3)
data=bpy.data.cameras.new('Preview');cam=bpy.data.objects.new('Preview',data);scene.collection.objects.link(cam);scene.camera=cam
for name,loc,aim,lens in [('Riser_3quarter',(2.4,4.0,2.7),(0,0,1.42),49),('Riser_gameplay',(1.0,4.2,6.6),(0,0,1.25),62)]:
 cam.location=loc;cam.rotation_euler=(Vector(aim)-cam.location).to_track_quat('-Z','Y').to_euler();data.lens=lens;scene.render.filepath=str(out.parent/(name+'.png'));bpy.ops.render.render(write_still=True)
print('COMPLETE')
