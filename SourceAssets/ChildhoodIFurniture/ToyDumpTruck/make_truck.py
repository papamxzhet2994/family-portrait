"""Generate worn vintage child dump truck in Blender 4.3.
Front is original +Y, floor Z=0. All parts are authored and static.
The final Blender bounds equal legacy Stage04 ToyDumpTruck.
"""
import bpy, math, sys
from pathlib import Path
from mathutils import Vector
from math import sin,cos,pi,sqrt
ROOT=Path.cwd()
OUT=ROOT/'Assets/_Game/Resources/ChildhoodIFurniture/ToyDumpTruck'
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
parts=[]
MATERIALS=[]
for name,rough,metal in [('FP_ToyDumpTruck_Cloth',.77,0.),('FP_ToyDumpTruck_Hardware',.61,.14)]:
 m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=(.25,.31,.23,1.) if metal==0 else (.13,.14,.12,1.)
 nodes=m.node_tree.nodes;bs=nodes.get('Principled BSDF');bs.inputs['Roughness'].default_value=rough;bs.inputs['Metallic'].default_value=metal
 col=nodes.new('ShaderNodeTexImage');col.image=bpy.data.images.load(str(OUT/'TruckShell.png'),check_existing=True)
 norm=nodes.new('ShaderNodeTexImage');norm.image=bpy.data.images.load(str(OUT/'TruckNormal.png'),check_existing=True);norm.image.colorspace_settings.name='Non-Color'
 nm=nodes.new('ShaderNodeNormalMap');nm.inputs['Strength'].default_value=.48
 m.node_tree.links.new(col.outputs['Color'],bs.inputs['Base Color']);m.node_tree.links.new(norm.outputs['Color'],nm.inputs['Color']);m.node_tree.links.new(nm.outputs['Normal'],bs.inputs['Normal'])
 MATERIALS.append(m)
def mesh(name,verts,faces,cell=0,metal=0,smooth=True,uvaxes=None):
 data=bpy.data.meshes.new('FP_'+name);data.from_pydata(verts,[],faces);data.update()
 o=bpy.data.objects.new('FP_'+name,data);bpy.context.collection.objects.link(o);data.materials.append(MATERIALS[metal]);parts.append(o)
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT');o.select_set(False)
 uv=data.uv_layers.new(name='ToyDumpTruck Atlas')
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
 r=min(r,w*.499,d*.499)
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
# Original miniature toy dump truck.
# Coordinates: Blender +Y front, -Y rear, +Z top. This form intentionally
# follows the low and wide legacy toy-truck silhouette.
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
# Toy's broad tires and short cab faithfully retain legacy toy proportions:
# wheels 0.13m diameter, wheelbase 0.31m, upright mustard cab and blue tray.
# A compact chassis supports the real hollow bed/axles rather than solid boxes.
rr('Pressed lower steel chassis',0,0,[(.078,.190,.360,.013),(.085,.218,.370,.014),(.114,.230,.369,.014),(.129,.222,.353,.011)],1,1)
rr('Cab platform and rear frame',0,.001,[(.116,.210,.350,.009),(.133,.214,.352,.009),(.142,.198,.336,.009)],1,1)
for x in [-.062,.062]:
 rr('Underframe longitudinal beam '+str(x),x,-.003,[(.064,.024,.319,.005),(.077,.025,.320,.005),(.093,.025,.318,.005)],1,1)
# Individual wheels with actual tire tread, softened shoulders, hub lip and
# original brown-orange metal centers. Axles are separate real cylinders.
for y in [-.160,.150]:
 disk_profile('Solid axle shaft '+str(y),(0,y,.065),(1,0,0),[(-.133,.008),(.133,.008)],2,1,16)
 for sign in [-1,1]:
  center=(sign*.127,y,.065);axis=(sign,0,0)
  disk_profile('Molded rubber tire '+str(sign)+str(y),center,axis,[(-.018,.047),(-.018,.057),(-.012,.063),(-.005,.0645),(.006,.0645),(.012,.062),(.017,.056),(.018,.048),(.016,.039)],3,1,28)
  # Recessed axle hub, contrasting trim, subtle rolled edges.
  disk_profile('Inset pressed wheel hub '+str(sign)+str(y),center,axis,[(.012,.038),(.018,.038),(.021,.034),(.023,.026),(.024,.024)],5,1,24)
  disk_profile('Wheel hub center '+str(sign)+str(y),center,axis,[(.023,.016),(.025,.016),(.026,.013)],2,1,20)
  for j in range(5):
   a=2*pi*j/5
   bolt=(sign*.150,y+.025*cos(a),.065+.025*sin(a))
   disk_profile('Hub rivet '+str(sign)+str(y)+str(j),bolt,axis,[(0,.0034),(.0006,.0034),(.0011,.0028)],1,1,10)
  # Raised toy rubber tread has rounded grooves; no excessive realistic
  # all-terrain tire detail. 16 evenly spaced patches preserve contact.
  for j in range(16):
   a=2*pi*j/16
   # Two rows of molded short blocks along tire tread, staggered across axle.
   for row in [-1,1]:
    aa=a+row*.055;r=.063
    p0=(sign*.127+row*.008,y+r*cos(aa-.058),.065+r*sin(aa-.058))
    p1=(sign*.127+row*.008,y+r*cos(aa+.058),.065+r*sin(aa+.058))
    tube('Tread lug '+str(sign)+str(y)+str(j)+str(row),[p0,p1],.0017,3,1,False,6,axis=(1,0,0))
