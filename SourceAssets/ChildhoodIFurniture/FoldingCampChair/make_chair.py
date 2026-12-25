"""Generate worn vintage canvas folding camp chair in Blender 4.3.
Front is original +Y, floor Z=0. All parts are authored and static.
The final Blender bounds equal legacy Stage04 FoldingCampChair.
"""
import bpy, math, sys
from pathlib import Path
from mathutils import Vector
from math import sin,cos,pi,sqrt
ROOT=Path.cwd()
OUT=ROOT/'Assets/_Game/Resources/ChildhoodIFurniture/FoldingCampChair'
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
parts=[]
MATERIALS=[]
for name,rough,metal in [('FP_FoldingCampChair_Cloth',.77,0.),('FP_FoldingCampChair_Hardware',.61,.14)]:
 m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=(.25,.31,.23,1.) if metal==0 else (.13,.14,.12,1.)
 nodes=m.node_tree.nodes;bs=nodes.get('Principled BSDF');bs.inputs['Roughness'].default_value=rough;bs.inputs['Metallic'].default_value=metal
 col=nodes.new('ShaderNodeTexImage');col.image=bpy.data.images.load(str(OUT/'CampChairCloth.png'),check_existing=True)
 norm=nodes.new('ShaderNodeTexImage');norm.image=bpy.data.images.load(str(OUT/'CampChairNormal.png'),check_existing=True);norm.image.colorspace_settings.name='Non-Color'
 nm=nodes.new('ShaderNodeNormalMap');nm.inputs['Strength'].default_value=.48
 m.node_tree.links.new(col.outputs['Color'],bs.inputs['Base Color']);m.node_tree.links.new(norm.outputs['Color'],nm.inputs['Color']);m.node_tree.links.new(nm.outputs['Normal'],bs.inputs['Normal'])
 MATERIALS.append(m)
