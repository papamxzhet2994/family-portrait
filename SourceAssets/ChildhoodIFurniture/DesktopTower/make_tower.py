"""Generate aged home desktop computer tower in Blender 4.3.
Front is original +Y, floor Z=0. All parts are authored and static.
The final Blender bounds equal legacy Stage04 DesktopTower.
"""
import bpy, math, sys
from pathlib import Path
from mathutils import Vector
from math import sin,cos,pi,sqrt
ROOT=Path.cwd()
OUT=ROOT/'Assets/_Game/Resources/ChildhoodIFurniture/DesktopTower'
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
parts=[]
MATERIALS=[]
for name,rough,metal in [('FP_DesktopTower_Cloth',.77,0.),('FP_DesktopTower_Hardware',.61,.14)]:
 m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=(.25,.31,.23,1.) if metal==0 else (.13,.14,.12,1.)
 nodes=m.node_tree.nodes;bs=nodes.get('Principled BSDF');bs.inputs['Roughness'].default_value=rough;bs.inputs['Metallic'].default_value=metal
 col=nodes.new('ShaderNodeTexImage');col.image=bpy.data.images.load(str(OUT/'TowerShell.png'),check_existing=True)
 norm=nodes.new('ShaderNodeTexImage');norm.image=bpy.data.images.load(str(OUT/'TowerNormal.png'),check_existing=True);norm.image.colorspace_settings.name='Non-Color'
 nm=nodes.new('ShaderNodeNormalMap');nm.inputs['Strength'].default_value=.48
 m.node_tree.links.new(col.outputs['Color'],bs.inputs['Base Color']);m.node_tree.links.new(norm.outputs['Color'],nm.inputs['Color']);m.node_tree.links.new(nm.outputs['Normal'],bs.inputs['Normal'])
 MATERIALS.append(m)
def mesh(name,verts,faces,cell=0,metal=0,smooth=True,uvaxes=None):
 data=bpy.data.meshes.new('FP_'+name);data.from_pydata(verts,[],faces);data.update()
 o=bpy.data.objects.new('FP_'+name,data);bpy.context.collection.objects.link(o);data.materials.append(MATERIALS[metal]);parts.append(o)
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT');o.select_set(False)
 uv=data.uv_layers.new(name='DesktopTower Atlas')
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
# Early-2000s ATX case, steel chassis and separate molded ABS fascia.
# Coordinates: Blender +Y front, -Y rear, +Z top. This form intentionally
# follows the old narrow tall tower, 3 bays + lower dark intake grille.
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
# Chassis: recessed structural feet and subtly stepped top cap.
rr('Steel chassis',(0),-.004,[(.008,.188,.444,.009),(.017,.201,.452,.009),(.032,.207,.456,.009),(.526,.207,.456,.009),(.541,.198,.448,.008),(.549,.190,.440,.006)],0,1)
rr('Top cap profile',0,-.002,[(.518,.209,.458,.010),(.535,.211,.459,.011),(.545,.201,.451,.010),(.550,.186,.436,.007)],0,1)
# Side metal seams and actual removable steel panels, bevelled.
for sign in [-1,1]:
 sidepanel('Side panel seam '+str(sign),sign,-.007,.275,[(.102,.427,.497,.008),(.104,.427,.497,.008)],1,1)
 sidepanel('Stamp-formed removable panel '+str(sign),sign,-.006,.275,[(.104,.423,.493,.008),(.106,.422,.492,.009),(.1065,.416,.486,.009)],0,1)
 # Long pressed-in longitudinal grip near rear; set below dark perimeter.
 sidepanel('Rear panel handle well '+str(sign),sign,-.182,.465,[(.1063,.051,.035,.012),(.107,.050,.034,.012)],1,1)
 sidepanel('Pressed pull grip '+str(sign),sign,-.181,.465,[(.1073,.042,.025,.009),(.108,.038,.020,.008)],4,1)
 # Rear thermal louver punch pattern is confined to a narrow strip.
 for j in range(12):
  z=.144+j*.014
  sidepanel('Side ventilation slot '+str(sign)+'_'+str(j),sign,-.150,z,[(.1064,.083,.0058,.0027),(.1072,.083,.0058,.0027)],3,1)
  sidepanel('Raised louver lip '+str(sign)+'_'+str(j),sign,-.150,z+.0032,[(.1068,.085,.003,.00135),(.108,.084,.0025,.0011)],4,1)
 # Tiny side panel fasteners are part of enclosure not floating details.
 for z in [.051,.498]:
  disk_profile('Panel screw '+str(sign)+str(z),(sign*.106,-.205,z),(sign,0,0),[(0,.006),(.0015,.006),(.002,.005)],2,1,16)
