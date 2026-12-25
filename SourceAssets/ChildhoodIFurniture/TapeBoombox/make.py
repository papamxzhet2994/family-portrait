"""Portable late-1990s cassette stereo: molded ABS, two real loudspeaker grilles, mechanical transport."""
import bpy,sys,math,bmesh
from mathutils import Vector
from pathlib import Path
out=Path(sys.argv[-1]);bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_TapeBoombox');parts=[]
def finish(o,zone,bevel=0,seg=2):
 bpy.context.view_layer.objects.active=o;o.select_set(True)
 if bevel:
  mod=o.modifiers.new('molded bevel','BEVEL');mod.width=bevel;mod.segments=seg;mod.limit_method='ANGLE';mod.angle_limit=.25;bpy.ops.object.modifier_apply(modifier=mod.name)
 for p in o.data.polygons:p.use_smooth=True
 mod=o.modifiers.new('weighted normals','WEIGHTED_NORMAL');mod.keep_sharp=True;bpy.ops.object.modifier_apply(modifier=mod.name)
 o.data.materials.append(mat);o.select_set(False);parts.append((o,zone));return o
def mesh(name,v,f,zone):
 m=bpy.data.meshes.new(name);m.from_pydata(v,[],f);m.update()
 bm=bmesh.new();bm.from_mesh(m);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(m);bm.free()
 o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o);return finish(o,zone)
def box(name,lo,hi,zone,bevel=.004,seg=2):
 bpy.ops.mesh.primitive_cube_add(size=1,location=tuple((a+b)/2 for a,b in zip(lo,hi)))
 o=bpy.context.object;o.name=name;o.dimensions=tuple(b-a for a,b in zip(lo,hi))
 bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 return finish(o,zone,min(bevel,.24*min(b-a for a,b in zip(lo,hi))),seg)
def outline(hx,hz,r,cx,cz):
 v=[]
 for sx,sz,start in [(1,1,0),(-1,1,90),(-1,-1,180),(1,-1,270)]:
  for j in range(7):
   a=math.radians(start+90*j/6)
   v.append((cx+sx*(hx-r)+r*math.cos(a),cz+sz*(hz-r)+r*math.sin(a)))
 return v
def loft(name,rings,zone):
 # y,hx,hz,r,cx,cz
 v=[(x,y,z) for y,hx,hz,r,cx,cz in rings for x,z in outline(hx,hz,r,cx,cz)]
 n=28;f=[tuple(range(n-1,-1,-1)),tuple(range(len(v)-n,len(v)))]
 for j in range(len(rings)-1):
  for i in range(n):f.append((j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i))
 return mesh(name,v,f,zone)
# Slightly convex sculpted ABS rear body and contrasting satin molded front housing.
# The continuous flat bottom carries the same old .012m datum.
loft('contoured rear ABS case',[(-.089,.289,.132,.029,0,.166),(-.082,.302,.145,.030,0,.166),(-.061,.314,.154,.032,0,.166),
                                (.036,.315,.154,.032,0,.166),(.065,.312,.151,.031,0,.166),(.081,.302,.142,.030,0,.166)],0)
loft('rounded silver fascia',[(.065,.305,.149,.030,0,.166),(.082,.311,.151,.033,0,.166),(.092,.303,.145,.032,0,.166),(.096,.291,.136,.029,0,.166)],1)
# discreet molded rubber foot pads, base support exactly z=.012; no decorative loose props.
for sx in (-1,1):
 box('shallow integral base skid',(sx*.21-.060,-.055,.012),(sx*.21+.060,.058,.018),2,.001)
# Both speakers have real circular annular frame and recessed black acoustical mesh with visible opening rows.
def ring(name,profile,zone,cx,cz,n=40):
 v=[(cx+r*math.cos(k*math.tau/n),y,cz+r*math.sin(k*math.tau/n)) for r,y in profile for k in range(n)]
 f=[(j*n+k,j*n+(k+1)%n,((j+1)%len(profile))*n+(k+1)%n,((j+1)%len(profile))*n+k) for j in range(len(profile)) for k in range(n)]
 return mesh(name,v,f,zone)
def disc(name,r,y0,y1,cx,cz,zone,n=32):
 bpy.ops.mesh.primitive_cylinder_add(vertices=n,radius=r,depth=y1-y0,rotation=(math.pi/2,0,0),location=(cx,(y0+y1)/2,cz))
 return finish(bpy.context.object,zone,min(.001,.2*(y1-y0)))
for sx in (-1,1):
 x=.201*sx;z=.160
 ring('thick embossed speaker surround',[(.081,.087),(.093,.092),(.097,.098),(.097,.104),(.094,.109),(.089,.112),(.083,.112),(.079,.108),(.079,.092)],2,x,z)
 ring('pewter outer speaker trim',[(.095,.098),(.098,.099),(.099,.104),(.096,.107),(.095,.106)],1,x,z)
 disc('recessed acoustical black cloth',.080,.094,.099,x,z,3)
 # Physical curved grille ribs. Open slots show dark fabric beyond.
 for k in range(-6,7):
  h=k*.0111
  half=math.sqrt(max(.0,.079**2-(abs(h)+.0024)**2))
  box('formed grille rib',(x-half,.104,z+h-.0024),(x+half,.111,z+h+.0024),2,.0012,1)
 # small circular silver dust-cap glimpse behind grille
 disc('speaker recessed central diaphragm',.023,.0992,.102,x,z,3,n=32)
