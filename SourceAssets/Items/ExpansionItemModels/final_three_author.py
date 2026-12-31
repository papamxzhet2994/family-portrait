import bpy, math, sys, os, random, json, numpy as np
from mathutils import Vector
from math import sin,cos,pi,sqrt
root=os.path.dirname(__file__)
kind=sys.argv[-1];out=os.path.join(root,kind);os.makedirs(out,exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
def V(x,y,z): return Vector((x,y,z))
X=V(1,0,0);Y=V(0,1,0);Z=V(0,0,1)
FU=V(0,.35,.937).normalized();FT=FU.cross(X)
def B(p):return (p.x,-p.z,p.y)
def rgb(code):return tuple(int(code[i:i+2],16) for i in (0,2,4))
def linear(c):return ((c/255+.055)/1.055)**2.4 if c>10 else c/3294.6
def rgba(c):return tuple(linear(v) for v in c)+(1,)
def tone(c,a):return tuple(min(255,int(v*a)) for v in c)
Black=rgb('19171D');Coal=rgb('36333C');Pewter=rgb('868C8E');Wood=rgb('694738');Brass=rgb('B47D40');Bone=rgb('E1D19D');Oxide=rgb('843225')
oldm={}
def flat(c):
 if c not in oldm:
  m=bpy.data.materials.new('Legacy '+str(c));m.diffuse_color=rgba(c);m.use_nodes=True;p=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED');p.inputs['Base Color'].default_value=m.diffuse_color;p.inputs['Roughness'].default_value=.82;oldm[c]=m
 return oldm[c]
def mesh(name,verts,faces,m,uvs=None,convert=True):
 me=bpy.data.meshes.new(name);me.from_pydata([B(v) for v in verts] if convert else verts,[],faces);me.update();o=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(o);o.data.materials.append(m)
 if uvs:
  layer=me.uv_layers.new()
  for lo in me.loops:layer.data[lo.index].uv=uvs[lo.vertex_index]
 return o
class Old:
 def __init__(self):self.v=[];self.f=[];self.c=[]
 def tri(self,a,b,c,n,col):
  d=(b-a).cross(c-a)
  if d.length_squared<1e-12:return
  if d.dot(n)<0:b,c=c,b
  f=len(self.v);self.v.extend([a,b,c]);self.f.append((f,f+1,f+2));self.c.append(col)
 def face(self,a,b,c,d,n,col):self.tri(a,b,c,n,col);self.tri(a,c,d,n,col)
 def bevel(self,ct,dim,col,chop):
  x,y,z=dim/2;tr=max(.002,min(chop,min(x,z)*.85));bev=min(y*.52,tr*.67)
  E=[V(x-tr,0,z),V(-x+tr,0,z),V(-x,0,z-tr),V(-x,0,-z+tr),V(-x+tr,0,-z),V(x-tr,0,-z),V(x,0,-z+tr),V(x,0,z-tr)]
  for i,a in enumerate(E):
   b=E[(i+1)%8];c=V(a.x*(1-bev/x),0,a.z*(1-bev/z));d=V(b.x*(1-bev/x),0,b.z*(1-bev/z));top=ct+Y*y;bot=ct-Y*y
   A=ct+a+Y*(y-bev);B1=ct+b+Y*(y-bev);C=ct+a-Y*(y-bev);D=ct+b-Y*(y-bev)
   self.face(A,B1,D,C,a+b,tone(col,.98 if i%2==0 else .84));self.face(top+c,top+d,B1,A,a+b+Y,tone(col,1.18));self.face(bot+c,bot+d,D,C,a+b-Y,tone(col,.76));self.tri(top,top+c,top+d,Y,tone(col,1.06));self.tri(bot,bot+c,bot+d,-Y,tone(col,.67))
 def polar(self,u,v,i,n):return u*cos(2*pi*i/n)+v*sin(2*pi*i/n)
 def axes(self,a):
  u=(Z if abs(a.dot(Y))>.9 else Y).cross(a).normalized();return u,a.cross(u)
 def cyl(self,fr,to,r0,r1,n,col):
  axis=(to-fr).normalized();u,v=self.axes(axis)
  for i in range(n):
   a=self.polar(u,v,i,n);b=self.polar(u,v,i+1,n)
   self.face(fr+a*r0,fr+b*r0,to+b*r1,to+a*r1,a+b,tone(col,.83+.17*(i%3)*.5));self.tri(fr,fr+a*r0,fr+b*r0,-axis,tone(col,.72));self.tri(to,to+a*r1,to+b*r1,axis,col)
 def rod(self,a,b,r,n,col):self.cyl(a,b,r,r,n,col)
 def oval(self,c,axis,rx,ry,t,n,col):
  u=X*rx;v=axis.cross(X).normalized()*ry;f=c+axis*t*.5;k=c-axis*t*.5
  for i in range(n):
   a=self.polar(u,v,i,n);b=self.polar(u,v,i+1,n)
   self.tri(f,f+a,f+b,axis,col);self.tri(k,k+a,k+b,-axis,tone(col,.69));self.face(f+a,f+b,k+b,k+a,a+b,tone(col,.76 if i%2==0 else .88))
 def torus(self,c,axis,r,w,n,m,col):
  u,v=self.axes(axis)
  for i in range(n):
   a=self.polar(u,v,i,n);b=self.polar(u,v,i+1,n);A=c+a*r;B1=c+b*r
   for j in range(m):
    C=self.polar(a,axis,j,m);D=self.polar(a,axis,j+1,m);E=self.polar(b,axis,j,m);F=self.polar(b,axis,j+1,m)
    self.face(A+C*w,B1+E*w,B1+F*w,A+D*w,C+D+E+F,tone(col,.78+.074*j))
 def finish(self):
  o=mesh('Legacy exact source reconstruction',self.v,self.f,flat(self.c[0]))
  slots={self.c[0]:0}
  for poly,c in zip(o.data.polygons,self.c):
   if c not in slots:slots[c]=len(slots);o.data.materials.append(flat(c))
   poly.material_index=slots[c]
  return o
def material(name,col,rough=.7,metal=0,style='clay'):
 m=bpy.data.materials.new(name);m.diffuse_color=rgba(rgb(col));m.use_nodes=True;n=m.node_tree.nodes;p=next(x for x in n if x.type=='BSDF_PRINCIPLED');p.inputs['Base Color'].default_value=m.diffuse_color;p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metal
 N=384;yy,xx=np.mgrid[0:1:N*1j,0:1:N*1j];r=np.random.default_rng(len(name)*131);grain=r.random((N,N))-.5
 drift=.11*np.sin((xx*3+yy*4)*pi)+.08*np.sin((xx*7-yy*2)*pi)*np.cos(yy*4*pi)
 wear=drift+.08*grain
 if style=='wood':wear+=.065*np.sin((xx*51+.4*np.sin(yy*17)+.18*np.sin(yy*51))*2*pi)
 if style=='cloth':wear+=.08*np.sin(xx*2*pi*67)*np.sin(yy*2*pi*68)
 if style=='metal':wear+=.09*grain+.018*np.sin(xx*154+yy*12)
 if style=='glass':
  edge=np.minimum.reduce([xx,yy,1-xx,1-yy]);wear=-(np.clip((.026-edge+.009*np.sin(xx*41+yy*49))*16,0,.5))+.025*grain
 value=np.clip(.96+wear,.54,1.16);arr=np.ones((N,N,4),np.float32);arr[:,:,:3]=np.array(m.diffuse_color[:3])[None,None,:]*value[:,:,None]
 im=bpy.data.images.new(name,N,N,alpha=False);im.pixels.foreach_set(arr.ravel());im.filepath_raw=os.path.join(out,name+'_BaseColor.png');im.file_format='PNG';im.save();im.pack()
 t=n.new('ShaderNodeTexImage');t.image=im;m.node_tree.links.new(t.outputs['Color'],p.inputs['Base Color'])
 return m
def loft(name,centers,radii,m,sides=20,twist=0,wobble=.02):
 C=[Vector(c) for c in centers];verts=[];uv=[]
 for i,c in enumerate(C):
  axis=(C[min(len(C)-1,i+1)]-C[max(0,i-1)]).normalized();a=(X-(axis.dot(X))*axis).normalized() if abs(axis.dot(X))<.96 else (Z-axis.dot(Z)*axis).normalized();b=axis.cross(a).normalized()
  for j in range(sides):
   t=2*pi*j/sides+twist*i;w=1+wobble*sin(3*t+.9*i)
   verts.append(c+w*(a*cos(t)*radii[i][0]+b*sin(t)*radii[i][1]));uv.append((j/sides,i/max(1,len(C)-1)))
 f=[tuple(reversed(range(sides)))]
 for i in range(len(C)-1):
  for j in range(sides):f.append((i*sides+j,i*sides+(j+1)%sides,(i+1)*sides+(j+1)%sides,(i+1)*sides+j))
 f.append(tuple(range((len(C)-1)*sides,len(C)*sides)));o=mesh(name,verts,f,m,uv)
 for p in o.data.polygons:p.use_smooth=len(p.vertices)==4
 return o
def curve(name,path,r,m,closed=False):
 c=bpy.data.curves.new(name,'CURVE');c.dimensions='3D';c.resolution_u=1;c.bevel_depth=r;c.bevel_resolution=1
 s=c.splines.new('POLY');s.points.add(len(path)-1)
 for p,co in zip(s.points,path):p.co=(*B(Vector(co)),1)
 s.use_cyclic_u=closed;o=bpy.data.objects.new(name,c);bpy.context.collection.objects.link(o);o.data.materials.append(m);return o
def ring(name,c,axis,profile,m,N=36,wobble=.012):
 c=Vector(c);n=Vector(axis).normalized();u=X if abs(n.dot(X))<.001 else (X-n*n.dot(X)).normalized();v=n.cross(u);verts=[];uv=[]
 for i,(rx,ry,h) in enumerate(profile):
  for j in range(N):
   a=2*pi*j/N;w=1+wobble*sin(3*a+.5*i)
   verts.append(c+n*h+(u*rx*cos(a)+v*ry*sin(a))*w);uv.append((j/N,i/(len(profile)-1)))
 faces=[(i*N+j,i*N+(j+1)%N,(i+1)*N+(j+1)%N,(i+1)*N+j) for i in range(len(profile)-1) for j in range(N)]
 if name=='Oval actual glass pane':faces=[tuple(reversed(f)) for f in faces]
 o=mesh(name,verts,faces,m,uv)
 for p in o.data.polygons:p.use_smooth=True
 return o
def sphere(name,c,dim,m):
 bpy.ops.mesh.primitive_uv_sphere_add(segments=16,ring_count=10,location=B(Vector(c)));o=bpy.context.object;o.name=name;o.scale=(dim[0],dim[2],dim[1]);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);o.data.materials.append(m)
 for p in o.data.polygons:p.use_smooth=True
 return o


