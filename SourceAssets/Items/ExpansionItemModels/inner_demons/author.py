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
def oldmodel():
 f=Old();ink=rgb({'uncontrolled_anger':'D85C36','inner_demons':'A483AD','screaming_mirror':'8DC4D1'}[kind]);rim=tone(ink,.58);gleam=tone(ink,1.27)
 if kind=='uncontrolled_anger':
  f.bevel(V(0,.065,.022),V(.414,.129,.41),Coal,.046);f.cyl(V(0,.111,0),V(-.026,.292,.013),.109,.135,8,Oxide);f.bevel(V(-.024,.36,.026),V(.326,.232,.223),Oxide,.043)
  for i in range(4):f.bevel(V(-.144+i*.081,.495-.014*i,.064),V(.102,.148-.014*i,.172),ink if i%2==0 else gleam,.023)
  f.bevel(V(.145,.370,.122),V(.137,.165,.118),ink,.026)
  for i in range(4):
   ray=V(sin(i*pi/2+.64),0,cos(i*pi/2+.64));f.cyl(ray*.105+Y*.126,ray*.241+Y*.189,.033,.007,5,Brass)
 elif kind=='screaming_mirror':
  c=V(0,.42,.015);f.bevel(V(0,.037,-.049),V(.52,.074,.29),Wood,.04);f.rod(V(0,.07,-.12),c-Z*.05,.041,6,Brass)
  f.oval(c-FU*.026,FU,.306,.336,.075,16,Wood);f.oval(c+FU*.015,FU,.275,.302,.026,16,Pewter);f.oval(c+FU*.034,FU,.249,.278,.016,14,ink)
  g=c+FU*.046;s=g+FT*.096-X*.047;n=g-FT*.03+X*.074
  for x,y,r,col in [(g+FT*.243-X*.104,s,.013,Black),(s,n,.012,Black),(n,g-FT*.215+X*.122,.011,Black),(s,g-X*.205,.009,Black),(s,g+X*.205+FT*.127,.009,Black),(g+FT*.155+X*.171,g-FT*.079+X*.205,.008,gleam)]:f.rod(x,y,r,5,col)
 else:
  f.oval(V(0,.061,.012),Y,.313,.228,.103,13,Black);f.torus(V(0,.112,.012),Y,.221,.028,13,5,Brass);f.oval(V(0,.126,.012),Y,.196,.187,.031,11,Coal)
  for c,s,col,skew in [(V(0,.395,-.028),.85,ink,0),(V(-.224,.230,.066),.61,rim,-.028),(V(.212,.241,.082),.59,tone(ink,.75),.022)]:
   a=c+V(skew,-.047*s,-.017);f.oval(a,FU,.136*s,.162*s,.102*s,9,Coal);f.oval(a+FU*.047*s,FU,.096*s,.123*s,.029*s,8,col)
   for h in [-1,1]:
    so=a+V(.068*s*h,.066*s,.018);f.cyl(so,so+V(h*.051*s,.142*s,-.015),.042*s,.004*s,5,Black);e=a+FU*.072*s+X*.041*h*s+FT*.032*s;f.rod(e-V(.021*s,.004*h*s,0),e+V(.021*s,.004*h*s,0),.012*s,5,Bone)
   f.rod(a-Y*.11*s,a-Y*.22*s-Z*.04,.038*s,6,col)
 return f.finish()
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

