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
def oldmodel():
 f=Old();ink=rgb({'dead_channel':'65ADA5','pressure_point':'CB9E6D','damaged_eardrum':'BD7184'}[kind]);rim=tone(ink,.58);gleam=tone(ink,1.27);lead=rgb('48515D')
 if kind=='dead_channel':
  old_box(f,V(0,.047,-.04),V(.57,.09,.39),Black)
  f.bevel(V(0,.284,-.024),V(.66,.484,.447),lead,.073)
  f.bevel(V(-.047,.30,.216),V(.48,.355,.055),Black,.049)
  f.bevel(V(-.049,.307,.254),V(.385,.269,.035),rim,.050)
  for i in range(6):old_box(f,V(-.050,.215+i*.036,.278),V(.30+(i%2)*.026,.008,.006),tone(ink,.98 if i==2 else .72))
  old_box(f,V(-.055,.292,.285),V(.226,.034,.008),gleam)
  f.oval(V(.237,.19,.235),Z,.038,.040,.038,8,Pewter)
  f.oval(V(.237,.29,.235),Z,.040,.042,.036,8,Black)
  f.rod(V(-.041,.509,-.022),V(-.214,.647,-.086),.016,5,Pewter)
  f.rod(V(-.041,.509,-.022),V(.112,.702,-.140),.011,5,Pewter)
 elif kind=='pressure_point':
  f.bevel(V(0,.070,.020),V(.57,.14,.52),Wood,.052)
  f.oval(V(0,.158,.010),Y,.208,.190,.05,12,lead)
  f.torus(V(0,.182,.010),Y,.149,.064,13,4,Brass)
  a=V(.031,.202,.057);b=V(-.078,.428,-.04);c=V(-.164,.578,-.121)
  f.cyl(a,b,.010,.059,7,Pewter);f.cyl(b,c,.091,.074,9,ink)
  f.cyl(b,b.lerp(c,.14),.102,.095,8,Coal);f.torus(b.lerp(c,.83),(c-b).normalized(),.074,.016,8,4,gleam)
 else:
  c=V(0,.346,.015)
  f.bevel(V(0,.035,-.013),V(.49,.070,.311),lead,.031)
  f.rod(V(-.109,.074,-.054),c-FU*.045,.042,6,Pewter)
  f.oval(c,FU,.251,.298,.092,15,rim)
  f.oval(c+FU*.049,FU,.208,.252,.046,13,ink)
  f.oval(c+FU*.075,FU,.151,.196,.022,12,Oxide)
  f.oval(c+FU*.091,FU,.111,.14,.014,10,Black)
  h=c+FU*.103
  f.rod(h-X*.089+FT*.099,h+FT*.025,.012,5,gleam)
  f.rod(h+FT*.025,h+X*.013-FT*.056,.017,5,Bone)
  f.rod(h+X*.013-FT*.056,h+X*.103-FT*.017,.010,5,gleam)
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

def static_glass():
 m=material('Channel_CurvedPhosphor','456D66',.38,.22,'glass')
 p=next(x for x in m.node_tree.nodes if x.type=='BSDF_PRINCIPLED');tex=next(x for x in m.node_tree.nodes if x.type=='TEX_IMAGE')
 N=384;yy,xx=np.mgrid[0:1:N*1j,0:1:N*1j];rng=np.random.default_rng(42)
 raw=rng.random((N,N));pattern=.12*np.sin(yy*2*pi*90)+.30*(raw-.5)+.07*np.sin(xx*190+yy*200)
 glow=.50*np.exp(-((yy-.49-.012*np.sin(xx*20))/.037)**2)
 glow+=.08*np.exp(-((yy-.69)/.018)**2)
 vign=np.clip(1.-.75*((xx-.5)**2+(yy-.5)**2),.4,1)
 val=np.clip(.54+pattern+glow,.1,1.3)*vign
 arr=np.ones((N,N,4),np.float32);arr[:,:,:3]=val[:,:,None]*np.array([.12,.28,.23],np.float32)
 im=tex.image;im.pixels.foreach_set(arr.ravel());im.filepath_raw=os.path.join(out,m.name+'_BaseColor.png');im.file_format='PNG';im.save();im.pack()
 return m