# Four independent anti-slip feet, same floor envelope as original.
for x in [-.073,.073]:
 for y in [-.178,.180]:
  rr('Rubber support foot '+str(x)+str(y),x,y,[(0,.043,.053,.008),(.003,.047,.056,.008),(.010,.047,.056,.008),(.013,.041,.050,.007)],3,1)
# Main ABS face wraps around front. The top nose is curved, lower intake
# narrower with the inset panels, not a row of separate boxes.
faceplate('Front plastic fascia',0,.274,[(.211,.211,.536,.012),(.227,.211,.536,.012),(.237,.202,.524,.014),(.244,.194,.514,.015)],4)
# Subtle separation line at lower transfer between power area and intake.
faceplate('Lower bezel seam',0,.216,[(.2445,.176,.004,.0015),(.2453,.176,.004,.0015)],1)
# Upper drive cage with open recess and 3 actual bay inserts.
faceplate('Drive cage cavity backing',0,.438,[(.244,.177,.153,.008),(.247,.177,.153,.008)],3,1)
frame('Drive bay surround',0,.438,.246,.258,.190,.160,.010,.169,.138,.0055,1,0)
for i,z in enumerate([.486,.438,.390]):
 faceplate('Drive tray frame '+str(i),0,z,[(.248,.162,.042,.004),(.254,.163,.043,.004),(.259,.159,.039,.004)],1)
 # separate subtly recessed tray with eject indentation, CD/floppy details
 if i==0:
  faceplate('Optical disc tray',-.004,z+.005,[(.259,.145,.024,.0025),(.264,.145,.024,.0025)],2,1)
  faceplate('Optical tray seam',-.004,z+.015,[(.264,.131,.002,.0008),(.265,.131,.002,.0008)],3,1)
  faceplate('Optical eject button',-.061,z-.013,[(.258,.017,.007,.002),(.267,.017,.007,.002)],4)
  faceplate('Optical drive status',.055,z-.013,[(.259,.009,.004,.0014),(.261,.009,.004,.0014)],5)
 elif i==1:
  faceplate('Second optical bay blank',0,z,[(.259,.147,.027,.003),(.263,.145,.026,.003)],2,1)
  faceplate('Second optical seam',0,z+.009,[(.263,.132,.0025,.001),(.264,.132,.0025,.001)],3,1)
  faceplate('Second eject',-.06,z-.009,[(.262,.014,.006,.0017),(.265,.014,.006,.0017)],4)
 else:
  frame('Floppy slot opening',0,z+.004,.258,.266,.140,.019,.0025,.118,.008,.0018,2,1)
  faceplate('Deep floppy slot',0,z+.004,[(.258,.121,.010,.002),(.259,.121,.010,.002)],3,1)
  faceplate('Floppy eject button',.059,z-.009,[(.260,.014,.008,.002),(.2695,.014,.008,.002)],4)
