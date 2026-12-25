"""Generate worn vintage wooden miniature toy piano in Blender 4.3.
Front is original +Y, floor Z=0. All parts are authored and static.
The final Blender bounds equal legacy Stage04 ToyPiano.
"""
import bpy, math, sys
from pathlib import Path
from mathutils import Vector
from math import sin,cos,pi,sqrt
ROOT=Path.cwd()
OUT=ROOT/'Assets/_Game/Resources/ChildhoodIFurniture/ToyPiano'
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
parts=[]
MATERIALS=[]
for name,rough,metal in [('FP_ToyPiano_Cloth',.77,0.),('FP_ToyPiano_Hardware',.61,.14)]:
 m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=(.25,.31,.23,1.) if metal==0 else (.13,.14,.12,1.)
 nodes=m.node_tree.nodes;bs=nodes.get('Principled BSDF');bs.inputs['Roughness'].default_value=rough;bs.inputs['Metallic'].default_value=metal
 col=nodes.new('ShaderNodeTexImage');col.image=bpy.data.images.load(str(OUT/'PianoShell.png'),check_existing=True)
 norm=nodes.new('ShaderNodeTexImage');norm.image=bpy.data.images.load(str(OUT/'PianoNormal.png'),check_existing=True);norm.image.colorspace_settings.name='Non-Color'
 nm=nodes.new('ShaderNodeNormalMap');nm.inputs['Strength'].default_value=.48
 m.node_tree.links.new(col.outputs['Color'],bs.inputs['Base Color']);m.node_tree.links.new(norm.outputs['Color'],nm.inputs['Color']);m.node_tree.links.new(nm.outputs['Normal'],bs.inputs['Normal'])
 MATERIALS.append(m)
def mesh(name,verts,faces,cell=0,metal=0,smooth=True,uvaxes=None):
 data=bpy.data.meshes.new('FP_'+name);data.from_pydata(verts,[],faces);data.update()
 o=bpy.data.objects.new('FP_'+name,data);bpy.context.collection.objects.link(o);data.materials.append(MATERIALS[metal]);parts.append(o)
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT');o.select_set(False)
 uv=data.uv_layers.new(name='ToyPiano Atlas')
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
# Original wooden miniature upright toy piano.
# Coordinates: Blender +Y front, -Y rear, +Z top. This form intentionally
# follows the low and wide legacy piano silhouette.
def faceplate(name,cx,cz,rings,cell,metal=0):
 # Rounded rectangular contour in X/Z, extrusion along front Y.
 v=[];f=[]
 for y,w,h,r in rings:v.extend([(x,y,z) for x,z in rounded(cx,cz,w,h,r)])
 n=len(v)//len(rings)
 for j in range(len(rings)-1):
  for i in range(n):
   a=j*n+i;b=j*n+(i+1)%n;f.append((a,b,b+n,a+n))
 f.extend([tuple(reversed(range(n))),tuple(range((len(rings)-1)*n,len(rings)*n))])
 return mesh(name,v,f,cell,metal)
def frame(name,cx,cz,y0,y1,w,h,r,wi,hi,ri,cell,metal=0):
 v=[];f=[]
 for y,a,b,c in [(y0,w,h,r),(y1,w,h,r),(y1,wi,hi,ri),(y0,wi,hi,ri)]:
  v.extend([(x,y,z) for x,z in rounded(cx,cz,a,b,c)])
 n=len(v)//4
 for j in range(4):
  for i in range(n):
   a=j*n+i;b=j*n+(i+1)%n;f.append((a,b,((j+1)%4)*n+(i+1)%n,((j+1)%4)*n+i))
 return mesh(name,v,f,cell,metal)
def sidepanel(name,sign,cy,cz,rings,cell,metal=1):
 v=[];f=[]
 for x,w,h,r in rings:v.extend([(sign*x,y,z) for y,z in rounded(cy,cz,w,h,r)])
 n=len(v)//len(rings)
 for j in range(len(rings)-1):
  for i in range(n):
   a=j*n+i;b=j*n+(i+1)%n;f.append((a,b,b+n,a+n))
 f.extend([tuple(reversed(range(n))),tuple(range((len(rings)-1)*n,len(rings)*n))])
 return mesh(name,v,f,cell,metal)
