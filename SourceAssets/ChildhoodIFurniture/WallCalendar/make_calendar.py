"""Generate vintage domestic paper wall calendar in Blender 4.3.
Front is original +Y, floor Z=0. All parts are authored and static.
The final Blender bounds equal legacy Stage04 WallCalendar.
"""
import bpy, math, sys
from pathlib import Path
from mathutils import Vector
from math import sin,cos,pi,sqrt
ROOT=Path.cwd()
OUT=ROOT/'Assets/_Game/Resources/ChildhoodIFurniture/WallCalendar'
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
parts=[]
MATERIALS=[]
for name,rough,metal in [('FP_WallCalendar_Cloth',.77,0.),('FP_WallCalendar_Hardware',.61,.14)]:
 m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=(.25,.31,.23,1.) if metal==0 else (.13,.14,.12,1.)
 nodes=m.node_tree.nodes;bs=nodes.get('Principled BSDF');bs.inputs['Roughness'].default_value=rough;bs.inputs['Metallic'].default_value=metal
 col=nodes.new('ShaderNodeTexImage');col.image=bpy.data.images.load(str(OUT/'CalendarShell.png'),check_existing=True)
 norm=nodes.new('ShaderNodeTexImage');norm.image=bpy.data.images.load(str(OUT/'CalendarNormal.png'),check_existing=True);norm.image.colorspace_settings.name='Non-Color'
 nm=nodes.new('ShaderNodeNormalMap');nm.inputs['Strength'].default_value=.48
 m.node_tree.links.new(col.outputs['Color'],bs.inputs['Base Color']);m.node_tree.links.new(norm.outputs['Color'],nm.inputs['Color']);m.node_tree.links.new(nm.outputs['Normal'],bs.inputs['Normal'])
 MATERIALS.append(m)
def uvcell(u,v,cell):
 if cell==0: return (.025+.60*u,.025+.95*v)
 return (.67+.30*u,(cell-1)*.25+.02+.21*v)
def mesh(name,verts,faces,cell=0,metal=0,smooth=True,uvaxes=None):
 data=bpy.data.meshes.new('FP_'+name);data.from_pydata(verts,[],faces);data.update()
 o=bpy.data.objects.new('FP_'+name,data);bpy.context.collection.objects.link(o);data.materials.append(MATERIALS[metal]);parts.append(o)
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT');o.select_set(False)
 uv=data.uv_layers.new(name='WallCalendar Atlas')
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
def spow(a,e):
 return math.copysign(abs(a)**e,a)
def tube(name,pts,r,cell,metal=0,closed=True,sections=8,axis=(0,0,1)):
 p=[Vector(x) for x in pts];v=[];f=[];axis=Vector(axis)
 for i,c in enumerate(p):
    t=(p[(i+1)%len(p)]-p[(i-1)%len(p)]).normalized() if closed else (p[min(i+1,len(p)-1)]-p[max(0,i-1)]).normalized()
    b=t.cross(axis)
    if b.length<.05:b=t.cross(Vector((0,1,0)))
    b.normalize();n=t.cross(b).normalized()
    for j in range(sections):
       a=2*pi*j/sections;v.append(tuple(c+r*(b*cos(a)+n*sin(a))))
 for i in range(len(p) if closed else len(p)-1):
    for j in range(sections):
       f.append((i*sections+j,i*sections+(j+1)%sections,((i+1)%len(p))*sections+(j+1)%sections,((i+1)%len(p))*sections+j))
 if not closed:f.extend((tuple(reversed(range(sections))),tuple(range((len(p)-1)*sections,len(p)*sections))))
 return mesh(name,v,f,cell,metal)

def disk_profile(name,c,axis,rings,cell,metal=1,n=20):
 # Axial ring lathe with nonzero end radii, capped.
 c=Vector(c);w=Vector(axis).normalized();u=w.cross(Vector((0,0,1)))
 if u.length<.05:u=w.cross(Vector((0,1,0)))
 u.normalize();v=w.cross(u)
 verts=[];faces=[]
 for z,r in rings:
    for j in range(n):
      a=2*pi*j/n;verts.append(tuple(c+w*z+r*(u*cos(a)+v*sin(a))))
 for i in range(len(rings)-1):
    for j in range(n):faces.append((i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j))
 faces.extend([tuple(reversed(range(n))),tuple(range((len(rings)-1)*n,len(rings)*n))])
 return mesh(name,verts,faces,cell,metal)