def dead_channel():
 cab=material('Channel_AgedBakelite','514D48',.76,0,'wood')
 side=material('Channel_SmokedWalnut','735847',.72,0,'wood')
 bezel=material('Channel_CharcoalBezel','272E2C',.83)
 gasket=material('Channel_RubbedRubber','3B4440',.87)
 metal=material('Channel_DullAluminium','9E9B87',.47,.66,'metal')
 brass=material('Channel_TarnishedHardware','A68B58',.53,.61,'metal')
 dark=material('Channel_VentShadow','1D2220',.93)
 glass=static_glass()
 box('Cabinet molded bottom',(0,.047,-.04),(.57,.09,.39),cab,.026,4)
 box('Heavy rounded TV body',(0,.284,-.024),(.66,.484,.447),side,.055,5)
 box('Molded rear body',(0,.29,-.205),(.55,.41,.068),cab,.03,4)
 front=V(-.047,.30,.211)
 crt_loft('Rounded flared screen surround',front,[(.481,.356,.077,-.026),(.488,.36,.076,-.010),(.478,.35,.075,.015),(.447,.320,.067,.036),(.403,.280,.058,.041),(.391,.27,.055,.022),(.481,.356,.077,-.026)],bezel)
 crt_loft('Rubber gasket around picture tube',front,[(.403,.28,.058,.023),(.408,.283,.059,.030),(.393,.269,.055,.039),(.378,.254,.052,.04),(.38,.255,.052,.024),(.403,.28,.058,.023)],gasket)
 crt_loft('Curved phosphor glass with actual static picture',front,[(.38,.255,.051,.030),(.363,.245,.051,.044),(.29,.194,.041,.06),(.17,.117,.027,.071),(.062,.04,.011,.075)],glass,True)
 box('Control panel separate from glass',(.237,.30,.205),(.108,.34,.042),cab,.013,4)
 for y in [.19,.29]:
  c=V(.237,y,.235)
  ring('Machined channel dial',c,Z,[(.001,.001,-.017),(.036,.036,-.018),(.04,.04,-.011),(.038,.038,.014),(.031,.031,.019),(.001,.001,.019)],metal,32,0)
  ring('Bakelite control center',c,Z,[(.001,.001,.019),(.027,.027,.019),(.027,.027,.021),(.001,.001,.023)],gasket,24,0)
  for i in range(10):
   a=i*2*pi/10
   curve('Machined dial grip',[c+V(.034*cos(a),.034*sin(a),-.006),c+V(.034*cos(a),.034*sin(a),.013)],.0024,dark)
  curve('White channel index',[c+V(0,.013,.024),c+V(0,.026,.024)],.002,metal)
 for i in range(5):box('Speaker panel fine grille',(.237,.365+i*.018,.23),(.074,.006,.003),dark,.001)
 for i in range(7):box('Recessed top ventilation',(-.195+i*.057,.526,-.117),(.029,.002,.095),dark,.001)
 for x in [-.262,.262]:
  for z in [-.19,.10]:box('Rubber foot',(x,.008,z),(.054,.016,.06),dark,.007)
 a=V(-.041,.509,-.022)
 ring('Rabbit ears base',a,Y,[(.001,.001,-.004),(.033,.033,-.006),(.039,.039,.001),(.031,.031,.018),(.001,.001,.018)],brass,24,0)
 for i,tip in enumerate([V(-.214,.647,-.086),V(.112,.702,-.140)]):
  mid=a.lerp(tip,.48);rod('Telescopic sleeve '+str(i),a+Y*.006,mid,.014,metal,.010,18);rod('Polished aerial '+str(i),mid,tip,.008,metal,.006,16);sphere('Aerial ball',tip,(.009,.009,.009),metal)

