"""Original EMPTY molded polyethylene milk crate, matching legacy AABB and pivot.
Run in Blender 5.2: blender -b --python make.py -- <output MilkCrate folder>.
No external models, labels, or textures. All slots are open geometry, not alpha."""
import bpy,sys,math,struct,zlib
from pathlib import Path
from mathutils import Vector
import numpy as np
from math import sin,cos,pi
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
W,H=1536,1024; tw,th=W//4,H//2
rng=np.random.default_rng(4111956)
yy,xx=np.mgrid[0:th,0:tw];u=xx/(tw-1);v=yy/(th-1)
al=np.zeros((H,W,4),np.uint8);su=np.zeros_like(al)
def png(path,im):
 def chunk(a,b):return struct.pack('!I',len(b))+a+b+struct.pack('!I',zlib.crc32(a+b)&0xffffffff)
 path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('!2I5B',W,H,8,6,0,0,0))+chunk(b'IDAT',zlib.compress(b''.join(b'\x00'+row.tobytes() for row in im),7))+chunk(b'IEND',b''))
def blend(c,col,mask):
 mask=np.clip(mask,0,1);return c*(1-mask[...,None])+np.array(col)[None,None,:]*mask[...,None]
def oval(a,b,rx,ry):return np.exp(-2*((u-a)/rx)**2-2*((v-b)/ry)**2)
def cloudy(k):return np.sin(12*u+2.6*np.sin(10*v)+k)*np.cos(8*v+k)+.46*np.sin(57*u+19*v+k)+.20*np.sin(79*u-31*v)
# Original BlueToy becomes faded slate-blue dyed plastic. Perimeter handling
# rub, floor grime, small white stress marks and scraped matte surfaces.
palette=[((30,57,90),.28),((35,57,82),.24),((38,68,99),.32),
         ((30,42,52),.20),((31,59,89),.25),((29,52,81),.24),
         ((43,68,87),.22),((28,44,55),.20)]
for k,(rgb,sm) in enumerate(palette):
 # Lumpy isotropic mottling suited to molded plastic, not a directional wood grain.
 nx,ny=(56,7) if k in (0,2,6) else (11,49) if k==4 else (18,18)
 lx=u*nx;ly=v*ny;ix=np.minimum(lx.astype(np.int32),nx-1);iy=np.minimum(ly.astype(np.int32),ny-1)
 fx=np.clip(lx-ix,0,1);fy=np.clip(ly-iy,0,1);fx=fx*fx*(3-2*fx);fy=fy*fy*(3-2*fy)
 n=rng.normal(0,1,(ny+1,nx+1))
 macro=(1-fy)*((1-fx)*n[iy,ix]+fx*n[iy,ix+1])+fy*((1-fx)*n[iy+1,ix]+fx*n[iy+1,ix+1])
 grain=rng.normal(0,2.1,(th,tw))
 c=np.array(rgb)[None,None,:]+(macro*2.7+grain)[...,None]
 smooth=np.full((th,tw),sm)+macro*.028
 # Chalky oxidation is fine-grained and mottled, not a speckled paint job.
 oxidation=(.18*oval(.28,.22,.46,.39)+.17*oval(.85,.76,.35,.27)+.14*oval(.15,.80,.20,.23))*(.50+.50*np.cos(23*u+17*v+macro*2)**2)
 c=blend(c,(104,123,136),oxidation);smooth-=oxidation*.11
 # Tactile use-polish, particularly the carried edge and corner posts.
 edge=np.exp(-((u-.03)/.035)**2)+.78*np.exp(-((u-.97)/.043)**2)+.78*np.exp(-((v-.95)/.048)**2)+.34*np.exp(-((v-.045)/.05)**2)
 wear=(.48 if k in (2,4,6) else .22)*edge*(.55+.45*np.sin(24*u+31*v+macro)**2)
 c=blend(c,(144,157,161),wear);smooth+=wear*.13
 dirt=(.30*oval(.28,.84,.23,.13)+.18*oval(.78,.08,.28,.14)+.13*oval(.62,.54,.27,.25))
 if k in (1,3,7):dirt+=.18*oval(.42,.42,.43,.33)
 dirt*=.55+.45*np.sin(59*u-22*v+macro)**2
 c=blend(c,(61,52,40),dirt);smooth-=dirt*.18
 # A few long kerfs on the molded rails; interrupted highlights give a
 # shallow real-plastic abrasion instead of white painted random lines.
 for j in range(14 if k in (0,2,4,6) else 7):
  a,b=rng.uniform(.06,.94,2);length=rng.uniform(.022,.115)
  slope=rng.uniform(-.48,.48) if k!=4 else rng.uniform(-1.6,1.6)
  curve=v-b-slope*(u-a)-.004*np.sin(29*u+j)
  gate=np.maximum(0,1-(abs(u-a)/length)**3)
  dark=gate*np.exp(-(curve/.0017)**2)*rng.uniform(.19,.46)
  light=gate*np.exp(-((curve-.0034)/.0019)**2)*rng.uniform(.14,.41)
  c=blend(c,(33,45,49),dark);c=blend(c,(143,157,158),light)
 # Localized irregular chalk stress marks from years of crate stacking. The
 # character of each handling tile is different, with a dirty rubbed perimeter.
 for j in range(10 if k in (2,4,6) else 5):
  a,b=rng.uniform(.06,.94,2)
  if k==4:b=rng.choice([.08,.90])+rng.uniform(-.06,.06)
  rx,ry=(rng.uniform(.009,.042),rng.uniform(.09,.23)) if k in (0,2,6) else (rng.uniform(.018,.056),rng.uniform(.06,.16)) if k==4 else (rng.uniform(.025,.10),rng.uniform(.022,.095))
  d=((u-a)/rx)**2+((v-b)/ry)**2
  scuff=np.clip((1-d+.27*macro+.08*np.sin(u*470+v*130+j))*1.6,0,1)*rng.uniform(.12,.37)
  c=blend(c,(113,128,138),scuff);smooth-=scuff*.12
 # Larger rubbed regions on handling areas, subtle softer edges.
 if k==2:c=blend(c,(127,141,145),(.26*oval(.5,.42,.35,.24)+.20*oval(.84,.80,.17,.13)))
 if k==6:c=blend(c,(139,150,149),.37*oval(.55,.53,.27,.15))
 iy=k//4*th;ix=k%4*tw
 al[iy:iy+th,ix:ix+tw,:3]=np.clip(c,0,255);al[iy:iy+th,ix:ix+tw,3]=255
 su[iy:iy+th,ix:ix+tw,:3]=0;su[iy:iy+th,ix:ix+tw,3]=np.clip(smooth*255,0,255)
