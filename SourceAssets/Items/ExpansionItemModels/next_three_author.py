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
 f=Old();ink=rgb({'sound_collapse':'53ABB7','broken_frequency':'D7A44F','nervous_system':'E6A94F'}[kind]);rim=tone(ink,.58);gleam=tone(ink,1.27);lead=rgb('48515D')
 if kind=='sound_collapse':
  a=V(0,.27,-.21);b=V(0,.47,.24);d=(b-a).normalized()
  f.bevel(V(0,.055,-.073),V(.50,.11,.45),Coal,.035);old_box(f,V(0,.148,-.135),V(.22,.13,.17),lead)
  f.cyl(a-d*.07,a+d*.06,.11,.118,10,Pewter)
  oldhorn(f,a,b,[.12,.143,.19,.27,.339],10,rim)
  oldhorn(f,a+d*.11,b+d*.008,[.083,.095,.142,.225,.306],10,Black,True)
  f.torus(b,d,.325,.022,12,4,gleam);f.torus(a.lerp(b,.57),d,.214,.014,10,4,ink)
 elif kind=='broken_frequency':
  f.bevel(V(0,.225,0),V(.69,.42,.28),Wood,.043);old_box(f,V(0,.075,0),V(.56,.14,.22),Coal)
  f.bevel(V(-.107,.242,.152),V(.387,.256,.039),lead,.023)
  for i in range(6):old_box(f,V(-.107,.153+i*.035,.175),V(.328-.011*i,.011,.008),Black)
  f.oval(V(.204,.255,.168),Z,.085,.098,.025,11,Brass);f.oval(V(.204,.255,.184),Z,.055,.068,.017,9,ink)
  f.rod(V(.204,.253,.197),V(.233,.294,.198),.009,4,Black);f.rod(V(-.234,.413,-.034),V(-.287,.613,-.046),.016,5,Pewter);f.rod(V(-.287,.613,-.046),V(-.143,.676,-.094),.010,5,ink);f.rod(V(-.092,.68,-.125),V(-.004,.724,-.148),.010,5,Pewter)
 else:
  f.bevel(V(0,.081,0),V(.62,.16,.51),Coal,.06);f.bevel(V(0,.163,0),V(.51,.041,.428),Oxide,.028);f.torus(V(0,.239,0),Y,.11,.025,9,4,gleam)
  core=V(0,.255,-.010)
  for b in range(6):
   a=b*pi/3+.27;ray=V(cos(a),0,sin(a));tang=Y.cross(ray);last=core
   for j in range(1,6):
    u=j/5;to=core+V(ray.x*1.18,0,ray.z*.89)*(u*.219)+tang*(.032*sin(u*7+b)*sin(u*pi))+Y*(sin(u*pi)*.097)
    f.rod(last,to,.016 if j<3 else .012,5,ink if j%3==0 else Bone);last=to
   f.cyl(last-Y*.098,last-Y*.004,.032,.023,7,Brass)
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
def horn():
 wood=material('Collapse_BlackenedWalnut','55423B',.76,0,'wood')
 trim=material('Collapse_RubbedEdges','8B6447',.65,0,'wood')
 br=material('Collapse_OxidisedBrass','9A7647',.48,.68,'metal')
 teal=material('Collapse_Verdigris','426A68',.56,.54,'metal')
 inner=material('Collapse_BellInterior','617C75',.56,.52,'metal')
 black=material('Collapse_DeepThroat','242523',.85)
 box('Rounded wooden sound box',(0,.055,-.073),(.49,.11,.44),wood,.026,4)
 box('Fine moulded foot',(0,.022,-.073),(.50,.037,.45),trim,.014)
 box('Tarnished phonograph neck bracket',(0,.148,-.135),(.21,.125,.16),wood,.017)
 for x in [-.19,.19]:
  for z in [-.22,.075]:screw('Mount screw',V(x,.105,z),Y,.010,br,black)
 a=V(0,.27,-.21);b=V(0,.47,.24);axis=(b-a).normalized();u=X;v=axis.cross(u)
 ring('Rotary collar',a,axis,[(.094,.094,-.066),(.107,.107,-.048),(.122,.122,-.015),(.121,.121,.046),(.105,.105,.063),(.088,.088,.055)],br,40,.006)
 # The continuous fluted bell wall is a closed lathed sheet with a real hollow interior.
 prof=[(0,.113),(.12,.120),(.25,.136),(.39,.159),(.52,.190),(.65,.231),(.78,.272),(.89,.307),(1,.333)]
 N=72;verts=[];uv=[]
 section=[(t,r,0) for t,r in prof]+[(1,.329,1)]+[(t,max(.070,r-.012),1) for t,r in reversed(prof[:-1])]+[(0,.113,0)]
 for i,(t,r,z) in enumerate(section):
  c=a.lerp(b,t)
  for j in range(N):
   th=2*pi*j/N
   wav=(.070*sin(8*th+.15)+.012*cos(5*th-.4))*t*t+.005*sin(3*th+t*3)
   verts.append(c+(u*cos(th)+v*sin(th))*r*(1+wav));uv.append((j/N,i/(len(section)-1)))
 faces=[];slots=[]
 for i in range(len(section)-1):
  for j in range(N):
   faces.append((i*N+j,i*N+(j+1)%N,(i+1)*N+(j+1)%N,(i+1)*N+j));slots.append(1 if i>=len(prof) else (2 if i in (0,1,7) else 0))
 o=mesh('Fluted, rolled and patinated horn',verts,faces,teal,uv);o.data.materials.append(inner);o.data.materials.append(br)
 for p,ix in zip(o.data.polygons,slots):p.material_index=ix;p.use_smooth=True
 lip=[]
 for j in range(96):
  th=2*pi*j/96;wav=.070*sin(8*th+.15)+.012*cos(5*th-.4)+.005*sin(3*th+3);lip.append(b+(u*cos(th)+v*sin(th))*.333*(1+wav))
 curve('Rolled fluted brass bell lip',lip,.012,br,True)
 p=a.lerp(b,.55);ring('Soldered antique reinforcing band',p,axis,[(.207,.207,-.014),(.216,.216,-.012),(.218,.218,.012),(.207,.207,.015),(.207,.207,-.014)],br,48,.009)
 ring('Dark acoustic throat',a+axis*.018,axis,[(.001,.001,0),(.093,.093,0),(.093,.093,.015),(.001,.001,.015)],black,36,0)
 for j in range(8):
  th=(j*2*pi+pi/2-.15)/8;pts=[]
  for t,r in prof[2:]:
   c=a.lerp(b,t);pts.append(c+(u*cos(th)+v*sin(th))*r*1.015)
  curve('Faint formed brass rib',pts,.0019,br)