# Stamped front and rear fenders just above wheels, deliberately modest toy
# moulding delineates cab chassis and dumping frame.
def fender(sign,y):
 v=[];f=[];n=13
 for x,r in [(sign*.093,.073),(sign*.112,.073),(sign*.112,.079),(sign*.093,.079)]:
  for i in range(n):
   a=math.radians(26+i*128/(n-1));v.append((x,y+r*cos(a),.065+r*sin(a)))
 for j in range(4):
  for i in range(n-1):
   a=j*n+i;b=a+1;f.append((a,b,((j+1)%4)*n+i+1,((j+1)%4)*n+i))
 f.extend([tuple(j*n for j in range(4)),tuple(j*n+n-1 for j in range(4))])
 return mesh('Arched wheel fender '+str(sign)+str(y),v,f,1,1)
for s in [-1,1]:
 for y in [-.160,.150]:fender(s,y)
# Sculpted pressed mustard cab. A cab-over toy with gently leaning front
# windshield, rolled roof corners and distinct lower nose; no driver.
rr('Yellow cab lower stamping',0,.132,[(.117,.186,.121,.011),(.131,.201,.128,.014),(.168,.206,.130,.014),(.195,.204,.126,.014),(.206,.195,.120,.012)],0)
rr('Yellow sculpted cabin shell',0,.130,[(.174,.202,.126,.014),(.199,.204,.125,.014),(.233,.197,.115,.014),(.251,.191,.107,.013),(.259,.175,.094,.012)],0)
rr('Rolled yellow roof cap',0,.130,[(.247,.193,.111,.014),(.253,.202,.114,.015),(.259,.193,.109,.013),(.2615,.181,.099,.011)],0)
# Front windshield inset with thicker black rubber seal, separately framed.
faceplate('Windscreen recessed gasket',0,.214,[(.188,.164,.058,.010),(.195,.166,.059,.011)],1,1)
frame('Windshield molded surround',0,.214,.194,.204,.164,.058,.010,.147,.044,.008,1,1)
faceplate('Muted blue windscreen glass',0,.214,[(.196,.148,.045,.009),(.200,.147,.044,.008)],4)
# Front glass is two panes with central metal wiper simplified.
faceplate('Window divider',0,.214,[(.200,.0035,.044,.0014),(.202,.0035,.044,.0014)],1,1)
tube('Driver side miniature wiper',[(-.055,.202,.196),(-.031,.202,.210),(-.011,.202,.214)],.0014,1,1,False,6,axis=(0,1,0))
# Cab face lower grille with real recessed dark backing, ribs and two
# molded round headlight lenses; front bumper tucked into legacy depth.
faceplate('Front grille dark backing',0,.163,[(.195,.111,.034,.006),(.199,.111,.034,.006)],1,1)
frame('Pressed radiator surround',0,.163,.199,.208,.119,.039,.006,.102,.027,.004,2,1)
for j in range(4):
 z=.152+j*.007
 faceplate('Radiator grille slat '+str(j),0,z,[(.202,.103,.0028,.001),(.207,.103,.0028,.001)],2,1)
for x in [-.081,.081]:
 disk_profile('Headlamp pressed rim',(x,.197,.164),(0,1,0),[(0,.013),(.004,.013),(.006,.011)],2,1,24)
 disk_profile('Headlamp aged lens',(x,.202,.164),(0,1,0),[(-.001,.010),(.004,.010),(.005,.0088)],6,0,20)
faceplate('Dark gray front bumper',0,.123,[(.187,.221,.026,.008),(.199,.222,.026,.008),(.209,.220,.023,.007)],1,1)
# Side cab windows are formed as actual trapezoidal inset plates, not blue
# decals. Separate door pressing, small recessed handle, no logos.
def side_window(sign):
 pts=[(.090,.188),(.090,.236),(.165,.235),(.185,.189),(.172,.182),(.101,.182)]  # y,z
 def ring(name,coords,x1,x2,cell,metal=0):
  n=len(coords);v=[(sign*x,y,z) for x in [x1,x2]for y,z in coords];f=[]
  for j in range(n):f.append((j,(j+1)%n,(j+1)%n+n,j+n))
  f.extend([tuple(reversed(range(n))),tuple(range(n,n*2))]);return mesh(name,v,f,cell,metal)
 ring('Side window black molding '+str(sign),pts,.096,.104,1,1)
 cy=sum(y for y,z in pts)/len(pts);cz=sum(z for y,z in pts)/len(pts)
 glass=[(cy+(y-cy)*.87,cz+(z-cz)*.80) for y,z in pts]
 ring('Side window blue insert '+str(sign),glass,.1045,.106,4)
 sidepanel('Door pressed decorative seam '+str(sign),sign,.136,.153,[(.101,.079,.045,.005),(.103,.078,.044,.005)],0)
 sidepanel('Cab door handle '+str(sign),sign,.113,.177,[(.103,.024,.005,.002),(.106,.021,.005,.002)],2,1)
 sidepanel('Lower cab step '+str(sign),sign,.133,.119,[(.105,.050,.011,.003),(.112,.046,.010,.003)],1,1)
