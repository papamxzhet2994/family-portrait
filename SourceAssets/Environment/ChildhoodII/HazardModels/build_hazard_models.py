import bpy,sys,math,random,json,struct,hashlib,numpy as np
from pathlib import Path
from mathutils import Vector
from math import sin,cos,pi,sqrt
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
rng=np.random.default_rng(92173); N=384; Y,X=np.mgrid[0:N,0:N].astype(float)/N
# tactile materials: aged oak, ivory ceramic, cloth, dull Bakelite, copper/brass and oxidised glass.
spec={
 'Walnut':((.245,.117,.055),.65,'wood'), 'Oak':((.44,.25,.115),.72,'wood'), 'SplitWood':((.51,.34,.19),.93,'wood'),
 'Soot':((.065,.070,.062),.85,'rubber'), 'Bakelite':((.105,.075,.047),.38,'rubber'), 'Ivory':((.65,.53,.35),.47,'ceramic'),
 'Copper':((.59,.24,.080),.45,'metal'), 'Brass':((.51,.33,.15),.47,'metal'), 'Steel':((.24,.27,.25),.61,'metal'),
 'BlueGlass':((.13,.29,.32),.21,'glass'), 'SilverGlass':((.31,.45,.44),.17,'glass'), 'DarkGlass':((.075,.13,.115),.25,'glass'),
 'RustRed':((.46,.17,.10),.72,'paint'), 'FadedTeal':((.15,.35,.30),.81,'paint'), 'Canvas':((.43,.30,.18),.9,'cloth'),
 'RedFelt':((.47,.15,.12),.91,'cloth'), 'Stuffing':((.66,.56,.42),.96,'cloth'), 'Paper':((.62,.49,.28),.95,'cloth'),
}
mat={}; material_specs={}
for name,(rgb,rough,kind) in spec.items():
 n=rng.normal(0,1,(N,N)); broad=np.sin(X*17+np.sin(Y*5)*3)*np.sin(Y*12+X*3)
 if kind=='wood':
  grain=np.sin((X+np.sin(Y*19)*.015+np.sin(Y*8)*.04)*2*pi*22)
  h=.5+.16*grain+.075*np.sin((X+np.sin(Y*27)*.011)*2*pi*51)+.035*n+.028*broad
  value=.79+.23*h+.07*grain+.06*n+.10*broad+.045*np.sin(Y*18+np.sin(X*14)*3)
 elif kind=='cloth':
  h=.5+.08*np.sin(X*2*pi*78)*np.sin(Y*2*pi*91)+.045*n+.04*broad;value=.81+.18*h+.06*n+.12*broad
 elif kind=='glass':
  h=.5+.015*n+.020*broad; value=.88+.16*h+.025*n+.06*broad
 elif kind=='metal':
  h=.5+.045*n+.05*np.sin(Y*35+X*.9)+.018*broad;value=.81+.20*h+.05*n+.12*broad
 else:
  h=.5+.05*n+.055*broad+.025*np.sin(X*72+Y*58);value=.86+.17*h+.05*n+.075*broad
 # Sparse worn specks at material scale, not decorative stickers.
 if kind in ('paint','metal','ceramic'):
  abrasion=(np.sin(X*113+np.sin(Y*77)*2)*np.sin(Y*87-X*13)>.978)
  value=np.where(abrasion,value*1.14,value);h=np.where(abrasion,h-.035,h)
 value=np.clip(value,.60,1.20); c=np.ones((N,N,4));c[:,:,:3]=np.clip(value[:,:,None]*np.array(rgb)[None,None,:],0,1)
 tex=bpy.data.images.new('Hazard_'+name+'_Albedo',N,N,alpha=True);tex.pixels.foreach_set(c.astype(np.float32).ravel());tex.filepath_raw=str(out/(tex.name+'.png'));tex.file_format='PNG';tex.save()
 dx=np.roll(h,-1,axis=1)-np.roll(h,1,axis=1);dy=np.roll(h,-1,axis=0)-np.roll(h,1,axis=0)
 nor=np.stack((-dx*.65,-dy*.65,np.ones_like(h)),axis=2);nor=nor/np.linalg.norm(nor,axis=2)[:,:,None];nor=np.concatenate((nor*.5+.5,np.ones((N,N,1))),axis=2)
 normal=bpy.data.images.new('Hazard_'+name+'_Normal',N,N,alpha=True);normal.colorspace_settings.name='Non-Color';normal.pixels.foreach_set(nor.astype(np.float32).ravel());normal.filepath_raw=str(out/(normal.name+'.png'));normal.file_format='PNG';normal.save()
 m=bpy.data.materials.new('Hazard_'+name);m.use_nodes=True;m.diffuse_color=(*rgb,1);bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Roughness'].default_value=rough
 metal=.58 if kind=='metal' else .43 if name=='SilverGlass' else 0;bs.inputs['Metallic'].default_value=metal
 bump=.26 if kind=='glass' else .45
 nt=m.node_tree;it=nt.nodes.new('ShaderNodeTexImage');it.image=tex;nt.links.new(it.outputs['Color'],bs.inputs['Base Color'])
 nt2=nt.nodes.new('ShaderNodeTexImage');nt2.image=normal;nm=nt.nodes.new('ShaderNodeNormalMap');nm.inputs['Strength'].default_value=bump;nt.links.new(nt2.outputs['Color'],nm.inputs['Color']);nt.links.new(nm.outputs['Normal'],bs.inputs['Normal'])
 mat[name]=m;material_specs[m.name]={'roughness':rough,'metallic':metal,'normal':bump}