def old_box(f,ct,dim,col):
 x,y,z=dim/2
 corners=[ct+V(a*x,b*y,c*z) for a,b,c in [(-1,-1,-1),(1,-1,-1),(1,1,-1),(-1,1,-1),(-1,-1,1),(1,-1,1),(1,1,1),(-1,1,1)]]
 for ids,n in [((0,3,2,1),-Z),((4,5,6,7),Z),((0,4,7,3),-X),((1,2,6,5),X),((0,1,5,4),-Y),((3,7,6,2),Y)]:
  f.face(*[corners[i] for i in ids],n,col)
def oldhorn(f,fr,to,spans,num,col,inside=False):
 axis=(to-fr).normalized();u,v=f.axes(axis)
 for j in range(1,len(spans)):
  root=fr.lerp(to,(j-1)/(len(spans)-1));tip=fr.lerp(to,j/(len(spans)-1))
  for i in range(num):
   a=f.polar(u,v,i,num);b=f.polar(u,v,i+1,num)
   f.face(root+a*spans[j-1],root+b*spans[j-1],tip+b*spans[j],tip+a*spans[j],(a+b)*(-1 if inside else 1),tone(col,(i%3)*.065+.84+.04*j))

def old_panel(f,ct,n,w,h,d,col):
 u=X*w/2;v=n.cross(X).normalized()*h/2;q=n*d/2
 a,b,c,e=ct-u-v-q,ct+u-v-q,ct+u+v-q,ct-u+v-q
 A,B,C,E=a+q*2,b+q*2,c+q*2,e+q*2
 for ps,norm,t in [((a,b,c,e),-q,.85),((A,B,C,E),q,1),((a,A,E,e),-u,.81),((b,c,C,B),u,.92),((a,b,B,A),-v,.70),((e,c,C,E),v,1.12)]:f.face(*ps,norm,tone(col,t))
