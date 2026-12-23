"""Generate FAMILY PORTRAIT's existing NOT GOOD ENOUGH art.
An original open school copybook with sewn spine, actual stacked pages and folded
paper. Blender 4.3.2, metres. Front faces -Y in Blender (+Z Unity).
blender -b -P SourceAssets/RewardModels/not_good_enough/make_copybook.py
"""
from pathlib import Path
import math
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
import bpy,bmesh
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[3];OUT=ROOT/'Assets/_Game/Resources/RewardModels/not_good_enough';OUT.mkdir(parents=True,exist_ok=True)
rng=np.random.default_rng(69279)
S=512;Y,X=np.mgrid[0:S,0:S];A=Image.new('RGB',(1024,1024))
def field(n):return (np.asarray(Image.fromarray(np.uint8(rng.uniform(30,225,(n,n)))).resize((S,S),Image.Resampling.BICUBIC)).astype(float)-127)/128
f=field(8);med=field(24);fine=field(62);edge=np.minimum.reduce([X,Y,S-1-X,S-1-Y]);wear=np.exp(-edge/15)
def line(draw,pts,c,width):
 # Soft uneven handwriting, actual freehand stroke interpolation with varying pressure.
 for i in range(len(pts)-1):
  a,b=pts[i],pts[i+1];w=max(1,int(width*(.86+.25*math.sin(1.7*i+.5))))
  draw.line([a,b],fill=c,width=w)
  r=w/2;draw.ellipse((b[0]-r,b[1]-r,b[0]+r,b[1]+r),fill=c)
digits={
 '1': [[(.19,.28),(.44,.07),(.38,.93)]],
 '2': [[(.05,.24),(.22,.07),(.47,.04),(.70,.14),(.76,.31),(.60,.54),(.22,.81),(.08,.91),(.81,.90)]],
 '3': [[(.08,.13),(.36,.06),(.67,.14),(.58,.42),(.35,.48),(.70,.53),(.76,.72),(.56,.91),(.15,.88)]],
 '4': [[(.53,.04),(.06,.61),(.84,.59)],[(.61,.12),(.63,.95)]],
 '5': [[(.75,.08),(.20,.08),(.10,.48),(.42,.43),(.69,.58),(.73,.73),(.49,.91),(.13,.88)]],
 '6': [[(.69,.08),(.37,.14),(.14,.46),(.11,.76),(.27,.94),(.58,.91),(.75,.69),(.50,.50),(.14,.55)]],
 '7': [[(.08,.11),(.80,.12),(.33,.90)]],
 '8': [[(.43,.48),(.16,.27),(.17,.13),(.42,.05),(.66,.16),(.70,.28),(.43,.48),(.14,.65),(.15,.84),(.42,.95),(.71,.91),(.79,.71),(.43,.48)]],
 '9': [[(.64,.43),(.32,.43),(.11,.26),(.17,.09),(.46,.04),(.71,.20),(.72,.49),(.55,.79),(.28,.92)]],
 '0': [[(.39,.05),(.15,.17),(.11,.64),(.26,.9),(.55,.91),(.72,.71),(.73,.26),(.61,.08),(.39,.05)]],
 '+': [[(.1,.48),(.8,.48)],[(.45,.16),(.46,.81)]],
 '-': [[(.12,.49),(.82,.48)]],
 '=': [[(.11,.37),(.83,.37)],[(.10,.66),(.84,.65)]],
 ' ': []
}
def handwritten(draw,txt,x,y,w,h,c=(48,61,83),th=3):
 for ch in txt:
   ox=float(rng.uniform(-1.5,1.5));oy=float(rng.uniform(-2.2,2.2));skew=float(rng.uniform(-.1,.10))
   for seg in digits.get(ch,[]):
    pts=[(x+ox+w*(p+skew*q)+float(rng.uniform(-.38,.38)),y+oy+h*q+float(rng.uniform(-.4,.4))) for p,q in seg]
    line(draw,pts,c,th)
   x+=w*1.04