def pill(name,c,d,r,cell,metal=1):
 return disk_profile(name,c,d,[(-.007,r*.78),(-.003,r),(.003,r),(.007,r*.78)],cell,metal,12)
def rounded(cx,cy,w,d,r,segments=4):
 p=[]
 for angle,x,y in [(0,cx+w/2-r,cy+d/2-r),(90,cx-w/2+r,cy+d/2-r),(180,cx-w/2+r,cy-d/2+r),(270,cx+w/2-r,cy-d/2+r)]:
  for j in range(segments):
   t=math.radians(angle+j*90/(segments-1));p.append((x+r*cos(t),y+r*sin(t)))
 return p
def rr(name,cx,cy,rings,cell,metal=0):
 v=[];f=[]
 for z,w,d,r in rings:v.extend([(x,y,z) for x,y in rounded(cx,cy,w,d,r)])
 n=len(v)//len(rings)
 for j in range(len(rings)-1):
  for i in range(n):
   a=j*n+i;b=j*n+(i+1)%n;f.append((a,b,b+n,a+n))
 f.extend([tuple(reversed(range(n))),tuple(range((len(rings)-1)*n,len(rings)*n))])
 return mesh(name,v,f,cell,metal)
def ring_rr(name,cx,cy,z0,z1,w,d,r,wi,di,ri,cell,metal=0):
 v=[];f=[]
 for z,a,b,c in [(z0,w,d,r),(z1,w,d,r),(z1,wi,di,ri),(z0,wi,di,ri)]:
  v.extend([(x,y,z) for x,y in rounded(cx,cy,a,b,c)])
 n=len(v)//4
 for j in range(4):
  for i in range(n):
   a=j*n+i;b=j*n+(i+1)%n;f.append((a,b,((j+1)%4)*n+(i+1)%n,((j+1)%4)*n+i))
 return mesh(name,v,f,cell,metal)
# The old authored calendar is a rectangular cardboard-backed wall object,
# front +Y, and has FamilyB artwork above an undated 4×7 grid. This replaces
# the protruding dark rectangles with authentic printed paper and calendar
# typography, retaining the exact original swept envelope and wall offset.
def rounded(cx,cz,w,h,r,segments=5):
 p=[]
 for angle,x,z in [(0,cx+w/2-r,cz+h/2-r),(90,cx-w/2+r,cz+h/2-r),(180,cx-w/2+r,cz-h/2+r),(270,cx+w/2-r,cz-h/2+r)]:
  for j in range(segments):
   t=math.radians(angle+j*90/(segments-1));p.append((x+r*cos(t),z+r*sin(t)))
 return p
def faceplate(name,cx,cz,rings,cell,metal=0):
 v=[];f=[]
 for y,w,h,r in rings:v.extend([(x,y,z) for x,z in rounded(cx,cz,w,h,r)])
 n=len(v)//len(rings)
 for j in range(len(rings)-1):
  for i in range(n):
   a=j*n+i;b=j*n+(i+1)%n;f.append((a,b,b+n,a+n))
 f.extend([tuple(reversed(range(n))),tuple(range((len(rings)-1)*n,len(rings)*n))])
 return mesh(name,v,f,cell,metal)