png(out/'CrateAlbedo.png',al);png(out/'CrateSurface.png',su)
mat=bpy.data.materials.new('FPR_MilkCrate');mat.use_nodes=True
p=mat.node_tree.nodes.get('Principled BSDF');L=mat.node_tree.links
im=mat.node_tree.nodes.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(out/'CrateAlbedo.png'));L.new(im.outputs['Color'],p.inputs['Base Color'])
tex=mat.node_tree.nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(out/'CrateSurface.png'));tex.image.colorspace_settings.name='Non-Color';L.new(tex.outputs['Color'],p.inputs['Metallic'])
inv=mat.node_tree.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;L.new(tex.outputs['Alpha'],inv.inputs[1]);L.new(inv.outputs[0],p.inputs['Roughness'])
parts=[]
def finish(o,n,k,fac=None):
 o.name=n;o.data.materials.append(mat);parts.append((o,k,fac));return o
def box(n,loc,ds,k,bev=.003,seg=2,rot=None):
 bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.dimensions=ds
 bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 m=o.modifiers.new('molded radius','BEVEL');m.width=min(bev,min(ds)*.4);m.segments=seg;m.limit_method='ANGLE';bpy.ops.object.modifier_apply(modifier=m.name)
 for f in o.data.polygons:f.use_smooth=True
 m=o.modifiers.new('weight broad plastic faces','WEIGHTED_NORMAL');bpy.ops.object.modifier_apply(modifier=m.name)
 if rot:o.rotation_euler=rot
 return finish(o,n,k)
def brace(n,a,b,depth,width,k,seg=2):
 a,b=Vector(a),Vector(b)
 o=box(n,(a+b)*.5,(width,depth,(b-a).length),k,.003,seg)
 o.rotation_euler=(b-a).to_track_quat('Z','Y').to_euler()
 return o
def curved_long_rail(n,ysign,z,height,depth,k,warp=0):
 # One injection-molded bar sagged in the middle a few mm after handling.
 # Section corners are rounded by 8-sided bevel profile; ends are closed.
 points=[]
 cham=.003;d=depth*.5;h=height*.5
 profile=[(-d+cham,-h), (d-cham,-h), (d,-h+cham), (d,h-cham),
          (d-cham,h),(-d+cham,h),(-d,h-cham),(-d,-h+cham)]
 for i in range(9):
  t=i/8;x=-.187+.374*t
  centY=ysign*(.143-warp*sin(pi*t)**2)
  zz=z-.0017*sin(pi*t)**2 if warp else z
  for dy,dz in profile:points.append((x,centY+dy,zz+dz))
 faces=[]
 for i in range(8):
  for j in range(8):
   a=i*8+j;b=i*8+(j+1)%8;faces.append((a,b,b+8,a+8))
 faces.extend([tuple(reversed(range(8))),tuple(64+j for j in range(8))])
 mesh=bpy.data.meshes.new(n);mesh.from_pydata(points,[],faces);mesh.update()
 o=bpy.data.objects.new(n,mesh);bpy.context.collection.objects.link(o)
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
 bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
 for f in mesh.polygons:f.use_smooth=True
 m=o.modifiers.new('rolled rail normals','WEIGHTED_NORMAL');bpy.ops.object.modifier_apply(modifier=m.name)
 return finish(o,n,k)