def radio():
 wood=material('Frequency_WalnutVeneer','806047',.71,0,'wood')
 edge=material('Frequency_RubbedBakelite','46352F',.64,0,'wood')
 brass=material('Frequency_TarnishedDial','AD8953',.49,.55,'metal')
 grill=material('Frequency_WovenSpeaker','A29A7B',.88,0,'cloth')
 dark=material('Frequency_GrilleRecess','292B29',.85)
 glass=material('Frequency_AmberDialGlass','D2A764',.28,.25,'glass')
 steel=material('Frequency_AntennaSteel','969CA0',.43,.68,'metal')
 oxide=material('Frequency_CopperWire','A36344',.58,.5,'metal')
 box('Bakélite rounded pedestal',(0,.046,0),(.56,.09,.22),edge,.014)
 box('Rounded old radio cabinet',(0,.225,0),(.69,.42,.28),wood,.038,5)
 box('Recessed dial face',(0,.234,.143),(.62,.32,.034),edge,.021,4)
 box('Woven cloth speaker',(-.111,.242,.17),(.381,.252,.024),grill,.023,4)
 for i in range(7):
  y=.152+i*.028
  box('Rounded grille rib',(-.111,y,.185),(.332-.012*abs(i-3),.012,.013),dark,.004,3)
 # Thin period-correct analog tuner; engraved scale with unequal ticks and a slender moving needle.
 c=V(.205,.254,.177)
 ring('Pressed brass tuning bezel',c,Z,[(.073,.089,-.014),(.086,.098,-.007),(.089,.101,.008),(.076,.085,.019),(.062,.075,.019),(.059,.072,.012)],brass,48,.004)
 ring('Worn dial glass',c,Z,[(.001,.001,.012),(.062,.075,.012),(.061,.074,.019),(.001,.001,.019)],glass,48,0)
 for i in range(13):
  th=pi*.14+i*pi*1.73/12;a=V(c.x+.051*cos(th),c.y+.065*sin(th),.198);b=V(c.x+(.040 if i%3==0 else .046)*cos(th),c.y+(.051 if i%3==0 else .058)*sin(th),.198)
  curve('Dial engraved tick',[a,b],.0018,dark)
 curve('Long radio tuning needle',[c+Z*.023,c+V(.033,.048,.024)],.0029,oxide)
 sphere('Dial center rivet',c+Z*.024,(.006,.006,.004),brass)
 for x in [-.285,.284]:
  screw('Radio fascia screw',V(x,.105,.16),Z,.009,brass,dark)
 for x in [-.25,.25]:
  box('Rubber foot',(x,.014,-.055),(.084,.025,.11),edge,.006)
 # Real telescoping snapped antenna, with oxidised discontinuity and a visible crooked copper core.
 start=V(-.234,.419,-.034);mid=V(-.287,.61,-.046);end=V(-.148,.675,-.092)
 rod('Antenna mounting joint',start-Y*.006,start+Y*.018,.022,brass,.019,20)
 rod('Bent telescoping sleeve',start,mid,.015,steel,.009,16);rod('Broken top segment',mid,end,.009,steel,.006,14)
 rod('Detached short bent antenna segment',V(-.092,.680,-.125),V(-.004,.724,-.148),.008,steel,.005,14)
 curve('Exposed bent copper core holding the snapped sleeve',[end,end+V(.012,.012,-.006),V(-.121,.660,-.110),V(-.092,.680,-.125)],.0032,oxide)
 # Small brass badge and rear vent slits make the shape readable from elevated camera.
 box('Brass maker plate',(-.06,.405,.10),(.155,.012,.046),brass,.006)
 for i in range(5):box('Top ventilation slot',(.07+i*.04,.436,-.05),(.022,.003,.075),dark,.001)