def pressure_point():
 wood=material('Pressure_WornWalnut','76503C',.72,0,'wood')
 trim=material('Pressure_RubbedOakEdge','966E4D',.68,0,'wood')
 brass=material('Pressure_OldBrass','AC8957',.47,.68,'metal')
 steel=material('Pressure_WornSteel','A5A9A1',.39,.75,'metal')
 dark=material('Pressure_SocketShadow','292525',.91)
 felt=material('Pressure_FadedCrimsonFelt','784B41',.91,0,'cloth')
 woodhandle=material('Pressure_OiledRosewood','83523D',.59,0,'wood')
 grip=material('Pressure_BlackLeather','483D35',.85,0,'cloth')
 box('Resting block of old workbench',(0,.070,.020),(.57,.14,.52),wood,.035,4)
 box('Rounded lower plinth',(0,.024,.020),(.55,.042,.50),trim,.015,4)
 base=V(0,.158,.010)
 ring('Inset circular steel backing',base,Y,[(.001,.001,-.025),(.202,.183,-.025),(.208,.190,-.016),(.202,.185,.021),(.001,.001,.025)],steel,48,0)
 c=V(0,.182,.01)
 ring('Heavy machined brass ring',c,Y,[(.081,.081,-.022),(.132,.132,-.047),(.178,.178,-.035),(.206,.206,-.015),(.211,.211,.008),(.201,.201,.031),(.178,.178,.052),(.149,.149,.059),(.116,.116,.047),(.098,.098,.024),(.081,.081,-.022)],brass,48,.007)
 ring('Recessed padded target',c,Y,[(.001,.001,-.018),(.09,.09,-.018),(.101,.101,-.008),(.096,.096,.008),(.001,.001,.010)],felt,40,.014)
 for i in range(12):
  a=i*2*pi/12;u=V(cos(a),0,sin(a));curve('Engraved calibration cut',[c+u*.181+Y*.048,c+u*.196+Y*.038],.0025,dark)
 for x in [-.225,.225]:
  for z in [-.168,.205]:screw('Countersunk brass fastener',V(x,.14,z),Y,.013,brass,dark)
 a=V(.031,.202,.057);b=V(-.078,.428,-.04);e=V(-.164,.578,-.121);axis=(e-b).normalized()
 loft('Machined rounded pressure probe',[a,a+(b-a)*.12,a.lerp(b,.55),b],[(.010,.010),(.024,.024),(.038,.038),(.057,.057)],steel,32,wobble=0)
 # Solid lobed wooden grip, collar and rubbed ferrules; a rounded blunt contact probe.
 ring('Lower ferrule',b,axis,[(.050,.05,-.012),(.087,.087,-.010),(.099,.099,.009),(.096,.096,.03),(.084,.084,.034),(.050,.05,.024)],brass,36,.005)
 centers=[b.lerp(e,t) for t in [.10,.22,.38,.55,.72,.88,1.0]]
 radii=[(.087,.085),(.086,.082),(.076,.073),(.070,.069),(.080,.077),(.076,.073),(.061,.060)]
 loft('Hand turned rosewood handle',centers,radii,woodhandle,40,wobble=.016)
 ring('Leather textured grip band',b.lerp(e,.43),axis,[(.072,.072,-.025),(.079,.079,-.020),(.076,.076,.010),(.074,.074,.032),(.068,.068,.035)],grip,36,.012)
 ring('Top brass cap and seam',e,axis,[(.056,.056,-.014),(.072,.072,-.012),(.072,.072,.002),(.065,.065,.012),(.001,.001,.013)],brass,36,.008)
 u=(X-X.dot(axis)*axis).normalized();v=axis.cross(u)
 for i in range(3):
  cc=b.lerp(e,.22+i*.23);curve('Fine scored ferrule seam',[cc+(u*cos(j*2*pi/36)+v*sin(j*2*pi/36))*.076 for j in range(36)],.0018,dark,True)