# All shape descriptions use Unity intended raw coordinates: X across, Y upright, -Z front.
def M(p):return Vector((p[0],-p[2],p[1]))
parts={}
def add(o,material,group='Body'):
 o.data.materials.append(mat[material]);parts.setdefault(group,[]).append(o);return o
def select(o):
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
def apply(o,rot=False):
 select(o);bpy.ops.object.transform_apply(location=False,rotation=rot,scale=True)
def box(name,p,d,m,bevel=.012,yaw=0,roll=0,group='Body'):
 bpy.ops.mesh.primitive_cube_add(size=1,location=M(p));o=bpy.context.object;o.name=name;o.dimensions=(d[0],d[2],d[1]);o.rotation_euler=(math.radians(roll),0,-math.radians(yaw));apply(o)
 if bevel>0:
  mod=o.modifiers.new('Worn rounded arris','BEVEL');mod.width=min(bevel,min(d)*.24);mod.segments=3;select(o);bpy.ops.object.modifier_apply(modifier=mod.name)
  mod=o.modifiers.new('Soft corner normals','WEIGHTED_NORMAL');select(o);bpy.ops.object.modifier_apply(modifier=mod.name)
 return add(o,m,group)
def ell(name,p,d,m,group='Body',yaw=0,roll=0):
 bpy.ops.mesh.primitive_uv_sphere_add(segments=24,ring_count=14,location=M(p));o=bpy.context.object;o.name=name;o.scale=(d[0]/2,d[2]/2,d[1]/2);o.rotation_euler.z=-math.radians(yaw);o.rotation_euler.y=math.radians(roll);apply(o)
 for v in o.data.vertices:
  x,y,z=v.co;v.co*=1+.025*sin(x*38+y*26+z*13)+.019*sin(z*45-x*17)
 for poly in o.data.polygons:poly.use_smooth=True
 return add(o,m,group)
def cyl(name,a,b,r,m,group='Body',n=20,r2=None):
 a,b=M(a),M(b);d=b-a
 if d.length<.00001:return
 bpy.ops.mesh.primitive_cone_add(vertices=n,radius1=r,radius2=r if r2 is None else r2,depth=d.length,location=(a+b)*.5)
 o=bpy.context.object;o.name=name;o.rotation_euler=d.to_track_quat('Z','Y').to_euler()
 for f in o.data.polygons:f.use_smooth=len(f.vertices)==4
 return add(o,m,group)
def tube(name,points,r,m,group='Body'):
 c=bpy.data.curves.new(name,'CURVE');c.dimensions='3D';c.resolution_u=1;c.bevel_depth=r;c.resolution_u=1;c.bevel_resolution=3;c.use_fill_caps=True
 s=c.splines.new('POLY');s.points.add(len(points)-1)
 for pt,p in zip(s.points,points):pt.co=(*M(p),1)
 o=bpy.data.objects.new(name,c);bpy.context.collection.objects.link(o);select(o);bpy.ops.object.convert(target='MESH');o=bpy.context.object
 for f in o.data.polygons:f.use_smooth=True
 return add(o,m,group)
def plate(name,poly,zFront,zBack,m,group='Body'):
 # watertight extruded x/y polygon with planar faces
 n=len(poly);vs=[M((x,y,z)) for z in (zFront,zBack) for x,y in poly];fs=[tuple(range(n-1,-1,-1)),tuple(range(n,2*n))]
 fs.extend((i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n));mesh=bpy.data.meshes.new(name);mesh.from_pydata(vs,[],fs);mesh.update();o=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(o);select(o);bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT');return add(o,m,group)
def bolt(p,r=.02,axis='z'):
 a=list(p);b=list(p);idx={'x':0,'y':1,'z':2}[axis];a[idx]-=.009;b[idx]+=.009;cyl('Oxidized slotted screw',a,b,r,'Brass',n=12)
 p0=list(p);p1=list(p);p0[(idx+1)%3]-=r*.68;p1[(idx+1)%3]+=r*.68;tube('Screw slot',(p0,p1),.0025,'Soot')
def knob(x,y,z,r,len=.028,m='Bakelite'):
 cyl('Knurled dial',(x,y,z),(x,y,z-len),r,m,n=24);cyl('Dial brass collar',(x,y,z+.004),(x,y,z-.003),r*1.20,'Brass',n=24);tube('Dial indicator',[(x,y,z-len-.003),(x+r*.62,y+r*.24,z-len-.003)],r*.075,'Ivory')
def coil(center,axis,r,wire,pitch,loops,material='Copper',group='Body'):
 x,y,z=center;pts=[]
 for i in range(loops*24+1):
  a=i*2*pi/24;v=(i/(loops*24)-.5)*pitch*loops
  pts.append((x+v,y+r*cos(a),z+r*sin(a)) if axis=='x' else (x+r*cos(a),y+v,z+r*sin(a)) if axis=='y' else (x+r*cos(a),y+r*sin(a),z+v))
 return tube('Exposed winding',pts,wire,material,group)
