"""Generate authored fleshy household aloe in a terracotta pot in Blender 4.3.
Front is original +Y, floor Z=0. All parts are authored and static.
The final Blender bounds equal legacy Stage04 PottedAloe.
"""
import bpy, math, sys
from pathlib import Path
from mathutils import Vector
from math import sin,cos,pi,sqrt
ROOT=Path.cwd()
OUT=ROOT/'Assets/_Game/Resources/ChildhoodIFurniture/PottedAloe'
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
parts=[]
MATERIALS=[]
for name,rough,metal in [('FP_PottedAloe_Cloth',.77,0.),('FP_PottedAloe_Hardware',.61,.14)]:
 m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=(.25,.31,.23,1.) if metal==0 else (.13,.14,.12,1.)
 nodes=m.node_tree.nodes;bs=nodes.get('Principled BSDF');bs.inputs['Roughness'].default_value=rough;bs.inputs['Metallic'].default_value=metal
 col=nodes.new('ShaderNodeTexImage');col.image=bpy.data.images.load(str(OUT/'AloeShell.png'),check_existing=True)
 norm=nodes.new('ShaderNodeTexImage');norm.image=bpy.data.images.load(str(OUT/'AloeNormal.png'),check_existing=True);norm.image.colorspace_settings.name='Non-Color'
 nm=nodes.new('ShaderNodeNormalMap');nm.inputs['Strength'].default_value=.48
 m.node_tree.links.new(col.outputs['Color'],bs.inputs['Base Color']);m.node_tree.links.new(norm.outputs['Color'],nm.inputs['Color']);m.node_tree.links.new(nm.outputs['Normal'],bs.inputs['Normal'])
 MATERIALS.append(m)
def mesh(name,verts,faces,cell=0,metal=0,smooth=True,uvaxes=None):
 data=bpy.data.meshes.new('FP_'+name);data.from_pydata(verts,[],faces);data.update()
 o=bpy.data.objects.new('FP_'+name,data);bpy.context.collection.objects.link(o);data.materials.append(MATERIALS[metal]);parts.append(o)
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT');o.select_set(False)
 uv=data.uv_layers.new(name='PottedAloe Atlas')
 xyzmin=[min(v[i] for v in verts) for i in range(3)];xyzmax=[max(v[i] for v in verts) for i in range(3)]
 for p in data.polygons:
    p.use_smooth=smooth
    if uvaxes: axes=uvaxes
    else:
      dom=max(range(3),key=lambda i:abs(p.normal[i]));axes=((1,2),(0,2),(0,1))[dom]
    for li in p.loop_indices:
      co=data.vertices[data.loops[li].vertex_index].co
      f=(co[axes[0]]-xyzmin[axes[0]])/max(1e-7,xyzmax[axes[0]]-xyzmin[axes[0]])
      g=(co[axes[1]]-xyzmin[axes[1]])/max(1e-7,xyzmax[axes[1]]-xyzmin[axes[1]])
      uv.data[li].uv=((cell%4+.03+.94*f)/4,(cell//4+.03+.94*g)/2)
 return o
# Wheel-thrown pot, exactly legacy 0.145m rim and 0.064m foot radius.
# Separate thick ceramic shell with actual inside and undercut rolled lip.
def uvcell(u,v,cell):
 return ((cell%4+.03+.94*u)/4,(cell//4+.03+.94*v)/2)
def pot():
 N=48
 rings=[(.055,0),(.064,0),(.065,.004),(.064,.009),(.066,.015),(.070,.025),(.074,.042),(.080,.067),(.087,.095),(.092,.114),(.094,.121),(.098,.126),(.100,.134),(.099,.140),(.096,.145),(.090,.145),(.086,.140),(.086,.132),(.085,.124),(.080,.103),(.067,.065),(.057,.025),(.051,.018)]
 verts=[];f=[]
 for radius,z in rings:
  for i in range(N):
   a=2*pi*i/N
   irregular=(.0006*sin(a*3+z*13)+.00035*sin(a*7-z*28))*min(1,z/.04)
   # Ceramic texture detail rather than a mathematically perfect cone.
   rr=radius+irregular
   zz=z+.00045*sin(a*5)*min(1,z/.04) if z<.144 else z
   verts.append((rr*cos(a),rr*sin(a),zz))
 for j in range(len(rings)-1):
  for i in range(N):
   a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,b+N,a+N))
 f.extend([tuple(reversed(range(N))),tuple(range((len(rings)-1)*N,len(rings)*N))])
 o=mesh('Hand-thrown dark terracotta pot',verts,f,3,1)
 # Ceramic UVs: circumferential U and height/inside V.
 uv=o.data.uv_layers.active
 for p in o.data.polygons:
  js=[o.data.loops[li].vertex_index%N for li in p.loop_indices]
  seam=0 in js and N-1 in js
  for li in p.loop_indices:
   idx=o.data.loops[li].vertex_index;j=idx//N;i=idx%N
   u=1 if seam and i==0 else i/N
   v=min(1,max(0,verts[idx][2]/.145))
   uv.data[li].uv=uvcell(u,v,3)
pot()
# Soil has an actual shallow uneven surface below rim, not a flat top slab.
def soil():
 N=48;radii=[.012,.025,.040,.058,.071,.083]
 verts=[];f=[]
 for j,r in enumerate(radii):
  for i in range(N):
   a=2*pi*i/N
   z=.1165+.00145*sin(a*4+r*100)+.00085*sin(a*13+r*55)*sin(a*7-r*10)
   verts.append((r*cos(a),r*sin(a),z))
 for j in range(len(radii)-1):
  for i in range(N):
   a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,b+N,a+N))
 f.append(tuple(reversed(range(N))))
 # vertical side ring and bottom cap provide watertight soil mass.
 for i in range(N):
  a=2*pi*i/N;verts.append((.082*cos(a),.082*sin(a),.108))
 k=len(radii)*N
 for i in range(N):
  a=k-N+i;b=k-N+(i+1)%N;f.append((a,b,b+N,a+N))
 f.append(tuple(range(k,k+N)))
 mesh('Recessed granular potting soil',verts,f,5,0,True,uvaxes=(0,1))