# Thick low stacking base, preserving legacy original floor thickness/profile.
# Real perforated cells in the molded lower floor, not fake dark squares.
for s in [-1,1]:
 box('long stacking foot rail',(0,s*.139,.010),(.388,.034,.021),3,.004,3)
 box('short stacking foot rail',(s*.187,0,.010),(.035,.280,.021),3,.004,3)
 box('inner thick lower wall',(0,s*.137,.030),(.388,.029,.028),1,.004,2)
 box('inner thick end wall',(s*.187,0,.030),(.038,.278,.028),1,.004,2)
for i,y in enumerate([-.105,-.063,-.021,.021,.063,.105]):
 box('molded plastic transverse floor slat '+str(i),(0,y,.024),(.347,.030,.025),1,.003,2)
for i,x in enumerate([-.119,0,.119]):
 box('cross support beneath drainage cells '+str(i),(x,0,.015),(.018,.246,.024),3,.003,1)
# Four bulky load-bearing corner columns, a slight inset mould seam on each.
for sx in [-1,1]:
 for sy in [-1,1]:
  loc=(sx*.190,sy*.139,.126)
  box('rounded load bearing corner post',loc,(.033,.037,.250),4,.0055,3)
  box('outer raised corner wall mould rib',(sx*.198,sy*.128,.125),(.012,.009,.216),5,.0025,1)
  box('upper molded corner stack socket',(sx*.190,sy*.139,.238),(.035,.039,.034),4,.006,2)
  box('corner recess stiffening flange',(sx*.172,sy*.133,.124),(.013,.029,.212),4,.003,1)
  box('bottom landing reinforcement',(sx*.182,sy*.135,.008),(.041,.034,.018),3,.0035,1)
  brace('inner low triangle support',(sx*.155,sy*.125,.039),(sx*.173,sy*.125,.072),.013,.018,1,1)
# Original four horizontal slatted rails on each side, actual open windows.
# Upper edge is deeper and rounded where the hands rub; end slots are open.
levels=[(.074,.022,.021),(.128,.022,.019),(.184,.023,.020),(.237,.034,.027)]
for i,(z,h,d) in enumerate(levels):
 for sign in [-1,1]:
  curved_long_rail('long side molded horizontal rail '+str(i),sign,z,h,d,(6 if sign==-1 else 2) if i==3 else 0,
                   .0042 if sign==-1 and i==1 else 0)
  box('short end molded horizontal rail '+str(i),(sign*.191,0,z),(d,.281,h),2 if i==3 else 0,.0045,3 if i==3 else 2)
# Small flange immediately underneath top rim adds a thick grip surface
# and encloses no cells. Two actual long hand grip slots remain open.
for sign in [-1,1]:
 box('long inner stacking lip',(0,sign*.130,.228),(.365,.012,.017),1,.003,2)
 box('short inner stacking lip',(sign*.177,0,.228),(.015,.264,.017),1,.003,2)
 # Short end window supports: outer ends of the horizontal handhold, not a filled plate.
 for y in [-.081,.081]:
  box('arched handhold rounded stop',(sign*.195,y,.212),(.017,.018,.046),2,.008,3)
  box('lower end reinforcement upright',(sign*.195,y,.128),(.017,.012,.118),5,.003,1)
 # Small broad lower wall ribs, stop below the upper handhold opening.
 for x in [-.106,0,.106]:
  box('long side reinforcement upright',(x,sign*.149,.128),(.011,.015,.118),5,.0025,1)
 # Visible upper window vertical stops near the corners only; central top slot remains clear.
 for x in [-.147,.147]:
  box('long handhold integrated shoulder',(x,sign*.1455,.211),(.013,.015,.045),4,.003,1)
# Worn top rim fine molded ridge and lip; no metal, stickers, or bottles.
for sign in [-1,1]:
 box('long top polished inside bead',(0,sign*.131,.245),(.356,.007,.012),6,.0028,2)
 box('short top polished inside bead',(sign*.177,0,.245),(.007,.255,.012),6,.0028,2)