def round_screen(cx,cy,w,h,z,bulge,m,group):
 n=48;vs=[]
 for frac,front in [(1,z),(1,z-.012),(.85,z-bulge*.45),(.55,z-bulge*.80),(.24,z-bulge*.96)]:
  for i in range(n):
   a=2*pi*i/n;xx=math.copysign(abs(cos(a))**.45,cos(a));yy=math.copysign(abs(sin(a))**.45,sin(a));vs.append(M((cx+xx*w*.5*frac,cy+yy*h*.5*frac,front)))
 fs=[tuple(range(n-1,-1,-1))]
 for j in range(4):
  for i in range(n):fs.append((j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i))
 fs.append(tuple(range(4*n,5*n)));me=bpy.data.meshes.new('Convex glass');me.from_pydata(vs,[],fs);me.update();o=bpy.data.objects.new(group,me);bpy.context.collection.objects.link(o);select(o);bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
 for f in me.polygons:f.use_smooth=True
 return add(o,m,group)

def cut(o,p,d,yaw=0):
 bpy.ops.mesh.primitive_cube_add(size=1,location=M(p));c=bpy.context.object;c.dimensions=(d[0],d[2],d[1]);c.rotation_euler.z=-math.radians(yaw);apply(c)
 select(o);mod=o.modifiers.new('Broken service aperture','BOOLEAN');mod.operation='DIFFERENCE';mod.solver='EXACT';mod.object=c;bpy.ops.object.modifier_apply(modifier=mod.name);bpy.data.objects.remove(c,do_unlink=True)
def stitches(name,pts,spacing=.035,group='Body'):
 for j in range(len(pts)-1):
  a,b=Vector(pts[j]),Vector(pts[j+1]);steps=max(1,int((b-a).length/spacing))
  for i in range(steps):
   t=(i+.28)/steps;u=(i+.66)/steps;tube(name,[a.lerp(b,t),a.lerp(b,u)],.0038,'Ivory',group)
def wire():
 # A porcelain rail junction with chipped lid, three real woven cable loops and exposed copper fork terminals.
 box('Ceramic insulator base',(0,.047,0),(.35,.085,.29),'Ivory',.014)
 box('Burnt terminal plate',(0,.094,-.008),(.29,.030,.23),'Soot',.008);tube('Cracked ceramic edge',[(-.15,.094,-.105),(-.11,.095,-.074),(-.143,.096,-.045)],.004,'Soot')
 box('Displaced ceramic lid',(-.12,.126,.055),(.13,.035,.28),'Ivory',.008,yaw=-14)
 for k,x in enumerate([-.078,.0,.078]):
  cyl('Brass terminal',(x,.102,-.044),(x,.145,-.044),.026,'Brass',n=16)
  tube('Bare copper fork',[(x-.035,.13,.05),(x,.141,.02),(x,.143,-.04),(x+.032,.13,-.08)],.012,'Copper')
  bolt((x,.15,-.044),.015,'y')
  for side in (-1,1):
   pts=[]
   for j in range(21):
    t=j/20;pts.append((side*(.10+t*.39),.035+.014*sin(t*pi),-.08+k*.082+side*.095*sin(t*pi*1.25+k*.45)*t))
   tube('Cloth insulated lead',pts,.017,'RustRed' if k==1 else 'Soot')
   cap=pts[-1];a=(cap[0],cap[1],cap[2]);b=(cap[0]+side*.035,cap[1]+.016,cap[2]+.015);tube('Frayed copper conductor',[a,b],.008,'Copper')
 for x in (-.16,.16):bolt((x,.087,.10),.017,'y')

def crt():
 cab=box('Moulded Bakelite CRT cabinet',(0,.38,.015),(.90,.65,.64),'Bakelite',.095);cut(cab,(.12,.70,.065),(.51,.27,.39),-5)
 box('Rear vent shell',(0,.38,.29),(.75,.49,.12),'Soot',.035)
 box('Rounded front frame',(0,.38,-.278),(.85,.57,.10),'Walnut',.06)
 box('Inset metal bezel',(-.06,.40,-.335),(.64,.47,.050),'Steel',.035)
 round_screen(-.06,.40,.565,.399,-.366,.029,'BlueGlass','Convex cold glass')
 box('Side control escutcheon',(.33,.41,-.325),(.113,.46,.025),'Soot',.012)
 for y in (.22,.36,.51):knob(.33,y,-.347,.041,.043,'Bakelite')
 for k in range(8):
  box('Recessed rear vent slot',(-.266+k*.076,.43,.356),(.033,.26,.008),'Ivory',.006)
 for x in (-.31,.31):
  box('Rubber isolation feet',(x,.034,.15),(.14,.065,.30),'Soot',.012)
  bolt((x,.62,-.185),.014,'y')
 # A pulled top seam exposes copper degaussing coil and a broken insulated lead.
 box('Exposed cavity floor',(.12,.59,.065),(.48,.025,.36),'Soot',.008,yaw=-5);box('Raised hinged service cover',(-.15,.699,.12),(.30,.020,.41),'FadedTeal',.008,yaw=-10,roll=13);tube('Bent cover hinge',[(-.30,.699,-.07),(-.32,.725,.02),(-.31,.699,.16)],.014,'Steel')
 coil((.16,.65,.07),'x',.055,.009,.025,7)
 tube('Exposed top lead',[(.20,.69,.19),(.30,.75,.22),(.38,.72,.10)],.012,'RustRed')

