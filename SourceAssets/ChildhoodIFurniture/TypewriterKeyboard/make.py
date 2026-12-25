"""Original measured keyboard and ball mouse. Run with kind argument from repo root."""
import bpy,bmesh,math,sys
from pathlib import Path
from mathutils import Vector
from math import pi,sin,cos
kind=sys.argv[-1];OUT=Path.cwd()/'Assets/_Game/Resources/ChildhoodIFurniture'/kind
bpy.ops.wm.read_factory_settings(use_empty=True)
m=bpy.data.materials.new('FPR_'+kind);m.use_nodes=True;m.diffuse_color=(.63,.60,.53,1);bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Roughness'].default_value=.65;tex=m.node_tree.nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(OUT/'ABSAtlas.png'));m.node_tree.links.new(tex.outputs['Color'],bs.inputs['Base Color'])
parts=[]
def mesh(name,verts,faces,tiles,sm=True,top=True):
 data=bpy.data.meshes.new(name);data.from_pydata(verts,[],faces);data.update();o=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(o);parts.append(o);data.materials.append(m)
 bm=bmesh.new();bm.from_mesh(data);bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(data);bm.free()
 uv=data.uv_layers.new(name='Atlas');mins=[min(v[i] for v in verts) for i in range(3)];maxs=[max(v[i] for v in verts) for i in range(3)]
 for p in data.polygons:
  p.use_smooth=sm and (len(p.vertices)==4 or ("sculpted button" in name and len(p.vertices)==3))
  t=tiles[p.index] if isinstance(tiles,list) else tiles
  dom=max(range(3),key=lambda j:abs(p.normal[j]));a,b=((1,2),(0,2),(0,1))[dom]
  for li in p.loop_indices:
   c=data.vertices[data.loops[li].vertex_index].co;u=(c[a]-mins[a])/max(1e-8,maxs[a]-mins[a]);v=(c[b]-mins[b])/max(1e-8,maxs[b]-mins[b])
   # text faces the audience at +Y: x reversed and y reversed (180 degrees)
   if t<112 and kind=='TypewriterKeyboard':u=1-u;v=1-v
   uv.data[li].uv=((t%16+.045+.91*u)/16,(t//16+.045+.91*v)/8)
 return o
def rounded(rx,ry,r,steps=4):
 v=[]
 for sx,sy,offset in [(1,1,0),(-1,1,90),(-1,-1,180),(1,-1,270)]:
  for j in range(steps+1):
   a=math.radians(offset+j*90/steps)
   v.append((sx*(rx-r)+r*cos(a),sy*(ry-r)+r*sin(a)))
 return v
def box(name,x,y,profiles,tiles,slant=0,steps=4):
 v=[];f=[];n=4*(steps+1)
 for z,rx,ry,r in profiles:
  for a,b in rounded(rx,ry,r,steps):v.append((x+a,y+b,z+slant*b))
 for i in range(len(profiles)-1):
  for j in range(n):f.append((i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j))
 f.extend([tuple(reversed(range(n))),tuple((len(profiles)-1)*n+j for j in range(n))])
 tt=([tiles[0]]*((len(profiles)-1)*n)+[tiles[0],tiles[1]]) if isinstance(tiles,tuple) else tiles
 return mesh(name,v,f,tt)
if kind=='TypewriterKeyboard':
 # Forward +Y, rear -Y. Slight upward incline at rear. Generic 2000s full-size layout.
 box('ABS lower case',0,0,[(.001,.239,.079,.009),(.004,.243,.083,.012),(.011,.245,.085,.014),(.021,.245,.085,.014),(.024,.242,.082,.011)],113)
 box('Ivory profiled upper shell',0,0,[(.024,.242,.082,.011),(.027,.244,.084,.013),(.031,.241,.081,.013),(.032,.237,.077,.010)],112,slant=-.10)
 box('Recessed charcoal switch plate',0,-.004,[(.033,.229,.070,.006),(.035,.230,.071,.006),(.037,.229,.070,.006)],114,slant=-.10)
 # Keyboard audience at +Y, their left corresponds Blender +X. Standard keyboard blocks.
 U=.0206; keyid=0
 def key(label,x,y,w=1,h=1):
  global keyid
  z=.039-.10*(y+.004)
  rx=w*U*.5-.00115;ry=h*.0194*.5-.00125
  # Sculpted skirt, taper, and eased cap top; unvarying geometry footprint.
  box(label,x,y,[(z,rx,ry,.0017),(z+.0025,rx,ry,.0017),(z+.010,rx-.0016,ry-.0015,.0020),(z+.012,rx-.0022,ry-.0020,.0020)],(115,keyid),steps=2)
  keyid+=1
 def row(labels,y,start=.226):
  x=start
  for a in labels:
   label,w=(a if isinstance(a,tuple) else (a,1))
   key(label,x-U*w*.5,y,w);x-=U*w
 row(['Esc']+[f'F{i}' for i in range(1,13)]+['PrtSc','ScrLk','Pause'],-.062)
 row(['Ё','1','2','3','4','5','6','7','8','9','0','-','=',('Back',2)],-.037)
 row([('Tab',1.5),'Q','W','E','R','T','Y','U','I','O','P','[',']',('\\',1.5)],-.017)
 row([('Caps',1.75),'A','S','D','F','G','H','J','K','L',';',"'",('Enter',2.25)],.003)
 row([('Shift',2.25),'Z','X','C','V','B','N','M',',','.','/',('Shift',2.75)],.023)
 row([('Ctrl',1.25),('Win',1.25),('Alt',1.25),('Space',6.25),('AltGr',1.25),('Win',1.25),('Menu',1.25),('Ctrl',1.25)],.043)
 for labels,y in [(['Ins','Home','PgUp'],-.037),(['Del','End','PgDn'],-.017)]:row(labels,y,-.089)
 key('Up',-.120,.023)
 row(['Left','Down','Right'],.043,-.089)
 # Numpad: space carefully allocated at right. Smaller pitch to fit original width.
 # All top surfaces keep same section height; 3D keycaps remain individually separated.
 for lab,x,y in [('Num',-.166,-.037),('/',-.189,-.037),('*',-.212,-.037),('-',-.235,-.037),('7',-.166,-.017),('8',-.189,-.017),('9',-.212,-.017),('+',-.235,-.007),('4',-.166,.003),('5',-.189,.003),('6',-.212,.003),('1',-.166,.023),('2',-.189,.023),('3',-.212,.023),('Enter',-.235,.033),('0',-.178,.043),('.',-.212,.043)]:
  # exact layout narrower keys near edge, overlap prevented by >2mm gaps
  key(lab,x+.009,y, (1.65 if lab=='0' else .82),1.85 if lab in ('+','Enter') else 1)
 for j in range(3):box('Recessed status light',-.17-j*.019,-.063,[(.043,.005,.0028,.001),(.044,.0045,.0024,.001)],118+j,steps=3)
 # molded identification plate near palm rest
 box('PC-104 badge',.181,.065,[(.030,.023,.005,.0015),(.031,.022,.0045,.0015)],117,steps=3)
else:
 # Body profile with continuous perimeter, wide rear and shallow rounded front.
 # Old buttons occupy +Y, cord routes -Y exactly as authored; preserve that silhouette.
 def shell(name,profiles,tile):
  v=[];f=[];N=40
  for z,rx,cy,ry in profiles:
   for j in range(N):
    a=2*pi*j/N
    taper=1-.13*sin(a);yy=cy+ry*sin(a)
    dz=.017*max(0,min(1,(yy+.015)/.03))*max(0,min(1,(z-.028)/.012)) if 'palm' in name else 0
    v.append((rx*cos(a)*taper,yy,z-dz))
  for i in range(len(profiles)-1):
   for j in range(N):f.append((i*N+j,i*N+(j+1)%N,(i+1)*N+(j+1)%N,(i+1)*N+j))
  f.extend([tuple(reversed(range(N))),tuple((len(profiles)-1)*N+j for j in range(N))])
  return mesh(name,v,f,tile)
 shell('Dark lower mouse skirt',[(.003,.027,-.008,.047),(.006,.030,-.008,.050),(.012,.032,-.008,.052),(.017,.032,-.008,.052),(.019,.031,-.008,.051)],113)
 shell('Sculpted ABS palm shell',[(.0185,.031,-.008,.051),(.023,.032,-.008,.052),(.031,.032,-.008,.052),(.041,.030,-.010,.048),(.049,.026,-.013,.042),(.053,.020,-.016,.031),(.054,.013,-.020,.018)],112)
 # slender separated sculpted button paddles, moderately dark grey, no added scrollwheel.
 # Two carefully contoured paddle panels sit flush with the sloping nose.
 controls=[(.0017,-.007,.0545),(.017,-.006,.0525),(.025,.002,.0498),(.028,.017,.0438),(.024,.033,.0368),(.014,.042,.0305),(.003,.043,.0315),(.0017,.027,.0398)]
 from mathutils import Vector
 def catmull(a,b,c,d,t):
  return .5*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t)
 for sx in (-1,1):
  P=[Vector(q) for q in controls];boundary=[]
  for i,q in enumerate(P):
   for j in range(4):boundary.append(catmull(P[(i-1)%len(P)],q,P[(i+1)%len(P)],P[(i+2)%len(P)],j/4))
  N=len(boundary);v=[];f=[]
  center=Vector((.0135,.015,.055))
  for alpha,offset in [(1,-.005),(1,-.001),(.94,.001)]:
   for q in boundary:
    # Preserve the center-divider gap, avoid big slab-like button walls.
    v.append((sx*max(.0014,center.x+(q.x-center.x)*alpha),center.y+(q.y-center.y)*alpha,q.z+offset))
  v.append((sx*center.x,center.y,center.z))
  for i in range(2):
   f.extend([(i*N+j,i*N+(j+1)%N,(i+1)*N+(j+1)%N,(i+1)*N+j) for j in range(N)])
  f.extend([(2*N+j,2*N+(j+1)%N,3*N) for j in range(N)])
  f.append(tuple(reversed(range(N))))
  mesh('Left sculpted button' if sx>0 else 'Right sculpted button',v,f,115)
 # underside rubber ball, circular socket rim and glides sit inside old floor envelope.
 def cyl(name,c,r,z,depth,tile):
  v=[];N=24
  for zz,rr in [(z,r*.93),(z+.001,r),(z+depth-.001,r),(z+depth,r*.93)]:
   v.extend([(c[0]+rr*cos(2*pi*j/N),c[1]+rr*sin(2*pi*j/N),zz) for j in range(N)])
  f=[(i*N+j,i*N+(j+1)%N,(i+1)*N+(j+1)%N,(i+1)*N+j) for i in range(3)for j in range(N)]
  f+=[tuple(reversed(range(N))),tuple(3*N+j for j in range(N))]
  return mesh(name,v,f,tile)
 cyl('Ball retaining ring',(0,-.008),.017,.003,.004,115);cyl('Rubber ball',(0,-.008),.013,.0023,.005,116)
 for x,y in [(-.018,-.033),(.018,-.033),(-.013,.026),(.013,.026)]:box('PTFE glide',x,y,[(.0023,.006,.003,.001),(.004,.006,.003,.001)],117,steps=3)
 # Preserve legacy cord centerline (rear exit, four control positions) and flat desk-support height.
 path=[(0,-.060,.019),(-.005,-.071,.017),(-.014,-.094,.0145),(-.020,-.106,.013),(-.031,-.120,.010),(-.042,-.133,.008),(-.047,-.138,.007),(-.058,-.136,.0067),(-.071,-.132,.0063),(-.085,-.130,.006)]
 V=[];F=[];N=12
 for i,p in enumerate(map(Vector,path)):
  t=(Vector(path[min(i+1,len(path)-1)])-Vector(path[max(0,i-1)])).normalized();b=t.cross(Vector((0,0,1))).normalized();k=t.cross(b).normalized()
  r=.0038
  V.extend([tuple(p+r*(b*cos(2*pi*j/N)+k*sin(2*pi*j/N))) for j in range(N)])
 for i in range(len(path)-1):
  F.extend([(i*N+j,i*N+(j+1)%N,(i+1)*N+(j+1)%N,(i+1)*N+j) for j in range(N)])
 F.extend([tuple(reversed(range(N))),tuple((len(path)-1)*N+j for j in range(N))])
 mesh('Continuous moulded rubber cord',V,F,116)
 # molded relief strain relief ribs, follow old cable exit direction
 for i in range(3):
  box('Cable relief',-.002*i,-.058-.003*i,[(.013-.0005*i,.005,.0015,.001),(.022-.001*i,.004,.0015,.001)],115,steps=2)
# Fit EXACT legacy measured envelope. Uniform-ish axis normalization keeps all support contacts.
bpy.ops.object.select_all(action='DESELECT')
for o in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();o=bpy.context.object;o.name=kind;o.data.name='FPR_'+kind
bounds={'TypewriterKeyboard':((-0.245,-.085,.000999987),(.245,.085,.061500013)), 'BallMouse':((-.086803779,-.141918406,.002196995),(.033,.044783641,.058))}
lo,hi=bounds[kind]
for i in range(3):
 a=min(v.co[i] for v in o.data.vertices);b=max(v.co[i] for v in o.data.vertices)
 for v in o.data.vertices:v.co[i]=lo[i]+(v.co[i]-a)*(hi[i]-lo[i])/(b-a)
o.data.update();bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,add_leaf_bones=False,mesh_smooth_type='FACE',bake_anim=False,path_mode='STRIP')
print('BUILT',kind,len(o.data.vertices),len(o.data.polygons))
