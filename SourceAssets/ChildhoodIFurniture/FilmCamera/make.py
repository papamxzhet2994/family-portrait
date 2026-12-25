"""Original compact 35 mm rangefinder camera, Blender Z-up +Y-front."""
import bpy,sys,math,bmesh
from mathutils import Vector
from pathlib import Path
out=Path(sys.argv[-1]);bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_FilmCamera');parts=[]
def finish(o,zone,bevel=0):
 bpy.context.view_layer.objects.active=o;o.select_set(True)
 if bevel:
  mod=o.modifiers.new('machined bevel','BEVEL');mod.width=bevel;mod.segments=1 if 'knurl' in o.name else 2;mod.limit_method='ANGLE';mod.angle_limit=.25;bpy.ops.object.modifier_apply(modifier=mod.name)
 for p in o.data.polygons:p.use_smooth=True
 mod=o.modifiers.new('weighted normals','WEIGHTED_NORMAL');mod.keep_sharp=True;bpy.ops.object.modifier_apply(modifier=mod.name)
 o.data.materials.append(mat);o.select_set(False);parts.append((o,zone));return o
def mesh(name,v,f,zone):
 m=bpy.data.meshes.new(name);m.from_pydata(v,[],f);m.update()
 bm=bmesh.new();bm.from_mesh(m);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(m);bm.free()
 o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o);return finish(o,zone)
def box(name,lo,hi,zone,bevel=.001):
 bpy.ops.mesh.primitive_cube_add(size=1,location=tuple((a+b)/2 for a,b in zip(lo,hi)))
 o=bpy.context.object;o.name=name;o.dimensions=tuple(b-a for a,b in zip(lo,hi))
 bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 return finish(o,zone,min(bevel,.24*min(b-a for a,b in zip(lo,hi))))
def rounded_outline(hx,hy,r,cx=0,cy=0):
 v=[]
 for sx,sy,start in [(1,1,0),(-1,1,90),(-1,-1,180),(1,-1,270)]:
  for j in range(7):
   a=math.radians(start+90*j/6)
   v.append((cx+sx*(hx-r)+r*math.cos(a),cy+sy*(hy-r)+r*math.sin(a)))
 return v
def loft(name,rings,zone):
 # z,hx,hy,r,cx,cy
 v=[(x,y,z) for z,hx,hy,r,cx,cy in rings for x,y in rounded_outline(hx,hy,r,cx,cy)]
 n=28;f=[tuple(range(n-1,-1,-1)),tuple(range(len(v)-n,len(v)))]
 for j in range(len(rings)-1):
  for i in range(n):f.append((j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i))
 return mesh(name,v,f,zone)
# Rounded die-cast body, thin darker base shoe, pressed champagne metal top.
loft('contoured black leather body',[(.004,.069,.019,.005,0,0),(.010,.073,.021,.006,0,0),(.017,.073,.022,.006,0,0),(.074,.073,.022,.006,0,0),(.082,.070,.020,.005,0,0),(.087,.068,.019,.004,0,0)],0)
loft('formed steel bottom cover',[(0,.066,.018,.004,0,0),(.0015,.070,.020,.004,0,0),(.004,.072,.022,.006,0,0),(.009,.071,.021,.005,0,0),(.010,.068,.019,.004,0,0)],1)
loft('stamped tapered top cap',[(.080,.069,.020,.004,0,0),(.084,.072,.022,.005,0,-.001),(.100,.072,.022,.005,0,-.001),(.105,.068,.019,.004,0,-.001),(.108,.065,.017,.004,0,0)],1)
# Front grip, molded sloping shoulder and shallow inset back door film chamber.
box('front right embossed handgrip',(.049,.019,.020),(.067,.026,.076),0,.005)
box('back film hatch',(-.057,-.0225,.012),(.055,-.020,.079),0,.003)
box('back latch',(.057,-.023,.040),(.065,-.021,.067),2,.001)
# Lens assembly, genuine continuous annular rings, dark recess, curved optical element.
def ring(name,profile,zone,cx=0,cz=.054,axis='Y',n=40,c_y=0):
 # profile entries (radius, axial depth), forms closed ring cross section.
 v=[]
 for r,d in profile:
  for k in range(n):
   a=math.tau*k/n; x=cx+r*math.cos(a)
   if axis=='Y':v.append((x,d,cz+r*math.sin(a)))
   else:v.append((x,c_y+r*math.sin(a),d))
 f=[]
 for j in range(len(profile)):
  for k in range(n):f.append((j*n+k,j*n+(k+1)%n,((j+1)%len(profile))*n+(k+1)%n,((j+1)%len(profile))*n+k))
 return mesh(name,v,f,zone)