def nervous():
 wood=material('Nerves_EbonizedOak','4F4540',.74,0,'wood')
 base=material('Nerves_BakeliteBoard','7A4B3A',.7,0,'wood')
 ivory=material('Nerves_CeramicTerminals','C6BDA0',.78)
 metal=material('Nerves_BrassContacts','9A784A',.48,.62,'metal')
 copper=material('Nerves_ExposedCopper','A86940',.53,.61,'metal')
 dark=material('Nerves_SootedCore','29252A',.88)
 cloth=material('Nerves_FadedCreamBraid','A3997D',.87,0,'cloth')
 red=material('Nerves_BrittleRedInsulation','A9603B',.80,0,'cloth')
 green=material('Nerves_OldOliveInsulation','68705A',.78,0,'cloth')
 box('Radio repair junction block',(0,.081,0),(.62,.16,.51),wood,.047,4)
 box('Brown inset Bakelite panel',(0,.163,0),(.51,.041,.428),base,.025,4)
 for x in [-.23,.23]:
  for z in [-.18,.18]:screw('Old countersunk panel screw',V(x,.184,z),Y,.013,metal,dark)
 core=V(0,.242,-.01)
 ring('Ribbed cracked coil inner spool',core,Y,[(.001,.001,-.054),(.095,.095,-.054),(.103,.103,-.041),(.093,.093,.036),(.108,.108,.043),(.103,.103,.057),(.001,.001,.057)],dark,40,.006)
 ring('Aged porcelain dielectric flange',core,Y,[(.084,.084,.026),(.117,.117,.037),(.119,.119,.052),(.101,.101,.063),(.083,.083,.05)],ivory,40,.01)
 path=[]
 for i in range(145):
  t=i/144;ang=t*2*pi*9
  path.append(core+V(.099*cos(ang),-.024+.066*t,.099*sin(ang)))
 curve('Nine visible tightly wound copper coil turns',path,.0032,copper)
 screw('Main coil terminal',core+Y*.063,Y,.021,metal,dark)
 for b in range(6):
  a=b*pi/3+.27;ray=V(cos(a),0,sin(a));tang=Y.cross(ray);last=core;pts=[]
  for j in range(18):
   t=j/17
   pts.append(core+V(ray.x*1.18,0,ray.z*.89)*(t*.219)+tang*(.023*sin(t*7+b)*sin(t*pi))+Y*(.013+sin(t*pi)*(.092+.012*(b%2))))
  end=pts[-1]
  # Six genuine curved rubber/cloth leads with metal connector endings on ceramic insulating posts.
  curve('Aged insulated radial lead '+str(b),pts,.013 if b%2==0 else .011,[cloth,red,green][b%3])
  ring('Isolating porcelain terminal '+str(b),end,Y,[(.001,.001,-.092),(.028,.028,-.092),(.032,.032,-.082),(.022,.022,-.057),(.031,.031,-.042),(.021,.021,-.021),(.018,.018,.006),(.001,.001,.006)],ivory,20,.02)
  screw('Brass contact top '+str(b),end+Y*.010,Y,.018,metal,dark)
  for j in range(2):
   p=pts[-3-j];curve('Exposed copper at worn insulation end',[p+tang*.009,p+Y*.009],.0025,copper)
 # Small paper identification strip and a missing enamel corner.
 box('Faded repair label',(0,.185,.165),(.172,.005,.028),ivory,.003)
 for i in range(5):box('Hand stamped tiny label mark',(-.06+i*.029,.189,.164),(.014,.002,.006),dark,.001)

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
new,new_objs=group({'sound_collapse':horn,'broken_frequency':radio,'nervous_system':nervous}[kind],'MODEL | authored Blender replacement')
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
stats={'id':kind,'old_source':'ExpansionItemArt.Props.cs Sculpt cases 0,2,3, exact coordinate geometry reconstructed; not Unity capture','old_triangles':n0,'old_bounds_Unity':unitybounds(bb0),'new_triangles':n,'new_bounds_Unity':unitybounds(bb),'roundtrip':{'meshes':1,'triangles':rt[1],'bounds_Unity':unitybounds(rt[0])},'materials':materials,'legacy_icon':'unchanged; review model only','pivot':'local origin at existing floor/parent anchor; Blender Z-up to Unity Y-up; front +Unity Z'}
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