def anger():
 base=material('Base_TarredAsh','3E3836',.72,0,'wood');wood=material('Base_WornEdges','694B3B',.68,0,'wood');red=material('Fist_TerracottaLeather','A84832',.72,0,'cloth');top=material('Fist_KnuckleLeather','C26A48',.65,0,'cloth');crease=material('Fist_DarkSeams','5A2E28',.83);br=material('Fist_TarnishedBrass','A67D49',.48,.5,'metal')
 ring('Rounded faceted keepsake plinth',V(0,.001,.022),Y,[(.17,.169,0),(.203,.202,.031),(.201,.200,.087),(.173,.171,.128),(.003,.003,.128)],base,32,.012)
 ring('Inset rubbed wood foot rim',V(0,.018,.022),Y,[(.197,.197,0),(.205,.205,.007),(.205,.205,.014),(.198,.198,.018)],wood,32,.01)
 loft('Cupped wrist and continuous metacarpal body',[(0,.101,.006),(-.012,.151,.02),(-.021,.221,.014),(-.033,.286,.018),(-.028,.346,.020),(-.025,.412,.035),(-.025,.445,.050)],[(.094,.088),(.103,.091),(.105,.092),(.135,.105),(.154,.106),(.153,.105),(.122,.084)],red,28,wobble=.03)
 # Four well-defined clenched fingers, with descending knuckle height; each curls forward and back into palm.
 for i in range(4):
  x=-.138+i*.080;z0=.011+.012*i;h=.55-.022*i;w=.044-.004*i
  pp=[(x,.354,z0-.031),(x-.003,h-.105,z0-.018),(x-.002,h-.046,z0+.005),(x,h-.017,z0+.048),(x+.002,h-.045,z0+.103),(x+.004,h-.100,z0+.122),(x+.008,h-.145,z0+.092),(x+.010,h-.154,z0+.059)]
  rr=[(w*.82,.040),(w,.045),(w,.046),(w*.95,.039),(w*.89,.034),(w*.82,.029),(w*.75,.026),(.018,.017)]
  loft('Curled finger '+str(i+1),pp,rr,top if i%2==0 else red,18,wobble=.035)
  # Thin seam partly follows flexion joint, not an external red line.
  curve('Flexed crease '+str(i),[(x-.028,h-.103,z0+.142),(x-.012,h-.111,z0+.148),(x+.009,h-.112,z0+.148),(x+.029,h-.103,z0+.141)],.0024,crease)
 # Thumb originates from thenar pad and folds across lower fingers.
 loft('Bent opposing thumb',[(.089,.268,.044),(.139,.314,.048),(.165,.356,.079),(.142,.389,.132),(.103,.401,.161),(.058,.383,.169),(.020,.362,.151)],[(.054,.043),(.051,.046),(.047,.046),(.046,.044),(.041,.037),(.035,.031),(.023,.021)],top,22,wobble=.025)
 curve('Thumb fold',[(.130,.349,.165),(.118,.362,.174),(.095,.377,.183)],.003,crease)
 # Wrapped leather cuff and visible coarse stitches at wrist.
 ring('Cuff band',V(-.013,.16,.011),Y,[(.104,.094,-.033),(.111,.101,-.025),(.111,.101,.022),(.105,.095,.028)],red,32)
 for i in range(18):
  a=2*pi*i/18;curve('Short cuff seam stitch',[(-.013+.113*cos(a),.143,.011+.103*sin(a)),(-.013+.113*cos(a+.055),.154,.011+.103*sin(a+.055))],.0018,wood)
 for i in range(4):
  a=i*pi/2+.64;d=V(sin(a),0,cos(a));loft('Small riveted tapered support',[d*.15+Y*.102,d*.182+Y*.13,d*.226+Y*.172],[(.024,.021),(.013,.012),(.004,.004)],br,10)