ring('lens mount bright satin metal',[(.028,.018),(.031,.020),(.034,.024),(.034,.0265),(.032,.030),(.026,.030),(.026,.020)],1)
ring('front barrel stepped black',[(.027,.026),(.031,.029),(.031,.037),(.029,.039),(.029,.053),(.027,.059),(.024,.060),(.021,.060),(.021,.026)],2)
ring('front lens rim',[(.023,.057),(.025,.058),(.025,.061),(.023,.063),(.0217,.063),(.021,.061),(.021,.058)],1)
ring('recessed aperture seating',[(.0212,.052),(.0212,.0598),(.0195,.0598),(.0188,.057),(.0188,.052)],2)
# radial optical surface with closed cap mesh, gently convex
def optic(name,r,cy,cx,cz,depth,zone,n=40):
 v=[(cx,cy+depth,cz)]
 for rr in (.25,.51,.76,1):
  y=cy+depth*math.sqrt(max(0,1-rr*rr))
  for j in range(n):
   a=math.tau*j/n;v.append((cx+r*rr*math.cos(a),y,cz+r*rr*math.sin(a)))
 for j in range(n):
  a=math.tau*j/n;v.append((cx+r*math.cos(a),cy-.008,cz+r*math.sin(a)))
 f=[(0,1+j,1+(j+1)%n) for j in range(n)]
 for k in range(4):
  s=1+k*n;t=s+n
  for j in range(n):f.append((s+j,s+(j+1)%n,t+(j+1)%n,t+j))
 f.append(tuple(range(1+4*n,1+5*n)))
 return mesh(name,v,f,zone)
optic('curved coated front glass',.0193,.058,0,.054,.0032,3)
# finely raised focusing splines cut into hand-grip ring (individual physical knurls)
for i in range(24):
 a=math.tau*i/24
 r=.03005
 bpy.ops.mesh.primitive_cube_add(size=1,location=(r*math.cos(a),.045,.054+r*math.sin(a)))
 o=bpy.context.object;o.name='lens grip knurl';o.dimensions=(.0016,.012,.0021);o.rotation_euler[1]=-a
 bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);finish(o,2,.00022)
# viewfinder only upper left, matches legacy. Actual recessed glass, metal lip and dark inset.
box('front finder satin housing',(-.064,.021,.079),(-.036,.025,.097),1,.003)
box('front finder rubber rim',(-.061,.024,.082),(-.039,.028,.094),2,.0025)
box('front finder coated glass',(-.058,.026,.084),(-.042,.0295,.092),3,.0013)
# Small rangefinder secondary aperture and original-era lettering plate
box('rangefinder secondary inset',(-.023,.0215,.086),(-.007,.025,.095),2,.0016)
box('rangefinder dark coated glass',(-.021,.024,.0875),(-.009,.026,.0935),3,.001)
box('small raised brand badge',(.015,.021,.086),(.055,.0238,.097),1,.001)
box('badge inset',(.018,.023,.088),(.052,.0242,.095),4,.0005)
# Real shutter button, rewind knob and winding wheel on top, bounded height .113
def disc(name,x,y,z0,z1,r,zone,n=32):
 bpy.ops.mesh.primitive_cylinder_add(vertices=n,radius=r,depth=z1-z0,location=(x,y,(z0+z1)/2))
 finish(bpy.context.object,zone,min(.0006,.18*(z1-z0)))
disc('rewind knob seat',-.048,0,.105,.108,.011,2)
disc('rewind knob metal',-.048,0,.108,.111,.0094,1)
box('foldable rewind crank',(-.055,-.002,.110),(-.042,.002,.112),2,.0005)
disc('film advance wheel',.049,0,.106,.112,.015,2)
disc('shutter collar',.049,0,.111,.1125,.0067,1)
disc('shutter release',.049,0,.112,.113,.0045,1)
# Back eyepiece and film advance lever, no straps or loose objects
box('back eyepiece surround',(-.060,-.023,.080),(-.040,-.020,.096),2,.002)
box('back eyepiece dark glass',(-.057,-.0229,.083),(-.043,-.021,.093),3,.001)
# Adjust extents exactly to legacy, preserve ground and full lens length.
targetlo=Vector((-.073,-.023,0));targethi=Vector((.073,.063,.113))
allvs=[o.matrix_world@v.co for o,_ in parts for v in o.data.vertices]
lo=Vector([min(v[i] for v in allvs) for i in range(3)]);hi=Vector([max(v[i] for v in allvs) for i in range(3)])
for o,zone in parts:
 M=o.matrix_world.copy()
 for v in o.data.vertices:
  p=M@v.co;v.co=Vector([targetlo[j]+(p[j]-lo[j])*(targethi[j]-targetlo[j])/(hi[j]-lo[j]) for j in range(3)])
 o.matrix_world.identity();o.data.update()
 while o.data.uv_layers:o.data.uv_layers.remove(o.data.uv_layers[0])
 uv=o.data.uv_layers.new(name='Atlas')
 l=[min(v.co[j] for v in o.data.vertices) for j in range(3)];h=[max(v.co[j] for v in o.data.vertices) for j in range(3)]
 for p in o.data.polygons:
  ax=max(range(3),key=lambda j:abs(p.normal[j]))
  axes=([1,2] if ax==0 else [0,2] if ax==1 else [0,1])
  if zone==3:axes=[0,2]
  for li in p.loop_indices:
   v=o.data.vertices[o.data.loops[li].vertex_index].co
   u,t=[(v[j]-l[j])/max(h[j]-l[j],.000001) for j in axes]
   if zone==4 and p.normal.y>0: u=1-u
   uv.data[li].uv=((zone%3+.025+.95*u)/3,(zone//3+.025+.95*t)/2)
 o.select_set(True)
bpy.context.view_layer.objects.active=parts[0][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_FilmCamera_Authored';o.data.name='FPR_FilmCameraMesh'
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',object_types={'MESH'},add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