# Base: old piano was a flat-bottom two-tier cabinet. Keep the same resting
# contact plane, broad width and shallow keyboard rather than adding legs.
rr('Flat wooden underside',0,0,[(0,.382,.207,.013),(.003,.396,.216,.013),(.010,.400,.220,.013),(.014,.400,.220,.012)],1)
# Molded base step and apron with a slight antique bow toward the front.
rr('Rounded base molding',0,0,[(.014,.395,.216,.012),(.021,.401,.219,.015),(.030,.396,.217,.015),(.034,.390,.211,.014)],0)
rr('Lower shaped wood cabinet',0,-.002,[(.034,.389,.211,.014),(.043,.393,.215,.014),(.092,.393,.213,.015),(.108,.389,.206,.014),(.117,.382,.196,.011)],0)
# Front apron surface uses a thin wooden recessed panel with shaped moldings.
faceplate('Apron recessed shadow seam',0,.067,[(.104,.356,.072,.013),(.108,.356,.072,.013)],1)
frame('Apron profiled blue lip',0,.067,.107,.115,.356,.072,.013,.342,.058,.009,0)
faceplate('Apron wooden panel',0,.067,[(.108,.343,.059,.009),(.112,.341,.057,.009),(.114,.334,.050,.007)],2)
# Keyboard well with front lip and actual gaps between individual keys.
rr('Deep keyboard tray',0,.048,[(.106,.371,.102,.008),(.113,.373,.104,.008),(.116,.373,.104,.008)],1)
# Rear upright body: shoulders roll inward at top, and lid slightly overhangs.
rr('Rear shaped wooden sounding case',0,-.058,[(.112,.390,.115,.011),(.126,.400,.120,.013),(.173,.399,.120,.014),(.197,.391,.113,.015),(.207,.383,.109,.015)],0)
rr('Rounded hinged top lid',0,-.059,[(.199,.391,.115,.015),(.205,.410,.120,.016),(.212,.409,.119,.016),(.2185,.385,.105,.015)],0)
# Rear-front inset fallboard, darker grain through aged paint and real beveled frame.
faceplate('Fallboard recess',0,.167,[(.000,.356,.062,.010),(.006,.356,.062,.010)],1)
frame('Fallboard shaped border',0,.167,.005,.012,.365,.071,.011,.348,.056,.008,0)
faceplate('Inner painted fallboard',0,.167,[(.006,.348,.056,.008),(.0095,.346,.054,.007),(.0105,.342,.050,.006)],2)
# Subtle central maker's plate on a traditional toy (unbranded ornamental).
faceplate('Old brass maker badge',0,.179,[(.011,.052,.014,.003),(.0128,.052,.014,.003),(.0134,.048,.011,.002)],6,1)
for x in [-.019,.019]:
 disk_profile('Tiny badge pin '+str(x),(x,.0134,.179),(0,1,0),[(0,.002),(.0006,.002),(.001,.0017)],1,1,12)
# Escutcheon embossing, a simple original shallow line rather than a logo.
tube('Badge horizontal emboss', [(-.011,.014,.179),(.011,.014,.179)],.00075,1,1,False,6,axis=(0,1,0))
# Side cheeks have actual curved top silhouettes; they cradle the keyboard
# and look like the wooden carcass of a small upright, not collision blocks.
def cheek(sign):
 # Cross section in Y/Z with curved transition from raised rear upright to key front.
 outline=[(-.113,.019),(.086,.019),(.104,.025),(.110,.034),(.108,.107),(.099,.127),(.090,.136),(.078,.140),(.063,.140),(.043,.145),(.025,.177),(.006,.201),(-.012,.209),(-.100,.211),(-.115,.199)]
 v=[];f=[];n=len(outline)
 # bevel by inset silhouette on outer sides, preserving soft wooden edges
 for x,scale in [(sign*.189,.91),(sign*.193,1.),(sign*.200,1.),(sign*.204,.92)]:
  for y,z in outline:v.append((x,(y+.003)*scale-.003,(z-.112)*scale+.112))
 for j in range(3):
  for i in range(n):
   a=j*n+i;b=j*n+(i+1)%n;f.append((a,b,b+n,a+n))
 f.extend([tuple(reversed(range(n))),tuple(range(3*n,4*n))])
 mesh('Sculpted wooden cheek '+str(sign),v,f,0,0)