# Backing: near-wall plane remains .014 and exact old .254 x .393 outline,
# with modest rounded/worn edges; not a modern plastic frame.
faceplate('Pressed brown cardboard calendar backing',0,.197,[(.014,.249,.388,.003),(.016,.254,.393,.003),(.024,.254,.393,.003),(.027,.250,.389,.003)],1)
# Folded lower pages: each sheet is a thin closed surface (not a billboard)
# with irregular edge alignment and subtle drape. Main printed page curls
# away from wall in lower-right corner, revealing paper stack.
def sheet(name,width,height,z0,ybase,thick,curl,cell,nx=24,nz=32,xoff=0):
 verts=[];f=[]
 for side in [-1,1]:
  for j in range(nz+1):
   v=j/nz
   for i in range(nx+1):
    u=i/nx
    x=xoff+(u-.5)*width+.0006*sin(v*2*pi)*(u-.5)
    lower=(max(0,.26-v)/.26)**2
    # viewer-right is -X; edge lifting and a diagonal folded corner.
    edge=(max(0,.30-u)/.30)**2
    crease=.0010*math.exp(-((u-.17-.34*v)/.055)**2)*lower
    y=ybase+curl*lower*edge + .0015*sin(pi*u)*sin(pi*v)+.0008*sin(2*pi*u+.3)*(1-v)+crease
    z=z0+v*height + .0035*lower*edge + .0007*sin(u*3*pi)*(1-v)
    verts.append((x,y+side*thick/2,z))
 n=(nx+1)*(nz+1)
 for o in [0,n]:
  for j in range(nz):
   for i in range(nx):
    k=o+j*(nx+1)+i;f.append((k,k+1,k+nx+2,k+nx+1))
 for j in range(nz):
  for i in [0,nx]:
   k=j*(nx+1)+i;f.append((k,k+nx+1,k+nx+1+n,k+n))
 for i in range(nx):
  for j in [0,nz]:
   k=j*(nx+1)+i;f.append((k,k+1,k+1+n,k+n))
 ob=mesh(name,verts,f,cell,0)
 # Explicit front UVs: viewed from +Y, viewer's left is world +X, so
 # reverse U to preserve typography and the portrait's original orientation.
 uv=ob.data.uv_layers.active
 for p in ob.data.polygons:
  printed=(cell==0 and all(ob.data.loops[li].vertex_index>=n for li in p.loop_indices))
  for li in p.loop_indices:
   idx=ob.data.loops[li].vertex_index
   layer=idx//n;idx%=n;i=idx%(nx+1);j=idx//(nx+1)
   use=0 if printed else 2
   uv.data[li].uv=uvcell(1-i/nx,j/nz,use)
 return ob
sheet('Old off-white page beneath',.244,.376,.007,.028,.0010,.002,2,nx=10,nz=14,xoff=.0007)
sheet('Second gently warped calendar page',.244,.376,.008,.030,.0010,.003,2,nx=10,nz=14,xoff=-.0006)
sheet('Printed February paper leaf',.244,.375,.010,.032,.0014,.012,0,nx=28,nz=36)
# Thin metal eyelet hanger at top. A real suspended wire loop and stamped
# backing plate / nail head provide plausible wall attachment, no extra props.
# Eyelet loop geometry is deliberately within the old max z and y.
faceplate('Hanging clip tab',0,.382,[(.027,.023,.019,.004),(.030,.023,.019,.004),(.031,.020,.017,.003)],3,1)
tube('Oval wire calendar hanger',[(.010*cos(2*pi*i/32),.032,.384+.0085*sin(2*pi*i/32)) for i in range(32)],.0014,3,1,True,8,axis=(0,1,0))
disk_profile('Old pin head',(0,.0305,.387),(0,1,0),[(0,.0038),(.002,.0038),(.0032,.0030)],4,1,18)
# Tiny binding staples along the existing header, not a row of excess ornaments.
for x in [-.094,.094]:
 tube('Paper binding staple '+str(x),[(x-.005,.033,.378),(x-.005,.0345,.382),(x+.005,.0345,.382),(x+.005,.033,.378)],.00065,3,1,False,6,axis=(0,1,0))
# Exact legacy AABB, including y wall standoff. Parent retains root rotation
# and old target placements. Warp remains small and non-intersecting.
bpy.ops.object.select_all(action='DESELECT')
for ob in parts:ob.select_set(True)
bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_WallCalendar_Authored';o.data.name='FP_WallCalendar_Geometry'
mins=[-.12700000405311584,.01400000136345625,.000499994435813278]
maxs=[.12700000405311584,.045000020414590836,.3935000002384186]
vmin=[min(v.co[k] for v in o.data.vertices) for k in range(3)];vmax=[max(v.co[k] for v in o.data.vertices) for k in range(3)]
print('AUTHORED prefit',vmin,vmax)
for vert in o.data.vertices:
 for k in range(3):vert.co[k]=mins[k]+(vert.co[k]-vmin[k])*(maxs[k]-mins[k])/(vmax[k]-vmin[k])
o.data.update()
bpy.ops.object.modifier_add(type='TRIANGULATE');bpy.ops.object.modifier_apply(modifier=o.modifiers[-1].name)
o.data.calc_loop_triangles()
print('AUTHORED triangles',len(o.data.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_NONE',bake_anim=False,path_mode='RELATIVE',embed_textures=False,add_leaf_bones=False,mesh_smooth_type='FACE')