# Preserve the legacy 3D extents to floating point tolerance, including
# non-centered z and exact origin. Everything remains in old obstacle envelope.
for o,k,fac in parts:
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
allv=[v.co.copy() for o,k,fac in parts for v in o.data.vertices]
mn=[min(v[i] for v in allv) for i in range(3)];mx=[max(v[i] for v in allv) for i in range(3)]
lo=[-.20649999380111694,-.15800000727176666,-.0005000248784199357]
hi=[.20649999380111694,.15800005197525024,.2540000379085541]
for idx,(o,k,fac) in enumerate(parts):
 m=o.data
 for vt in m.vertices:
  for a in range(3):vt.co[a]=lo[a]+(vt.co[a]-mn[a])*(hi[a]-lo[a])/(mx[a]-mn[a])
 m.update()
 while m.uv_layers:m.uv_layers.remove(m.uv_layers[0])
 uv=m.uv_layers.new(name='SurfaceUV');mn1=[min(v.co[i] for v in m.vertices) for i in range(3)];mx1=[max(v.co[i] for v in m.vertices) for i in range(3)]
 for f in m.polygons:
  axis=max(range(3),key=lambda j:abs(f.normal[j]));a,b=[i for i in range(3) if i!=axis]
  # Map wide horizontal rails along length; use distinct wear tiles inside/outside.
  tile=fac if fac is not None and f.normal.y>.65 else k
  if tile==0 and abs(f.normal.z)>.78:tile=2
  for li in f.loop_indices:
   co=m.vertices[m.loops[li].vertex_index].co;aa=(co[a]-mn1[a])/max(1e-8,mx1[a]-mn1[a]);bb=(co[b]-mn1[b])/max(1e-8,mx1[b]-mn1[b])
   # Flip independent mirrored sections to avoid visible repetitions.
   if idx%2:aa=1-aa
   if idx%5==1:bb=1-bb
   uv.data[li].uv=((tile%4+.025+.95*aa)/4,(1-tile//4+.025+.95*bb)/2)
bpy.ops.object.select_all(action='DESELECT')
for o,k,fac in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_MilkCrate';o.data.name='FP_MilkCrate'
m=o.modifiers.new('game triangles','TRIANGULATE');m.keep_custom_normals=True;bpy.ops.object.modifier_apply(modifier=m.name)
o.data.calc_loop_triangles()
print('TRIS',len(o.data.loop_triangles),'verts',len(o.data.vertices),'parts',len(parts),'minArea',min(t.area for t in o.data.loop_triangles),'bounds',[[min(v.co[k] for v in o.data.vertices) for k in range(3)],[max(v.co[k] for v in o.data.vertices) for k in range(3)]],flush=True)
assert min(t.area for t in o.data.loop_triangles)>1e-12
assert len(o.data.materials)==1
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
# Neutral studio: real authored geometry, no Unity capture or illustrative substitute.
def solid(name,col,rough):
 m=bpy.data.materials.new(name);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*col,1);p.inputs['Roughness'].default_value=rough;return m
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.002));bpy.context.object.data.materials.append(solid('warm charcoal studio',(.038,.048,.055),.83))
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=24;scene.cycles.use_denoising=True;scene.render.threads_mode='FIXED';scene.render.threads=2
scene.render.resolution_x=720;scene.render.resolution_y=720;scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new('Neutral studio');scene.world.use_nodes=True;scene.world.node_tree.nodes.get('Background').inputs[0].default_value=(.24,.24,.24,1);scene.world.node_tree.nodes.get('Background').inputs[1].default_value=.35
def area(name,loc,energy,col,size):
 d=bpy.data.lights.new(name,'AREA');d.energy=energy;d.color=col;d.size=size;o=bpy.data.objects.new(name,d);scene.collection.objects.link(o);o.location=loc;o.rotation_euler=(Vector((0,0,.13))-o.location).to_track_quat('-Z','Y').to_euler()
area('warm key',(1.3,-1.7,2.1),118,(1,.85,.67),1.5);area('cool side',(-1.6,.6,1.3),92,(.57,.77,1),1.4);area('top rim',(.2,1.4,2.1),130,(.86,.94,1),1.5)
data=bpy.data.cameras.new('Preview');cam=bpy.data.objects.new('Preview',data);scene.collection.objects.link(cam);scene.camera=cam
for name,az,pitch,distance,lens in [('MilkCrate_3quarter',-52,32,1.12,68),('MilkCrate_game52',-72,52,1.18,68)]:
 a=math.radians(az);p=math.radians(pitch);aim=Vector((0,0,.12));cam.location=aim+distance*Vector((cos(p)*cos(a),cos(p)*sin(a),sin(p)))
 cam.rotation_euler=(aim-cam.location).to_track_quat('-Z','Y').to_euler();data.lens=lens
 scene.render.filepath=str(out.parent/(name+'.png'));bpy.ops.render.render(write_still=True)
print('COMPLETE',flush=True)