def oldmodel():
 f=Old();ink=rgb({'aftershock':'D7A662','dead_pixels':'73B6C6','memory_loss':'DFCCA0'}[kind]);gleam=tone(ink,1.27);lead=rgb('48515D')
 if kind=='aftershock':
  f.bevel(V(0,.088,0),V(.665,.176,.47),Wood,.037);old_panel(f,V(0,.187,.027),Z,.56,.032,.295,Black)
  old_panel(f,V(0,.208,.082),Z,.524,.018,.161,Bone)
  for i in range(8):old_panel(f,V(-.221+i*.066,.220,.082),Z,.005,.006,.147,tone(Bone,.63))
  w=[.087,.105,.031,.145,.045,.131,.077,.092,.083]
  for i in range(1,len(w)):f.rod(V(-.252+(i-1)*.063,.226,w[i-1]),V(-.252+i*.063,.226,w[i]),.008,5,Oxide)
  f.rod(V(-.215,.186,-.132),V(-.215,.548,-.132),.031,6,lead)
  f.rod(V(-.215,.548,-.132),V(.223,.548,-.132),.026,6,Brass)
  f.rod(V(.106,.548,-.130),V(.033,.320,-.058),.015,6,Pewter)
  f.oval(V(.028,.31,-.057),Z,.072,.068,.062,9,gleam)
 elif kind=='dead_pixels':
  c=V(0,.236,-.016);n=V(0,.87,.49).normalized();v=n.cross(X)
  f.bevel(V(0,.047,-.014),V(.58,.094,.415),Coal,.038)
  old_panel(f,c,n,.620,.418,.071,lead);old_panel(f,c+n*.039,n,.546,.340,.018,Black)
  old_panel(f,c+n*.05-v*.152,n,.517,.043,.014,tone(Brass,.73))
  for i in range(14):
   a=i*7%11;b=i*3//5%5
   if i>6 and (a+b)%4==0:continue
   p=c+n*(.066+i%3*.004)+X*((a-5)*.042)+v*((b-2)*.05)
   old_panel(f,p,n,.038,.041,.011,rgb('D153A9') if i%4==0 else gleam if i%3==0 else ink)
  old_panel(f,c+v*.131+X*.249+n*.116,n,.064,.065,.024,gleam)
 else:
  c=V(0,.323,.011)
  f.bevel(V(0,.036,-.026),V(.511,.072,.32),Wood,.035)
  f.rod(c-FU*.046,V(0,.054,-.155),.036,6,Coal)
  old_panel(f,c,FU,.505,.478,.101,Wood)
  old_panel(f,c+FU*.057,FU,.435,.421,.025,Brass)
  old_panel(f,c+FU*.075,FU,.385,.373,.018,ink)
  p=c+FU*.09
  f.oval(p+FT*.05,FU,.072,.084,.012,11,tone(Wood,.74))
  f.oval(p-FT*.098,FU,.134,.066,.012,12,tone(Wood,.74))
  old_panel(f,p-FT*.015-X*.084,FU,.171,.068,.02,Bone)
  old_panel(f,p+FT*.078+X*.123,FU,.073,.134,.017,Bone)
  f.rod(p-X*.205+FT*.18,p+X*.165-FT*.17,.013,6,Oxide)
 return f.finish()

