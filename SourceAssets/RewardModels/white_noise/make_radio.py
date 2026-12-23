"""Original FAMILY PORTRAIT portable radio / WHITE NOISE.
Blender 4.3.2; metres, author front -Y => exported Unity +Z.
blender -b -P SourceAssets/RewardModels/white_noise/make_radio.py
"""
from pathlib import Path
import math
import numpy as np
from PIL import Image,ImageDraw,ImageFont
import bpy,bmesh
from mathutils import Vector,Quaternion
ROOT=Path(__file__).resolve().parents[3];OUT=ROOT/'Assets/_Game/Resources/RewardModels/white_noise';OUT.mkdir(parents=True,exist_ok=True)
rng=np.random.default_rng(8731);pi=math.pi;T=2*pi
# Nine regions of one atlas: scuffed plastic, rubber, satin metal, cloth, white glass
# frequency window, red tuning pointer, warm PCB, faded insulating paper and nickel.
S=256;Y,X=np.mgrid[0:S,0:S];A=Image.new('RGB',(1024,1024))
def field(n):return (np.asarray(Image.fromarray(np.uint8(rng.uniform(30,225,(n,n)))).resize((S,S),Image.Resampling.BICUBIC)).astype(float)-127)/128
f=field(8);med=field(22);fine=field(54);edge=np.minimum.reduce([X,Y,S-1-X,S-1-Y]);wear=np.exp(-edge/8)
pal=[(65,73,78),(42,45,43),(128,128,112),(30,35,34),(152,154,139),(134,57,38),(77,69,46),(170,159,137),(84,91,92)]
for k,c in enumerate(pal):
    N=rng.normal(0,1.3,(S,S));p=7*f+5*med+3*fine+N
    if k==0:p+=6*wear+2*np.sin(X*1.6+med*4)*np.cos(Y*1.4+fine*4)-7*np.exp(-((X-223)/54)**2-((Y-42)/55)**2)
    if k==1:p+=4*wear
    if k in [2,8]:p+=4*np.sin(Y*2.7+med)+8*wear
    if k==3:p+=3*np.sin(X*1.5)*np.cos(Y*1.5)
    if k==4:p+=3*np.sin(Y*.07)+8*wear-9*np.exp(-((X-233)/55)**2-((Y-215)/65)**2)
    if k==6:p+=9*wear
    if k==7:p-=14*wear
    img=Image.fromarray(np.uint8(np.clip(np.array(c)+p[...,None]*np.array([1.10,1.0,.9]),0,255)));d=ImageDraw.Draw(img)
    if k in (0,2,8,4):
      for l in range(34 if k==0 else 13):
        x,y=rng.uniform(3,252,2); dx,dy=rng.uniform(2,20),rng.uniform(-4,7)
        if k==0:col=(101,107,105) if l%3 else (48,54,59)
        elif k==4:col=(186,188,166)
        else:col=(156,152,138)
        d.line([(x,y),(x+dx,y+dy)],fill=col,width=1)
    if k==0:
      for pts in [[(3,8),(9,14),(12,42),(6,37),(3,28)],[(246,224),(254,231),(253,248),(246,247),(243,233)]]:
       d.polygon(pts,fill=(107,105,95))
       d.line(pts[:3],fill=(144,139,126),width=1)
    if k==4:
      # Two authentic dial bands, no logos or item names. Texture contrast is deliberately strong.
      # Horizontal axis fills most of the window; rows separated so they read even at small size.
      # Draw at the physical window aspect first, then pack into its atlas tile.
      # This keeps the tiny typography proportional rather than stretched/flattened by UVs.
      dial=img.resize((768,128),Image.Resampling.BICUBIC);dd=ImageDraw.Draw(dial)
      ft='/usr/share/fonts/truetype/dejavu/DejaVuSansCondensed-Bold.ttf'
      big=ImageFont.truetype(ft,20);small=ImageFont.truetype(ft,17)
      dd.rectangle((30,9,740,119),outline=(67,77,68),width=2)
      dd.line((85,59,717,59),fill=(83,89,80),width=2)
      dd.line((85,110,717,110),fill=(104,106,88),width=2)
      dd.text((37,18),'FM',font=big,fill=(32,43,39))
      dd.text((37,72),'УКВ',font=big,fill=(36,50,40))
      for j in range(26):
        xx=97+j*24;lng=14 if j%5==0 else 6
        dd.line([(xx,59),(xx,59-lng)],fill=(36,50,45),width=3 if j%5==0 else 2)
        dd.line([(xx,110),(xx,110-(12 if j%5==0 else 6))],fill=(51,63,46),width=2)
      for x,lab in [(112,'88'),(255,'94'),(401,'100'),(548,'104'),(694,'108')]:
        dd.text((x,21),lab,font=small,fill=(32,43,39),anchor='mm')
      for x,lab in [(116,'65'),(303,'68'),(498,'71'),(694,'74')]:
        dd.text((x,77),lab,font=small,fill=(42,56,40),anchor='mm')
      img=dial.resize((S,S),Image.Resampling.LANCZOS)
    if k==7:
      # only service-contact glyphs inside the old battery recess.
      d.line((90,122,114,122),fill=(78,75,60),width=3)
      d.line((102,110,102,134),fill=(78,75,60),width=3)
      d.line((151,122,177,122),fill=(78,75,60),width=3)
    A.paste(img,((k%4)*S,(k//4)*S))
A.save(OUT/'RadioSurfaces.png',optimize=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
names=['FP_RadioCase','FP_RadioRubber','FP_RadioMetal','FP_RadioCloth','FP_RadioScale','FP_RadioNeedle','FP_RadioBattery','FP_RadioPaper','FP_RadioNickel']
rough=[.75,.85,.39,.91,.46,.56,.67,.87,.47];metal=[0,0,.65,0,0,0,.20,0,.75]
mats=[]
for name,r,met in zip(names,rough,metal):
 m=bpy.data.materials.new(name);m.use_nodes=True;nt=m.node_tree;bs=nt.nodes.get('Principled BSDF');bs.inputs['Roughness'].default_value=r;bs.inputs['Metallic'].default_value=met
 tex=nt.nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(OUT/'RadioSurfaces.png'),check_existing=True);nt.links.new(tex.outputs['Color'],bs.inputs['Base Color']);mats.append(m)
def uv(mi,x,y):
 return ((mi%4+.014+.972*min(1,max(0,x)))/4,1-(mi//4+1-.014-.972*min(1,max(0,y)))/4)
objs=[]
def partmesh(name,vs,fs,mi,uvcoords=None,smooth=False):
 mesh=bpy.data.meshes.new(name);mesh.from_pydata(vs,[],fs);mesh.update()
 ob=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(ob);mesh.materials.append(mats[mi])
 ly=mesh.uv_layers.new(name='Surface')
 for p in mesh.polygons:
    p.use_smooth=smooth
    if uvcoords:pts=uvcoords[p.index]
    else:pts=[(.5+vs[i][0]/.61,.5+vs[i][2]/.38) for i in p.vertices]
    for i,lp in enumerate(p.loop_indices):ly.data[lp].uv=uv(mi,*pts[i])
 objs.append(ob);return ob
def rr(w,h,r,N=7):
 pts=[]
 for cx,cz,start in [(w/2-r,h/2-r,0),(-w/2+r,h/2-r,pi/2),(-w/2+r,-h/2+r,pi),(w/2-r,-h/2+r,3*pi/2)]:
  for i in range(N):
   a=start+i*pi/(2*(N-1));pts.append((cx+r*math.cos(a),cz+r*math.sin(a)))
 return pts
def planeY(z,y):return y+.19*z
def casing(name,profiles,mi,xc=0,zc=0,cap=False,slope=True):
 # Each ring is rounded rectangle. Flexible, physically recessed bezel/lip/gasket.
 vs=[];fs=[];uvs=[]
 for w,h,r,y in profiles:
  for x,z in rr(w,h,r):
   xx=x+xc;zz=z+zc;vs.append((xx,planeY(zz,y) if slope else y,zz))
 n=28
 for j in range(len(profiles)-1):
  for i in range(n):
    k=(i+1)%n;ids=[j*n+i,j*n+k,(j+1)*n+k,(j+1)*n+i]
    fs.append(ids);a,b,c=(Vector(vs[v]) for v in ids[:3]);norm=(b-a).cross(c-a)
    axis=max(range(3),key=lambda q:abs(norm[q]))
    uvlist=[]
    for v in ids:
      x,y,z=vs[v];x-=xc;z-=zc
      if axis==2:uvlist.append((.5+x/.59,.5+y/.26))
      elif axis==0:uvlist.append((.5+y/.26,.5+z/.38))
      else:uvlist.append((.5+x/.59,.5+z/.38))
    uvs.append(uvlist)
 if cap:
  fs.append(list(range(n-1,-1,-1)));uvs.append([(.5+vs[i][0]/.61,.5+vs[i][2]/.38) for i in fs[-1]])
  fs.append(list(range((len(profiles)-1)*n,len(profiles)*n)));uvs.append([(.5+vs[i][0]/.61,.5+vs[i][2]/.38) for i in fs[-1]])
 return partmesh(name,vs,fs,mi,uvs,True)
def bevel(name,p,dim,r,mi,rot=None):
 bpy.ops.mesh.primitive_cube_add(size=1,location=p);o=bpy.context.object;o.name=name;o.dimensions=dim;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 if rot:o.rotation_euler=rot
 o.data.materials.append(mats[mi]);o.data.uv_layers.active.name='Surface'
 for l in o.data.uv_layers.active.data:l.uv=uv(mi,*l.uv)
 b=o.modifiers.new('Manufactured rolled corner','BEVEL');b.width=r;b.segments=3;b.limit_method='ANGLE';o.modifiers.new('Face normals','WEIGHTED_NORMAL')
 objs.append(o);return o
def lathe(name,cent,direction,profile,mi,n=32,rib=0):
 axis=Vector(direction).normalized();basis=axis.cross(Vector((0,0,1)))
 if basis.length<.05:basis=axis.cross(Vector((0,1,0)))
 basis.normalize();e2=axis.cross(basis).normalized()
 vs=[];fs=[];u=[]
 for r,d in profile:
  for j in range(n):
   a=T*j/n;r1=r*(1+rib*math.cos(a*n/3))
   v=Vector(cent)+d*axis+r1*(math.cos(a)*basis+math.sin(a)*e2);vs.append(tuple(v))
 for k in range(len(profile)-1):
  for j in range(n):
   jj=(j+1)%n;fs.append([k*n+j,k*n+jj,(k+1)*n+jj,(k+1)*n+j]);u.append([(j/n,0),(jj/n,0),(jj/n,1),(j/n,1)])
 fs.extend([list(range(n-1,-1,-1)),list(range((len(profile)-1)*n,len(profile)*n))])
 u.extend([[(.5+.47*math.cos(T*i/n),.5+.47*math.sin(T*i/n)) for i in range(n-1,-1,-1)],[(.5+.47*math.cos(T*i/n),.5+.47*math.sin(T*i/n)) for i in range(n)]])
 return partmesh(name,vs,fs,mi,u,True)
def rod(name,p1,p2,r,mi,n=18):
 v=Vector(p2)-Vector(p1);return lathe(name,p1,v,[(r*.85,0),(r,.003),(r,v.length-.003),(r*.85,v.length)],mi,n)
# Radio cabinet shell: rounded asymmetric wedge with pronounced rear seam and no primitive cube.
casing('Injection moulded cabinet',[(.544,.320,.030,.111),(.574,.350,.037,.086),(.589,.359,.041,-.052),(.580,.350,.035,-.098),(.558,.325,.025,-.111),(.536,.302,.015,-.099)],0)
# Front inset back panel behind both openings, as a dark backing not a flat cover.
bevel('Recessed support backing',(0,planeY(0,-.077),0),(.543,.013,.302),.014,1)
# Face bezel with shaped recessed frequency glass well.
casing('Full outer face lip',[(.557,.325,.028,-.110),(.543,.310,.019,-.126),(.515,.281,.014,-.126),(.508,.274,.012,-.111)],0)
# Upper dial frame, outer shell with true recessed cavity.
casing('Recessed scale satin bezel',[(.493,.114,.019,-.111),(.487,.109,.017,-.136),(.461,.086,.011,-.139),(.447,.074,.009,-.112)],2,0,.083)
# printed dial plane physically behind the face and needle in front of it. Opaque material with
# satin highlights avoids transparent render-order dependency, while showing the readable scale.
def frequencyglass():
 pts=rr(.447,.074,.009)
 vs=[(x,planeY(z+.083,-.116),z+.083) for x,z in pts];fs=[list(range(len(vs)))]
 return partmesh('Printed recessed acrylic tuning scale',vs,fs,4,[[((x/.447)+.5,(z/.074)+.5) for x,z in pts]])
frequencyglass()
# raised red indicator, with a tiny bend from use, separated 4mm from the dial plane
nd=bevel('Detached red needle',(.102,planeY(.081,-.123),.081),(.007,.006,.071),.002,5,(.19,0.07,-.04))
# lower grille: opening and dark cloth behind spaced louvers; no waste on microscopic holes.
casing('Recessed loudspeaker aperture',[(.397,.144,.016,-.109),(.394,.143,.014,-.127),(.375,.119,.012,-.130),(.368,.112,.011,-.103)],0,-.058,-.064)
bevel('Speaker cloth inside opening',(-.058,planeY(-.066,-.104),-.064),(.369,.007,.117),.010,3)
for j in range(8):
 z=-.112+j*.0135;w=.334 if j in (0,7) else .351
 bevel('Vent slat %02d'%j,(-.058,planeY(z,-.133),z),(w,.016,.0057),.0022,0,(.19,0,0))
for x in [-.151,.035]:
 bevel('Perforation support strut',(x,planeY(-.065,-.127),-.064),(.008,.009,.108),.002,1,(.19,0,0))
# Lower right warm volume control (legacy icon), recessed round wheel with vertical ridged edge.
center=(.185,planeY(-.067,-.130),-.067)
lathe('Volume escutcheon',center,(0,-1,.19),[(.044,0),(.045,.003),(.041,.007),(.034,.009)],2,40)
lathe('Rubbed volume knob',center,(0,-1,.19),[(.033,.007),(.034,.011),(.034,.028),(.030,.035),(.021,.036)],1,48,.045)
lathe('Knob brass face',center,(0,-1,.19),[(.020,.035),(.018,.038),(.008,.040)],2,32)
ang=.81
bevel('White volume index',(.185+.012*math.cos(ang),planeY(-.067,-.171)+.002,-.067+.012*math.sin(ang)),(.014,.004,.004),.001,7,(0,-ang,0))
# Real side tuning dial partially embedded in right side of the cabinet.
lathe('Right tuning wheel',(.281,.019,.062),(1,0,0),[(.052,0),(.055,.007),(.054,.031),(.047,.036)],1,60,.06)
lathe('Side wheel inset',(.313,.019,.062),(1,0,0),[(.039,0),(.037,.006),(.029,.008)],8,40)
# Top small power switch and strap mounts embedded in cabinet.
bevel('Power switch recess',(-.188,-.011,.181),(.074,.042,.016),.009,1)
bevel('Sliding power switch',(-.201,-.012,.194),(.037,.026,.016),.006,2)
for sx in [-1,1]:
 bevel('Top strap eyelet',(sx*.251,.057,.168),(.048,.038,.020),.009,8)
# Folded telescopic antenna — nested sections with visible collar, kink and stub.
lathe('Antenna pivot base',(.154,.035,.174),(0,0,1),[(.025,0),(.030,.006),(.026,.015),(.019,.024)],8,32)
lathe('Antenna hinge',(.158,.035,.196),(0,1,0),[(.017,-.016),(.020,-.012),(.021,.013),(.017,.017)],2,24)
p0=(.153,.035,.205);p1=(.251,.032,.307);p2=(.299,.031,.349);p3=(.310,.033,.404)
rod('Collapsed antenna outer tube',p0,p1,.013,8)
rod('Chrome inner telescope',p1,p2,.0093,2)
rod('Bent thin aerial stub',p2,p3,.0069,8)
lathe('Antenna end cuff',p3,(.19,.04,1),[(.009,-.005),(.009,.007),(.006,.011)],2,20)
# Back cover: exterior rounded border and actual inset missing door with contacts/springs visible.
# Exterior plate is constructed from four moulded strips filling the region around battery aperture.
# Separate recessed bottom and four internal walls form a hollow bay, visible from rear.
bevel('Rear top cover',(0,.108,.122),(.545,.027,.059),.011,0)
bevel('Rear right cover',(.169,.108,-.038),(.208,.027,.260),.016,0)
bevel('Rear left cover',(-.241,.108,-.039),(.069,.027,.258),.010,0)
bevel('Rear lower cover',(-.070,.108,-.146),(.277,.027,.042),.009,0)
bevel('Battery cavity floor',(-.073,.068,-.038),(.279,.008,.187),.010,6)
for x in [-.210,.064]:
 bevel('Missing battery cover side wall',(x,.088,-.036),(.015,.044,.194),.004,1)
for z in [-.134,.060]:
 bevel('Battery compartment ribs',(-.073,.088,z),(.277,.037,.013),.004,1)
for zz in [-.093,-.035,.023]:
 bevel('Contact metal strip',(.044,.088,zz),(.022,.016,.034),.003,2)
 # springs are wound metal wires with genuine helix geometry, not black decals.
 cs=[]
 for j in range(37):
  a=T*3*j/36;cs.append((-.199+.046*j/36,.090+.012*math.cos(a),zz+.013*math.sin(a)))
 vs=[];fs=[]
 for j,c in enumerate(cs):
  axis=Vector(cs[min(j+1,len(cs)-1)])-Vector(cs[max(j-1,0)]);axis.normalize()
  a=axis.cross(Vector((1,0,0))).normalized();b=axis.cross(a).normalized()
  for k in range(6):vs.append(tuple(Vector(c)+.0021*(a*math.cos(T*k/6)+b*math.sin(T*k/6))))
 for j in range(36):
  for k in range(6):kk=(k+1)%6;fs.append([j*6+k,j*6+kk,(j+1)*6+kk,(j+1)*6+k])
 partmesh('Battery spring',vs,fs,2,smooth=True)
bevel('Faded battery polarity paper',(-.087,.073,-.025),(.132,.004,.080),.002,7)
# Rear ventilation slots, screw heads and small edge abrasions as physical wear.
for x in [.093,.126,.159,.192,.225]:
 bevel('Back ventilation insert',(x,.124,.116),(.013,.006,.030),.003,1)
for x in [-.238,.238]:
 for z in [-.141,.138]:lathe('Rear recessed fastener',(x,.122,z),(0,1,0),[(.009,0),(.010,.003),(.008,.006)],8,16)
for x in [-.235,.235]:
 bevel('Molded foot',(x,.021,-.177),(.060,.061,.019),.007,1)
# small rubbed-through corner on top casing as actual patch, not a gratuitous floating extra.
partmesh('Exposed plastic abrasion',[(-.245,-.044,.173),(-.230,-.063,.174),(-.208,-.055,.179),(-.222,-.020,.179),(-.243,-.028,.175)],[(0,1,2,3,4)],8,[[(0,.2),(.4,0),(1,.3),(.8,1),(0,.7)]])
# Merge into a single static art mesh while retaining authored material slots/UVs.
bpy.ops.object.select_all(action='DESELECT')
for ob in objs:
 bpy.context.view_layer.objects.active=ob;ob.select_set(True)
 for mo in list(ob.modifiers):bpy.ops.object.modifier_apply(modifier=mo.name)
for ob in objs:ob.select_set(True)
bpy.context.view_layer.objects.active=objs[0]
bpy.ops.object.join();ob=bpy.context.object;ob.name='White Noise portable radio'
# slight backwards tilt of the radio face towards the elevated gameplay camera
a=math.radians(26)
for v in ob.data.vertices:
 x,y,z=v.co;v.co=(x,y*math.cos(a)+z*math.sin(a),z*math.cos(a)-y*math.sin(a)-.070)
bm=bmesh.new();bm.from_mesh(ob.data)
bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=.000001)
bmesh.ops.dissolve_degenerate(bm,edges=bm.edges[:],dist=.000001)
tiny=[f for f in bm.faces if f.calc_area()<1e-9]
if tiny:bmesh.ops.delete(bm,geom=tiny,context='FACES_ONLY')
bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(ob.data);bm.free();ob.data.update()
bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',bake_anim=False,path_mode='STRIP',add_leaf_bones=False,embed_textures=False)
print('WHITE_NOISE',len(ob.data.vertices),'verts',sum(len(p.vertices)-2 for p in ob.data.polygons),'triangles')
