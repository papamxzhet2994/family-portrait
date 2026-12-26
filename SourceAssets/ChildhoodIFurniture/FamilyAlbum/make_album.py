"""Generate worn family photograph album in Blender 4.3.
Front is original +Y, floor Z=0. All parts are authored and static.
The final Blender bounds equal legacy Stage04 FamilyAlbum.
"""
import bpy, math, sys
from pathlib import Path
from mathutils import Vector
from math import sin,cos,pi,sqrt
ROOT=Path.cwd()
OUT=ROOT/'Assets/_Game/Resources/ChildhoodIFurniture/FamilyAlbum'
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
parts=[]
MATERIALS=[]
for name,rough,metal in [('FP_FamilyAlbum_Cloth',.77,0.),('FP_FamilyAlbum_Hardware',.61,.14)]:
 m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=(.25,.31,.23,1.) if metal==0 else (.13,.14,.12,1.)
 nodes=m.node_tree.nodes;bs=nodes.get('Principled BSDF');bs.inputs['Roughness'].default_value=rough;bs.inputs['Metallic'].default_value=metal
 col=nodes.new('ShaderNodeTexImage');col.image=bpy.data.images.load(str(OUT/'AlbumShell.png'),check_existing=True)
 norm=nodes.new('ShaderNodeTexImage');norm.image=bpy.data.images.load(str(OUT/'AlbumNormal.png'),check_existing=True);norm.image.colorspace_settings.name='Non-Color'
 nm=nodes.new('ShaderNodeNormalMap');nm.inputs['Strength'].default_value=.48
 m.node_tree.links.new(col.outputs['Color'],bs.inputs['Base Color']);m.node_tree.links.new(norm.outputs['Color'],nm.inputs['Color']);m.node_tree.links.new(nm.outputs['Normal'],bs.inputs['Normal'])
 MATERIALS.append(m)
