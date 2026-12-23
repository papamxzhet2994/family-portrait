"""Generate worn vintage FEEDBACK combo amplifier in metres, Blender 4.3.2.
Front faces -Y in Blender (+Z Unity). Original cabinet/cone/handle subject;
no existing item mechanics, icon, marker or prefab changed. Geometry and texture original.
blender -b -P SourceAssets/RewardModels/feedback/make_amp.py
"""
from pathlib import Path
import math
import numpy as np
from PIL import Image,ImageDraw,ImageFont,ImageFilter
import bpy,bmesh
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[3]
OUT=ROOT/'Assets/_Game/Resources/RewardModels/feedback';OUT.mkdir(parents=True,exist_ok=True)
rng=np.random.default_rng(86357);pi=math.pi;T=2*pi
# One 1024x1024 atlas: 4x4 independent material palettes with shaped/coherent wear,
# rather than uniform plastic primitive colours. UVs inset to avoid mip-map bleeding.
S=256;Y,X=np.mgrid[0:S,0:S];A=Image.new('RGB',(1024,1024))
def field(n):
 data=np.uint8(rng.uniform(30,225,(n,n)))
 return (np.asarray(Image.fromarray(data).resize((S,S),Image.Resampling.BICUBIC)).astype(float)-127)/128
f=field(8);fine=field(32);medium=field(18);noise=rng.normal(0,1.3,(S,S))
edge=np.minimum.reduce([X,Y,S-1-X,S-1-Y]);wear=np.exp(-edge/15)
colors=[(63,94,83),(31,39,35),(91,81,61),(52,56,52),(74,75,68),(131,119,88),(47,49,44),(178,167,133),(39,50,45)]
for i,c in enumerate(colors):
 N=rng.normal(0,1.7,(S,S))
 base=np.ones((S,S,3))*np.array(c)
 if i==0: # pebbled green cloth-backed vinyl, mottled and rubbed at folded seams
    grain=(np.sin(X*1.6+fine*5)*np.cos(Y*1.7+medium*6)+np.sin(X*2.7-Y*1.4)*.5)*4.0
    p=9*f+5*fine+grain+8*medium+wear*11+N
    # dark finger grime in edge creases and fine speckled lowered seams
    p-=6.5*wear*(.55+.45*np.sin((X+Y)*.071+f*2.1))
    base+=p[...,None]*np.array([1.13,1.0,.83])
 elif i==1: # fibrous black speaker paper
    r=np.hypot(X-128,Y-128)
    p=7*f+2*fine+N+2.6*np.sin(r*.27+medium*3)
    base+=p[...,None]
 elif i==2: # tarnished brass/silver frame with oxidized dark mottles
    p=10*f+medium*7+wear*16+3*np.sin(Y*1.7+fine*.8)+N
    base+=p[...,None]*[1.2,.98,.69]
 elif i==3: # molded rubber
    p=5*f+6*fine+wear*10+N
    base+=p[...,None]
 elif i==4: # scratched painted steel
    p=9*f+5*fine+wear*13+3*np.sin(Y*2.0+f*2)+N
    base+=p[...,None]
 elif i==5: # exposed cabinet wood, long fibres readable in a damaged corner
    p=9*f+11*medium+5*np.sin(Y*.77+X*.02+medium*4)+N
    base+=p[...,None]*[1.1,.8,.55]
 elif i==6: # recessed charcoal speaker cloth
    p=6*f+3*np.sin(X*pi/3)*np.cos(Y*pi/3)+N
    base+=p[...,None]
 elif i==7: # faded cream label paper
    p=7*f+2*fine-wear*12+N
    base+=p[...,None]
 elif i==8: # enamel panel, muted markings
    p=9*f+6*medium+wear*11+N
    for px in (52,108,164):
      d2=((X-px)/23)**2+((Y-110)/66)**2
      p-=12*np.exp(-d2*.9)*(1+.25*fine)
    base+=p[...,None]
 img=Image.fromarray(np.uint8(np.clip(base,0,255))); d=ImageDraw.Draw(img)
 if i in (0,2,4,8):
    for k in range(25 if i==0 else 17):
      x=float(rng.uniform(2,254));y=float(rng.uniform(2,254));dx=float(rng.uniform(2,22));dy=float(rng.uniform(-3,6))
      if i==0 and rng.random()<.25: fill=(137,114,80)
      elif i==0:fill=(90,112,91)
      else:fill=tuple(min(255,v+int(rng.uniform(10,25))) for v in c)
      d.line([(x,y),(x+dx,y+dy)],fill=fill,width=1)
 if i==0:
    for pts in [[(3,14),(7,10),(10,22),(8,31),(4,29)],[(244,206),(253,200),(255,219),(249,225),(243,216)],[(18,252),(21,244),(32,245),(28,254)]]:
      d.polygon(pts,fill=(113,94,69))
      d.line(pts[:3],fill=(156,132,88),width=1)
 if i==8:
    # mapped only on front control face: its legends align with knobs
    font=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSansCondensed-Bold.ttf',13)
    for cx,tx in [(52,'ГРОМ'),(108,'ТОН'),(164,'ВХОД')]:
      d.text((cx,208),tx,font=font,fill=(189,179,148),anchor='mm')
      for a in range(0,10):
        th=pi*(.13+.174*a);px=cx+19*math.cos(th);py=101-19*math.sin(th)
        d.line([(px,py),(cx+23*math.cos(th),101-23*math.sin(th))],fill=(139,147,122),width=1)
 A.paste(img,((i%4)*S,(i//4)*S))
A.save(OUT/'AmpSurfaces.png',optimize=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
names=['FP_FeedbackVinyl','FP_FeedbackCone','FP_FeedbackRim','FP_FeedbackRubber','FP_FeedbackSteel','FP_FeedbackWood','FP_FeedbackGrille','FP_FeedbackPaper','FP_FeedbackControls']
rough=[.82,.88,.53,.80,.46,.88,.85,.82,.67];metal=[0,0,.60,0,.73,0,0,0,.09]
mats=[]
for name,r,met in zip(names,rough,metal):
 m=bpy.data.materials.new(name);m.use_nodes=True;nt=m.node_tree;bs=nt.nodes.get('Principled BSDF');bs.inputs['Roughness'].default_value=r;bs.inputs['Metallic'].default_value=met
 tex=nt.nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(OUT/'AmpSurfaces.png'),check_existing=True);nt.links.new(tex.outputs['Color'],bs.inputs['Base Color']);mats.append(m)
V=[];F=[];U=[];MI=[]
def uv(mi,x,y):
    # local UV y upwards; atlas tile coordinate from top
    return ((mi%4+.012+.976*max(0,min(1,x)))/4,1-(mi//4+1-.012-.976*max(0,min(1,y)))/4)
def vert(p): V.append(tuple(p));return len(V)-1
def face(ids,mi,coords):
 F.append(ids);MI.append(mi);U.append([uv(mi,u,v) for u,v in coords])
def ring(lo,hi,loop,mi):
 for i in range(len(lo)):
  j=(i+1)%len(lo);face([lo[i],lo[j],hi[j],hi[i]],mi,[(i/len(lo),0),(j/len(lo),0),(j/len(lo),1),(i/len(lo),1)])
def rr(w,h,r,N=7):
 # CCW as viewed from front (-Y), X horizontal and Z vertical
 pts=[]
 for cx,cz,start in [(w/2-r,h/2-r,0),(-w/2+r,h/2-r,pi/2),(-w/2+r,-h/2+r,pi),(w/2-r,-h/2+r,3*pi/2)]:
  for i in range(N):
   a=start+i*pi/(2*(N-1));pts.append((cx+r*math.cos(a),cz+r*math.sin(a)))
 return pts
def planeY(x,z,base):return base + .16*z
def rr_ring(w,h,r,y,xc=0,zc=0,slope=True):
 return [vert((x+xc,planeY(x+xc,z+zc,y) if slope else y,z+zc)) for x,z in rr(w,h,r)]
# Cabinet: five rolled sections, rear narrower and top taper; real open front cavity.
profiles=[(.590,.530,.036,.171),(.636,.565,.043,.144),(.659,.587,.050,-.114),(.644,.573,.045,-.191),(.616,.546,.040,-.208),(.557,.489,.028,-.201),(.528,.460,.019,-.153)]
rs=[rr_ring(w,h,r,y,slope=True) for w,h,r,y in profiles]
for i in range(len(rs)-1):
    for j in range(len(rs[i])):
      k=(j+1)%len(rs[i]);ids=[rs[i][j],rs[i][k],rs[i+1][k],rs[i+1][j]]
      a,b,c=(Vector(V[v]) for v in ids[:3]);n=(b-a).cross(c-a)
      # Local triplanar coordinates per cabinet panel keep actual vinyl grain square
      # instead of stretching it around a faceted rounded-rectangle perimeter.
      axis=max(range(3),key=lambda q:abs(n[q]));uvs=[]
      for v in ids:
        x,y,z=V[v]
        if axis==2:uvs.append((.5+x/.66,(y+.225)/.425))
        elif axis==0:uvs.append(((y+.225)/.425,.5+z/.60))
        else:uvs.append((.5+x/.66,.5+z/.60))
      face(ids,0 if i<5 else 5,uvs)
# dark closed back
face(rs[0][::-1],0,[(.5+V[j][0]/.61,.5+V[j][2]/.55) for j in rs[0][::-1]])
# baffle, real opening by connecting an outer rounded rectangle to a concentric inner ring
zc=-.039;xc=-.025;R=.213
outline=rr_ring(.538,.440,.017,-.163,0,-.045,True)
def c_ring(r,y,centerx=xc,centerz=zc,n=28):
 res=[]
 for i in range(n):
    a=math.atan2(V[outline[i]][2]-centerz,V[outline[i]][0]-centerx)
    res.append(vert((centerx+r*math.cos(a),planeY(0,centerz+r*math.sin(a),y),centerz+r*math.sin(a))))
 return res
inner=c_ring(R+.014,-.161)
for i in range(28):
 j=(i+1)%28;ids=[outline[i],outline[j],inner[j],inner[i]]
 face(ids,6,[(.5+V[k][0]/.55,.5+(V[k][2]+.045)/.46) for k in ids])
# ring and true concave speaker cone with paper roll suspension
# 72 segments on actual cone ensure no faceted round shape at close-up.
def lathe(cx,cz,profile,mi_list,n=64,angle=0):
 qs=[]
 for rad,y in profile:
  row=[]
  for i in range(n):
   a=T*i/n+angle;x=cx+rad*math.cos(a);z=cz+rad*math.sin(a)
   row.append(vert((x,planeY(x,z,y),z)))
  qs.append(row)
 for k in range(len(qs)-1):
   ring(qs[k],qs[k+1],None,mi_list[k])
 return qs
lathe(xc,zc,[(R+.016,-.161),(R+.022,-.180),(R+.021,-.207),(R+.010,-.215),(R,-.213),(R-.005,-.197),(R+.006,-.177)], [4,2,2,2,3,4],64)
lathe(xc,zc,[(R,-.198),(R-.009,-.212),(R-.020,-.214),(R-.033,-.203),(R-.047,-.179),(R-.066,-.153),(.108,-.106),(.073,-.089),(.054,-.095)], [3,3,3,1,1,1,1,1],64)
# shallow inward-vaulted dust cap center, not just a flat disc
cap=lathe(xc,zc,[(.055,-.095),(.048,-.114),(.035,-.129),(.015,-.139),(.001,-.140)], [1,1,1,1],48)[-1]
face(cap,1,[(.5+.45*math.cos(T*i/48),.5+.45*math.sin(T*i/48)) for i in range(48)])
# Blender object helpers for small hardware. They are bevel-designed actual forms, joined on export.
objs=[]
def partmesh(name,meshv,meshf,mi,uvcoords=None,smooth=False):
 mesh=bpy.data.meshes.new(name);mesh.from_pydata(meshv,[],meshf);mesh.update()
 ob=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(ob)
 mesh.materials.append(mats[mi]);layer=mesh.uv_layers.new(name='Surface')
 for p in mesh.polygons:
    p.use_smooth=smooth
    coords=uvcoords[p.index] if uvcoords else [(0,0),(1,0),(1,1),(0,1)]
    for i,lp in enumerate(p.loop_indices):layer.data[lp].uv=uv(mi,*coords[i%len(coords)])
 objs.append(ob);return ob
def bevelbox(name,p,dim,r,mi,rot=0):
 bpy.ops.mesh.primitive_cube_add(size=1,location=p);o=bpy.context.object;o.name=name;o.dimensions=dim;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 o.rotation_euler.x=rot; o.data.materials.append(mats[mi]);
 o.data.uv_layers.active.name='Surface'
 for l in o.data.uv_layers.active.data:l.uv=uv(mi,*l.uv)
 b=o.modifiers.new('Rolled edge','BEVEL');b.width=r;b.segments=3
 b.affect='EDGES'; b.limit_method='ANGLE';o.modifiers.new('Face normals','WEIGHTED_NORMAL')
 objs.append(o);return o
def profilefront(name,center,prof,mi,n=20,rib=False):
 x,z=center;vs=[];fs=[]
 for rad,depth in prof:
   for j in range(n):
    a=j*T/n;rrad=rad*(1+(.05*math.cos(10*a) if rib else 0))
    vs.append((x+rrad*math.cos(a),planeY(x,z,depth),z+rrad*math.sin(a)))
 for k in range(len(prof)-1):
  for j in range(n):q=(j+1)%n;fs.append((k*n+j,k*n+q,(k+1)*n+q,(k+1)*n+j))
 fs.extend([tuple(range(n-1,-1,-1)),tuple(range((len(prof)-1)*n,len(prof)*n))])
 return partmesh(name,vs,fs,mi,smooth=True)
# Four distinct bent grille slats over the opening. Enough negative space to see black cone.
for k,z in enumerate([-.187,-.122,-.057,.012,.077,.142]):
 reach=math.sqrt(max(.0001,(R-.005)**2-(z-zc)**2))+.014
 x0=xc-reach;x1=xc+reach
 if k==1:x1-=.037
 vs=[];fs=[]
 for i in range(16):
  t=i/15;x=x0+t*(x1-x0); yy=planeY(x,z,-.237)-(.014 if k in (1,4) else .003)*math.sin(pi*t);zz=z+(0 if k!=1 else .018*t*t)
  for dy,dz in [(-.004,-.006),(.004,-.006),(.004,.006),(-.004,.006)]:vs.append((x,yy+dy,zz+dz))
 for i in range(15):
  for j in range(4):q=(j+1)%4;fs.append((i*4+j,i*4+q,(i+1)*4+q,(i+1)*4+j))
 fs+=[(3,2,1,0),(60,61,62,63)]
 partmesh('Rolled damaged guard %d'%k,vs,fs,4)
# Control panel enamel, not an anonymous primitive face; custom rounded shape with real depth.
# Top area offset, mapped across face to make silk-screen legends readable.
def panelmesh():
 pts=rr(.542,.103,.015);vs=[]
 for depth in [-.185,-.213]:
  for x,z in pts:vs.append((x,planeY(x,z+.223,depth),z+.223))
 fs=[];uvs=[];n=len(pts)
 fs.append(list(range(n,n*2)))
 uvs.append([(.5+vs[i][0]/.542,.5+(vs[i][2]-.223)/.103) for i in fs[0]])
 for i in range(n):j=(i+1)%n;fs.append([i,j,n+j,n+i]);uvs.append([(0,0),(1,0),(1,1),(0,1)])
 fs.append(list(range(n-1,-1,-1)));uvs.append([(.5+vs[i][0]/.542,.5+(vs[i][2]-.223)/.103) for i in fs[-1]])
 return partmesh('Recessed enamel controls',vs,fs,8,uvs)
panelmesh()
for k,x in enumerate([-.159,-.041,.079]):
 profilefront('Knurl surround', (x,.226),[(.038,-.213),(.036,-.226),(.030,-.228)],2,28)
 profilefront('Bakelite knob', (x,.226),[(.030,-.221),(.031,-.23),(.028,-.260),(.023,-.271)],3,40,True)
 # Cream indicator raised paint index.
 a=[.55,1.7,-.26][k];rrr=.017
 box=bevelbox('Pointer',(x+rrr*math.cos(a),planeY(x,.226,-.273),.226+rrr*math.sin(a)),(.017,.004,.004),.001,7)
 box.rotation_euler.y=-a
profilefront('Recessed input socket',(.189,.225),[(.024,-.216),(.023,-.232),(.013,-.238)],2)
profilefront('Socket dark center',(.189,.225),[(.013,-.238),(.011,-.245),(.009,-.243)],1)
profilefront('Amber pilot glass',(.237,.226),[(.011,-.212),(.014,-.228),(.012,-.237),(.006,-.241)],7)
# Protective steel corners with bulged metal shoulders and countersunk screw heads.
for xsign in (-1,1):
 for zsign in (-1,1):
  x,z=xsign*.292,zsign*.246
  bevelbox('Worn metal corner',(x,planeY(x,z,-.19),z),(.075,.067,.078),.019,4)
  profilefront('Corner screw',(x,z),[(.009,-.229),(.011,-.232),(.010,-.236)],2,16)
# Exposed chip and small peeling vinyl repair at lower right shoulder, actual layered shapes.
patch=partmesh('Exposed veneer chip',[(.307,-.206,-.178),(.325,-.193,-.195),(.329,-.191,-.239),(.307,-.208,-.259),(.292,-.209,-.229),(.302,-.207,-.210)],[(0,1,2,3,4,5)],5,[[(0,.9),(1,.8),(1,.1),(.4,0),(0,.3),(0,.6)]])
# A thin chipped section of the upper vinyl fold exposes veneer's darker substrate.
partmesh('Lifted top vinyl edge', [(-.253,-.125,.294),(-.229,-.128,.297),(-.212,-.112,.294),(-.221,-.093,.296),(-.242,-.101,.298),(-.249,-.110,.295)],[(0,1,2,3,4,5)],5,[[(0,.2),(.35,0),(1,.3),(.75,1),(.2,.8),(.1,.4)]])
# handle has asymmetric load sag, bowed strap, rounded bends and metal anchors (not a box).
for sx in [-1,1]:
 bevelbox('Strap steel plate',(sx*.165,.006,.298),(.092,.077,.023),.012,4)
 bevelbox('Strap mount',(sx*.165,.006,.320),(.045,.054,.044),.010,3)
for i in range(23):
 t=i/22; xx=-.170+.340*t
 zz=.321+.103*(math.sin(pi*t)**.62)-.019*t+.009*math.sin(2*pi*t)
 yy=.006+.015*t+.007*math.sin(pi*t)
 # strap cross-section looks chunky, curved rectangular leather.
 if i==0:hvs=[]
 for y,z in [(-.027,-.010),(-.027,.007),(-.020,.013),(.020,.013),(.027,.007),(.027,-.010),(.019,-.014),(-.019,-.014)]:
   hvs.append((xx,yy+y,zz+z))
hfs=[];huvs=[]
for i in range(22):
 for j in range(8):
  q=(j+1)%8;hfs.append([i*8+j,i*8+q,(i+1)*8+q,(i+1)*8+j]);huvs.append([(i/22,j/8),(i/22,q/8),((i+1)/22,q/8),((i+1)/22,j/8)])
hfs.extend([list(range(7,-1,-1)),list(range(22*8,23*8))]);huvs.extend([[(.5,.5)]*8,[(.5,.5)]*8])
partmesh('Bent carry strap',hvs,hfs,3,huvs,True)
# Bedside-use rubber feet and back vent fans.
for sx in (-1,1):
 for sy in (-1,1):bevelbox('Rubber foot',(sx*.23,sy*.10,-.296),(.089,.070,.035),.010,3)
for i in range(6):
 bevelbox('Rear heatsink',(-.193+i*.077,.174,.18),(.036,.015,.085),.008,4)
bevelbox('Rear faded service label',(.12,.180,-.046),(.145,.006,.097),.005,7)
# consolidated carved cabinet and rings
mesh=bpy.data.meshes.new('Cabinet and recessed loudspeaker');mesh.from_pydata(V,[],F);mesh.update()
ob=bpy.data.objects.new('Feedback combo case and driver',mesh);bpy.context.collection.objects.link(ob)
for m in mats:mesh.materials.append(m)
layer=mesh.uv_layers.new(name='Surface')
for p,mi,cs in zip(mesh.polygons,MI,U):
 p.material_index=mi;p.use_smooth=True
 for j,lp in enumerate(p.loop_indices):layer.data[lp].uv=cs[j]
objs.append(ob)
# Apply geometric bevels, combine objects for one static renderable pickup with material submeshes.
bpy.ops.object.select_all(action='DESELECT')
for o in objs:
 bpy.context.view_layer.objects.active=o;o.select_set(True)
 for mo in list(o.modifiers):bpy.ops.object.modifier_apply(modifier=mo.name)
bpy.context.view_layer.objects.active=ob
# Some modifier operators may deselect others; explicitly select every asset mesh.
for o in objs:o.select_set(True)
bpy.ops.object.join()
ob=bpy.context.object;ob.name='Feedback portable combo'
# Centre the actual cabinet + asymmetric handle. Slight backward lean so front can read at gameplay angle.
for v in ob.data.vertices:
 x,y,z=v.co
 a=math.radians(14);v.co=(x,y*math.cos(a)+z*math.sin(a),z*math.cos(a)-y*math.sin(a)-.015)
# Blender's very small beveled corners may produce coincident edge vertices.
# Remove collapsed faces before export, retain UVs/material IDs and smooth groups.
bm=bmesh.new();bm.from_mesh(ob.data)
bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=.000001)
bmesh.ops.dissolve_degenerate(bm,edges=bm.edges[:],dist=.000001)
tiny=[f for f in bm.faces if f.calc_area()<1e-9]
if tiny:bmesh.ops.delete(bm,geom=tiny,context='FACES_ONLY')
bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
bm.to_mesh(ob.data);bm.free();ob.data.update()
bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,object_types={'MESH'},
 axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',bake_anim=False,path_mode='STRIP',add_leaf_bones=False,embed_textures=False)
print('FEEDBACK',len(ob.data.vertices),'verts',sum(len(p.vertices)-2 for p in ob.data.polygons),'triangles')