# Cassette compartment central, deeply framed and slightly protruding.
loft('raised tape compartment frame',[(.090,.090,.071,.011,0,.161),(.103,.091,.072,.012,0,.161),(.114,.086,.068,.011,0,.161)],2)
loft('smoked cassette door',[(.112,.083,.061,.009,0,.161),(.119,.082,.060,.009,0,.161),(.123,.078,.057,.008,0,.161)],0)
loft('clear tinted cassette window',[(.122,.062,.032,.006,0,.165),(.126,.061,.031,.006,0,.165),(.130,.058,.028,.005,0,.165)],4)
# Cassette reels are visible through the smooth tinted window texture, not raised above glass.
# Cassette door finger notch and small printed mechanical badge on its lower panel.
box('cassette latch thumb notch',(-.024,.121,.108),(.024,.125,.116),2,.002)
box('small cassette label inlay',(-.048,.121,.207),(.048,.124,.218),1,.001)
box('cassette label plate',(-.045,.123,.209),(.045,.125,.216),5,.0004)
# Radio tuner set into upper center face; strip (distinct from the cassette window).
loft('recessed analog tuner black bezel',[(.092,.088,.024,.005,0,.269),(.104,.086,.022,.005,0,.269),(.108,.083,.019,.004,0,.269)],2)
box('tuner window',(-.078,.107,.253),(.078,.112,.285),4,.002)
box('tuner dial printed insert',(-.074,.111,.256),(.074,.113,.282),5,.001)
# top transport keys on original line, elevated top profiles, stop/eject, play and search controls.
for i in range(8):
 x=.145-.038*i
 box('mechanical transport key',(x-.012,-.027,.310),(x+.012,-.007,.3305),2,.0025)
 box('brushed key cap',(x-.010,-.026,.328),(x+.010,-.008,.332),1,.001)
# Volume and tuning wheels flank keys; preserve envelope below handle.
for x in (-.242,.242):
 bpy.ops.mesh.primitive_cylinder_add(vertices=28,radius=.022,depth=.009,location=(x,-.008,.320))
 finish(bpy.context.object,2,.001)
 bpy.ops.mesh.primitive_cylinder_add(vertices=28,radius=.017,depth=.003,location=(x,-.008,.325))
 finish(bpy.context.object,1,.0005)
# Shaped fold-down handle, continuous, true hole for grip, rounded rectangular section along U profile.
path=[(-.220,.307),(-.220,.356)]
for j in range(1,9):
 a=math.pi-j*math.pi/16;path.append((-.184+.036*math.cos(a),.395+.036*math.sin(a)))
# above left shoulder, gently arched top
for j in range(1,10):
 t=j/10;path.append((-.184+.368*t,.431+.0015*math.sin(t*math.pi)))
path.append((.184,.431))
for j in range(1,9):
 a=math.pi/2-j*math.pi/16;path.append((.184+.036*math.cos(a),.395+.036*math.sin(a)))
path += [(.220,.356),(.220,.307)]
def handle_mesh(points,n=12):
 v=[]
 for i,(x,z) in enumerate(points):
  a=Vector(points[max(0,i-1)]);b=Vector(points[min(i+1,len(points)-1)]);d=(b-a).normalized();normal=Vector((-d.y,d.x))
  for j in range(n):
   th=j*math.tau/n
   # Superellipse oval flat top grip, physically smooth and slightly squared.
   cs=math.copysign(abs(math.cos(th))**.72,math.cos(th));sn=math.copysign(abs(math.sin(th))**.72,math.sin(th))
   v.append((x+normal.x*.015*cs, .017*sn, z+normal.y*.015*cs))
 f=[tuple(range(n-1,-1,-1)),tuple(range(len(v)-n,len(v)))]
 for k in range(len(points)-1):
  for j in range(n):f.append((k*n+j,k*n+(j+1)%n,(k+1)*n+(j+1)%n,(k+1)*n+j))
 return mesh('continuous molded carrying handle',v,f,0)
handle_mesh(path)
# Visible hinge feet and side screws in handle cradle
for sx in (-1,1):
 box('handle hinge housing',(sx*.220-.021,-.021,.304),(sx*.220+.021,.021,.325),2,.004)
# Affine normalize exactly to prior FBX bound incl handle height & offset foot support.
targetlo=Vector((-.315,-.089,.012));targethi=Vector((.315,.130,.4471190273761749))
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
  for li in p.loop_indices:
   v=o.data.vertices[o.data.loops[li].vertex_index].co
   u,t=[(v[j]-l[j])/max(h[j]-l[j],.000001) for j in axes]
   if zone in (4,5) and p.normal.y>0:u=1-u
   if zone==4: t=.51+.45*t if 'cassette window' in o.name else .03+.42*t
   # label tile subregions, to avoid repeating tuner markings on tiny reel hubs.
   if zone==5:
    if 'tuner dial' in o.name: t=.56+.41*t
    elif 'label plate' in o.name:t=.28+.23*t
    else:t=.03+.18*t
   uv.data[li].uv=((zone%3+.025+.95*u)/3,(zone//3+.025+.95*t)/2)
 o.select_set(True)
bpy.context.view_layer.objects.active=parts[0][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_TapeBoombox_Authored';o.data.name='FPR_TapeBoomboxMesh'
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',object_types={'MESH'},add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
