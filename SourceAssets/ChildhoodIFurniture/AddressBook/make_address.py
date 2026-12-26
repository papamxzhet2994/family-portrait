"""Generate worn vintage domestic address book in Blender 4.3.
Front is original +Y, floor Z=0. All parts are authored and static.
The final Blender bounds equal legacy Stage04 AddressBook.
"""
import bpy, math, sys
from pathlib import Path
from mathutils import Vector
from math import sin,cos,pi,sqrt
ROOT=Path.cwd()
OUT=ROOT/'Assets/_Game/Resources/ChildhoodIFurniture/AddressBook'
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
parts=[]
MATERIALS=[]
for name,rough,metal in [('FP_AddressBook_Cloth',.77,0.),('FP_AddressBook_Hardware',.61,.14)]:
 m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=(.25,.31,.23,1.) if metal==0 else (.13,.14,.12,1.)
 nodes=m.node_tree.nodes;bs=nodes.get('Principled BSDF');bs.inputs['Roughness'].default_value=rough;bs.inputs['Metallic'].default_value=metal
 col=nodes.new('ShaderNodeTexImage');col.image=bpy.data.images.load(str(OUT/'AddressShell.png'),check_existing=True)
 norm=nodes.new('ShaderNodeTexImage');norm.image=bpy.data.images.load(str(OUT/'AddressNormal.png'),check_existing=True);norm.image.colorspace_settings.name='Non-Color'
 nm=nodes.new('ShaderNodeNormalMap');nm.inputs['Strength'].default_value=.48
 m.node_tree.links.new(col.outputs['Color'],bs.inputs['Base Color']);m.node_tree.links.new(norm.outputs['Color'],nm.inputs['Color']);m.node_tree.links.new(nm.outputs['Normal'],bs.inputs['Normal'])
 MATERIALS.append(m)