def maskform(name,c,s,shell,back,edge,mode):
 c=Vector(c);n=FU;u=X;v=FT
 # Hand-cut wooden face silhouette; closed profile with uneven tapered chin and carved depth.
 N=48;R=10;verts=[];UV=[]
 def shape(r,a):
  ca=cos(a);sa=sin(a);x=ca*r*.125*s*(1-.12*max(0,-sa));y=sa*r*.151*s
  w=1+.025*sin(5*a+mode)+.022*cos(8*a);x*=w;y*=w
  return x,y
 def height(x,y,r):
  xx=x/s;yy=y/s
  base=.011*s+.045*s*(1-r*r)
  eye_y=.027
  wells=sum(math.exp(-(((xx-h*.051)/.029)**2+((yy-eye_y-(abs(xx)-.05)*.35+h*.006)/.019)**2)) for h in [-1,1])
  nose=.029*math.exp(-((xx/.025)**2+((yy+.006)/.045)**2))
  brow=.025*sum(math.exp(-(((xx-h*.055)/.040)**2+((yy-.055-(abs(xx)-.05)*.54)/.015)**2)) for h in [-1,1])
  cheek=.018*sum(math.exp(-(((xx-h*.081)/.025)**2+((yy+.033)/.032)**2)) for h in [-1,1])
  mouth=.009*math.exp(-((xx/.049)**4+((yy+.066)/.017)**2))
  return base+s*(nose+brow+cheek-.036*wells-mouth)
 p=lambda x,y,h:c+u*x+v*y+n*h
 for j in range(R+1):
  r=.018+(1-.018)*j/R
  for i in range(N):
   a=2*pi*i/N;x,y=shape(r,a);verts.append(p(x,y,height(x,y,r)));UV.append((x/(.27*s)+.5,y/(.33*s)+.5))
 faces=[tuple(range(N))]
 for j in range(R):
  for i in range(N):
   ids=(j*N+i,j*N+(i+1)%N,(j+1)*N+(i+1)%N,(j+1)*N+i)
   avg=sum((verts[q] for q in ids),Vector())/4-c;xx=avg.dot(u)/s;yy=avg.dot(v)/s
   eye=any(((xx-h*.051)/.029)**2+((yy-.027+h*.006)/.022)**2<1.10 for h in [-1,1])
   if not eye:faces.append(tuple(reversed(ids)))
 o=mesh(name+' carved hollow mask',verts,faces,shell,UV)
 for poly in o.data.polygons:poly.use_smooth=True
 mod=o.modifiers.new('Carved shell thickness','SOLIDIFY');mod.thickness=.006*s
 # Black recess behind the true apertures; small dark eyes never act as misleading targets.
 liner=[p(.112*s*cos(i*2*pi/36),.138*s*sin(i*2*pi/36),-.003*s) for i in range(36)]
 mesh(name+' deep interior lining',liner,[tuple(range(36))],back,[(.5+.5*cos(i*2*pi/36),.5+.5*sin(i*2*pi/36)) for i in range(36)])
 for h in [-1,1]:
  path=[]
  for t in range(16):
   a=2*pi*t/16;x=(h*.051+.029*cos(a))*s;y=(.027-h*.006+.020*sin(a))*s;rr=min(.99,math.hypot(x/(.125*s),y/(.151*s)));path.append(p(x,y,height(x,y,rr)+.002*s))
  curve(name+' rubbed carved eye lip',path,.0011*s,back,True)
 # Crooked engraved mouth, not cartoon face.
 path=[]
 for i in range(11):
  x=(-.047+.094*i/10)*s;y=((- .068 + .006*sin(i*.6+mode)-.017*(abs(i-5)/5)**2) if mode==1 else (-.062-.011*sin(i*.55+mode)+(i-5)*.0025*(-1 if mode==0 else 1)))*s;r=min(.99,math.hypot(x/(.125*s),y/(.151*s)));path.append(p(x,y,height(x,y,r)+.0025*s))
 curve(name+' carved mouth',path,.0065*s,back)
 # Thin rubbed lip edge beneath mouth.
 curve(name+' worn lower lip',[(x+v*(-.009*s)+n*.003*s) for x in path],.0014*s,edge)
 # Distinct curled horns, attached to sides and shaped by hand.
 for h in [-1,1]:
  H=[p(h*.087*s,.103*s,-.013*s),p(h*.113*s,.154*s,-.012*s),p(h*(.127+.012*mode)*s,.191*s,-.024*s),p(h*(.133-.011*mode)*s,.228*s,-.041*s)]
  if mode==0:H[-1]=p(h*.174*s,.216*s,-.046*s)
  if mode==2 and h==1:H[-1]=p(.156*s,.191*s,-.039*s)
  loft(name+' pointed worn horn',H,[(.030*s,.023*s),(.025*s,.020*s),(.014*s,.011*s),(.002*s,.002*s)],edge if mode==0 else shell,16,wobble=.08)
 # chin narrows to pointed ornament.
 loft(name+' tapered chin', [p(0,-.124*s,-.006*s),p(.006*s,-.178*s,-.012*s),p(-.006*s,-.216*s,-.030*s)],[(.035*s,.026*s),(.024*s,.015*s),(.003*s,.003*s)],shell,14)
 # Fine carved forehead scars and small metal pin on edge.
 for h in [-1,1]:
  points=[p(h*.073*s,.104*s,.027*s),p(h*.083*s,.079*s,.033*s),p(h*.077*s,.062*s,.039*s)]
  curve(name+' age incision',points,.0017*s,back)
def demons():
 ash=material('MaskPedestal_EbonizedWood','383237',.75,0,'wood');bru=material('MaskPedestal_OldBrass','8E714D',.57,.48,'metal');back=material('Mask_DeepHollows','251F26',.93);bone=material('Mask_WornIvoryEdges','817068',.78);plum=material('Mask_PlasterMauve','81717F',.86);umber=material('Mask_DriedWine','655459',.86);pale=material('Mask_AshViolet','948D85',.86)
 ring('Oval lacquered curio stand',V(0,.009,.012),Y,[(.278,.198,-.008),(.309,.225,.014),(.311,.225,.060),(.283,.205,.091),(.003,.003,.096)],ash,36,.005)
 ring('Decorative bronze rim',V(0,.1,.012),Y,[(.224,.208,-.008),(.249,.229,.006),(.247,.228,.018),(.217,.199,.027)],bru,36)
 ring('Inset dark painted display pad',V(0,.1,.012),Y,[(.216,.198,.013),(.216,.198,.025),(.002,.002,.025)],ash,36,.006)
 for c,s,col,mode in [(V(0,.355,-.045),.85,plum,1),(V(-.249,.199,.049),.61,umber,0),(V(.234,.211,.065),.59,pale,2)]:
  maskform('Three relic faces '+str(mode),c,s,col,back,bone,mode)