def box(name,ct,dim,m,bev=.009,seg=3):
 bpy.ops.mesh.primitive_cube_add(size=1,location=B(Vector(ct)));o=bpy.context.object;o.name=name;o.dimensions=(dim[0],dim[2],dim[1]);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);o.data.materials.append(m)
 if bev:
  mod=o.modifiers.new('Soft rubbed corners','BEVEL');mod.width=bev;mod.segments=seg;mod.limit_method='ANGLE'
  w=o.modifiers.new('Weighted normals','WEIGHTED_NORMAL');w.keep_sharp=True
 return o
def rod(name,a,b,r,m,ends=None,sides=16):
 return loft(name,[a,b],[(r,r),(ends or r,ends or r)],m,sides,wobble=0)
def screw(name,c,axis,r,m,black):
 c=Vector(c);n=Vector(axis).normalized();r0=r*.95
 ring(name,c,n,[(.001,.001,-.003),(r0,r0,-.003),(r,r,.001),(r*.80,r*.80,.004),(.001,.001,.004)],m,16,0)
 u=(X-n*n.dot(X)).normalized() if abs(n.dot(X))<.96 else Z
 curve(name+' slot',[c+n*.004-u*r*.59,c+n*.004+u*r*.59],r*.12,black)
def rounded_points(w,h,r,N=7):
 # Counterclockwise rounded rectangle, tangent-continuous corners.
 pts=[]
 for k,(cx,cy) in enumerate([(w/2-r,h/2-r),(-w/2+r,h/2-r),(-w/2+r,-h/2+r),(w/2-r,-h/2+r)]):
  for j in range(N+1):
   a=(k*pi/2)+(j/N)*pi/2
   pts.append((cx+r*cos(a),cy+r*sin(a)))
 return pts

def crt_loft(name,center,profiles,m,cap=False):
 # Profiles (width,height,corner radius,depth) in the face plane.
 n=len(rounded_points(*profiles[0][:3]));verts=[];uv=[]
 for i,(w,h,r,z) in enumerate(profiles):
  for j,(x,y) in enumerate(rounded_points(w,h,r)):
   verts.append(center+V(x,y,z));uv.append((.5+x/.52,.5+y/.40))
 faces=[]
 for i in range(len(profiles)-1):
  for j in range(n):faces.append((i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j))
 if cap:
  verts.append(center+V(0,0,profiles[-1][3]+.003))
  uv.append((.5,.5))
  for j in range(n):faces.append(((len(profiles)-1)*n+j,(len(profiles)-1)*n+(j+1)%n,len(verts)-1))
 o=mesh(name,verts,faces,m,uv)
 for p in o.data.polygons:p.use_smooth=True
 return o


def panel(name,c,n,w,h,d,m,bevel=.004,segments=3):
 from mathutils import Matrix
 n=Vector(n).normalized();v=n.cross(X).normalized()
 o=box(name,c,(w,h,d),m,bevel,segments)
 # box local axes (X, -front, vertical) mapped onto tilted face.
 o.rotation_euler=Matrix((Vector(B(X)), -Vector(B(n)),Vector(B(v)))).transposed().to_euler()
 return o
def surface(name,c,n,w,h,m):
 c=Vector(c);n=Vector(n).normalized();v=n.cross(X).normalized()
 return mesh(name,[c-X*w/2-v*h/2,c+X*w/2-v*h/2,c+X*w/2+v*h/2,c-X*w/2+v*h/2],[(0,1,2,3)],m,[(0,0),(1,0),(1,1),(0,1)])