def uvcell(u,v,cell):
 if cell==0: return (.025+.60*u,.025+.95*v)
 if cell in [1,2,3]:
  return (.66+.32*u,.025+(cell-1)*.21+.18*v)
 if cell==4: return (.66+.32*u,.66+.12*v)
 k=cell-5
 return (.66+(k%3+.06+.88*u)*.106,.80+(k//3+.07+.86*v)*.085)
def mesh(name,verts,faces,cell=0,metal=0,smooth=True,uvaxes=None):
 data=bpy.data.meshes.new('FP_'+name);data.from_pydata(verts,[],faces);data.update()
 o=bpy.data.objects.new('FP_'+name,data);bpy.context.collection.objects.link(o);data.materials.append(MATERIALS[metal]);parts.append(o)
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT');o.select_set(False)
 uv=data.uv_layers.new(name='AddressBook Atlas')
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
# The original model is a closed .123 x .178m book, tan cardboard cover,
# maroon cloth spine/boards. Preserve that combination while giving it
# a believable leatherette/cloth binding and generic address-book label.
def rounded(cx,cy,w,d,r,seg=6):
 r=min(r,w*.499,d*.499);p=[]
 for a,x,y in [(0,cx+w/2-r,cy+d/2-r),(90,cx-w/2+r,cy+d/2-r),(180,cx-w/2+r,cy-d/2+r),(270,cx+w/2-r,cy-d/2+r)]:
  for i in range(seg):
   t=math.radians(a+i*90/(seg-1));p.append((x+r*cos(t),y+r*sin(t)))
 return p
def board(name,cx,cy,rings,cell):
 v=[];f=[]
 for z,w,d,r in rings:v.extend([(x,y,z) for x,y in rounded(cx,cy,w,d,r)])
 n=len(v)//len(rings)
 for j in range(len(rings)-1):
  for i in range(n):
   a=j*n+i;b=j*n+(i+1)%n;f.append((a,b,b+n,a+n))
 f.extend([tuple(reversed(range(n))),tuple(range((len(rings)-1)*n,len(rings)*n))])
 return mesh(name,v,f,cell,0)
def print_sheet(name,cx,cy,w,d,zbase,cell,nx=16,ny=18,thick=.0010,curl=0):
 v=[];f=[]
 for side in [-1,1]:
  for j in range(ny+1):
   t=j/ny
   for i in range(nx+1):
    u=i/nx;x=cx+(u-.5)*w;y=cy+(t-.5)*d
    bend=curl*max(0,.27-u)**2/.27**2*max(0,t-.65)**2/.35**2
    z=zbase+bend+side*thick/2
    v.append((x,y,z))
 n=(nx+1)*(ny+1)
 for o in [0,n]:
  for j in range(ny):
   for i in range(nx):
    k=o+j*(nx+1)+i;f.append((k,k+1,k+nx+2,k+nx+1))
 for j in range(ny):
  for i in [0,nx]:
   k=j*(nx+1)+i;f.append((k,k+nx+1,k+nx+1+n,k+n))
 for i in range(nx):
  for j in [0,ny]:
   k=j*(nx+1)+i;f.append((k,k+1,k+1+n,k+n))
 ob=mesh(name,v,f,2,0)
 uv=ob.data.uv_layers.active
 for p in ob.data.polygons:
  front=all(ob.data.loops[li].vertex_index>=n for li in p.loop_indices)
  for li in p.loop_indices:
   idx=ob.data.loops[li].vertex_index%n;i=idx%(nx+1);j=idx//(nx+1)
   uv.data[li].uv=uvcell(1-i/nx,1-j/ny,cell if front else 2)
 return ob
# Lower board and narrow top board; both rounded cloth-covered edges
# expose worn page signatures rather than solid rectangular paper brick.
board('Lower maroon binding board',0,0,[(-.001,.119,.172,.003),(.001,.123,.178,.005),(.007,.123,.178,.005),(.008,.119,.174,.003)],1)
board('Old compact paper block',.003,0,[(.007,.106,.161,.003),(.010,.108,.164,.004),(.024,.108,.164,.004),(.027,.106,.162,.003)],3)
for i in range(8):
 z=.009+i*.0022
 # subtle wear on each independent folded signature, slight fore-edge offsets.
 board('Layered exposed paper signature '+str(i),.0025+.0004*cos(i*1.1),.0004*sin(i*1.7),[(z,.110+.0008*sin(i*2),.165+.0005*cos(i),.003),(z+.0007,.110+.0008*sin(i*2),.165+.0005*cos(i),.003)],2)
# Top board slightly withdrawn on fore-edge, exposing address index tabs.
board('Cloth top board with worn fore-edge',.003,0,[(.025,.113,.174,.004),(.027,.116,.178,.005),(.031,.116,.176,.004),(.032,.112,.171,.003)],1)
# Original prominent tan cardboard cover area now finely embossed/printed
# with a small generic title; no names, places, numbers, or story text.
print_sheet('Aged cardboard cover label',.0005,0,.105,.165,.0322,0,nx=16,ny=20,thick=.0010,curl=.0002)
# Rolled maroon cloth spine wraps the exact old +X binding side.
v=[];f=[];n=24
for y in [-.089,-.085,.085,.089]:
 for i in range(n):
  a=2*pi*i/n;v.append((.0579+.01214*cos(a),y,.0159+.0169*sin(a)))
for j in range(3):
 for i in range(n):
  a=j*n+i;b=j*n+(i+1)%n;f.append((a,b,b+n,a+n))
f.extend([tuple(reversed(range(n))),tuple(range(3*n,4*n))])
mesh('Rounded burgundy fabric binding spine',v,f,1,0)
# Pressed fold seam and understated individual stitches in spine cloth.
tube('Pressed binding crease',[(.047,-.083,.031),(.047,-.04,.032),(.047,.04,.032),(.047,.083,.031)],.00075,4,0,False,6,axis=(1,0,0))
for i in range(15):
 y=-.074+i*.0105
 tube('Fine linen spine stitch '+str(i),[(.054,y,.0318),(.054,y+.003,.0318)],.00037,4,0,False,5,axis=(0,0,1))
# Actual alphabet index tabs along the fore-edge are generic letter groups,
# no personal contact records. Their little raised ends sit under the
# withdrawn top cover and never extend beyond legacy outer board bounds.
for i in range(6):
 y=-.066+i*.0264
 z=.013+i*.0021
 # slim, slightly curled paper tab with visible labelled upper surface.
 print_sheet('Alphabet index paper tab '+str(i),-.055,y,.0105,.021,z,5+i,nx=6,ny=5,thick=.00085,curl=.00035)
# Match actual original legacy book envelope, including tiny negative base
# and asymmetric spine width. Pivot remains unchanged in original room.
bpy.ops.object.select_all(action='DESELECT')
for ob in parts:ob.select_set(True)
bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_AddressBook_Authored';o.data.name='FP_AddressBook_Geometry'
mins=[-.061500001698732376,-.08900000154972076,-.001000014366582036]
maxs=[.07004000246524811,.08900000900030136,.03300001472234726]
vmin=[min(v.co[k] for v in o.data.vertices) for k in range(3)];vmax=[max(v.co[k] for v in o.data.vertices) for k in range(3)]
print('AUTHORED prefit',vmin,vmax)
for vert in o.data.vertices:
 for k in range(3):vert.co[k]=mins[k]+(vert.co[k]-vmin[k])*(maxs[k]-mins[k])/(vmax[k]-vmin[k])
o.data.update()
bpy.ops.object.modifier_add(type='TRIANGULATE');bpy.ops.object.modifier_apply(modifier=o.modifiers[-1].name)
o.data.calc_loop_triangles()
print('AUTHORED triangles',len(o.data.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_NONE',bake_anim=False,path_mode='RELATIVE',embed_textures=False,add_leaf_bones=False,mesh_smooth_type='FACE')