def furniture(variant):
 if variant=='armoire':
  w,h,d=1.03,1.61,.64;box('Warped plank back',(0,.81,.27),(w*.92,h*.89,.075),'Oak',.014)
  for s in (-1,1):
   box('Raised damaged side',(s*w*.458,.8,0),(.075,h*.9,d*.91),'Walnut',.014,yaw=s*2.7)
   box('Heavy side stile',(s*.46,.82,-.29),(.09,h*.93,.09),'Walnut',.018)
   box('Split plinth foot',(s*.38,.075,.15),(.15,.15,.42),'Walnut',.014)
  box('Split upper crown left',(-.263,1.54,.006),(w*.48,.105,d),'Walnut',.019,yaw=1.5);box('Split upper crown right',(.264,1.52,-.006),(w*.49,.105,d),'Oak',.019,yaw=-1.5,roll=-3);tube('Fracture across top',[(-.027,1.594,-.28),(-.006,1.594,-.10),(-.019,1.592,.10),(.019,1.59,.28)],.004,'Soot');box('Collapsed inner shelf',(0,.65,.06),(w*.83,.045,d*.68),'SplitWood',.008,roll=7)
  box('Lower kick plate',(0,.16,-.25),(.96,.11,.08),'Walnut',.012)
  for s in (-1,1):
   yaw=s*19;cx=s*.25;z=-.33 if s<0 else -.22
   box('Off-axis panel door',(cx,.85,z),(.46,1.28,.071),'Oak',.018,yaw=yaw)
   for yy in (.52,1.18):box('Raised inset panel',(cx,yy,z-.048),(.32,.44,.027),'Walnut',.012,yaw=yaw)
   tube('Split veneer grain',[(cx-.07,.82,z-.079),(cx-.04,.71,z-.079),(cx+.01,.62,z-.079),(cx+.035,.55,z-.075)],.0035,'SplitWood')
   x=cx-s*.11;tube('Bent brass handle',[(x,.74,z-.06),(x,.80,z-.11),(x,.89,z-.055)],.014,'Brass')
   for yy in (.36,1.32):box('Loose hinge plate',(cx+s*.20,yy,z-.048),(.065,.085,.016),'Brass',.006,yaw=yaw)
  for i in range(3):plate('Exposed fractured end grain',[(-.52+i*.03,.25),(-.49+i*.035,.35),(-.46+i*.03,.22)],-.322,-.257,'SplitWood')
 else:
  w=.55;h=1.68;d=.40
  box('Tall uneven clock case',(0,.80,0),(.53,1.52,.38),'Walnut',.025)
  box('Broken carved crown',(0,1.60,.01),(.60,.105,.43),'Oak',.018);tube('Clock crown dark fissure',[(-.21,1.657,-.10),(-.08,1.657,-.067),(.012,1.655,.01),(.02,1.654,.20)],.005,'Soot');plate('Hanging glass fragment',[(-.16,.90),(-.14,1.06),(-.04,.99),(-.10,.86)],-.258,-.243,'DarkGlass')
  box('Foot plinth',(0,.055,0),(.61,.11,.45),'Walnut',.024)
  box('Open pendulum recess',(0,.68,-.204),(.36,.79,.026),'Soot',.018)
  for s in (-1,1):box('Loose pendulum frame rail',(s*.19,.68,-.23),(.047,.83,.035),'Oak',.008)
  cyl('Pendulum spindle',(.037,1.04,-.24),(-.037,.42,-.26),.018,'Brass')
  cyl('Heavy brass pendulum bob',(-.037,.40,-.223),(-.037,.40,-.278),.105,'Brass')
  cyl('Cracked dial rim',(0,1.285,-.205),(0,1.285,-.247),.162,'Brass')
  cyl('Painted ivory dial',(0,1.285,-.245),(0,1.285,-.259),.140,'Ivory')
  for i in range(12):
   a=2*pi*i/12;cyl('Dial minute notch',(.121*sin(a),1.285+.121*cos(a),-.258),(.121*sin(a),1.285+.121*cos(a),-.263),.012,'Soot',n=8)
  tube('Bent clock hands',[(0,1.285,-.269),(.06,1.32,-.270)],.008,'Soot');tube('Long pointer',[(0,1.285,-.27),(-.04,1.19,-.27)],.008,'Soot')
  for i in range(3):plate('Splintered window edge',[(-.18+i*.033,.36),(-.14+i*.029,.50),(-.12+i*.031,.37)],-.254,-.204,'SplitWood')