def aftershock():
 walnut=material('Echo_WornWalnut','76503C',.76,0,'wood')
 metal=material('Echo_BurnishedBrass','A48557',.44,.65,'metal')
 iron=material('Echo_DarkCastIron','454746',.65,.45,'metal')
 paper=material('Echo_AgedGraphPaper','D7C6A0',.92)
 ink=material('Echo_OxideTrace','8E332B',.9)
 graph=material('Echo_PencilRuling','9C927B',.9)
 black=material('Echo_BlackenedFittings','292927',.82)
 box('Rounded walnut recorder base',(0,.083,0),(.66,.166,.466),walnut,.033,4)
 box('Blackened inset recording platen',(0,.176,.046),(.575,.032,.315),iron,.012)
 box('Ivory graph-paper roll',(0,.201,.083),(.536,.014,.185),paper,.0015)
 for j in range(21):
  x=-.253+j*.0253;curve('Pale longitudinal graph rule',[V(x,.209,-.004),V(x,.209,.171)],.00085,graph)
 for j in range(7):
  z=.004+j*.027;curve('Graph cross rule',[V(-.264,.209,z),V(.264,.209,z)],.00085,graph)
 # Visible trace: long quiet baseline, primary seismic impulse, ringing decays.
 path=[]
 for j in range(61):
  t=j/60;x=-.25+.5*t
  z=.081+.004*sin(43*t)+(.065*math.exp(-max(t-.32,0)*5.5)*sin((t-.32)*61) if t>.32 else .002*sin(t*92))
  path.append(V(x,.213,z))
 curve('Red recorded seismograph waveform',path,.0038,ink)
 for z in (-.02,.185):
  rod('Paper transport roller',V(-.278,.208,z),V(.278,.208,z),.015,metal,sides=20)
  for xx in (-.283,.283):rod('Roller dark cap',V(xx-.008,.208,z),V(xx+.008,.208,z),.019,black,sides=18)
 for x in (-.266,.266):
  for z in (-.171,.170):screw('Countersunk frame screw',V(x,.168,z),Y,.012,metal,black)
 rod('Casted recorder upright',V(-.218,.17,-.135),V(-.218,.545,-.135),.028,iron,sides=24)
 for y in (.194,.51):rod('Brass reinforcement collar',V(-.218,y-.014,-.135),V(-.218,y+.014,-.135),.036,metal,sides=24)
 rod('Horizontal rack axis',V(-.218,.545,-.135),V(.224,.545,-.135),.022,metal,sides=24)
 rod('Counterweight sleeve',V(.158,.545,-.135),V(.219,.545,-.135),.036,iron,sides=24)
 piv=V(.07,.545,-.135);tip=V(.028,.302,-.039)
 rod('Suspended measuring lever',piv,tip,.014,metal,sides=18)
 ring('Brass pendular sensor',V(.026,.315,-.033),Z,[(.001,.001,-.034),(.065,.065,-.034),(.071,.071,-.024),(.071,.071,.024),(.060,.060,.033),(.001,.001,.033)],iron,32,0)
 ring('Round brass sensor face',V(.026,.315,.002),Z,[(.001,.001,-.003),(.057,.057,-.003),(.060,.060,.003),(.054,.054,.007),(.001,.001,.007)],metal,32,0)
 rod('Fine recording stylus',V(.026,.285,-.002),V(.039,.213,.072),.007,iron,.002,14)
 box('Inset identification tag',(0,.080,.231),(.18,.047,.005),metal,.004)
 for x in (-.075,.075):screw('Nameplate rivet',V(x,.080,.235),Z,.006,metal,black)