side_window(-1);side_window(1)
# Dump bed is a physically hollow pressed-shell container with sloped side
# walls, thick rolled lip and embossed longitudinal reinforcement. Closed
# outer + inner surfaces with no hidden lid over contents.
def shell_bed():
 # bottom outer and inner floor, flared lip, and inward corner rounding.
 v=[];f=[];cy=-.071
 specs=[(.136,.214,.239,.010),(.150,.224,.250,.011),(.239,.239,.254,.010),(.250,.242,.252,.011),(.253,.231,.240,.009),(.243,.217,.227,.008),(.160,.194,.213,.008)]
 for z,w,d,r in specs:
  v.extend([(x,y,z)for x,y in rounded(0,cy,w,d,r)])
 n=len(v)//len(specs)
 for j in range(len(specs)-1):
  for i in range(n):
   a=j*n+i;b=j*n+(i+1)%n;f.append((a,b,b+n,a+n))
 f.extend([tuple(reversed(range(n))),tuple(range((len(specs)-1)*n,len(specs)*n))])
 return mesh('Pressed hollow blue tipping bed',v,f,7,0)
shell_bed()
# Outside ribs and tailgate stamping read from elevated gameplay camera.
for sign in [-1,1]:
 for y in [-.154,-.075,.008]:
  # three gently sloping vertical pressed channels, integrated into shell.
  tube('Bed side stamped rib '+str(sign)+str(y),[(sign*.110,y,.158),(sign*.115,y,.190),(sign*.119,y,.234)],.004,7,0,False,8,axis=(0,1,0))
 for j in [-1,1]:
  tube('Bed rolled rail '+str(sign)+str(j),[(sign*.120,-.183,.246+j*.0015),(sign*.121,-.150,.249+j*.0015),(sign*.121,.014,.249+j*.0015),(sign*.120,.040,.246+j*.0015)],.002,7,0,False,8,axis=(1,0,0))
# Tailgate separate pressed plate, behind rear taper, with miniature hinges.
faceplate('Separate tailgate stamping',0,.204,[(-.198,.219,.090,.007),(-.203,.222,.092,.008),(-.206,.216,.088,.007)],7)
for z in [.183,.224]:
 faceplate('Tailgate horizontal rib '+str(z),0,z,[(-.206,.204,.006,.003),(-.209,.202,.006,.003)],7)
for x in [-.078,.078]:
 disk_profile('Rear tipping bed hinge '+str(x),(x,-.188,.142),(1,0,0),[(-.014,.011),(.014,.011)],2,1,16)
 faceplate('Tailgate latch '+str(x),x,.226,[(-.210,.014,.024,.003),(-.207,.014,.024,.003)],2,1)
# Hidden mechanical detail, with a visible pivot below bed but no behavior.
for x in [-.064,.064]:
 tube('Toy tipping linkage '+str(x),[(x,-.137,.109),(x,-.055,.143),(x,.018,.134)],.006,2,1,False,10,axis=(1,0,0))
# Match exact legacy bounds without changing serialized meshes or gameplay.
bpy.ops.object.select_all(action='DESELECT')
for ob in parts:ob.select_set(True)
bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_ToyDumpTruck_Authored';o.data.name='FP_ToyDumpTruck_Geometry'
mins=[-.15025000274181366,-.22499997913837433,-2.443810309671335e-08]
maxs=[.15025000274181366,.21500001847743988,.2615000009536743]
vmin=[min(v.co[k] for v in o.data.vertices) for k in range(3)];vmax=[max(v.co[k] for v in o.data.vertices) for k in range(3)]
print('AUTHORED prefit',vmin,vmax)
for vert in o.data.vertices:
 for k in range(3):vert.co[k]=mins[k]+(vert.co[k]-vmin[k])*(maxs[k]-mins[k])/(vmax[k]-vmin[k])
o.data.update()
bpy.ops.object.modifier_add(type='TRIANGULATE');bpy.ops.object.modifier_apply(modifier=o.modifiers[-1].name)
o.data.calc_loop_triangles()
print('AUTHORED triangles',len(o.data.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_NONE',bake_anim=False,path_mode='RELATIVE',embed_textures=False,add_leaf_bones=False,mesh_smooth_type='FACE')