soil()
# Fleshy blades from actual curved centerline. Edges narrow to tapered tips.
# Raised bottom keel, gently concave upper face, and subtle asymmetric twist.
# Old plant was nine angular spikes, so keep nine mature leaves plus two
# short juvenile inner leaves, preserving the same overall silhouette.
leaf_start=len(parts)
def smooth(t):return t*t*(3-2*t)
def leaf(name,angle,end_r,end_z,arch,base_w,curve=0,cell=0,teeth=12):
 theta=math.radians(angle);rad=Vector((cos(theta),sin(theta),0));side=Vector((-sin(theta),cos(theta),0))
 tcount=25;ncross=10
 def center(t):
  # Radial spread slow at base, bends visibly in middle and tapers outward.
  r=.007+end_r*(.25*t+.75*t**1.65)
  z=.111+(end_z-.111)*t+arch*sin(pi*t)
  return rad*r+side*(curve*sin(pi*t)*t)+Vector((0,0,z))
 def section(t):
  c=center(t)
  tg=(center(min(1,t+.002))-center(max(0,t-.002))).normalized()
  # subtle rotational twist in mature leaves, around centerline
  lateral=side*cos(.18*sin(t*3+theta))+tg.cross(side)*sin(.18*sin(t*3+theta))
  lateral.normalize();normal=tg.cross(lateral).normalized()
  # taper: fleshy root, broader middle, needle-fine curved final point.
  w=base_w*(.62+.75*sin(pi*min(t,.999))) * (1-t)**.60+.00065
  th=.0135*(1-t)**.83 + .00075
  return c,lateral,normal,w,th
 verts=[];f=[]
 for i in range(tcount):
  t=i/(tcount-1);c,l,n,w,th=section(t)
  for j in range(ncross):
   a=2*pi*j/ncross
   # triangular-elliptic cross section with fleshy lower keel and shallow
   # longitudinal groove on top. Edge thickness falls toward the margins.
   x=w*cos(a)
   sn=sin(a)
   y=th*(.65*sn if sn>0 else 1.0*sn)
   if sn>0:y-=.0027*(1-t)*sn**6
   verts.append(tuple(c+l*x+n*y))
 for i in range(tcount-1):
  for j in range(ncross):
   a=i*ncross+j;b=i*ncross+(j+1)%ncross;f.append((a,b,b+ncross,a+ncross))
 f.extend([tuple(reversed(range(ncross))),tuple(range((tcount-1)*ncross,tcount*ncross))])
 ob=mesh(name,verts,f,cell,0)
 # Real UV along each leaf length, including the upper longitudinal groove.
 uv=ob.data.uv_layers.active
 for p in ob.data.polygons:
  js=[ob.data.loops[li].vertex_index%ncross for li in p.loop_indices];seam=0 in js and ncross-1 in js
  for li in p.loop_indices:
   idx=ob.data.loops[li].vertex_index;i=idx//ncross;j=idx%ncross
   uv.data[li].uv=uvcell(1 if seam and j==0 else j/ncross,i/(tcount-1),cell)
 # Tiny fleshy teeth, following curved margins. Actual pointed closed
 # wedges with a very short swept tip, not exaggerated cactus spikes.
 for s in [-1,1]:
  for j in range(teeth):
   t=.27+j*.62/max(1,teeth-1)
   c,l,n,w,th=section(t);tg=(center(min(1,t+.006))-center(max(0,t-.006))).normalized()
   root=c+l*s*(w-.00055)
   h=(.0013+.0012*sin(pi*t))
   tip=root+l*s*h+tg*.0015+n*.0005
   a=root-tg*.00135;b=root+tg*.00135
   v=[tuple(a),tuple(b),tuple(root+n*.0006),tuple(root-n*.0005),tuple(tip)]
   mesh(name+' margin tooth '+str(s)+' '+str(j),v,[(0,1,2),(0,3,1),(0,2,4),(2,1,4),(1,3,4),(3,0,4)],4,0)