# Power/reset switches retain old offset to +X and height.
disk_profile('Power button dark recess',(.055,.244,.286),(0,1,0),[(.000,.021),(.005,.021),(.008,.019)],1,1,32)
disk_profile('Power button cap',(.055,.251,.286),(0,1,0),[(.0,.0165),(.008,.0175),(.013,.016),(.015,.014)],2,0,32)
# Power icon is a real thin molded broken ring and vertical bar, not a decal.
pts=[(.055+.007*cos(a),.267,.286+.007*sin(a))for a in [math.radians(120+300*i/20) for i in range(21)]]
tube('Power icon ring',pts,.0009,4,0,False,6,axis=(0,1,0))
tube('Power icon stem',[(.055,.267,.288),(.055,.267,.296)],.0009,4,0,False,6,axis=(0,1,0))
# reset and single nonemissive blue-green LEDs (original power position retained).
disk_profile('Reset switch',(-.036,.245,.284),(0,1,0),[(0,.007),(.003,.008),(.005,.007)],2,0,20)
for x,z in [(-.055,.318),(-.035,.318)]:
 faceplate('Status lamp '+str(x),x,z,[(.244,.010,.004,.0015),(.247,.010,.004,.0015)],5)
# Real lower air intake: behind thick molded surround there is dark recess
# with thirteen long horizontal slits / center reinforcing ribs.
faceplate('Intake deep backing',0,.139,[(.244,.159,.124,.012),(.248,.159,.124,.012)],3,1)
frame('Intake opening surround',0,.139,.246,.257,.169,.138,.013,.141,.111,.008,1,0)
for j in range(12):
 z=.088+j*.0092
 faceplate('Horizontal vent rib '+str(j),0,z,[(.250,.142,.0042,.002),(.256,.142,.0042,.002)],2,1)
for x in [-.051,0,.051]:
 faceplate('Vertical intake reinforcement '+str(x),x,.139,[(.250,.004,.111,.0017),(.256,.004,.111,.0017)],2,1)
# Rear closure: rear openings are dark low-profile rather than a second
# front face. Actual power supply fan grille and expansion-cage slots.
for z in [.095,.112,.129,.146,.163,.180]:
 faceplate('Rear expansion slot '+str(z),.021,z,[(-.230,.089,.009,.0015),(-.228,.089,.009,.0015)],3,1)
faceplate('Rear I/O plate',-.049,.255,[(-.230,.065,.110,.002),(-.228,.065,.110,.002)],2,1)
for z in [.23,.253,.276]:
 faceplate('Rear IO socket '+str(z),-.049,z,[(-.231,.041,.012,.002),(-.229,.041,.012,.002)],3,1)
disk_profile('Rear PSU fan aperture',(0,-.229,.450),(0,-1,0),[(0,.062),(.001,.062),(.002,.059)],3,1,32)
for r in [.022,.033,.044,.055]:
 tube('Rear fan grille ring '+str(r),[(r*cos(2*pi*i/32),-.233,.45+r*sin(2*pi*i/32)) for i in range(32)],.0018,2,1,True,6,axis=(0,1,0))
for i in [0,1,2,3]:
 a=i*pi/2
 tube('Rear fan radial grille '+str(i),[(.006*cos(a),-.233,.45+.006*sin(a)),(.062*cos(a),-.233,.45+.062*sin(a))],.002,2,1,False,6,axis=(0,1,0))
# Match exact legacy bounds without changing source FBX or root.
bpy.ops.object.select_all(action='DESELECT')
for ob in parts:ob.select_set(True)
bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_DesktopTower_Authored';o.data.name='FP_DesktopTower_Geometry'
mins=[-.10649999976158142,-.23000000417232513,-3.571221540710212e-08]
maxs=[.10649999976158142,.26950007677078247,.5500000715255737]
vmin=[min(v.co[k] for v in o.data.vertices) for k in range(3)];vmax=[max(v.co[k] for v in o.data.vertices) for k in range(3)]
print('AUTHORED prefit',vmin,vmax)
for vert in o.data.vertices:
 for k in range(3):vert.co[k]=mins[k]+(vert.co[k]-vmin[k])*(maxs[k]-mins[k])/(vmax[k]-vmin[k])
o.data.update()
bpy.ops.object.modifier_add(type='TRIANGULATE');bpy.ops.object.modifier_apply(modifier=o.modifiers[-1].name)
o.data.calc_loop_triangles()
print('AUTHORED triangles',len(o.data.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_NONE',bake_anim=False,path_mode='RELATIVE',embed_textures=False,add_leaf_bones=False,mesh_smooth_type='FACE')