def dead_pixels():
 case=material('Pixels_SlateBakelite','505F60',.75)
 edge=material('Pixels_RubbedSteel','887F71',.48,.65,'metal')
 black=material('Pixels_BrokenDisplay','252C31',.54,.12,'glass')
 cyan=material('Pixels_TarnishedCyanGlass','78BDCB',.36,.1,'glass')
 violet=material('Pixels_FadedMagentaGlass','AD668D',.39,.1,'glass')
 pale=material('Pixels_PalePhosphor','D2DBBB',.48,.08)
 dark=material('Pixels_CharcoalDeadCells','3F4A4D',.72)
 board=material('Pixels_BakeliteCircuit','566B5D',.85)
 c=V(0,.236,-.016);n=V(0,.87,.49).normalized();v=n.cross(X)
 box('Low wedge base',(0,.047,-.014),(.58,.094,.415),case,.031,4)
 panel('Slanted display housing',c,n,.62,.418,.071,case,.022)
 panel('Inset oxidised bezel',c+n*.039,n,.568,.366,.022,edge,.012)
 panel('Deep display recess',c+n*.053,n,.531,.322,.010,black,.008)
 # Ceramic panel border and empty cells, some genuinely raised/disconnected.
 for y in range(7):
  for x in range(12):
   xx=(x-5.5)*.0405;yy=(y-3)*.039
   if (x+y*5)%9==0 or (x*7+y*13)%17==0:continue
   mat=dark
   if (x*13+y*3)%11==0:mat=violet
   elif (x*7+y*9)%10 in (0,1):mat=cyan
   elif (x*2+y*7)%23==0:mat=pale
   pos=c+n*(.061 if mat==dark else .064)+X*xx+v*yy
   panel('Individual glass phosphor cell',pos,n,.035,.034,.006 if mat==dark else .009,mat,.0018,1)
 for x,y,z,m in [(.23,.12,.099,cyan),(.15,.06,.098,violet),(-.19,-.101,.088,pale),(.06,-.045,.090,cyan)]:
  panel('Dislodged dead pixel',c+X*x+v*y+n*z,n,.045,.04,.025,m,.004)
 # Mechanical fractured corner, etched scratches across black glass rather than opaque warning decal.
 for points in [[(-.252,.139),(-.190,.086),(-.154,.019),(-.075,-.028)],[(-.19,.086),(-.10,.10),(-.06,.153)],[(-.154,.019),(-.21,-.055),(-.25,-.09)],[(.252,-.136),(.186,-.094),(.146,-.015),(.09,.012)]]:
  curve('Hairline fractures in faceplate',[c+X*x+v*y+n*.073 for x,y in points],.0016,edge)
 for x in (-.266,.266):
  for y in (-.159,.159):screw('Recessed face screw',c+X*x+v*y+n*.054,n,.009,edge,black)
 panel('Recessed miniature connection strip',c-v*.174+n*.041,n,.33,.025,.014,board,.003)
 for x in range(8):panel('Exposed solder pins',c-v*.176+X*(-.105+x*.03)+n*.052,n,.009,.017,.007,edge,.001)
def photo_mat():
 m=material('Memory_FadedFamilyPhoto','C7B694',.84)
 N=384;yy,xx=np.mgrid[0:1:N*1j,0:1:N*1j];rng=np.random.default_rng(576)
 # Use the established game family-portrait illustration; never modify its source.
 from pathlib import Path
 rel=Path('Assets/_Game/Resources/RewardModels/family_portrait/FamilyPrint.png')
 source=next((str(a/rel) for a in Path(root).parents if (a/rel).is_file()),None)
 assert source, 'Original in-game family print missing'
 original=bpy.data.images.load(source,check_existing=False)
 w,h=original.size;pix=np.empty(w*h*4,dtype=np.float32);original.pixels.foreach_get(pix);pix=pix.reshape(h,w,4)
 ix=np.round(w*(.045+.91*xx)).astype(int).clip(0,w-1)
 iy=np.round(h*(.055+.89*yy)).astype(int).clip(0,h-1)
 art=pix[iy,ix,:3]
 gray=art[:,:,:1]*.30+art[:,:,1:2]*.59+art[:,:,2:3]*.11
 art=art*.45+gray*np.array([1.13,.97,.78],np.float32)*.55
 # Missing memory: fade Adam's lower-centre face, distressed paper and damaged emulsion.
 erase=np.exp(-(((xx-.53)/.095)**2+((yy-.255)/.145)**2)*1.6)
 wear=.09*(rng.random((N,N))-.5)+.03*np.sin(xx*55+yy*73)
 edge=np.minimum.reduce([xx,yy,1-xx,1-yy]);vignette=np.clip(.75+edge*4,.75,1)
 art=art*.88+.045;art=art*(1-erase[:,:,None]*.82)+np.array([.56,.44,.28],np.float32)*erase[:,:,None]*.82
 art=(art+wear[:,:,None])*vignette[:,:,None]
 for i in range(25):
  a=rng.uniform(.04,.96);b=rng.uniform(.10,.90);s=rng.uniform(.005,.04)
  mark=.10*np.exp(-((xx-a-(yy-b)*rng.uniform(-.4,.4))/.0022)**2-((yy-b)/s)**2)
  art+=mark[:,:,None]
 arr=np.ones((N,N,4),np.float32);arr[:,:,:3]=np.clip(art,0,1)
 im=next(x for x in m.node_tree.nodes if x.type=='TEX_IMAGE').image;im.pixels.foreach_set(arr.ravel());im.save();im.pack()
 bpy.data.images.remove(original)
 return m