def uvcell(u,v,cell):
 # Atlas 2x2 large quadrants: original print cover (0), exact legacy
 # FamilyA (1), FamilyB (2); right-hand lower quadrant small swatches.
 if cell<3: return ((cell%2+.035+.93*u)/2,(cell//2+.035+.93*v)/2)
 # cell 3..6: linen, page paper, layered edges, paper mount hardware.
 q=cell-3
 return (.5+(q%2+.03+.94*u)*.25,.5+(q//2+.03+.94*v)*.25)
def mesh(name,verts,faces,cell=0,metal=0,smooth=True,uvaxes=None):
 data=bpy.data.meshes.new('FP_'+name);data.from_pydata(verts,[],faces);data.update()
 o=bpy.data.objects.new('FP_'+name,data);bpy.context.collection.objects.link(o);data.materials.append(MATERIALS[metal]);parts.append(o)
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT');o.select_set(False)
 uv=data.uv_layers.new(name='FamilyAlbum Atlas')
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
def rounded(cx,cy,w,d,r,seg=6):
 r=min(r,w*.499,d*.499);p=[]
 for a,x,y in [(0,cx+w/2-r,cy+d/2-r),(90,cx-w/2+r,cy+d/2-r),(180,cx-w/2+r,cy-d/2+r),(270,cx+w/2-r,cy-d/2+r)]:
  for i in range(seg):
   t=math.radians(a+i*90/(seg-1));p.append((x+r*cos(t),y+r*sin(t)))
 return p
def board(name,cx,cy,rings,cell,metal=0):
 v=[];f=[]
 for z,w,d,r in rings:v.extend([(x,y,z) for x,y in rounded(cx,cy,w,d,r)])
 n=len(v)//len(rings)
 for j in range(len(rings)-1):
  for i in range(n):
   a=j*n+i;b=j*n+(i+1)%n;f.append((a,b,b+n,a+n))
 f.extend([tuple(reversed(range(n))),tuple(range((len(rings)-1)*n,len(rings)*n))])
 return mesh(name,v,f,cell,metal)
# Photo patch with actual paper thickness and readable (non-mirrored)
# picture UV orientation in the original +Y front, -Y picture top.
def print_sheet(name,cx,cy,width,depth,zfunction,cell,nx=16,ny=14,thick=.0014,roll=.0008):
 v=[];f=[]
 for side in [-1,1]:
  for j in range(ny+1):
   t=j/ny
   for i in range(nx+1):
    u=i/nx
    x=cx+(u-.5)*width;y=cy+(t-.5)*depth
    # Slightly turned corner and subtle paper warp.
    lift=roll*max(0,.27-u)**2/.27**2*max(0,t-.65)**2/.35**2
    z=zfunction(x,y)+lift+side*thick/2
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
 o=mesh(name,v,f,4,0)
 uv=o.data.uv_layers.active
 for p in o.data.polygons:
  front=all(o.data.loops[li].vertex_index>=n for li in p.loop_indices)
  for li in p.loop_indices:
   idx=o.data.loops[li].vertex_index%n
   i=idx%(nx+1);j=idx//(nx+1)
   uv.data[li].uv=uvcell(1-i/nx,1-j/ny,cell if front else 4)
 return o
def signature_stack(cx,cy,w,d,z0,z1):
 board('Compressed page edge block',cx,cy,[(z0,w-.007,d-.008,.005),(z0+.004,w,d,.005),(z1-.004,w,d,.005),(z1,w-.003,d-.004,.005)],5)
 for i in range(7):
  z=z0+.004+i*(z1-z0-.007)/7
  a=.0007*sin(i*1.7)
  board('Individual exposed page signature '+str(cx)+' '+str(i),cx+(.0006*cos(i)),cy+a,[(z,w+.0016+.0011*sin(i*2),d+.0015+.0008*sin(i*1.6),.004),(z+.0007,w+.0016+.0011*sin(i*2),d+.0015+.0008*sin(i*1.6),.004)],4)
def closed():
 # Bottom and top cloth boards, page volume with visible layered leaves,
 # rolled spine at original +X side (viewer's left).
 board('Lower fabric covered board',0,0,[(-.00108,.334,.254,.005),(.002,.340,.260,.006),(.008,.340,.260,.006),(.010,.334,.254,.005)],3)
 signature_stack(-.004,0,.319,.244,.009,.045)
 board('Top aged cloth covered board',0,0,[(.043,.335,.255,.005),(.046,.340,.260,.006),(.052,.336,.257,.006),(.053,.331,.250,.005)],3)
 # Spine fully wraps board; slightly arched profile along y and rolled outer x.
 v=[];f=[];n=24
 for y in [-.130,-.126,.126,.130]:
  for i in range(n):
   a=2*pi*i/n;v.append((.160+.0142*cos(a),y,.026+.0265*sin(a)))
 for j in range(3):
  for i in range(n):
   a=j*n+i;b=j*n+(i+1)%n;f.append((a,b,b+n,a+n))
 f.extend([tuple(reversed(range(n))),tuple(range(3*n,4*n))])
 mesh('Rolled fabric binding spine',v,f,3,0)
 tube('Pressed top spine crease',[(.140,-.124,.052),(.140,-.06,.0525),(.140,.06,.052),(.140,.124,.052)],.00125,6,0,False,6,axis=(1,0,0))
 # Family motif remains large and clearly visible. Modern approved
 # childhood FamilyPrint from the shared game's own assets on cover.
 print_sheet('Mounted cover family print',-.007,-.001,.274,.197,lambda x,y:.0532,0,nx=18,ny=16,thick=.0012,roll=.0004)
 # restrained sewn binding along the spine, tiny stitches rather than
 # ornamental scatter or HUD-like graphic embellishments.
 for j in range(17):
  y=-.110+j*.0135
  tube('Spine linen stitch '+str(j),[(.148,y,.0527),(.148,y+.004,.0527)],.00055,6,0,False,5,axis=(0,0,1))
def open_album():
 # Two cloth-covered boards, central open spine and actual page stacks.
 for s in [-1,1]:
  board('Open fabric covered board '+str(s),s*.123,0,[(.0005,.235,.273,.007),(.003,.244,.283,.007),(.013,.244,.283,.007),(.016,.237,.275,.007)],3)
 # center spine volume, soft fabric on inside gutter.
 board('Open center binding cloth',0,0,[(.0005,.030,.273,.006),(.008,.037,.277,.006),(.024,.031,.270,.005),(.029,.020,.262,.004)],3)
 for s in [-1,1]:
  cx=s*.119
  signature_stack(cx,0,.221,.256,.015,.039)
  def surface(x,y,s=s):
   u=(abs(x)-.008)/.225
   u=min(1,max(0,u))
   # Broad bowed paper above the leaf block, low open gutter toward spine.
   return .0435+.0055*sin(pi*u)+.0016*(1-u)+.0007*sin(y*25+x*5)
  print_sheet('Open bent album page '+str(s),cx,0,.221,.256,surface,4,nx=22,ny=20,thick=.0012,roll=.0008)
  # Exactly legacy FamilyA on viewer-left (+X) and FamilyB on
  # viewer-right (-X), retaining original atlas photos and their order.
  photo_cell=1 if s==1 else 2
  ww=.158 if s==1 else .173;dd=.107 if s==1 else .113
  py=-.003 if s==1 else .002
  print_sheet('Original mounted photograph '+str(s),cx,py,ww,dd,lambda x,y:surface(x,y)+.0023,photo_cell,nx=16,ny=12,thick=.0018,roll=.0011)
  # Quiet caption strip following the old label shape; no invented words.
  print_sheet('Faded album caption strip '+str(s),cx,.078,.093 if s==1 else .068,.017,lambda x,y:surface(x,y)+.001,6,nx=6,ny=3,thick=.0012,roll=0)
  # Legacy four real corner mounts on FamilyB photograph only.
  if s==-1:
   for sx in [-1,1]:
    for sy in [-1,1]:
     x0=cx+sx*(ww/2-.002);y0=py+sy*(dd/2-.002)
     coords=[(x0,y0),(x0-sx*.021,y0),(x0,y0-sy*.021)]
     v=[(x,y,surface(x,y)+z)for z in [.0032,.005]for x,y in coords]
     f=[(0,1,2),(3,5,4),(0,3,4,1),(1,4,5,2),(2,5,3,0)]
     mesh('Paper photograph corner mount '+str(sx)+str(sy),v,f,6,0)
 # Visible center thread binding, low and understated.
 tube('Open linen gutter seam',[(0,-.116,.031),(0,-.058,.031),(0,0,.031),(0,.058,.031),(0,.116,.031)],.0015,6,0,False,8,axis=(0,0,1))
def export(name,mins,maxs):
 bpy.ops.object.select_all(action='DESELECT')
 for ob in parts:ob.select_set(True)
 bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_FamilyAlbum_Authored' if name=='Model' else 'FP_FamilyAlbum_OpenAuthored';o.data.name=o.name+'_Geometry'
 vmin=[min(v.co[k] for v in o.data.vertices) for k in range(3)];vmax=[max(v.co[k] for v in o.data.vertices) for k in range(3)]
 print('AUTHORED prefit',name,vmin,vmax)
 for vert in o.data.vertices:
  for k in range(3):vert.co[k]=mins[k]+(vert.co[k]-vmin[k])*(maxs[k]-mins[k])/(vmax[k]-vmin[k])
 o.data.update()
 bpy.ops.object.modifier_add(type='TRIANGULATE');bpy.ops.object.modifier_apply(modifier=o.modifiers[-1].name)
 o.data.calc_loop_triangles()
 print('AUTHORED triangles',name,len(o.data.loop_triangles))
 bpy.ops.export_scene.fbx(filepath=str(OUT/(name+'.fbx')),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_NONE',bake_anim=False,path_mode='RELATIVE',embed_textures=False,add_leaf_bones=False,mesh_smooth_type='FACE')
 bpy.ops.object.delete();parts.clear()
closed()
export('Model',[-.17000000178813934,-.12999999523162842,-.0010800206800922751],[.17419999837875366,.1300000101327896,.05400002375245094])
open_album()
export('Open',[-.24500000476837158,-.14149999618530273,.0004999773227609694],[.24500000476837158,.14149999618530273,.05650000646710396])
