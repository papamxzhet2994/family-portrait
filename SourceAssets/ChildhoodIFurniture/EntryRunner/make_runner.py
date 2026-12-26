"""Generate worn vintage woven corridor runner in Blender 4.3.
Front is original +Y, floor Z=0. All parts are authored and static.
The final Blender bounds equal legacy Stage04 EntryRunner.
"""
import bpy, math, sys
from pathlib import Path
from mathutils import Vector
from math import sin,cos,pi,sqrt
ROOT=Path.cwd()
OUT=ROOT/'Assets/_Game/Resources/ChildhoodIFurniture/EntryRunner'
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
parts=[]
MATERIALS=[]
for name,rough,metal in [('FP_EntryRunner_Cloth',.77,0.),('FP_EntryRunner_Hardware',.61,.14)]:
 m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=(.25,.31,.23,1.) if metal==0 else (.13,.14,.12,1.)
 nodes=m.node_tree.nodes;bs=nodes.get('Principled BSDF');bs.inputs['Roughness'].default_value=rough;bs.inputs['Metallic'].default_value=metal
 col=nodes.new('ShaderNodeTexImage');col.image=bpy.data.images.load(str(OUT/'RunnerShell.png'),check_existing=True)
 norm=nodes.new('ShaderNodeTexImage');norm.image=bpy.data.images.load(str(OUT/'RunnerNormal.png'),check_existing=True);norm.image.colorspace_settings.name='Non-Color'
 nm=nodes.new('ShaderNodeNormalMap');nm.inputs['Strength'].default_value=.48
 m.node_tree.links.new(col.outputs['Color'],bs.inputs['Base Color']);m.node_tree.links.new(norm.outputs['Color'],nm.inputs['Color']);m.node_tree.links.new(nm.outputs['Normal'],bs.inputs['Normal'])
 MATERIALS.append(m)
def uvcell(u,v,cell):
 if cell==0: return (.012+.476*u,.012+.976*v)
 return (.54+.44*u,(cell-1)*.33+.02+.29*v)
def mesh(name,verts,faces,cell=0,metal=0,smooth=True,uvaxes=None):
 data=bpy.data.meshes.new('FP_'+name);data.from_pydata(verts,[],faces);data.update()
 o=bpy.data.objects.new('FP_'+name,data);bpy.context.collection.objects.link(o);data.materials.append(MATERIALS[metal]);parts.append(o)
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT');o.select_set(False)
 uv=data.uv_layers.new(name='EntryRunner Atlas')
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
      uv.data[li].uv=uvcell(f,g,cell)
 return o
# The original long domestic runner (0.74 x 3.15m body) has a central
# maroon field, brown binder and two narrow ochre-gold longitudinal stripes.
# Keep the same raised fabric profile and support surface: legacy border
# .018m, field .0245m, stripe peak .028m. Real pile/geometry, never collider.
X=sorted(set([-0.370,-0.367,-0.359,-0.333,-0.331,-0.329,-.2745,-.2725,-.261,-.2495,-.2475,-.2455,-.11,0,.11,.2455,.2475,.2495,.261,.2725,.2745,.329,.331,.333,.359,.367,.370]))
Y=sorted(set([-1.575,-1.571,-1.554,-1.37025,-1.368,-1.365,-1.315,-1.312,-.99,-.66,-.33,0,.33,.66,.99,1.312,1.315,1.365,1.368,1.37025,1.554,1.571,1.575]))
def smooth(a,b,t):
 q=max(0,min(1,(t-a)/(b-a)))
 return q*q*(3-2*q)
def height(x,y):
 # flat seating/support field stays at original .0245m with woven stripe
 # peaks matching legacy physical bands. Border transition feels sewn in.
 field=(1-smooth(.329,.333,abs(x)))*(1-smooth(1.365,1.37025,abs(y)))
 stripe=(1-smooth(.0115,.0135,abs(abs(x)-.261)))*(1-smooth(1.312,1.315,abs(y)))
 edge=max(smooth(.359,.370,abs(x)),smooth(1.554,1.575,abs(y)))
 z=.018+.0065*field+.0035*stripe-.005*edge
 # Shallow, subtle edge buckling only outside centered prop support area.
 # z imperfection max .00025m, never above .028m.
 z+=.00025*edge*sin(16*y+7*x)*sin(21*x)
 return min(.028,z)