def mirror():
 # Delaminated backing and real glass plane with fractured bevels. No false figure or projected texture.
 outline=[(-.315,.06),(.286,.07),(.323,.94),(.258,1.08),(-.28,1.15),(-.342,.76)]
 plate('Torn walnut mirror back',outline,.018,.075,'Walnut')
 glass=[(-.259,.13),(.23,.131),(.268,.92),(.207,1.025),(-.229,1.085),(-.28,.75)]
 # Separate cracked silver panes, offset and separated into real fragments.
 center=(-.071,.535)
 for i in range(len(glass)):
  a=glass[i];b=glass[(i+1)%len(glass)];c=(sum(x[0] for x in (a,b,center))/3,sum(x[1] for x in (a,b,center))/3)
  poly=[(c[0]+(x-c[0])*.988,c[1]+(y-c[1])*.988) for x,y in (center,a,b)]
  plate('Separate cracked silver pane',poly,-.044-(i%3)*.0015,-.018,'SilverGlass' if i%3!=1 else 'BlueGlass','Mirror sliver')
 for i in range(len(outline)):
  a=outline[i];b=outline[(i+1)%len(outline)]
  tube('Carved uneven rim',[(a[0],a[1],-.035),(b[0],b[1],-.035)],.041,'Walnut')
 for i in range(len(glass)):
  a=glass[i];b=glass[(i+1)%len(glass)];tube('Tarnished silver bevel',[(a[0],a[1],-.044),(b[0],b[1],-.044)],.011,'Brass')
 for chain in [[(-.08,.54),(-.02,.68),(.091,.73),(.25,.91)],[(-.08,.54),(-.19,.47),(-.26,.28)],[(-.08,.54),(0,.39),(.17,.18)],[(-.08,.54),(-.12,.75),(-.19,1.054)],[(-.02,.68),(.08,.81),(.17,.8)]]:
  tube('Permanent hairline fracture',[(x,y,-.047) for x,y in chain],.0020,'Soot')
 # Broken mirrored corner actually exposes backing frame.
 plate('Missing silver edge',[(.13,.96),(.22,.91),(.27,.96),(.20,1.025)],-.047,-.021,'Steel')
 for yy in (.23,.92):box('Rear mounting crossbar',(0,yy,.092),(.47,.055,.034),'Oak',.008)
 for x in (-.2,.2):bolt((x,.92,.116),.014,'z')