def mesh(name,verts,faces,cell=0,metal=0,smooth=True,uvaxes=None):
 data=bpy.data.meshes.new('FP_'+name);data.from_pydata(verts,[],faces);data.update()
 o=bpy.data.objects.new('FP_'+name,data);bpy.context.collection.objects.link(o);data.materials.append(MATERIALS[metal]);parts.append(o)
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT');o.select_set(False)
 uv=data.uv_layers.new(name='CampChair Atlas')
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
      uv.data[li].uv=((cell%2+.03+.94*f)/2,(cell//2+.03+.94*g)/2)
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
# Two bent tubular hoops cross at the pin on each side. The longer hoop
# continues up into the back: its tube ends and foot caps physically land.
for sign in [-1,1]:
 x=sign*.214
 tube('Long slanted frame '+str(sign),[(x,.214,.027),(x,.201,.058),(x,.14,.205),(x,.049,.374),(x,-.011,.486),(x,-.124,.692),(x,-.195,.810),(sign*.204,-.216,.827)],.013,1,1,False,12,axis=(1,0,0))
 # Other hoop swings out to the rear foot and supports the front edge.
 tube('Short folding frame '+str(sign),[(sign*.201,-.232,.026),(sign*.206,-.220,.06),(sign*.206,-.135,.153),(sign*.208,.005,.298),(sign*.210,.160,.411),(sign*.206,.207,.421)],.013,1,1,False,12,axis=(1,0,0))
 # Oversleeves cap both feet, lightly flattened tread.
 for cy,axis in [(.211,(0,-.45,.89)),(-.230,(0,.57,.82))]:
  disk_profile('Rubber ferrule '+str(sign)+str(cy),(sign*.208,cy,.027),axis,[(-.021,.014),(-.016,.016),(.013,.016),(.026,.0135)],3,1,16)
 # Pivot is offset outside the tubing and includes washer/through-pin.
 # Both diagonals intersect near .31.
 p=(sign*.218,.060,.342)
 disk_profile('Cross joint hinge '+str(sign),p,(sign,0,0),[(-.013,.018),(-.01,.026),(.008,.026),(.011,.018)],1,1,20)
 disk_profile('Hinge washer '+str(sign),p,(sign,0,0),[(.011,.019),(.014,.019),(.016,.017)],2,1,20)
 disk_profile('Hinge rivet '+str(sign),p,(sign,0,0),[(.015,.009),(.021,.012),(.024,.009)],2,1,16)
 # Retaining pivot at canvas leading bar.
 p=(sign*.212,.207,.424)
 disk_profile('Front crosspiece pin '+str(sign),p,(sign,0,0),[(-.012,.013),(.006,.018),(.012,.012)],2,1,16)
 # Rear seat supporting tab connects hinge and long hoop, visibly under fabric.
 tube('Rear seat bracket '+str(sign),[(x,-.084,.424),(x,-.145,.419),(x,-.171,.419)],.010,1,1,False,10,axis=(1,0,0))
 # Foldable safety limiting strap itself is fabric, not extra decorative prop.
 tube('Opening limiter '+str(sign),[(sign*.193,-.103,.254),(sign*.193,-.02,.291),(sign*.193,.097,.285)],.006,0,0,False,8,axis=(1,0,0))
# Seat front/rear rails and low support stretchers are genuine crosspieces.
for label,y,z,r in [('Front canvas rail',.209,.427,.014),('Rear canvas rail',-.172,.427,.013),('Rear cross brace',-.217,.072,.010),('Front cross brace',.166,.139,.010),('Upper back rail',-.218,.824,.013),('Lower back rail',-.126,.638,.011)]:
 tube(label,[(-.209,y,z),(-.188,y,z),(.188,y,z),(.209,y,z)],r,1,1,False,12,axis=(0,0,1))
# Two surfaces with closed edges: canvas spans the internal rails with shallow
# gravity sag and thread tension, not a hard board or a flat primitive.
def panel(name,sampler,nx,ny,t,axis,cell):
 v=[];f=[]
 for side in [-1,1]:
  for j in range(ny+1):
   for i in range(nx+1):
    p=list(sampler(i/nx*2-1,j/ny*2-1));p[axis]+=side*t/2;v.append(p)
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
 return mesh(name,v,f,cell,0,True,((0,1) if axis==2 else (0,2)))
def seat(u,v):
 y=.016+.190*v
 x=u*(.225-.020*max(0.,-v)**2-.006*abs(v)**5)-.002*v
 sag=(1-v*v)*(.016+.005*(1-u*u))
 w=.448-sag+.003*(1-v*v)*sin(u*8+v*3)+.002*max(0.,abs(u)-.7)*sin(13*v)
 return x,y,w
def back(u,v):
 z=.729+.092*v+.005*(1-u*u)
 x=.229*u*(.985+.015*v)
 y=-.188-.043*v-.017*(1-u*u)*(1-.45*v*v)+.0025*sin(6*u+2*v)*(1-v*v)
 return x,y,z
panel('Sagging webbing seat',seat,22,18,.006,2,0)
panel('Tensioned canvas back',back,22,16,.007,1,0)
# Folded hems and edge piping. The stitched seam runs a few millimetres
# inside the rolled binding, catches grazing light without neon edging.
for fn,prefix,axis,sign in [(seat,'Seat',2,1),(back,'Back',1,1)]:
 boundary=[]
 for k in range(24):
  t=k/24*2-1;boundary.append(fn(t,-1))
 for k in range(24):
  t=k/24*2-1;boundary.append(fn(1,t))
 for k in range(24):
  t=1-k/24*2;boundary.append(fn(t,1))
 for k in range(24):
  t=1-k/24*2;boundary.append(fn(-1,t))
 tube(prefix+' rolled canvas seam',boundary,.0050,3,0,True,6,axis=(0,0,1) if axis==2 else (0,1,0))
 # Short real stitch segments laid on both visible long hems.
 for side in [-1,1]:
  for k in range(19):
   u=-.91+k*.098
   p0=list(fn(u,side*.95));p1=list(fn(u+.033,side*.95));p0[axis]+=sign*.004;p1[axis]+=sign*.004
   tube(prefix+' stitch '+str(side)+' '+str(k),[p0,p1],.00075,2,0,False,5,axis=(0,0,1) if axis==2 else (0,1,0))
# Join authored surfaces and match the original collider silhouette extents.
bpy.ops.object.select_all(action='DESELECT')
for o in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_FoldingCampChair_Authored';o.data.name='FP_FoldingCampChair_Geometry'
mins=[-.24500000476837158,-.2604568898677826,.005968162789940834]
maxs=[.24500000476837158,.23545695841312408,.8510964512825012]
vmin=[min(v.co[k] for v in o.data.vertices) for k in range(3)];vmax=[max(v.co[k] for v in o.data.vertices) for k in range(3)]
print('AUTHORED prefit',vmin,vmax)
for vert in o.data.vertices:
 for k in range(3):vert.co[k]=mins[k]+(vert.co[k]-vmin[k])*(maxs[k]-mins[k])/(vmax[k]-vmin[k])
o.data.update()
bpy.ops.object.modifier_add(type='TRIANGULATE');bpy.ops.object.modifier_apply(modifier=o.modifiers[-1].name)
o.data.calc_loop_triangles()
print('AUTHORED triangles',len(o.data.loop_triangles),'bounds',tuple(min(v.co[i] for v in o.data.vertices) for i in range(3)),tuple(max(v.co[i] for v in o.data.vertices) for i in range(3)),'MATS',[m.name for m in o.data.materials])
bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_NONE',bake_anim=False,path_mode='RELATIVE',embed_textures=False,add_leaf_bones=False,mesh_smooth_type='FACE')