# Outer rosette: asymmetrical bend and different lengths, with a large
# low sweeping old leaf on the -X side and upright young inner spear.
leaf('Outer sweeping west leaf',198,.135,.238,.027,.026,.008,0,12)
leaf('Outer curved east leaf',12,.107,.253,.023,.025,-.006,1,12)
leaf('Outer front curved leaf',74,.121,.240,.035,.026,.005,0,12)
leaf('Outer rear curved leaf',278,.118,.251,.023,.024,.006,1,12)
leaf('Middle north-west leaf',139,.089,.279,.014,.025,-.006,1,12)
leaf('Middle south-east leaf',322,.083,.281,.015,.023,.007,0,12)
leaf('Middle south-west leaf',229,.074,.285,.017,.024,-.004,1,12)
leaf('Tall inner west leaf',168,.045,.311,.006,.020,.001,2,10)
leaf('Tall inner north leaf',65,.038,.303,.008,.019,-.002,2,10)
leaf('Juvenile center leaf',355,.016,.276,.002,.013,.002,2,7)
leaf('Juvenile folded spear',259,.022,.261,.004,.014,-.001,2,7)
# Fit leaves only to original extents, leaving the pot's foot / soil / rim
# exactly the authored original pot dimensions. Shared fit maintains all
# teeth, curves and actual contact buried below soil.
leafparts=parts[leaf_start:]
mins=[-.13716664910316467,-.1254955232143402,.1052]
maxs=[.11241058260202408,.12290681153535843,.3111121654510498]
vmin=[min(v.co[k] for ob in leafparts for v in ob.data.vertices) for k in range(3)]
vmax=[max(v.co[k] for ob in leafparts for v in ob.data.vertices) for k in range(3)]
print('LEAF prefit',vmin,vmax)
for ob in leafparts:
 for vert in ob.data.vertices:
  for k in range(3):vert.co[k]=mins[k]+(vert.co[k]-vmin[k])*(maxs[k]-mins[k])/(vmax[k]-vmin[k])
 ob.data.update()
bpy.ops.object.select_all(action='DESELECT')
for ob in parts:ob.select_set(True)
bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_PottedAloe_Authored';o.data.name='FP_PottedAloe_Geometry'
# Z floor of legacy is -1e-8 due FBX float noise; exact floor zero is enough.
bpy.ops.object.modifier_add(type='TRIANGULATE');bpy.ops.object.modifier_apply(modifier=o.modifiers[-1].name)
o.data.calc_loop_triangles()
print('AUTHORED triangles',len(o.data.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_NONE',bake_anim=False,path_mode='RELATIVE',embed_textures=False,add_leaf_bones=False,mesh_smooth_type='FACE')