for mi,c in enumerate([(198,185,158),(202,188,161),(177,160,127),(92,91,78)]):
  P=7*f+5*med+2.7*fine+rng.normal(0,1.7,(S,S))
  if mi in (0,1,2):
    # fibre, tea-colored edge discoloration and hand grime in the gutter.
    P-=wear*13+10*np.exp(-((X-39)/57)**2-((Y-470)/77)**2)
    P+=2.5*np.sin(Y*2.7+fine*4)*np.cos(X*2.2+med*4)
  else:
    P+=4*wear+3*np.sin(X*1.4)*np.cos(Y*1.2)
  rgb=np.clip(np.array(c)+P[...,None]*np.array([1.,1.05,1.15]),0,255)
  img=Image.fromarray(np.uint8(rgb));d=ImageDraw.Draw(img)
  if mi in (0,1):
    # school notebook ruling blends quietly into paper; margins remain visible.
    for y in range(52,480,39):
      d.line([(24,y),(487,y+int(rng.integers(-1,2)))],fill=(101,115,116),width=2)
    d.line([(68,29),(66,484)],fill=(157,97,82),width=2)
    if mi==0:
      # No names or plot messages. Just mundane childlike schoolwork, some mistaken and crossed out.
      for k,txt in enumerate(['24 + 18 = 32','57 - 29 = 38','36 + 16 = 52','18 + 7 = 24','42 - 8 = 34']):
        handwritten(d,txt,84,66+k*78,21,30,th=3)
      line(d,[(303,100),(324,96),(354,93),(385,87)],(148,52,43),4)
      line(d,[(297,179),(325,172),(359,160),(397,151)],(148,52,43),4)
    else:
      handwritten(d,'52 - 17 = 45',86,66,21,29,th=3)
      handwritten(d,'7 + 16 = 21',85,145,22,29,th=3)
      line(d,[(291,99),(353,94),(398,84)],(149,48,38),5)
      line(d,[(280,178),(320,173),(385,164)],(149,48,38),5)
      # A clear handwritten red grade and loose teacher's ring. 2 signifies a failing mark.
      cx,cy=285,303
      oval=[]
      for i in range(51):
        t=2*math.pi*i/50+.15
        oval.append((cx+141*math.cos(t)+3*math.sin(5*t),cy-114*math.sin(t)+2.4*math.cos(3*t)))
      line(d,oval,(151,39,32),10)
      # broad angry pen pressure; draw custom red 2, not a font or flat symbol mesh.
      z=[(229,269),(244,241),(266,228),(297,225),(326,240),(338,259),(330,282),(312,304),(275,335),(240,356),(221,369),(291,370),(358,366)]
      line(d,z,(147,36,32),14)
      line(d,[(268,404),(314,400),(367,387)],(151,42,33),7)
      # Faint crease at lower right follows rolled corner physically.
      line(d,[(407,498),(432,472),(464,454),(501,418)],(227,204,165),3)
  if mi==2:
    # Plain reverse and paper edge with irregular laminate strokes.
    for j in range(8):
      y=int(24+j*61+rng.integers(-4,4));d.line([(0,y),(512,y+int(rng.integers(-2,3)))],fill=(164,147,118),width=1)
  if mi==3:
    for j in range(24):
      x,y=rng.uniform(4,506,2);d.line([(x,y),(x+rng.uniform(3,27),y+rng.uniform(-4,6))],fill=(119,112,91),width=1)
  A.paste(img,((mi%2)*S,(mi//2)*S))
A.save(OUT/'CopybookPaper.png',optimize=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
names=['FP_CopybookLeft','FP_CopybookGrade','FP_CopybookStock','FP_CopybookCover']
rough=[.87,.86,.92,.78]
mats=[]
for name,r in zip(names,rough):
 m=bpy.data.materials.new(name);m.use_nodes=True;nt=m.node_tree;bs=nt.nodes.get('Principled BSDF');bs.inputs['Roughness'].default_value=r;bs.inputs['Metallic'].default_value=0
 im=nt.nodes.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(OUT/'CopybookPaper.png'),check_existing=True);nt.links.new(im.outputs['Color'],bs.inputs['Base Color']);mats.append(m)
def uv(mi,x,y):
    # Single atlas with defensive 1% insets.
    return ((mi%2+.012+.976*max(0,min(1,x)))/2,1-(mi//2+1-.012-.976*max(0,min(1,y)))/2)
vs=[];fs=[];uvs=[];mi=[]
def addv(v):vs.append(tuple(v));return len(vs)-1
def face(ids,m,coords):fs.append(list(ids));mi.append(m);uvs.append([uv(m,*c) for c in coords])
# The open book is two naturally bowed reams, not two planes. Central gutter at x=0 and low
# curvature rising at inner shoulder. Flexed top page lies over five individually modeled sheets.
def mid(side,w,h,u,v,level,kind):
    x=.008+u*w
    y=(v-.5)*h
    # asymmetric curved cover edges and age-related paper ripple
    x+=.0015*(u**3)*math.sin(21*v+side*.8)+.0012*(1-u)*math.sin(14*v)
    y+=.0016*math.cos(17*u+side*.7)*(.7+.3*abs(v-.5))
    # physically soften the sheet corners
    trim=max(0,(u+abs(v-.5)*2-1.955)/.045)
    x-=.0040*trim*trim
    y-=math.copysign(.0055*trim*trim,y)
    # Toward viewer = negative Y. Page roll off the stitched binding.
    lift=.016*math.exp(-((u-.18)/.19)**2)-.009*math.exp(-((u-.00)/.085)**2)+.010*u*u
    lift+=.0036*math.sin(3.2*u)*math.sin(5.1*v+.4*side)+level
    # Lower outer corner rolls on the exposed graded page, revealing the stock reverse.
    if kind=='grade':
        nX,nY=.74,-.672606998;d=max(0,nX*x+nY*y-.298);r=.035
        b=d-r*math.sin(d/r);x-=nX*b;y-=nY*b;lift+=r*(1-math.cos(d/r))
    if kind=='left':
        lift+=.038*max(0,(u+v-1.66)/.34)**2
    if kind=='cover':
        lift-=.007*(1-u)*math.sin(math.pi*v)**2
    tilt=math.radians(42)
    return Vector((side*x,y*math.sin(tilt)-lift*math.cos(tilt),y*math.cos(tilt)+lift*math.sin(tilt)))
def norm(side,w,h,u,v,level,kind):
 e=.0001
 a=mid(side,w,h,u+e,v,level,kind)-mid(side,w,h,u-e,v,level,kind)
 b=mid(side,w,h,u,v+e,level,kind)-mid(side,w,h,u,v-e,level,kind)
 return side*a.cross(b).normalized()
def sheet(side,w,h,level,kind,m,nx,ny,thickness):
    ids=[]
    for pole in (1,-1):
        for j in range(ny+1):
            for i in range(nx+1):
                u,v=i/nx,j/ny
                pos=mid(side,w,h,u,v,level,kind)+pole*(thickness/2)*norm(side,w,h,u,v,level,kind)
                ids.append(addv(pos))
    cnt=(nx+1)*(ny+1)
    def ix(i,j,s):return ids[s*cnt+j*(nx+1)+i]
    def coord(i,j,s):return (i/nx if side==1 else 1-i/nx,j/ny)
    back=3 if m==3 else 2
    for j in range(ny):
      for i in range(nx):
       pts=[(i,j),(i+1,j),(i+1,j+1),(i,j+1)]
       for s in (0,1):
        pp=pts if ((side==1) != (s==1)) else pts[::-1]
        face([ix(x,y,s) for x,y in pp],m if s==0 else back,[coord(x,y,s) for x,y in pp])
    perimeter=[(i,0) for i in range(nx)]+[(nx,j) for j in range(ny)]+[(i,ny) for i in range(nx,0,-1)]+[(0,j) for j in range(ny,0,-1)]
    if side==-1:perimeter=perimeter[::-1]
    for a,b in zip(perimeter,perimeter[1:]+perimeter[:1]):
      face([ix(*b,0),ix(*a,0),ix(*a,1),ix(*b,1)],back,[(.12,.18),(.22,.18),(.22,.20),(.12,.20)])
# Characteristic muted clothboard cover and visible paper edges, intentionally not oversized.
for side in [-1,1]:
 sheet(side,.318,.450,-.018,'cover',3,10,15,.008)
 for i in range(5):
    sheet(side,.301+(.0027*math.sin(i*2.1+side)),.431+(.0012*math.cos(i*2.3)), -.011+i*.0042,'stock',2,5,7,.0046)
 sheet(side,.302 if side==-1 else .307,.434,.0105,'left' if side==-1 else 'grade',0 if side==-1 else 1,22,26,.0031)
# Real bent central spine sewn at three points. A low rounded cloth gusset, not a second board.
tilt=math.radians(42)
sx=[]
for i in range(23):
 z=-.222+i*.444/22
 for j in range(12):
    a=2*math.pi*j/12;x=.021*math.cos(a)+.002*math.sin(z*12)
    l=-.020+.011*math.sin(a)+.004*math.sin(z*15)
    sx.append(addv((x,z*math.sin(tilt)-l*math.cos(tilt),z*math.cos(tilt)+l*math.sin(tilt))))
for i in range(22):
 for j in range(12):k=(j+1)%12;face([sx[i*12+j],sx[i*12+k],sx[(i+1)*12+k],sx[(i+1)*12+j]],3,[(j/12,i/22),(k/12,i/22),(k/12,(i+1)/22),(j/12,(i+1)/22)])
face(sx[:12][::-1],3,[(.5,.5)]*12);face(sx[-12:],3,[(.5,.5)]*12)
# Visible thread bridging the inside of the gutter, subtly raised and recessed in page holes.
for z in [-.139,.006,.134]:
  centers=[]
  for i in range(21):
    t=i/20;x=-.013+.026*t;level=.003+.0050*math.sin(math.pi*t)
    zz=z+.0025*math.sin(math.pi*t);centers.append(Vector((x,zz*math.sin(tilt)-level*math.cos(tilt),zz*math.cos(tilt)+level*math.sin(tilt))))
  ids=[]
  for i,p in enumerate(centers):
    for j in range(8):
      a=math.tau*j/8;r=.0015;ids.append(addv(p+Vector((0,r*math.sin(a),r*math.cos(a)))))
  for i in range(20):
   for j in range(8):
    k=(j+1)%8;face([ids[i*8+j],ids[i*8+k],ids[(i+1)*8+k],ids[(i+1)*8+j]],3,[(.2,.3),(.25,.3),(.25,.34),(.2,.34)])
  face(ids[:8][::-1],3,[(.4,.4)]*8);face(ids[-8:],3,[(.4,.4)]*8)
mesh=bpy.data.meshes.new('Copybook sewn signatures');mesh.from_pydata(vs,[],fs);mesh.update()
obj=bpy.data.objects.new('Not Good Enough open copybook',mesh);bpy.context.collection.objects.link(obj)
for mat in mats:mesh.materials.append(mat)
ly=mesh.uv_layers.new(name='Surface')
for p,m,cs in zip(mesh.polygons,mi,uvs):
    p.material_index=m;p.use_smooth=True
    for j,lp in enumerate(p.loop_indices):ly.data[lp].uv=cs[j]
# Keep genuine seams and layered page intersections; remove only imperceptibly degenerate edges.
bm=bmesh.new();bm.from_mesh(mesh)
# Closed page winding is authored explicitly: preserve printed front direction.
# Auto recalc may flip the almost-flat curved right leaf when volume is numerically small.
tiny=[f for f in bm.faces if f.calc_area()<1e-12]
if tiny:bmesh.ops.delete(bm,geom=tiny,context='FACES_ONLY')
bm.to_mesh(mesh);bm.free();mesh.update()
obj.select_set(True);bpy.context.view_layer.objects.active=obj
bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,object_types={'MESH'},
 axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',bake_anim=False,path_mode='STRIP',add_leaf_bones=False,embed_textures=False)
print('COPYBOOK',len(mesh.vertices),'verts',sum(len(p.vertices)-2 for p in mesh.polygons),'triangles')