def memory_loss():
 wood=material('Memory_AgedWalnut','70503C',.72,0,'wood')
 brass=material('Memory_TarnishedFrameInlay','B09160',.48,.65,'metal')
 dark=material('Memory_DarkBacking','3C3935',.86)
 cream=material('Memory_IvoryMount','DACDB0',.88)
 scar=material('Memory_RedEmulsionScratch','8C473A',.82)
 photo=photo_mat()
 c=V(0,.323,.011)
 box('Rounded stand base',(0,.036,-.026),(.511,.072,.32),wood,.026,4)
 rod('Angled stand support',V(0,.068,-.15),c-FU*.046,.028,dark,sides=20)
 panel('Solid dark picture backing',c,FU,.505,.478,.101,wood,.014)
 panel('Recessed brass inner mount',c+FU*.054,FU,.455,.433,.017,brass,.009)
 panel('Ivory photograph mat',c+FU*.065,FU,.412,.397,.015,cream,.005)
 surface('Original faded family snapshot',c+FU*.075,FU,.367,.280,photo)
 for x in (-.231,.231):
  panel('Moulded walnut vertical rail',c+X*x+FU*.063,FU,.040,.456,.034,wood,.009)
  panel('Narrow brass bevel inlay',c+X*(x*.89)+FU*.082,FU,.010,.423,.009,brass,.003)
 for y in (-.218,.218):
  panel('Moulded walnut horizontal rail',c+FT*y+FU*.064,FU,.454,.040,.035,wood,.009)
  panel('Narrow brass bevel inlay',c+FT*(y*.88)+FU*.083,FU,.409,.010,.009,brass,.003)
 # Uneven marks cut through the photograph, not a perfect graphic cross.
 pts=[(-.168,.147),(-.113,.104),(-.071,.058),(-.020,.018),(.021,-.026),(.065,-.065),(.108,-.113),(.155,-.15)]
 curve('Abraded red diagonal across missing memory',[c+X*x+FT*(y*.85)+FU*.079 for x,y in pts],.0042,scar)
 for i in range(4):
  x=-.088+i*.04;y=.02-i*.023
  curve('Fine emulsion scuff',[c+X*x+FT*y+FU*.08,c+X*(x+.021)+FT*(y-.025)+FU*.08],.0016,cream)

def group(fn,name):
 before=set(bpy.data.objects);fn();objs=[o for o in bpy.data.objects if o not in before]
 c=bpy.data.collections.new(name);bpy.context.scene.collection.children.link(c)
 for o in objs:
  for q in list(o.users_collection):q.objects.unlink(o)
  c.objects.link(o)
 return c,objs
def geometry(objs):
 bpy.context.view_layer.update();dg=bpy.context.evaluated_depsgraph_get();verts=[];n=0
 for o in objs:
  e=o.evaluated_get(dg);m=e.to_mesh();m.calc_loop_triangles();n+=len(m.loop_triangles);verts.extend(e.matrix_world@v.co for v in m.vertices);e.to_mesh_clear()
 return [Vector(tuple(f(v[i] for v in verts) for i in range(3))) for f in (min,max)],n
def unitybounds(bb):
 a,b=bb;return [[round(a.x,5),round(a.z,5),round(-b.y,5)],[round(b.x,5),round(b.z,5),round(-a.y,5)]]
old,old_objs=group(oldmodel,'REFERENCE | procedural source exact geometry')
new,new_objs=group({'aftershock':aftershock,'dead_pixels':dead_pixels,'memory_loss':memory_loss}[kind],'MODEL | authored Blender replacement')
bb0,n0=geometry(old_objs);bb1,n1=geometry(new_objs)
# Only fit overflowing dimensions; preserve origin and X/Z center, fit height to actual original envelope.
from mathutils import Matrix
scale=[];delta=[]
for i in range(3):
 lo,hi=bb0[0][i],bb0[1][i];a,b=bb1[0][i],bb1[1][i];q=min(1.,(hi-lo-(.00035 if kind=="memory_loss" else 0))/(b-a))
 off=0
 if a*q<lo:off=lo-a*q
 elif b*q>hi:off=hi-b*q
 if i==2:off=lo-a*q
 scale.append(q);delta.append(off)
xform=Matrix.Translation(Vector(delta))@Matrix.Diagonal(Vector((*scale,1)))
for o in new_objs:o.matrix_world=xform@o.matrix_world
bb,n=geometry(new_objs)
assert all(bb[0][i]>=bb0[0][i]-.00002 and bb[1][i]<=bb0[1][i]+.00002 for i in range(3)),(bb0,bb)
# Single baked mesh for inexpensive gameplay. No colliders or other scene objects exported.
bpy.ops.object.select_all(action='DESELECT');dg=bpy.context.evaluated_depsgraph_get();clones=[]
for source in new_objs:
 obj=source.evaluated_get(dg);me=bpy.data.meshes.new_from_object(obj,preserve_all_data_layers=True,depsgraph=dg)
 # Blender's localized primitive UV layer is called UVКарта; custom parts use
 # UVMap. Normalize to one layer before joining so Unity UV0 contains every part.
 if len(me.uv_layers):
  layer=me.uv_layers.active
  for other in list(me.uv_layers):
   if other!=layer:me.uv_layers.remove(other)
  layer.name='UVMap';me.uv_layers.active=layer
 else:me.uv_layers.new(name='UVMap')
 cp=bpy.data.objects.new(source.name+' baked',me);bpy.context.scene.collection.objects.link(cp);cp.matrix_world=source.matrix_world.copy();cp.select_set(True);clones.append(cp)