def damaged_eardrum():
 base=material('Eardrum_DarkWoodStand','574740',.75,0,'wood')
 metal=material('Eardrum_OxidisedBrass','A58A6F',.49,.62,'metal')
 rim=material('Eardrum_WeatheredRoseBakelite','8D605D',.71)
 membrane=material('Eardrum_StretchedRoseSilk','B87E7F',.84,0,'cloth')
 edge=material('Eardrum_FrayedIvoryThread','D2B29B',.9,0,'cloth')
 dark=material('Eardrum_DeepResonatorCavity','38292A',.95)
 fold=material('Eardrum_DarkFiberCreases','845153',.9,0,'cloth')
 box('Rounded dark wooden base',(0,.035,-.013),(.49,.07,.311),base,.025,4)
 c=V(0,.346,.015)
 rod('Curved apparatus support',V(-.109,.074,-.054),c-FU*.052,.035,metal,.026,24)
 ring('Heavy acoustic shell',c,FU,[(.16,.19,-.046),(.22,.255,-.041),(.244,.286,-.025),(.251,.296,.005),(.248,.294,.033),(.229,.273,.055),(.211,.252,.049),(.190,.232,.022),(.191,.230,-.014),(.160,.19,-.046)],rim,56,.007)
 ring('Brass tensioning rim',c,FU,[(.191,.232,.040),(.212,.254,.046),(.222,.266,.053),(.218,.260,.064),(.203,.245,.071),(.197,.241,.058),(.191,.232,.040)],metal,56,.006)
 ring('Deep recessed acoustic cavity',c,FU,[(.001,.001,-.037),(.18,.22,-.037),(.191,.232,-.015),(.198,.241,.035),(.194,.238,.039)],dark,56,.009)
 # Real irregular hole in the diaphragm, with rippled edges and torn cloth fibres.
 N=72;verts=[];uv=[];rad=[]
 for j in range(N):
  a=2*pi*j/N
  rr=.40+.13*sin(3*a+.6)+.075*cos(7*a+.8)+.045*sin(13*a)
  rad.append(rr)
 for band in range(8):
  t=band/7
  for j in range(N):
   a=2*pi*j/N
   r=rad[j]*(1-t)+t
   x=.198*cos(a)*r;yy=.242*sin(a)*r
   y=.064-.025*sin(pi*t)-.014*(1-t)*sin(5*a+.6)+.003*cos(9*a)*sin(pi*t)
   verts.append(c+X*x+FT*yy+FU*y);uv.append((.5+x/.41,.5+yy/.50))
 faces=[]
 for band in range(7):
  for j in range(N):faces.append((band*N+j,band*N+(j+1)%N,(band+1)*N+(j+1)%N,(band+1)*N+j))
 o=mesh('Torn acoustic fabric with actual open hole',verts,faces,membrane,uv)
 # Face normal must point out toward glass; double-sided thickness is real geometry.
 for p in o.data.polygons:p.use_smooth=True
 solid=o.modifiers.new('Physical cloth thickness','SOLIDIFY');solid.thickness=.003;solid.offset=-.5
 for j in range(N):
  if j%2==0:
   a=2*pi*j/N;r=rad[j];p=verts[j]
   length=.008+.009*(.5+.5*sin(j*4.18));d=(X*cos(a)+FT*sin(a)).normalized()
   curve('Ruptured frayed silk strand',[p,p-d*length*.55+FU*.004,p-d*length+FU*(.002+.004*sin(j))],.0014,edge)
 curve('Frayed uneven edge around tear',[verts[j]+FU*.001 for j in range(N)],.0023,edge,True)
 for j in range(10):
  a=2*pi*j/10+.21;idx=int(a/(2*pi)*N)%N;p=verts[idx];start=c+(X*cos(a)*.190+FT*sin(a)*.232)+FU*.065
  mid=p.lerp(start,.55)+FU*.008+X*.004*sin(j)
  curve('Tension wrinkles toward damaged cloth',[p,mid,start],.0016,fold)
 for j in range(6):
  a=j*2*pi/6+.19;q=c+X*(cos(a)*.231)+FT*(sin(a)*.273)+FU*.047
  screw('Small brass tension screw',q,FU,.011,metal,dark)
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
new,new_objs=group({'dead_channel':dead_channel,'pressure_point':pressure_point,'damaged_eardrum':damaged_eardrum}[kind],'MODEL | authored Blender replacement')
bb0,n0=geometry(old_objs);bb1,n1=geometry(new_objs)
# Only fit overflowing dimensions; preserve origin and X/Z center, fit height to actual original envelope.
from mathutils import Matrix
scale=[];delta=[]
for i in range(3):
 lo,hi=bb0[0][i],bb0[1][i];a,b=bb1[0][i],bb1[1][i];q=min(1.,(hi-lo)/(b-a))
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
 obj=source.evaluated_get(dg);me=bpy.data.meshes.new_from_object(obj,preserve_all_data_layers=True,depsgraph=dg);cp=bpy.data.objects.new(source.name+' baked',me);bpy.context.scene.collection.objects.link(cp);cp.matrix_world=source.matrix_world.copy();cp.select_set(True);clones.append(cp)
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
stats={'id':kind,'old_source':'ExpansionItemArt.Props.cs Sculpt cases 4,6,7, exact coordinate geometry reconstructed; not Unity capture','old_triangles':n0,'old_bounds_Unity':unitybounds(bb0),'new_triangles':n,'new_bounds_Unity':unitybounds(bb),'roundtrip':{'meshes':1,'triangles':rt[1],'bounds_Unity':unitybounds(rt[0])},'materials':materials,'legacy_icon':'unchanged; review model only','pivot':'local origin at existing floor/parent anchor; Blender Z-up to Unity Y-up; front +Unity Z'}
with open(os.path.join(out,'manifest.json'),'w') as f:json.dump(stats,f,indent=2)
print(kind,stats['old_bounds_Unity'],stats['new_bounds_Unity'],n)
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