def mirror():
 wood=material('Mirror_WornWalnut','694A39',.69,0,'wood');dark=material('Mirror_DarkenedBack','48372C',.78,0,'wood');br=material('Mirror_PatinaBrass','9D805B',.45,.58,'metal');silver=material('Mirror_PewterRim','8F989B',.42,.65,'metal');glass=material('Mirror_QuietGlass','7597A1',.27,.62,'glass');fract=material('Mirror_DarkFractures','323A3C',.62);glint=material('Mirror_SilverChips','B0C4C7',.36,.45)
 c=V(0,.42,.015)
 ring('Shaped tabletop foot',V(0,.001,-.049),Y,[(.225,.115,0),(.255,.142,.019),(.251,.138,.049),(.225,.111,.072),(.002,.002,.072)],wood,40)
 loft('Scrolled bronze support',[(0,.068,-.119),(0,.111,-.133),(0,.177,-.117),(0,.255,-.071),(0,.318,-.056),(0,.369,-.04),(0,.421,-.039)],[(.041,.033),(.033,.035),(.028,.028),(.024,.022),(.030,.027),(.036,.030),(.045,.037)],br,20,wobble=.02)
 ring('Carved rear of oval frame',c,FU,[(.002,.002,-.063),(.24,.278,-.063),(.29,.322,-.047),(.306,.335,-.015),(.298,.33,.017),(.284,.316,.033),(.258,.289,.036),(.25,.281,.027)],dark,52,.005)
 ring('Profiled aged walnut frame',c,FU,[(.306,.335,-.018),(.304,.333,.003),(.291,.321,.023),(.278,.309,.035),(.264,.297,.044),(.257,.289,.044),(.251,.282,.033)],wood,52,.004)
 ring('Carved tarnished inner silver lip',c,FU,[(.264,.296,.037),(.263,.294,.044),(.252,.281,.049),(.246,.275,.047),(.244,.273,.041)],silver,52,.002)
 # Actual oval pane with shallow convex surface; quiet reflective response, no mirror cameras/actor silhouette.
 ring('Oval actual glass pane',c,FU,[(.001,.001,.048),(.12,.134,.048),(.241,.270,.043),(.245,.275,.041)],glass,48,.001)
 def pt(x,y,h=.047):return c+X*x+FT*y+FU*h
 impact=(-.048,.09)
 rays=[[( -.05,.09),(-.085,.146),(-.104,.196),(-.112,.243)],[( -.048,.09),(.014,.029),(.074,-.028),(.086,-.108),(.124,-.223)],[( -.048,.09),(-.107,.071),(-.157,.041),(-.201,.018),(-.237,-.006)],[( -.048,.09),(.027,.119),(.095,.115),(.165,.151),(.211,.13)],[(.074,-.028),(.136,-.005),(.197,-.037),(.232,-.091)],[( -.085,.146),(-.143,.170),(-.179,.191)]]
 for i,ray in enumerate(rays):
  curve('Naturally branched fracture '+str(i),[pt(x,y) for x,y in ray],.0018 if i<4 else .0012,fract)
  if i%2==0:curve('Silver edge on broken glass',[pt(x+.0013,y,.048) for x,y in ray],.0006,glint)
 a,b=impact
 mesh('Tiny missing silver chip at star impact',[pt(a-.006,b-.004,.048),pt(a+.003,b-.008,.048),pt(a+.009,b+.002,.048),pt(a-.004,b+.007,.048)],[(0,1,2,3)],fract)
 for j in range(5):
  ang=(j-2)*.34+pi/2;P=c+X*(.277*cos(ang))+FT*(.305*sin(ang))+FU*.044;sphere('Old riveted frame nail',P,(.005,.005,.004),br)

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
new,new_objs=group({'uncontrolled_anger':anger,'inner_demons':demons,'screaming_mirror':mirror}[kind],'MODEL | authored Blender replacement')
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
stats={'id':kind,'old_source':'ExpansionItemArt.Props.cs Sculpt cases 9,5,1 and Mask, exact coordinate geometry reconstructed; not Unity capture','old_triangles':n0,'old_bounds_Unity':unitybounds(bb0),'new_triangles':n,'new_bounds_Unity':unitybounds(bb),'roundtrip':{'meshes':1,'triangles':rt[1],'bounds_Unity':unitybounds(rt[0])},'materials':materials,'legacy_icon':'unchanged; review model only','pivot':'local origin at existing floor/parent anchor; Blender Z-up to Unity Y-up; front +Unity Z'}
with open(os.path.join(out,'manifest.json'),'w') as f:json.dump(stats,f,indent=2)
print(kind,stats['old_bounds_Unity'],stats['new_bounds_Unity'],n)
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=10;scene.cycles.use_denoising=True;scene.render.threads_mode='FIXED';scene.render.threads=2;scene.render.resolution_x=720;scene.render.resolution_y=480;scene.render.resolution_percentage=100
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
 for phase in ['before','after']:
  old.hide_render=phase!='before';new.hide_render=phase!='after';scene.render.filepath=os.path.join(out,angle+'-'+phase+'.png');bpy.ops.render.render(write_still=True)
old.hide_render=True;new.hide_render=False;bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,kind+'_Review.blend'))