bpy.context.view_layer.objects.active=clones[0];bpy.ops.object.join();o=bpy.context.object;o.name=kind+'_Static';o.data.name=o.name
bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR');bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
o.data.calc_loop_triangles();n=len(o.data.loop_triangles);materials={}
for m in o.data.materials:
 p=next(x for x in m.node_tree.nodes if x.type=='BSDF_PRINCIPLED');has_tex=any(x.type=='TEX_IMAGE' for x in m.node_tree.nodes)
 materials[m.name]={'albedo':m.name+'_BaseColor.png' if has_tex else None,'roughness':p.inputs['Roughness'].default_value,'metallic':p.inputs['Metallic'].default_value,'backup_linear':list(m.diffuse_color)}
asset=os.path.join(out,kind+'_Static.fbx')
bpy.ops.export_scene.fbx(filepath=asset,use_selection=True,apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',axis_forward='-Z',axis_up='Y',object_types={'MESH'},add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE',mesh_smooth_type='OFF')
bpy.data.objects.remove(o,do_unlink=True)
pre=set(bpy.data.objects);bpy.ops.import_scene.fbx(filepath=asset)
reimport=[q for q in bpy.data.objects if q not in pre and q.type=='MESH'];assert len(reimport)==1
rt=geometry(reimport);assert rt[1]==n and reimport[0].data.uv_layers.active is not None
for q in reimport:bpy.data.objects.remove(q,do_unlink=True)
stats={'id':kind,'old_source':'ExpansionItemArt.Props.cs Sculpt cases 8,10,default(11), exact coordinate geometry reconstructed; not Unity capture','old_triangles':n0,'old_bounds_Unity':unitybounds(bb0),'new_triangles':n,'new_bounds_Unity':unitybounds(bb),'roundtrip':{'meshes':1,'triangles':rt[1],'bounds_Unity':unitybounds(rt[0])},'materials':materials,'legacy_icon':'unchanged; review model only','pivot':'local origin at existing floor/parent anchor; Blender Z-up to Unity Y-up; front +Unity Z'}
with open(os.path.join(out,'manifest.json'),'w') as f:json.dump(stats,f,indent=2)
print(kind,stats['old_bounds_Unity'],stats['new_bounds_Unity'],n)
if os.environ.get('FP_EXPORT_ONLY')=='1':sys.exit(0)
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=12;scene.cycles.use_denoising=True;scene.render.threads_mode='FIXED';scene.render.threads=2;scene.render.resolution_x=720;scene.render.resolution_y=480;scene.render.resolution_percentage=100
scene.world.use_nodes=True;next(n for n in scene.world.node_tree.nodes if n.type=='BACKGROUND').inputs[0].default_value=(.24,.29,.35,1);next(n for n in scene.world.node_tree.nodes if n.type=='BACKGROUND').inputs[1].default_value=.28
scene.view_settings.view_transform='AgX';scene.view_settings.look='AgX - Medium High Contrast'
floor=flat(rgb('68605C'));bpy.ops.mesh.primitive_cube_add(size=1,location=(0,0,-.021));f=bpy.context.object;f.name='REVIEW ONLY floor';f.dimensions=(20,20,.04);f.data.materials.append(floor)
target=Vector((0,0,(bb0[1].z+bb0[0].z)*.50))
def light(name,l,c,w,s):
 d=bpy.data.lights.new(name,'AREA');d.energy=w;d.color=c;d.shape='DISK';d.size=s;o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);o.location=l;o.rotation_euler=(target-Vector(l)).to_track_quat('-Z','Y').to_euler()
light('Warm practical',(-.85,-1.2,1.42),(1,.76,.58),65,1.22);light('Cool bounce',(1.0,-.55,1.1),(.61,.78,1),30,1.10);light('Rim',(0,.8,1.05),(1,.78,.62),28,.85)
ca=bpy.data.cameras.new('Review camera');cam=bpy.data.objects.new('Review camera',ca);bpy.context.collection.objects.link(cam);scene.camera=cam;ca.type='ORTHO'
for angle in ['52-degree','three-quarter']:
 loc=target+Vector((0,-1.55,math.tan(math.radians(52))*1.55)) if angle=='52-degree' else target+Vector((.85,-1.5,.75))
 cam.location=loc;cam.rotation_euler=(target-loc).to_track_quat('-Z','Y').to_euler();ca.ortho_scale=max(bb0[1].x-bb0[0].x,bb0[1].z-bb0[0].z,bb0[1].y-bb0[0].y)*1.88
 for phase in (['after'] if os.environ.get('FP_ONLY_AFTER')=='1' else ['before','after']):
  old.hide_render=phase!='before';new.hide_render=phase!='after';scene.render.filepath=os.path.join(out,angle+'-'+phase+'.png');bpy.ops.render.render(write_still=True)
old.hide_render=True;new.hide_render=False;bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,kind+'_Review.blend'))