def toy(variant):
 if variant=='snail':
  ell('Painted tin snail base',(0,.105,0),(.58,.14,.27),'FadedTeal');cyl('Visible wheel axle',(-.18,.072,-.18),(-.18,.072,.18),.022,'Steel');cyl('Visible rear wheel axle',(.16,.072,-.18),(.16,.072,.18),.022,'Steel')
  for x in (-.18,.16):
   for s in (-1,1):
    cyl('Tiny scored tin wheel',(x,.072,s*.11),(x,.072,s*.17),.065,'RustRed',n=24)
    cyl('Brass wheel centre',(x,.072,s*.17),(x,.072,s*.18),.025,'Brass')
  ell('Bent tin neck',(.21,.21,0),(.16,.29,.17),'FadedTeal');ell('Snail painted head',(.26,.33,0),(.20,.15,.17),'Ivory')
  for s in (-1,1):
   tube('Snail feeler',[(.27,.36,s*.05),(.31,.44,s*.059),(.36,.46,s*.08)],.012,'Steel')
   ell('Mottled glass eye',(.34,.465,s*.08),(.054,.055,.055),'Soot')
  shell=ell('Split red snail shell',(-.075,.30,0),(.33,.37,.31),'RustRed','Spiral');cut(shell,(-.09,.30,.15),(.135,.135,.11));ell('Worn black opening',(-.09,.30,.102),(.135,.135,.035),'Soot','Spiral');tube('Shell split solder seam',[(-.235,.29,.03),(-.15,.42,.045),(-.06,.47,.03),(.05,.4,.04)],.0055,'Brass','Spiral')
  for s in (-1,1):
   pts=[]
   for i in range(83):
    t=i/82;a=t*4.3*pi;r=.124*(1-t)+.014;pts.append((-.075+r*cos(a),.30+r*sin(a),s*(.149-.042*(r/.124)**2)))
   tube('Tin shell spiral seam',pts,.010,'Brass','Spiral')
  coil((-.09,.30,.158),'z',.066,.008,.015,4,'Steel','Spiral')
  cyl('Winding spindle',(-.09,.30,.16),(-.09,.30,.23),.019,'Brass','Spiral')
  for x in (-.144,-.036):tube('Winding key wing',[(-.09,.30,.225),(x,.35,.236),(x,.25,.236),(-.09,.30,.225)],.012,'Brass','Spiral')
 else:
  body=ell('Worn stuffed body',(0,.20,0),(.37,.40,.26),'Canvas');cut(body,(0,.23,-.12),(.13,.21,.13));stitches('Ragged sewn side seam',[(-.155,.10,-.01),(-.173,.22,.02),(-.15,.32,.01),(-.08,.40,0)],.022)
  ell('Padded head',(.01,.43,-.008),(.28,.28,.25),'RedFelt');stitches('Head seam',[(-.128,.44,.03),(-.10,.53,.065),(0,.57,.047),(.10,.53,.065),(.145,.43,.028)],.025);ell('Worn forehead patch',(-.083,.516,-.086),(.075,.067,.028),'Canvas')
  ell('Felt ear',(-.105,.58,.008),(.11,.34,.085),'RedFelt',yaw=-8,roll=-17);ell('Torn asymmetric ear',(.10,.55,.015),(.11,.25,.08),'Canvas',yaw=12,roll=27);ell('Inner flattened ear patch',(-.126,.59,-.036),(.051,.21,.019),'Canvas',roll=-17)
  for s in (-1,1):
   ell('Sagging stuffed paw',(s*.19,.22,-.035),(.13,.23,.13),'RedFelt')
   ell('Floor foot',(s*.11,.058,-.065),(.20,.115,.22),'RedFelt')
   ell('Button eye',(s*.05,.48,-.132),(.05,.055,.022),'Soot')
  ell('Folded muzzle',(0,.40,-.128),(.13,.085,.055),'Canvas')
  ell('Nose',(0,.432,-.162),(.045,.033,.026),'RustRed')
  tube('Stitched mouth',[(-.037,.389,-.155),(0,.37,-.163),(.037,.39,-.155)],.006,'Soot')
  box('Torn chest slit',(0,.23,-.067),(.11,.18,.018),'Soot',.012,group='Split seam')
  for i in range(6):ell('Exposed uneven stuffing',(-.033+(i%2)*.054,.165+(i//2)*.067,-.12),(.051,.070,.055),'Stuffing','Split seam',roll=i*12-29)
  for i in range(5):tube('Loose thread',[(.058,.16+i*.029,-.158),(.018,.173+i*.029,-.192),(-.053,.17+i*.029,-.16)],.0045,'Ivory','Split seam')
  coil((0,.24,-.14),'y',.036,.006,.023,6,'Steel','Split seam');stitches('Torn diagonal chest stitches',[(-.071,.12,-.115),(-.084,.24,-.124),(-.058,.34,-.112)],.027,'Split seam')

def moving(variant):
 if variant=='chair':
  for i in range(3):box('Separated seat plank',(-.186+i*.186,.56+i*.003,0),(.177,.10,.53),'Oak' if i!=1 else 'Walnut',.024,yaw=i*2-2)
  for s in (-1,1):
   for t in (-1,1):
    a=(s*.193,.52,t*.193);b=(s*.24,.045,t*.23);cyl('Tapered bent leg',b,a,.037,'Walnut',n=16,r2=.049)
   cyl('Loose side stretcher',(s*.21,.22,-.21),(s*.19,.24,.21),.024,'Oak',n=12)
  cyl('Bent front stretcher',(-.21,.25,-.21),(.23,.21,-.19),.027,'Walnut',n=12)
  for s in (-1,1):
   cyl('Fractured back support',(s*.21,.55,.215),(s*.24,.89 if s<0 else .75,.25),.041,'Walnut',n=12,r2=.028)
   p=(s*.24,.89 if s<0 else .75,.25);cyl('Bare splinter end',p,(p[0]+.021,p[1]+.064,p[2]-.01),.019,'SplitWood',n=8,r2=.002)
  for x in (-.10,.10):tube('Seat dark hairline',[(x,.614,-.18),(x+.018,.614,0),(x-.008,.615,.19)],.0025,'Soot')
 else:
  box('Nightstand carcass',(0,.43,.03),(.67,.69,.47),'Walnut',.027)
  box('Worn tabletop',(0,.80,0),(.74,.085,.55),'Oak',.024)
  box('Open dark drawer cavity',(0,.43,-.221),(.56,.48,.030),'Soot',.016)
  for s in (-1,1):
   box('Front visible stile',(s*.295,.43,-.245),(.065,.60,.05),'Oak',.010)
   for t in (-1,1):cyl('Crooked foot',(s*.27,.045,t*.18),(s*.25,.115,t*.18),.045,'Walnut',n=16)
  box('Upper inset drawer front',(0,.59,-.267),(.52,.18,.055),'Oak',.012)
  box('Sagging lower drawer box',(.07,.31,-.34),(.49,.17,.34),'Walnut',.014,yaw=-11,roll=-7)
  box('Loose drawer face',(.07,.315,-.50),(.54,.18,.060),'Oak',.015,yaw=-11,roll=-7)
  for y,z,x in [(.59,-.31,0),(.31,-.545,.07)]:
   tube('Bent brass drawer pull',[(x-.09,y,z),(x-.055,y-.012,z-.032),(x+.055,y-.012,z-.032),(x+.09,y,z)],.013,'Brass')
  for s in (-1,1):bolt((s*.25,.75,-.292),.014,'z')

def explosive(variant):
 if variant=='receiver':
  cab=box('Walnut radio shell',(0,.225,.02),(.99,.42,.46),'Walnut',.048);cut(cab,(.13,.442,.025),(.54,.26,.28),-4)
  box('Dark front receiver grille',(0,.24,-.232),(.91,.34,.03),'Bakelite',.02)
  for i in range(12):
   x=-.397+i*.046;box('Brass grille rib',(x,.242,-.254),(.018,.245,.023),'Brass',.004)
  box('Recessed tuning glass',(.297,.30,-.254),(.31,.116,.024),'DarkGlass',.009)
  for i in range(7):
   x=.18+i*.036;box('Faded frequency scale tick',(x,.322,-.270),(.009,.039,.005),'Ivory',.002)
  for x in (.20,.37):knob(x,.155,-.266,.048,.042)
  box('Real recessed service opening floor',(.13,.326,.025),(.52,.025,.265),'Soot',.009,yaw=-4)
  box('Loose top hatch',(-.27,.47,.065),(.38,.025,.32),'Walnut',.01,yaw=-8,roll=8)
  coil((.13,.410,.085),'x',.060,.009,.025,7)
  for x in (.12,.31):
   cyl('Old radio valve',(x,.45,-.03),(x,.55,-.03),.037,'Glass' if 'Glass' in mat else 'BlueGlass')
   cyl('Valve metal cap',(x,.54,-.03),(x,.565,-.03),.026,'Brass')
  tube('Unsecured power lead',[(-.37,.455,.12),(-.30,.53,.15),(-.14,.52,.06),(.02,.48,.10)],.013,'RustRed')
 else:
  box('Chipped enamel meter body',(0,.52,0),(.47,1.00,.24),'FadedTeal',.036)
  box('Dark indicator panel',(0,.57,-.139),(.38,.78,.035),'Bakelite',.018)
  for i,y in enumerate((.31,.56,.80)):
   cyl('Brass oxidized bezel',(0,y,-.151),(0,y,-.181),.113,'Brass')
   cyl('Old meter glass',(0,y,-.18),(0,y,-.193),.091,'BlueGlass' if i!=2 else 'RustRed')
   for j in range(5):
    ang=(j-2)*.5;x=.065*sin(ang);yy=y+.065*cos(ang);tube('Indicator scale',[(x,yy,-.20),(x*.8,y+(yy-y)*.8,-.20)],.005,'Ivory')
   tube('Bent indicator needle',[(0,y,-.201),(.047,y+.047,-.201)],.006,'Copper')
  box('Open lower service compartment',(0,.09,-.13),(.36,.145,.05),'Soot',.008)
  coil((0,.13,-.173),'x',.03,.007,.023,7)
  tube('Loose cable',( (.11,.105,-.18),(.19,.04,-.22),(.08,.008,-.25),(-.14,.012,-.24)),.017,'Soot')

# Source variants correspond one-for-one to unchanged HazardModels table.
variants=[
 ('WireJunction','Signal bundle',wire,(.83,.07,.29)),
 ('FaultCRT','Rounded CRT with mute dial',crt,(.91,.73,.68)),
 ('FallingArmoire','Wonky armoire',lambda:furniture('armoire'),(1.08,1.31,.53)),
 ('PendulumCabinet','Tall pendulum cabinet',lambda:furniture('pendulum'),(.53,1.65,.43)),
 ('FracturedMirror','Wall mirror splinter',mirror,(.48,1.12,.15)),
 ('WindupSnail','Toy wind-up snail',lambda:toy('snail'),(.65,.49,.35)),
 ('SplitToy','Soft toy loop',lambda:toy('soft'),(.46,.70,.34)),
 ('SlidingChair','Chair without back',lambda:moving('chair'),(.67,.97,.72)),
 ('SlidingNightstand','Hollow nightstand',lambda:moving('nightstand'),(.91,.97,.72)),
 ('FaultReceiver','Long tuning receiver',lambda:explosive('receiver'),(.63,.30,.28)),
 ('SequenceMeter','Hall sequence meter',lambda:explosive('meter'),(.36,.73,.20))
]
def U(p): return (p[0],p[2],-p[1])
def combine(objs, name):
 bpy.ops.object.select_all(action='DESELECT')
 for o in objs:o.select_set(True)
 bpy.context.view_layer.objects.active=objs[0]
 bpy.ops.object.join();o=bpy.context.object;o.name=name
 bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
 return o

def serialize(o,filename,child):
 m=o.data;m.calc_loop_triangles();m.calc_tangents(uvmap=m.uv_layers.active.name)
 verts=[];indices=[[] for material in m.materials];cache={};skipped=0;bad=0;normal_opposes=0
 for tri in m.loop_triangles:
  if tri.area<1e-12:skipped+=1;continue
  ix=[]
  for li in tri.loops:
   loop=m.loops[li];co=U(m.vertices[loop.vertex_index].co);n=Vector(U(m.corner_normals[li].vector)).normalized();t=Vector(U(loop.tangent))
   if t.length<.5:
    t=n.cross(Vector((1,0,0)) if abs(n.x)<.8 else Vector((0,1,0))).normalized();bad+=1
   else:t.normalize()
   sign=loop.bitangent_sign if loop.bitangent_sign in (-1,1) else 1
   uv=m.uv_layers.active.data[li].uv
   k=tuple(float(x) for x in (*co,*n,*t,sign,*uv))
   assert all(math.isfinite(x) for x in k)
   j=cache.setdefault(k,len(verts))
   if j==len(verts):verts.append(k)
   ix.append(j)
  a,b,c=(Vector(verts[j][:3]) for j in ix)
  assert (b-a).cross(c-a).dot(Vector(U(tri.normal)))>0
  avg=sum((Vector(verts[j][3:6]) for j in ix),Vector())
  if (b-a).cross(c-a).dot(avg)<-1e-9:normal_opposes+=1
  indices[tri.material_index].extend(ix)
 keep=[i for i,x in enumerate(indices) if x];slots=[m.materials[i].name for i in keep];indices=[indices[i] for i in keep]
 bpath=out/(filename+'.bin')
 with bpath.open('wb') as f:
  f.write(b'FPH1');f.write(struct.pack('<II',len(verts),len(indices)))
  for v in verts:f.write(struct.pack('<12f',*v))
  for ix in indices:f.write(struct.pack('<I',len(ix)));f.write(struct.pack('<%dI'%len(ix),*ix))
 mn=[min(v[i] for v in verts) for i in range(3)];mx=[max(v[i] for v in verts) for i in range(3)]
 return dict(id=filename,child=child,vertices=len(verts),triangles=sum(len(x)//3 for x in indices),slots=slots,min=mn,max=mx,removed_zero_faces=skipped,tangent_fallback=bad,smooth_corner_normal_opposes_face=normal_opposes,sha256=hashlib.sha256(bpath.read_bytes()).hexdigest())

models=[];preview=[]
for id,source,fn,game_size in variants:
 parts.clear();fn();obs=[]
 for child,objs in parts.items():
  o=combine(objs,id+'_'+child.replace(' ','_'));obs.append((child,o))
 raw=[v.co.copy() for child,o in obs for v in o.data.vertices];low=Vector(tuple(min(v[i] for v in raw) for i in range(3)));high=Vector(tuple(max(v[i] for v in raw) for i in range(3)));size=high-low
 assert min(size)>.01
 center=(low+high)*.5
 rows=[];collection=bpy.data.collections.new(id);bpy.context.scene.collection.children.link(collection)
 for child,o in obs:
  for v in o.data.vertices:
   v.co=((v.co.x-center.x)/size.x,(v.co.y-center.y)/size.y,(v.co.z-low.z)/size.z)
  o.data.update();select(o);bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False)
  if not o.data.uv_layers:o.data.uv_layers.new(name='SurfaceUV')
  bpy.ops.uv.smart_project(angle_limit=math.radians(67),island_margin=.006);bpy.ops.mesh.select_all(action="SELECT");bpy.ops.mesh.quads_convert_to_tris(quad_method="BEAUTY",ngon_method="BEAUTY")
  bpy.ops.object.mode_set(mode='OBJECT')
  # UV split normals from actual source geometry; no baked studio lighting.
  for old in list(o.users_collection):old.objects.unlink(o)
  collection.objects.link(o)
  rows.append(serialize(o,id+'_'+child.replace(' ','_'),child))
 assert all(abs(min(r['min'][i] for r in rows)-(-.5 if i!=1 else 0))<.00001 and abs(max(r['max'][i] for r in rows)-(.5 if i!=1 else 1))<.00001 for i in range(3))
 bpy.ops.object.select_all(action='DESELECT')
 for child,o in obs:o.select_set(True)
 bpy.context.view_layer.objects.active=obs[0][1]
 bpy.ops.export_scene.fbx(filepath=str(out/(id+'.fbx')),use_selection=True,axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,bake_anim=False,object_types={'MESH'},use_mesh_modifiers=True,path_mode='RELATIVE')
 models.append(dict(id=id,source=source,parts=rows,triangles=sum(r['triangles'] for r in rows),game_size=game_size,source_size=[size.x,size.z,size.y],fbx_sha256=hashlib.sha256((out/(id+'.fbx')).read_bytes()).hexdigest()))
 preview.append((id,source,obs,game_size,Vector((size.x,size.y,size.z))))
 print('MODEL',id,'triangles',models[-1]['triangles'],'parts',len(rows),flush=True)
(out/'native_manifest.json').write_text(json.dumps({'models':models,'materials':[dict(name=k,**v) for k,v in material_specs.items()]},indent=2))
# Save exact authoring geometry and packed source maps, without stage lights.
bpy.ops.file.pack_all();bpy.ops.wm.save_as_mainfile(filepath=str(out/'HazardModels.blend'))
# Three real viewport-style contact sheets: front and game-like rear angle, actual meshes scaled per-source.
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.device='CPU';scene.cycles.samples=8;scene.cycles.use_denoising=True
scene.render.threads_mode='FIXED';scene.render.threads=2;scene.render.resolution_x=1250;scene.render.resolution_y=860;scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new('Studio');scene.world.color=(.10,.11,.12)
def aim(o,target):o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
def area(name,loc,energy,color,size):
 d=bpy.data.lights.new(name,'AREA');d.energy=energy;d.color=color;d.shape='DISK';d.size=size;o=bpy.data.objects.new(name,d);scene.collection.objects.link(o);o.location=loc;aim(o,(0,0,.4))
area('Window',(-3,4,5),580,(1,.80,.62),4)
area('Cool fill',(5,-3,4),380,(.58,.78,1),3.7)
area('Back edge',(0,-5,5),390,(.75,.85,1),3)
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.015));floor=bpy.context.object;floor.name='Studio support';fm=bpy.data.materials.new('Matte graphite studio');fm.use_nodes=True;fm.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(.105,.115,.118,1);floor.data.materials.append(fm)
camd=bpy.data.cameras.new('Preview camera');cam=bpy.data.objects.new('Preview camera',camd);scene.collection.objects.link(cam);scene.camera=cam;camd.type='ORTHO'
for page,group in enumerate([preview[:4],preview[4:8],preview[8:]]):
 for _,_,obs,_,_ in preview:
  for _,o in obs:o.hide_render=True
 for i,(id,source,obs,game_size,ss) in enumerate(group):
  # Keep original shape ratio in close-up sheet: all rows equally readable.
  sx,sy,sz=ss;fac=1.15/max(sx,sy,sz);coords=[(-.86,-.72),(.86,-.72),(-.86,.72),(.86,.72)]
  px,py=coords[i]
  for child,o in obs:
   o.hide_render=False;o.location=(px,py,0);o.scale=(sx*fac,sy*fac,sz*fac);o.rotation_euler.z=math.radians(-18)
 cam.location=(.05,5.2,6.65);aim(cam,(0,0,.35));camd.ortho_scale=4.2
 scene.render.filepath=str(out/f'Hazards_set_{page+1}_front52.png');bpy.ops.render.render(write_still=True)
 # Opposite direction, unchanged actual geometry, top/back exposed.
 cam.location=(.05,-5.2,6.65);aim(cam,(0,0,.35));scene.render.filepath=str(out/f'Hazards_set_{page+1}_back52.png');bpy.ops.render.render(write_still=True)
print('COMPLETE: 11 authored source variants, 11 FBX exports, '+str(sum(len(x['parts']) for x in models))+' native visual parts')