cheek(-1);cheek(1)
# Fine edge scuffs are restrained, no random extra objects or broken keys.
# Keyboard dimensions match the legacy 12 whites + 8 black keys. Updated
# position pattern corresponds to conventional chromatic keyboard, and
# no key shape repeats exactly: offsets and bevels differ subtly.
pitch=.031
start=-.172
for i in range(12):
 x=start+i*pitch;zoff=.0007*sin(i*1.52)+.00035*cos(i*4.8)
 # actual rounded/tapered key cap with a scooped leading edge.
 rr('Ivory white key '+str(i),x,.0505,[(.115+zoff,.0255,.088,.0025),(.118+zoff,.0273,.095,.0035),(.127+zoff,.0273,.095,.0035),(.131+zoff,.0248,.091,.003)],3)
# Pattern maintains eight black keys, removed legacy hanging accidental on edge.
for i in [0,1,3,4,5,7,8,10]:
 x=start+(10.5-i)*pitch
 zoff=.0005*sin(i*2.7)
 rr('Dark raised black key '+str(i),x,.025,[(.127+zoff,.016,.051,.0026),(.131+zoff,.016,.054,.0026),(.144+zoff,.014,.052,.0026),(.1475+zoff,.0128,.047,.0024)],4)
# Long, lightly worn front key slip runs under noses, leaving gaps visible.
faceplate('Key-slip rounded front rail',0,.112,[(.098,.375,.010,.003),(.104,.375,.010,.003),(.108,.368,.008,.003)],0)
# Back of toy: narrow resonance slots under lid, genuine openings dark inset.
faceplate('Rear sounding aperture shadow',0,.167,[(-.119,.230,.041,.006),(-.117,.230,.041,.006)],1)
frame('Rear aperture border',0,.167,-.121,-.118,.245,.051,.006,.225,.037,.005,0)
for i in range(12):
 x=(i-5.5)*.019
 faceplate('Rear resonance grille rib '+str(i),x,.167,[(-.120,.005,.036,.002),(-.116,.005,.036,.002)],2)
# Lid pin hinge fasteners, no moving or gameplay components.
for x in [-.144,.144]:
 faceplate('Rear piano hinge '+str(x),x,.201,[(-.121,.036,.014,.003),(-.118,.036,.014,.003)],6,1)
 disk_profile('Rear hinge pin '+str(x),(x,-.121,.201),(0,-1,0),[(0,.0025),(.001,.0025)],1,1,12)
# Exact source envelope on reimport (legacy flat bottom, support at .2185).
bpy.ops.object.select_all(action='DESELECT')
for ob in parts:ob.select_set(True)
bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_ToyPiano_Authored';o.data.name='FP_ToyPiano_Geometry'
mins=[-.20499999821186066,-.12099997699260712,-1.616173328500281e-08]
maxs=[.20499999821186066,.11000001430511475,.218500018119812]
vmin=[min(v.co[k] for v in o.data.vertices) for k in range(3)];vmax=[max(v.co[k] for v in o.data.vertices) for k in range(3)]
print('AUTHORED prefit',vmin,vmax)
for vert in o.data.vertices:
 for k in range(3):vert.co[k]=mins[k]+(vert.co[k]-vmin[k])*(maxs[k]-mins[k])/(vmax[k]-vmin[k])
o.data.update()
bpy.ops.object.modifier_add(type='TRIANGULATE');bpy.ops.object.modifier_apply(modifier=o.modifiers[-1].name)
o.data.calc_loop_triangles()
print('AUTHORED triangles',len(o.data.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_NONE',bake_anim=False,path_mode='RELATIVE',embed_textures=False,add_leaf_bones=False,mesh_smooth_type='FACE')