def rug():
 v=[];f=[];nx=len(X);ny=len(Y);n=nx*ny
 # underside lies on original floor plane; top supports are exact.
 for layer in [0,1]:
  for j,y in enumerate(Y):
   for i,x in enumerate(X):v.append((x,y,height(x,y) if layer else 0))
 for off in [0,n]:
  for j in range(ny-1):
   for i in range(nx-1):
    k=off+j*nx+i;f.append((k,k+1,k+nx+1,k+nx))
 for j in range(ny-1):
  for i in [0,nx-1]:
   k=j*nx+i;f.append((k,k+nx,k+nx+n,k+n))
 for i in range(nx-1):
  for j in [0,ny-1]:
   k=j*nx+i;f.append((k,k+1,k+1+n,k+n))
 ob=mesh('Single continuous woven runner pile and backing',v,f,0,0)
 uv=ob.data.uv_layers.active
 for p in ob.data.polygons:
  is_top=all(ob.data.loops[li].vertex_index>=n for li in p.loop_indices)
  for li in p.loop_indices:
   idx=ob.data.loops[li].vertex_index%n
   i=idx%nx;j=idx//nx
   u=(X[i]+.37)/.74;w=(Y[j]+1.575)/3.15
   uv.data[li].uv=uvcell(u,w,0 if is_top else 1)
rug()
# Bound end fringe consists of short real worn bundles. Old 19 straight
# rods per end are replaced by 29 subtly uneven, twisted cotton bundles.
# Individual slender fibres are represented by woven normal/albedo instead
# of expensive microscopic geometry. Overall old tassel sweep retained.
N=29
rng=__import__('random').Random(199607)
for sign in [-1,1]:
 for i in range(N):
  x=-.349+i*.698/(N-1)
  endlen=.104+.019*rng.random()
  if i in (0,N-1):endlen=.082+.018*rng.random()
  drift=(rng.random()-.5)*.014
  # Endpoint at original y≈1.701, overlapping body seam by .015.
  points=[]
  for j in range(5):
   t=j/4
   xx=x+drift*t+.0020*sin(t*pi*2+i*.9)*t
   yy=sign*(1.558+(endlen+.018)*t)
   zz=.008*(1-t)+.0023+(.0027*sin(pi*t))*sin(i*.7)
   points.append(Vector((xx,yy,zz)))
  verts=[];f=[];sections=5
  for j,c in enumerate(points):
   t=j/4
   tangent=(points[min(j+1,4)]-points[max(0,j-1)]).normalized()
   b=tangent.cross(Vector((1,0,0))).normalized();k=tangent.cross(b).normalized()
   r=(.0038*(1-t)+.0018*t)*(1+.08*sin(i*2+j))
   for q in range(sections):
    a=2*pi*q/sections
    verts.append(tuple(c+r*(b*cos(a)+k*sin(a))))
  for j in range(4):
   for q in range(sections):
    a=j*sections+q;b=j*sections+(q+1)%sections;f.append((a,b,b+sections,a+sections))
  f.extend([tuple(reversed(range(sections))),tuple(range(4*sections,5*sections))])
  mesh('Worn cotton tassel '+str(sign)+' '+str(i),verts,f,2,0)
# Fit only the fringe y and z sweep to exact original evaluated bounds;
# the body remains at its correct dimensions and .018/.0245/.028 top heights.
fringe=parts[1:]
old_y_min=-1.7011522054672241;old_y_max=1.701134204864502
vmin=min(v.co.y for ob in fringe for v in ob.data.vertices);vmax=max(v.co.y for ob in fringe for v in ob.data.vertices)
zmin=min(v.co.z for ob in fringe for v in ob.data.vertices)
old_z=-.000608550850301981
# Map fringe beyond body join along each end, not the original support area.
for ob in fringe:
 for v in ob.data.vertices:
  if v.co.y< -1.558:v.co.y=-1.558+(v.co.y+1.558)*(old_y_min+1.558)/(vmin+1.558)
  if v.co.y> 1.558:v.co.y=1.558+(v.co.y-1.558)*(old_y_max-1.558)/(vmax-1.558)
  # Minor shift to match legacy lowest fibre without dragging all bundles.
  v.co.z+=old_z-zmin
 ob.data.update()
bpy.ops.object.select_all(action='DESELECT')
for ob in parts:ob.select_set(True)
bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_EntryRunner_Authored';o.data.name='FP_EntryRunner_Geometry'
o.data.update()
bpy.ops.object.modifier_add(type='TRIANGULATE');bpy.ops.object.modifier_apply(modifier=o.modifiers[-1].name)
o.data.calc_loop_triangles()
print('AUTHORED triangles',len(o.data.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_NONE',bake_anim=False,path_mode='RELATIVE',embed_textures=False,add_leaf_bones=False,mesh_smooth_type='FACE')
