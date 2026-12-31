import bpy, math, sys, json, numpy as np
from pathlib import Path
from mathutils import Vector, Quaternion, Euler, Matrix
from math import sin,cos,pi,sqrt,exp
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(exist_ok=True,parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
M=lambda p: Vector((p[0],-p[2],p[1]))
# Original surface materials, authored small 384px maps. No stock or copyrighted media.
mat={};rng=np.random.default_rng(8644);N=384; Y,X=np.mgrid[0:N,0:N].astype(float)/N
spec={
 'Wood':((.45,.29,.16),.64,'wood'), 'Mask':((.51,.37,.20),.61,'wood'),
 'Coat':((.24,.105,.094),.89,'cloth'), 'Cuff':((.18,.19,.175),.94,'cloth'),
 'ClothTrim':((.35,.24,.14),.91,'cloth'), 'Shoes':((.15,.095,.07),.74,'wood'),
 'Brass':((.37,.25,.13),.50,'metal'),'Twine':((.52,.40,.25),.94,'cloth'),
 'Void':((.026,.018,.016),.98,'cloth'),'Skin':((.30,.26,.225),.72,'skin'),
 'Nail':((.33,.29,.23),.53,'skin'),'SkinFold':((.24,.19,.16),.78,'skin')}
def mkmat(name,c,rough,kind):
 n=rng.normal(0,1,(N,N)); waves=(sin(0) if False else np.sin((X+np.sin(Y*13)*.018+np.sin(Y*37)*.009)*2*pi*15))
 if kind=='wood': h=.52+.19*waves+.075*np.sin((X+np.sin(Y*19)*.026)*2*pi*47)+.035*n;v=.79+.20*h+.024*waves+.04*n+.04*np.sin(Y*9+X*3)
 elif kind=='cloth': h=.5+.09*np.sin(X*2*pi*96)*np.sin(Y*2*pi*104)+.05*n;v=.82+.17*h+.085*n+.045*np.sin(X*17+Y*12)
 elif kind=='skin': h=.5+.055*n+.05*np.sin(X*31+Y*13)*np.sin(Y*23-X*11);v=.86+.19*h+.055*n+.045*np.sin(X*19+Y*27)
 else: h=.5+.04*n+.08*np.sin(Y*49+np.sin(X*22));v=.85+.14*h+.09*n
 v=np.clip(v,.55,1.22);color=np.zeros((N,N,4));color[:,:,:3]=np.clip(v[:,:,None]*np.array(c)[None,None,:],0,1);color[:,:,3]=1
 img=bpy.data.images.new('FP_Summon_'+name+'_Albedo',N,N,alpha=True);img.pixels.foreach_set(color.astype(np.float32).ravel());img.filepath_raw=str(out/(img.name+'.png'));img.file_format='PNG';img.save()
 dx=np.roll(h,-1,axis=1)-np.roll(h,1,axis=1);dy=np.roll(h,-1,axis=0)-np.roll(h,1,axis=0);norm=np.stack((-dx*.65,-dy*.65,np.ones_like(h)),axis=2);norm=norm/np.linalg.norm(norm,axis=2)[:,:,None];norm=np.concatenate((norm*.5+.5,np.ones((N,N,1))),axis=2)
 normal=bpy.data.images.new('FP_Summon_'+name+'_Normal',N,N,alpha=True);normal.colorspace_settings.name='Non-Color';normal.pixels.foreach_set(norm.astype(np.float32).ravel());normal.filepath_raw=str(out/(normal.name+'.png'));normal.file_format='PNG';normal.save()
 m=bpy.data.materials.new('FP_Summon_'+name);m.use_nodes=True;m.diffuse_color=(*c,1);nt=m.node_tree;b=nt.nodes.get('Principled BSDF');b.inputs['Roughness'].default_value=rough;b.inputs['Metallic'].default_value=.22 if kind=='metal' else .0
 t=nt.nodes.new('ShaderNodeTexImage');t.image=img;nt.links.new(t.outputs['Color'],b.inputs['Base Color']);t2=nt.nodes.new('ShaderNodeTexImage');t2.image=normal;nm=nt.nodes.new('ShaderNodeNormalMap');nm.inputs['Strength'].default_value=.26 if kind=='skin' else .45;nt.links.new(t2.outputs['Color'],nm.inputs['Color']);nt.links.new(nm.outputs['Normal'],b.inputs['Normal']);mat[name]=m
for name,(color,rough,kind) in spec.items():mkmat(name,color,rough,kind)
oldpal=[]
for j,pal in enumerate([[(50,38,53),(141,84,67),(217,180,136),(116,51,60)],[(60,47,63),(147,112,132),(213,176,168),(76,67,89)]]):
 a=[]
 for i,c in enumerate(pal):
  m=bpy.data.materials.new('Legacy_'+str(j)+'_'+str(i));m.diffuse_color=(*[x/255 for x in c],1);m.use_nodes=True;b=m.node_tree.nodes.get('Principled BSDF');b.inputs['Base Color'].default_value=m.diffuse_color;b.inputs['Roughness'].default_value=1;a.append(m)
 oldpal.append(a)
class Mesh:
 def __init__(self):self.v=[];self.f=[];self.uv=[];self.mi=[];self.sm=[];self.materials=[]
 def add(self,v,faces,uv,m,smooth=True):
  idx=len(self.v);self.v.extend(v)
  if m not in self.materials:self.materials.append(m)
  for f,c in zip(faces,uv):self.f.append(tuple(i+idx for i in f));self.uv.append(c);self.mi.append(self.materials.index(m));self.sm.append(smooth)
 def loft(self,rings,m,n=24,axis=1,deform=None):
  # rings: axial position, center transverse 0,center transverse 1, two radii.
  v=[];f=[];uv=[];K=len(rings)
  for k,(a,c1,c2,r1,r2) in enumerate(rings):
   for j in range(n):
    th=2*pi*j/n;p=[c1+r1*cos(th),a,c2+r2*sin(th)] if axis==1 else [c1+r1*cos(th),c2+r2*sin(th),a]
    if deform:p=deform(p,th,k)
    v.append(tuple(p))
  for k in range(K-1):
   for j in range(n):
    j2=(j+1)%n;f.append((k*n+j,k*n+j2,(k+1)*n+j2,(k+1)*n+j));uv.append(((j/n,k/(K-1)),((j+1)/n,k/(K-1)),((j+1)/n,(k+1)/(K-1)),(j/n,(k+1)/(K-1))))
  for k in (0,K-1):
   p=tuple(sum(v[k*n+j][i] for j in range(n))/n for i in range(3));idx=len(v);v.append(p)
   for j in range(n):
    j2=(j+1)%n;f.append((idx,k*n+j2,k*n+j) if k==0 else (idx,k*n+j,k*n+j2));uv.append(((.5,.5),(.5+.48*cos(2*pi*j/n),.5+.48*sin(2*pi*j/n)),(.5+.48*cos(2*pi*j2/n),.5+.48*sin(2*pi*j2/n))))
  self.add(v,f,uv,m)
 def tube(self,points,radii,m,n=16,ell=1.,smooth=True):
  pts=[Vector(p) for p in points];v=[];f=[];uv=[];K=len(pts)
  for k,(p,r) in enumerate(zip(pts,radii)):
   t=(pts[min(k+1,K-1)]-pts[max(0,k-1)]).normalized();up=Vector((0,1,0)) if abs(t.y)<.85 else Vector((1,0,0));right=up.cross(t).normalized();b=t.cross(right).normalized()
   for j in range(n):a=2*pi*j/n;v.append(tuple(p+r*(right*cos(a)+b*sin(a)*ell)))
  for k in range(K-1):
   for j in range(n):
    j2=(j+1)%n;f.append((k*n+j,k*n+j2,(k+1)*n+j2,(k+1)*n+j));uv.append(((j/n,k/(K-1)),((j+1)/n,k/(K-1)),((j+1)/n,(k+1)/(K-1)),(j/n,(k+1)/(K-1))))
  for k in (0,K-1):
   idx=len(v);v.append(tuple(pts[k]));
   for j in range(n):j2=(j+1)%n;f.append((idx,k*n+j2,k*n+j) if k==0 else (idx,k*n+j,k*n+j2));uv.append(((.5,.5),(.5+.48*cos(2*pi*j/n),.5+.48*sin(2*pi*j/n)),(.5+.48*cos(2*pi*j2/n),.5+.48*sin(2*pi*j2/n))))
  self.add(v,f,uv,m,smooth)
 def oval(self,c,r,m,n=24,k=12):
  # Smooth custom rounded loft, capped with tiny rings not duplicate pole verts.
  rings=[]
  for i in range(k+1):
   a=-pi/2+pi*i/k; rings.append((c[1]+r[1]*sin(a),c[0],c[2],max(.0003,r[0]*cos(a)),max(.0003,r[2]*cos(a))))
  self.loft(rings,m,n)
 def plate(self,outline,back,front,m,horizontal=False):
  # exact legacy reference: faceted outline extrusion, no artist additions.
  v=[];f=[];uv=[];n=len(outline)
  for d in [back,front]:
   for x,y in outline:v.append((x,d,y) if horizontal else (x,y,d))
  f.extend([tuple(reversed(range(n))),tuple(range(n,2*n))]);uv.extend([tuple((0,0) for _ in range(n))]*2)
  for i in range(n):j=(i+1)%n;f.append((i,j,j+n,i+n));uv.append(((0,0),(1,0),(1,1),(0,1)))
  self.add(v,f,uv,m,False)
 def make(self,name,pivot):
  mesh=bpy.data.meshes.new(name+'_Geometry');mesh.from_pydata([M(v) for v in self.v],[],self.f);mesh.update();layer=mesh.uv_layers.new(name='UVMap')
  for m in self.materials:mesh.materials.append(m)
  for p,coords,mi,sm in zip(mesh.polygons,self.uv,self.mi,self.sm):
   p.material_index=mi;p.use_smooth=sm
   for k,c in zip(p.loop_indices,coords):layer.data[k].uv=c
  obj=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(obj);obj.location=M(pivot);bpy.ops.object.select_all(action='DESELECT');obj.select_set(True);bpy.context.view_layer.objects.active=obj;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT');return obj
# Five separate exact pivot parts. All coordinates below in Unity local XYZ, mapped to Blender (x,-z,y).
PIV0=[('SpoolCoat',(0,0,0)),('WoodenMask',(0,.77,.003)),('ShoulderL',(-.13,.61,.014)),('ShoulderR',(.13,.61,.014)),('HipHinge',(0,.30,0))]
PIV1=[('PalmCuff',(0,0,0))]
for i in range(4):
 x=-.117 if i==3 else -.068+i*.065;z=-.017 if i==3 else .095+(.022 if i==1 else 0);PIV1.append(('Digit'+str(i),(x,.012,z)))
def puppet(new):
 arr=[];t=Mesh();p=oldpal[0]
 if not new:
  t.plate([(-.15,.47),(-.098,.29),(.116,.29),(.161,.47),(.128,.67),(-.135,.68)],-.064,.061,p[1]);t.plate([(-.113,.50),(-.082,.31),(.074,.34),(.131,.60),(.045,.64)],.062,.078,p[3]);t.tube([(0,.64,.026),(0,.76,.008)],[.047,.039],p[0],6,smooth=False)
  for i in range(3):y=.37+i*.072;t.tube([(.009,y,.074),(.024,y+.014,.094)],[.014,.010],p[2],6,smooth=False)
  for a,b in [((-.12,.65,-.049),(-.091,1.08,-.073)),((.12,.64,-.049),(.04,1.13,-.073))]:t.tube([a,b],[.009,.004],p[2],6,smooth=False)
 else:
  t.loft([(.29,0,0,.104,.047),(.31,-.006,.002,.117,.052),(.35,-.005,.004,.117,.061),(.40,-.008,.005,.12,.064),(.47,.001,.004,.148,.073),(.54,.002,.003,.14,.071),(.61,0,0,.131,.062),(.65,-.003,.002,.13,.057),(.68,-.006,.003,.086,.045)],mat['Coat'],32,deform=lambda p,a,k:(p[0]*(1+.035*sin(a*7+k*.73)),p[1]+.005*sin(a*3+1)*((k==0) or (k==8)),p[2]*(1+.10*cos(a*6+k*.9))))
  # Sewn crossed lapels and turn-down collar: thick rounded folded fabric, not a flat overlay.
  t.tube([(-.088,.65,.045),(-.051,.60,.062),(-.024,.54,.071),(.008,.48,.074)],[.015,.014,.011,.007],mat['ClothTrim'],12,.45)
  t.tube([(.081,.642,.049),(.056,.605,.058),(.017,.554,.073),(-.012,.516,.074)],[.017,.014,.012,.007],mat['Coat'],12,.55)
  t.tube([(-.08,.32,.053),(-.042,.388,.067),(-.024,.46,.075),(-.018,.518,.076)],[.0035]*4,mat['ClothTrim'],9)
  t.tube([(0,.64,.018),(0,.71,.009),(0,.76,.008)],[.043,.036,.038],mat['Wood'],18)
  for i in range(3):
   y=.37+i*.072;t.oval((.025,y,.069),(.011,.013,.008),mat['Brass'],16,8)
   t.tube([(.018,y-.004,.077),(.031,y+.003,.078)],[.0018,.0018],mat['Void'],8)
  for side in (-1,1):
   # Cloth seam at shoulder and hem, worn short stitches rather than clutter.
   t.tube([(side*.12,.634,.017),(side*.131,.586,.029),(side*.125,.53,.039)],[.0035,.0031,.0029],mat['ClothTrim'],8)
   for j in range(5):
    y=.302+.002*sin(j);x=side*(.041+j*.012);t.tube([(x,y,.046),(x+side*.007,y+.005,.047)],[.0015,.0015],mat['ClothTrim'],7)
  for pts in [[(-.12,.65,-.049),(-.111,.76,-.063),(-.106,.93,-.068),(-.091,1.08,-.073)],[(.12,.64,-.049),(.097,.79,-.063),(.064,1.02,-.071),(.04,1.13,-.073)]]:t.tube(pts,[.0055,.004,.003,.0024],mat['Twine'],10)
 arr.append(t);h=Mesh()
 if not new:
  h.plate([(-.095,-.01),(-.076,-.072),(.035,-.087),(.104,-.029),(.111,.092),(.046,.134),(-.083,.115)],-.064,.065,p[2]);h.plate([(-.074,.045),(-.03,.027),(-.008,.062),(-.032,.077)],.066,.077,p[0]);h.plate([(.025,.055),(.058,.025),(.085,.046),(.067,.081)],.066,.077,p[0]);h.tube([(-.055,-.039,.070),(.039,-.042,.077)],[.008,.012],p[3],6,smooth=False)
 else:
  # Sculpted oval walnut face, asymmetric worn edges and recessed orbital sockets.
  def radii(y):
   keys=[(-.087,.043,.039),(-.079,.055,.049),(-.06,.071,.056),(-.025,.089,.063),(.01,.10,.063),(.045,.106,.066),(.078,.106,.064),(.105,.092,.057),(.123,.067,.041),(.134,.024,.016)]
   for k in range(len(keys)-1):
    a,b=keys[k],keys[k+1]
    if a[0]<=y<=b[0]+1e-6:
     u=(y-a[0])/(b[0]-a[0]);return (a[1]+(b[1]-a[1])*u,a[2]+(b[2]-a[2])*u)
   return keys[-1][1:]
  def shape(p,th,k):
   x,y,z=p
   x+=.003*sin(y*37)+.002*cos(th*3)*sin(y*14)
   if z>0:
    depress=.020*exp(-((x+.043)/.035)**2-((y-.053)/.024)**2)+.018*exp(-((x-.048)/.032)**2-((y-.057)/.024)**2)
    nose=.019*exp(-(x/.019)**2-((y-.020)/.037)**2)
    groove=.012*exp(-((y+.042-.012*x/.055+ .009*(x/.055)**2)/.0038)**2-(x/.051)**6)
    z+=nose-depress-groove
   return (x,y,z)
  rings=[]
  for i in range(36):y=-.087+(.221*i/35);rx,rz=radii(y);rings.append((y,0,-.001,rx,rz))
  h.loft(rings,mat['Mask'],48,deform=shape)
  # Dark narrow socket inlays nestled behind the brow surface. No cartoon pupils.
  h.oval((-.043,.053,.040),(.022,.009,.006),mat['Void'],24,10);h.oval((.048,.057,.041),(.020,.008,.006),mat['Void'],24,10)
  # Subtle carved brows in aged darker wood, asymmetric cheek seam and mouth.
  h.tube([(-.077,.074,.042),(-.050,.076,.050),(-.024,.068,.049)],[.0024,.0030,.0018],mat['Wood'],10)
  h.tube([(.019,.070,.05),(.049,.080,.053),(.079,.079,.038)],[.0020,.0027,.0018],mat['Wood'],10)
  h.tube([(-.045,-.050,.049),(-.021,-.040,.054),(.006,-.043,.055),(.040,-.051,.049)],[.0018,.0032,.0027,.0015],mat['Void'],9)
  h.tube([(.071,.098,.039),(.079,.077,.041),(.069,.055,.047),(.081,.030,.043)],[.0016,.0013,.0015,.0010],mat['Wood'],8)
  h.tube([(-.082,-.011,.032),(-.073,-.028,.042),(-.060,-.055,.035)],[.0015,.0013,.0011],mat['Wood'],8)
 arr.append(h)
 for side in (-1,1):
  a=Mesh();should=(side*.025,-.015,-.004);el=(side*.104,-.167,.004);w=(side*.139,-.28,.083);end=(side*.164,-.349,.109)
  if not new:a.tube([should,el],[.046,.032],p[3],6,smooth=False);a.tube([el,w],[.031,.024],p[1],6,smooth=False);a.tube([w,end],[.033,.017],p[2],6,smooth=False)
  else:
   a.oval(should,(.039,.041,.039),mat['Wood'],20,10)
   a.tube([should,(side*.041,-.052,-.007),(side*.065,-.104,-.003),(side*.084,-.139,.001),el],[.043,.043,.037,.033,.031],mat['Coat'],20,1.0)
   a.oval(el,(.032,.032,.029),mat['Wood'],20,10);a.tube([el,(side*.115,-.203,.024),(side*.129,-.248,.053),w],[.029,.026,.023,.023],mat['Wood'],18,.93)
   a.tube([(side*.128,-.242,.047),(side*.134,-.263,.067),w],[.028,.027,.027],mat['ClothTrim'],16,.9)
   a.tube([w,(side*.146,-.307,.092),(side*.158,-.334,.104),end],[.026,.030,.023,.014],mat['Mask'],20,.7)
   for j in range(2):a.tube([(side*(.144+j*.013),-.316,.112),(side*(.15+j*.012),-.337,.116)],[.0015,.001],mat['Wood'],8)
  arr.append(a)
 legs=Mesh()
 for side in (-1,1):
  hip=(side*.061,.019,0);knee=(side*.081,-.136,.031);ankle=(side*.096,-.229,side*.018)
  if not new:legs.tube([hip,knee],[.044,.031],p[0],6,smooth=False);legs.tube([knee,ankle],[.030,.027],p[1],6,smooth=False);legs.tube([(ankle[0],ankle[1],ankle[2]-.014),(ankle[0],ankle[1],ankle[2]+.089)],[.039,.029],p[0],6,smooth=False)
  else:
   legs.tube([hip,(side*.07,-.04,.012),(side*.076,-.10,.027),knee],[.042,.039,.034,.029],mat['Cuff'],20)
   legs.oval(knee,(.028,.028,.03),mat['Wood'],20,10);legs.tube([knee,(side*.087,-.18,.022),ankle],[.028,.025,.026],mat['Wood'],18)
   legs.oval((ankle[0],ankle[1]+.002,ankle[2]+.030),(.032,.032,.064),mat['Shoes'],24,12)
   legs.tube([(ankle[0]-.023,ankle[1]-.019,ankle[2]-.010),(ankle[0]-.027,ankle[1]-.019,ankle[2]+.03),(ankle[0],ankle[1]-.019,ankle[2]+.087),(ankle[0]+.027,ankle[1]-.019,ankle[2]+.03),(ankle[0]+.023,ankle[1]-.019,ankle[2]-.010)],[.0035]*5,mat['ClothTrim'],8)
 arr.append(legs);return [m.make((('New_' if new else 'Old_')+'Doll_'+name),pivot) for m,(name,pivot) in zip(arr,PIV0)]
def hand(new):
 arr=[];p=oldpal[1];m=Mesh()
 if not new:
  m.plate([(-.13,-.20),(-.146,-.048),(-.111,.105),(-.052,.145),(.095,.126),(.151,.068),(.124,-.077),(.059,-.198)],-.050,.050,p[1],True)
  m.plate([(-.091,-.102),(-.10,.076),(-.051,.135),(.087,.118),(.108,.041),(.053,-.104)],.050,.058,p[2],True)
  m.plate([(-.146,-.211),(-.13,-.097),(.119,-.078),(.103,-.208),(.053,-.181),(.014,-.234),(-.035,-.196),(-.092,-.223)],-.070,.064,p[3],True)
  m.tube([(-.115,.060,-.119),(.10,.067,-.103)],[.016,.013],p[0],6,smooth=False)
 else:
  # Bowed dorsal palm and tapered wrist, four digit roots remain original.
  rings=[(-.20,-.009,0,.090,.042),(-.16,-.007,.001,.106,.045),(-.10,-.002,.005,.12,.048),(-.04,-.002,.004,.136,.050),(.016,.000,.004,.141,.051),(.062,-.004,.004,.139,.048),(.098,-.009,.006,.112,.040),(.123,-.012,.01,.088,.034),(.144,-.027,.007,.051,.026)]
  def shape(v,a,k):
   x,y,z=v
   if y>0:
    y+=.010*exp(-((z-.085)/.035)**2)*(exp(-((x+.06)/.022)**2)+exp(-((x-.003)/.021)**2)+exp(-((x-.063)/.022)**2))
    y+=.003*sin(x*65)*exp(-((z+.025)/.1)**2)
    for x0 in (-.064,-.003,.061):
     xt=x0*(.74+.26*min(1,max(0,(z+.075)/.15)));y+=.005*exp(-((x-xt)/.017)**2-((z+.005)/.083)**2)
   return (x,y,z)
  m.loft(rings,mat['Skin'],40,axis=2,deform=shape)
  # Old sleeve fabric ring with irregular torn edge, actual cuff thickness.
  rings=[]
  for k,z in enumerate([-.230,-.214,-.18,-.125,-.081]):rings.append((z,-.008,0,.126 if k==0 else .132-.002*k,.059 if k==0 else .066-.001*k))
  def cuff(v,a,k):
   x,y,z=v;z+=.014*sin(a*5+.9)+.007*sin(a*9+2) if k==0 else (.006*sin(a*4) if k==4 else .002*sin(a*7));return(x*(1+.025*sin(a*8)),y*(1+.07*cos(a*7+k)),z)
  m.loft(rings,mat['Cuff'],40,axis=2,deform=cuff)
  # Folded cuff seam and a faint tear stitched through old yarn.
  pts=[(-.008+.126*cos(2*pi*j/40),.062*sin(2*pi*j/40),-.115+.005*sin(2*pi*j/40*4)) for j in range(41)]
  m.tube(pts,[.004]*len(pts),mat['ClothTrim'],8)
  for i in range(5):x=-.08+i*.026;m.tube([(x,.061,-.133),(x+.008,.061,-.122)],[.0013,.0013],mat['ClothTrim'],8)
  # Subtle dorsal tendon contours are broad tapered forms, not exposed bones.
  # Tendons are now sculpted into the continuous palm surface, not separate rods.
 arr.append(m)
 for i in range(4):
  thumb=i==3;L=.141 if thumb else .214-abs(i-1)*.029;J=Vector((-.052 if thumb else 0,.017,L*.50));Nxt=Vector((-.086 if thumb else (i-1)*.008,-.011,L*.82));tip=Vector((Nxt.x+(-.021 if thumb else 0),-.060,L));d=Mesh()
  if not new:
   d.tube([(0,0,0),J],[.031,.026],p[1],6,smooth=False);d.tube([J,Nxt],[.027,.023],p[2],6,smooth=False);d.tube([Nxt,tip],[.024,.014],p[1],6,smooth=False);d.tube([Nxt+Vector((0,.015,.005)),tip+Vector((0,.013,.004))],[.014,.007],p[0],6,smooth=False)
  else:
   roots=Vector((0,0,0));p1=roots.lerp(J,.46);p2=J.lerp(Nxt,.53);p3=Nxt.lerp(tip,.60)
   d.tube([roots+(roots-J).normalized()*.012,roots,p1,J,J.lerp(Nxt,.24),p2,Nxt,p3,tip],[.024,.029,.028,.029,.024,.022,.023,.019,.012],mat['Skin'],24,.81)
   # Knuckle geometry integrated as small broad ellipsoidal swell, natural skin crease.
   for k in [-.008,.006]:
    d.tube([(J.x-.014,J.y+.019,J.z+k),(J.x,J.y+.022,J.z+k-.003),(J.x+.015,J.y+.018,J.z+k)],[.0009,.0010,.0008],mat['SkinFold'],8)
   # Rounded, not talon-like nails follow the terminal segment dorsal surface.
   nr=[]
   for u,w in [(.22,.003),(.30,.010),(.51,.012),(.72,.0115),(.90,.008),(.96,.003)]:
    q=Nxt.lerp(tip,u);nr.append((q.z,q.x,q.y+.020-.006*u,w,.0018))
   d.loft(nr,mat['Nail'],20,axis=2)
  arr.append(d)
 return [q.make((('New_' if new else 'Old_')+'Hand_'+name),pivot) for q,(name,pivot) in zip(arr,PIV1)]
# Export only actual new parts, with exact pivot translations. Old comparison meshes are independent.
newd=puppet(True);newh=hand(True)
report={}
for label,objs,pivs in [('PuppetSummon',newd,PIV0),('GuestHand',newh,PIV1)]:
 bpy.ops.object.select_all(action='DESELECT')
 for o in objs:o.select_set(True)
 bpy.context.view_layer.objects.active=objs[0]
 bpy.ops.export_scene.fbx(filepath=str(out/(label+'.fbx')),use_selection=True,axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,bake_anim=False,add_leaf_bones=False,object_types={'MESH'},use_mesh_modifiers=True,path_mode='RELATIVE')
 rows=[]
 for o,(name,piv) in zip(objs,pivs):
  o.data.calc_loop_triangles();co=[o.matrix_world@v.co for v in o.data.vertices];rows.append({'name':o.name,'pivot_unity':piv,'local_position_blender':list(o.location),'triangles':len(o.data.loop_triangles),'min_blender':[min(v[i] for v in co)for i in range(3)],'max_blender':[max(v[i] for v in co)for i in range(3)],'materials':[m.name for m in o.data.materials]})
 report[label]=rows
(out/'model_audit.json').write_text(json.dumps(report,indent=2));print(json.dumps(report))
old_d=puppet(False);old_h=hand(False)
# Actual Blender preview poses at original neutral joint pivots and controlled goal lighting.
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.device='CPU';scene.cycles.samples=12;scene.cycles.use_denoising=True;scene.render.threads_mode='FIXED';scene.render.threads=2;scene.render.resolution_x=1100;scene.render.resolution_y=800;scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new('Studio');scene.world.color=(.07,.07,.07)
def aim(o,target):o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
def area(name,pos,energy,color,size):
 d=bpy.data.lights.new(name,'AREA');d.energy=energy;d.color=color;d.shape='DISK';d.size=size;o=bpy.data.objects.new(name,d);scene.collection.objects.link(o);o.location=pos;aim(o,(0,0,.4))
area('Warm window',(-2,-3,4),440,(1,.80,.62),3);area('Cool fill',(3,-1,2.4),320,(.64,.8,1),2.6);area('Rear edge',(0,3,3),340,(.88,.96,1),2)
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.001));floor=bpy.context.object;floor.name='Studio support';fm=bpy.data.materials.new('Studio graphite');fm.use_nodes=True;fm.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(.105,.115,.118,1);fm.node_tree.nodes.get('Principled BSDF').inputs['Roughness'].default_value=.81;floor.data.materials.append(fm)
camdata=bpy.data.cameras.new('Preview camera');cam=bpy.data.objects.new('Preview camera',camdata);scene.collection.objects.link(cam);scene.camera=cam;camdata.type='ORTHO'
allobjs=newd+newh+old_d+old_h
for new,old,label,spread,sc,zfocus in [(newd,old_d,'PuppetSummon',.48,1.90,.57),(newh,old_h,'GuestHand',.33,1.28,.12)]:
 for o in allobjs:o.hide_render=o not in new+old
 for o in new:o.location.x+=spread
 for o in old:o.location.x-=spread
 # Old and new hand are shown held at their actual neutral pose; base raised only during render.
 if label=='GuestHand':
  for o in new+old:o.location.z+=.105
 if label=='GuestHand' and '--puppet-only' in sys.argv:
  for o in new:o.location.x-=spread
  for o in old:o.location.x+=spread
  for o in new+old:o.location.z-=.105
  continue
 for suffix,pos in [('ThreeQuarter',(.50,-3.5,zfocus+1.45)),('Game52',(0,-3.0,zfocus+3.0*math.tan(math.radians(52))))]:
  cam.location=pos;aim(cam,(0,0,zfocus));camdata.ortho_scale=sc;scene.render.filepath=str(out/(label+'_'+suffix+'.png'));bpy.ops.render.render(write_still=True)
 for o in new:o.location.x-=spread
 for o in old:o.location.x+=spread
 if label=='GuestHand':
  for o in new+old:o.location.z-=.105
for o in allobjs:o.hide_render=o in old_d+old_h
# Save authored components without any gameplay asset change. Source image previews are packed.
bpy.ops.file.pack_all();bpy.ops.wm.save_as_mainfile(filepath=str(out/'Summons.blend'));print('COMPLETE')